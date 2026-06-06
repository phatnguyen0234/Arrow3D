using System;
using System.Collections.Generic;
using UnityEngine;

public class VoxelArrowMovement : MonoBehaviour
{
    [SerializeField] private float speed = 30f;
    [SerializeField] private int escapePaddingSteps = 3;
    [SerializeField] private float collisionRollbackDelay = 0.06f;
    [SerializeField] private bool destroyWhenCleared = true;

    private readonly List<VoxelSurfacePoint> basePath = new List<VoxelSurfacePoint>();
    private readonly List<VoxelSurfacePoint> runtimePath = new List<VoxelSurfacePoint>();
    private HashSet<VoxelBlockKey> blockSet = new HashSet<VoxelBlockKey>();
    private VoxelArrowRenderer arrowRenderer;
    private VoxelArrowOccupancyManager occupancyManager;
    private VoxelArrowData runtimeArrow;
    private float blockSpacing = 1f;
    private float surfaceOffset = 0.06f;
    private Vector3 levelOffset;
    private bool hasCleared;
    private bool hasEverCollided;
    private bool isMoving;
    private bool isResolvingCollision;
    private bool isEscaping;
    private int escapedSteps;
    private float stepTimer;

    public event Action<VoxelArrowMovement> CollisionOccurred;
    public event Action<VoxelArrowMovement> ArrowCleared;

    public void Configure(
        VoxelArrowData sourceArrow,
        VoxelArrowRenderer renderer,
        VoxelArrowOccupancyManager occupancy,
        IReadOnlyList<VoxelBlockData> levelBlocks,
        float spacing,
        float offset,
        Vector3 levelOffset)
    {
        arrowRenderer = renderer;
        occupancyManager = occupancy;
        blockSpacing = spacing;
        surfaceOffset = offset;
        this.levelOffset = levelOffset;
        blockSet = VoxelSurfaceUtility.BuildBlockSet(levelBlocks);

        basePath.Clear();
        runtimePath.Clear();
        if (sourceArrow != null && sourceArrow.path != null)
        {
            basePath.AddRange(sourceArrow.path);
            runtimePath.AddRange(sourceArrow.path);
        }

        runtimeArrow = new VoxelArrowData
        {
            arrowId = sourceArrow != null ? sourceArrow.arrowId : name
        };
        runtimeArrow.SetPath(runtimePath);

        hasCleared = false;
        isResolvingCollision = false;
        RefreshRender();
        ApplyCurrentVisualState();
    }

    public void StartMove()
    {
        if (hasCleared || isResolvingCollision || isMoving || runtimePath.Count < 2)
        {
            return;
        }

        if (arrowRenderer != null && !hasEverCollided)
        {
            arrowRenderer.SetActiveColor();
        }

        isMoving = true;
        isEscaping = false;
        escapedSteps = 0;
        stepTimer = 0f;
    }

    private void FixedUpdate()
    {
        if (!isMoving || isResolvingCollision)
        {
            return;
        }

        stepTimer += speed * Time.fixedDeltaTime;
        while (stepTimer >= 1f && isMoving)
        {
            stepTimer -= 1f;
            StepMove();
        }
    }

    private void StepMove()
    {
        if (runtimePath.Count < 2)
        {
            StopMove();
            return;
        }

        VoxelSurfacePoint secondLast = runtimePath[runtimePath.Count - 2];
        VoxelSurfacePoint head = runtimePath[runtimePath.Count - 1];
        if (!VoxelSurfaceUtility.TryGetMoveDirection(secondLast, head, out SurfaceDirection direction))
        {
            Debug.LogWarning($"{name} cannot move because its head direction is not on one face.");
            StopMove();
            return;
        }

        VoxelSurfacePoint nextHead = VoxelSurfaceUtility.AdvanceOnSameFaceUnchecked(head, direction);
        bool nextHeadOnSurface = VoxelSurfaceUtility.BlockExists(blockSet, nextHead.Block) &&
                                 VoxelSurfaceUtility.IsOuterFace(blockSet, nextHead);
        VoxelSurfacePoint tail = runtimePath[0];
        List<VoxelSurfacePoint> candidatePath = CreateCandidatePath(nextHead);

        if (nextHeadOnSurface && occupancyManager != null && occupancyManager.TryGetOwner(new VoxelSurfacePointKey(nextHead), out VoxelArrowMovement owner))
        {
            float contactT = 1f;
            if (!TryGetCollisionContactT(owner, head, nextHead, out contactT))
            {
                contactT = 1f;
            }

            StartCoroutine(ShowCollisionAndRollback(candidatePath, contactT));
            return;
        }

        if (nextHeadOnSurface && occupancyManager != null)
        {
            occupancyManager.TryCommitStep(this, tail, nextHead, out _);
        }
        else if (!nextHeadOnSurface && occupancyManager != null)
        {
            occupancyManager.RemoveTail(this, tail);
        }

        runtimePath.RemoveAt(0);
        runtimePath.Add(nextHead);

        if (!nextHeadOnSurface)
        {
            isEscaping = true;
            escapedSteps++;
        }
        else if (isEscaping)
        {
            // If the data ever re-enters an outer surface, continue normally instead of clearing early.
            isEscaping = false;
            escapedSteps = 0;
        }

        RefreshRender();

        if (isEscaping && escapedSteps >= Mathf.Max(1, escapePaddingSteps))
        {
            ClearArrow();
        }
    }

    private void StopMove()
    {
        isMoving = false;
        isEscaping = false;
        escapedSteps = 0;
        ApplyCurrentVisualState();
    }

    private void ClearArrow()
    {
        StopMove();
        hasCleared = true;
        ArrowCleared?.Invoke(this);
        Debug.Log($"{name} cleared.");
        if (occupancyManager != null)
        {
            occupancyManager.UnregisterArrowPath(this, runtimePath);
        }

        if (destroyWhenCleared)
        {
            Destroy(gameObject);
        }
    }

    private void HandleCollision()
    {
        StopMove();
        hasEverCollided = true;
        CollisionOccurred?.Invoke(this);
        ApplyCurrentVisualState();
    }

    private void ResetToBasePath()
    {
        runtimePath.Clear();
        for (int i = 0; i < basePath.Count; i++)
        {
            runtimePath.Add(basePath[i]);
        }

        RefreshRender();
    }

    private void RefreshRender()
    {
        if (runtimeArrow == null)
        {
            return;
        }

        runtimeArrow.SetPath(runtimePath);
        if (arrowRenderer != null)
        {
            arrowRenderer.Render(runtimeArrow, blockSpacing, surfaceOffset, levelOffset);
            ApplyCurrentVisualState();
        }
    }

    public static bool TryStartClosestArrowFromRay(Ray ray)
    {
        RaycastHit[] hits = Physics.RaycastAll(ray, float.MaxValue, ~0, QueryTriggerInteraction.Collide);
        if (hits == null || hits.Length == 0)
        {
            return false;
        }

        Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));
        for (int i = 0; i < hits.Length; i++)
        {
            VoxelArrowHitbox hitbox = hits[i].collider.GetComponentInParent<VoxelArrowHitbox>();
            VoxelArrowMovement arrow = hitbox != null && hitbox.Owner != null
                ? hitbox.Owner
                : hits[i].collider.GetComponentInParent<VoxelArrowMovement>();

            if (arrow == null || !arrow.CanStartFromPointer())
            {
                continue;
            }

            arrow.StartMove();
            return true;
        }

        return false;
    }

    private bool CanStartFromPointer()
    {
        return !hasCleared && !isResolvingCollision && !isMoving && runtimePath.Count >= 2 && isActiveAndEnabled;
    }

    public IReadOnlyList<VoxelSurfacePoint> GetRuntimePath()
    {
        return runtimePath;
    }

    public List<VoxelSurfacePoint> GetRuntimePathCopy()
    {
        return new List<VoxelSurfacePoint>(runtimePath);
    }

    public IReadOnlyList<VoxelSurfacePoint> GetBasePath()
    {
        return basePath;
    }

    public string ArrowId => runtimeArrow != null && !string.IsNullOrWhiteSpace(runtimeArrow.arrowId)
        ? runtimeArrow.arrowId
        : name;

    public bool HasEverCollided => hasEverCollided;
    public bool HasCleared => hasCleared;

    public void RestoreRuntimeState(IReadOnlyList<VoxelSurfacePoint> restoredPath, bool restoredHasEverCollided)
    {
        StopMove();
        hasCleared = false;
        hasEverCollided = restoredHasEverCollided;

        runtimePath.Clear();
        if (restoredPath != null)
        {
            for (int i = 0; i < restoredPath.Count; i++)
            {
                runtimePath.Add(restoredPath[i]);
            }
        }

        if (runtimePath.Count < 2)
        {
            runtimePath.Clear();
            for (int i = 0; i < basePath.Count; i++)
            {
                runtimePath.Add(basePath[i]);
            }
        }

        RefreshRender();
        ApplyCurrentVisualState();
    }

    private void ApplyCurrentVisualState()
    {
        if (arrowRenderer == null)
        {
            return;
        }

        if (hasEverCollided)
        {
            arrowRenderer.SetErrorColor();
            return;
        }

        if (isMoving)
        {
            arrowRenderer.SetActiveColor();
            return;
        }

        arrowRenderer.SetNormalColor();
    }

    private void OnDestroy()
    {
        if (occupancyManager != null)
        {
            occupancyManager.UnregisterArrowPath(this, runtimePath);
        }
    }

    private List<VoxelSurfacePoint> CreateCandidatePath(VoxelSurfacePoint nextHead)
    {
        List<VoxelSurfacePoint> candidatePath = new List<VoxelSurfacePoint>(runtimePath.Count);
        for (int i = 1; i < runtimePath.Count; i++)
        {
            candidatePath.Add(runtimePath[i]);
        }

        candidatePath.Add(nextHead);
        return candidatePath;
    }

    private System.Collections.IEnumerator ShowCollisionAndRollback(IReadOnlyList<VoxelSurfacePoint> candidatePath, float contactT)
    {
        isResolvingCollision = true;
        isMoving = false;
        stepTimer = 0f;

        RenderContactPose(candidatePath, contactT);
        HandleCollision();

        yield return new WaitForSeconds(collisionRollbackDelay);

        if (occupancyManager != null)
        {
            occupancyManager.UnregisterArrowPath(this, runtimePath);
        }

        ResetToBasePath();

        if (occupancyManager != null)
        {
            if (!occupancyManager.RegisterArrowPath(this, runtimePath))
            {
                Debug.LogWarning($"{name} failed to restore its base occupancy after collision.");
            }
        }

        isResolvingCollision = false;
        ApplyCurrentVisualState();
    }

    private void RenderContactPose(IReadOnlyList<VoxelSurfacePoint> candidatePath, float contactT)
    {
        if (arrowRenderer == null)
        {
            return;
        }

        List<Vector3> contactPositions = BuildContactRenderPositions(candidatePath, contactT);
        if (contactPositions.Count < 2)
        {
            return;
        }

        VoxelSurfacePoint headPoint = candidatePath[candidatePath.Count - 1];
        Vector3 headNormal = VoxelSurfaceGeometry.GetFaceNormal(headPoint.faceId);
        arrowRenderer.RenderContactPath(contactPositions, headNormal);
    }

    private bool TryGetCollisionContactT(
        VoxelArrowMovement targetOwner,
        VoxelSurfacePoint currentHead,
        VoxelSurfacePoint nextHead,
        out float contactT)
    {
        contactT = 1f;
        if (targetOwner == null || arrowRenderer == null)
        {
            return false;
        }

        Vector3 oldHeadWorld = VoxelSurfaceGeometry.GetSurfaceCenter(currentHead, blockSpacing, surfaceOffset, levelOffset);
        Vector3 newHeadWorld = VoxelSurfaceGeometry.GetSurfaceCenter(nextHead, blockSpacing, surfaceOffset, levelOffset);
        Vector3 movement = newHeadWorld - oldHeadWorld;
        float fullDistance = movement.magnitude;
        if (fullDistance <= 0.0001f)
        {
            return false;
        }

        Vector3 direction = movement / fullDistance;
        float castRadius = arrowRenderer.GetHitboxRadius();
        RaycastHit[] hits = Physics.SphereCastAll(
            oldHeadWorld,
            castRadius,
            direction,
            fullDistance,
            ~0,
            QueryTriggerInteraction.Collide);

        if (hits == null || hits.Length == 0)
        {
            return false;
        }

        Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));
        for (int i = 0; i < hits.Length; i++)
        {
            Collider collider = hits[i].collider;
            if (collider == null)
            {
                continue;
            }

            VoxelArrowHitbox hitbox = collider.GetComponent<VoxelArrowHitbox>();
            if (hitbox == null || hitbox.Owner != targetOwner)
            {
                continue;
            }

            contactT = Mathf.Clamp01(hits[i].distance / fullDistance);
            return true;
        }

        return false;
    }

    private List<Vector3> BuildContactRenderPositions(IReadOnlyList<VoxelSurfacePoint> candidatePath, float contactT)
    {
        List<Vector3> contactPositions = new List<Vector3>();
        if (candidatePath == null || candidatePath.Count != runtimePath.Count)
        {
            return contactPositions;
        }

        float clampedT = Mathf.Clamp01(contactT);
        for (int i = 0; i < runtimePath.Count; i++)
        {
            Vector3 from = VoxelSurfaceGeometry.GetSurfaceCenter(runtimePath[i], blockSpacing, surfaceOffset, levelOffset);
            Vector3 to = VoxelSurfaceGeometry.GetSurfaceCenter(candidatePath[i], blockSpacing, surfaceOffset, levelOffset);
            contactPositions.Add(Vector3.Lerp(from, to, clampedT));
        }

        return contactPositions;
    }
}
