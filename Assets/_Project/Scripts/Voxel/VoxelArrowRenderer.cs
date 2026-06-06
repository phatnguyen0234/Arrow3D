using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class VoxelArrowRenderer : MonoBehaviour
{
    private const string BodyNamePrefix = "Body_";
    private const string HitboxNamePrefix = "Hitbox_";
    private const string HeadName = "Head";
    private static Material fallbackArrowMaterial;

    [SerializeField] private float lineWidth = 0.14f;
    [SerializeField] private float hitboxWidthMultiplier = 2.25f;
    [SerializeField] private float arrowHeadLength = 0.09f;
    [SerializeField] private float arrowHeadAngle = 28f;
    [SerializeField] private Color normalColor = new Color(0.09f, 0.11f, 0.25f, 1f);
    [SerializeField] private Color activeColor = new Color(0.3f, 0.47f, 0.96f, 1f);
    [SerializeField] private Color errorColor = Color.red;
    [SerializeField] private Material lineMaterial;

    private Color currentColor;

    private void Awake()
    {
        currentColor = normalColor;
    }

    public void Configure(float width, float headLength, float headAngle, Color color, Material material)
    {
        lineWidth = Mathf.Max(0.001f, width);
        arrowHeadLength = Mathf.Max(0.001f, headLength);
        arrowHeadAngle = Mathf.Clamp(headAngle, 5f, 80f);
        lineMaterial = material;
    }

    public void SetNormalColor()
    {
        currentColor = normalColor;
        ApplyCurrentColor();
    }

    public void SetActiveColor()
    {
        currentColor = activeColor;
        ApplyCurrentColor();
    }

    public void SetErrorColor()
    {
        currentColor = errorColor;
        ApplyCurrentColor();
    }

    public float GetHitboxRadius()
    {
        return Mathf.Max(lineWidth * hitboxWidthMultiplier * 0.5f, 0.025f);
    }

    public void Render(VoxelArrowData arrow, float blockSpacing, float surfaceOffset, Vector3 levelOffset)
    {
        Clear();

        if (arrow == null || !arrow.HasValidPath())
        {
            return;
        }

        float renderSurfaceOffset = Mathf.Max(surfaceOffset, lineWidth * 0.55f);
        List<SurfaceRenderSegment> segments = BuildRenderSegments(arrow.path, blockSpacing, renderSurfaceOffset, levelOffset);
        if (segments.Count == 0)
        {
            return;
        }

        for (int i = 0; i < segments.Count; i++)
        {
            CreateLineRenderer($"{BodyNamePrefix}{i:00}", segments[i].Points, lineWidth);
        }

        RenderArrowHead(arrow.path[arrow.path.Count - 1], segments, blockSpacing);
    }

    public void RenderContactPath(IReadOnlyList<Vector3> localPositions, Vector3 headNormal)
    {
        Clear();

        if (localPositions == null || localPositions.Count < 2)
        {
            return;
        }

        CreateLineRenderer(BodyNamePrefix + "Contact", localPositions, lineWidth, false);
        RenderContactArrowHead(localPositions, headNormal);
    }

    public void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyTarget(transform.GetChild(i).gameObject);
        }
    }

    private List<SurfaceRenderSegment> BuildRenderSegments(
        IReadOnlyList<VoxelSurfacePoint> points,
        float blockSpacing,
        float surfaceOffset,
        Vector3 levelOffset)
    {
        List<SurfaceRenderSegment> segments = new List<SurfaceRenderSegment>();
        SurfaceRenderSegment current = null;

        for (int i = 0; i < points.Count - 1; i++)
        {
            VoxelSurfacePoint from = points[i];
            VoxelSurfacePoint to = points[i + 1];
            Vector3 fromPosition = VoxelSurfaceGeometry.GetSurfaceCenter(from, blockSpacing, surfaceOffset, levelOffset);
            Vector3 toPosition = VoxelSurfaceGeometry.GetSurfaceCenter(to, blockSpacing, surfaceOffset, levelOffset);

            if (from.faceId == to.faceId)
            {
                if (current == null || current.FaceId != from.faceId)
                {
                    current = new SurfaceRenderSegment(from.faceId);
                    current.Points.Add(fromPosition);
                    segments.Add(current);
                }
                else if (current.Points.Count == 0 || current.Points[current.Points.Count - 1] != fromPosition)
                {
                    current.Points.Add(fromPosition);
                }

                current.Points.Add(toPosition);
                continue;
            }

            AddSegmentIfValid(segments, current);
            current = null;

            if (VoxelSurfaceGeometry.TryGetSurfaceTransitionPoints(
                from,
                to,
                blockSpacing,
                surfaceOffset,
                levelOffset,
                out Vector3 fromEdge,
                out Vector3 toEdge))
            {
                SurfaceRenderSegment transitionSegment = new SurfaceRenderSegment(to.faceId);
                AddPointIfDifferent(transitionSegment.Points, fromPosition);
                AddPointIfDifferent(transitionSegment.Points, fromEdge);
                AddPointIfDifferent(transitionSegment.Points, toEdge);
                AddPointIfDifferent(transitionSegment.Points, toPosition);
                AddSegmentIfValid(segments, transitionSegment);
            }
            else
            {
                SurfaceRenderSegment fallbackSegment = new SurfaceRenderSegment(from.faceId);
                AddPointIfDifferent(fallbackSegment.Points, fromPosition);
                AddPointIfDifferent(fallbackSegment.Points, toPosition);
                AddSegmentIfValid(segments, fallbackSegment);
            }
        }

        AddSegmentIfValid(segments, current);
        return segments;
    }

    private void RenderArrowHead(VoxelSurfacePoint headPoint, IReadOnlyList<SurfaceRenderSegment> segments, float blockSpacing)
    {
        SurfaceRenderSegment headSegment = null;
        for (int i = segments.Count - 1; i >= 0; i--)
        {
            if (segments[i].Points.Count >= 2)
            {
                headSegment = segments[i];
                break;
            }
        }

        if (headSegment == null)
        {
            return;
        }

        Vector3 tip = headSegment.Points[headSegment.Points.Count - 1];
        Vector3 previous = headSegment.Points[headSegment.Points.Count - 2];
        Vector3 direction = tip - previous;
        if (direction.sqrMagnitude <= Mathf.Epsilon)
        {
            return;
        }

        direction.Normalize();
        Vector3 normal = VoxelSurfaceGeometry.GetFaceNormal(headPoint.faceId);
        float headLength = Mathf.Clamp(arrowHeadLength, lineWidth * 0.65f, blockSpacing * 0.4f);
        Vector3 back = -direction;
        Vector3 left = tip + Quaternion.AngleAxis(arrowHeadAngle, normal) * back * headLength;
        Vector3 right = tip + Quaternion.AngleAxis(-arrowHeadAngle, normal) * back * headLength;

        CreateLineRenderer(HeadName, new[] { left, tip, right }, lineWidth * 0.95f);
    }

    private void RenderContactArrowHead(IReadOnlyList<Vector3> localPositions, Vector3 headNormal)
    {
        if (localPositions == null || localPositions.Count < 2)
        {
            return;
        }

        Vector3 tip = localPositions[localPositions.Count - 1];
        Vector3 previous = localPositions[localPositions.Count - 2];
        Vector3 direction = tip - previous;
        if (direction.sqrMagnitude <= Mathf.Epsilon)
        {
            return;
        }

        direction.Normalize();
        Vector3 normal = headNormal.sqrMagnitude > Mathf.Epsilon ? headNormal.normalized : Vector3.up;
        float headLength = Mathf.Clamp(arrowHeadLength, lineWidth * 0.65f, 1f);
        Vector3 back = -direction;
        Vector3 left = tip + Quaternion.AngleAxis(arrowHeadAngle, normal) * back * headLength;
        Vector3 right = tip + Quaternion.AngleAxis(-arrowHeadAngle, normal) * back * headLength;

        CreateLineRenderer(HeadName, new[] { left, tip, right }, lineWidth * 0.95f, false);
    }

    private LineRenderer CreateLineRenderer(string objectName, IReadOnlyList<Vector3> points, float width, bool createHitboxes = true)
    {
        if (points == null || points.Count < 2)
        {
            return null;
        }

        GameObject lineObject = new GameObject(objectName);
        lineObject.transform.SetParent(transform, false);

        LineRenderer lineRenderer = lineObject.AddComponent<LineRenderer>();
        ConfigureLineRenderer(lineRenderer, width);

        Vector3[] positions = new Vector3[points.Count];
        for (int i = 0; i < points.Count; i++)
        {
            positions[i] = points[i];
        }

        lineRenderer.positionCount = positions.Length;
        lineRenderer.SetPositions(positions);
        if (createHitboxes)
        {
            CreateHitboxes(lineObject.transform, points, width);
        }
        return lineRenderer;
    }

    private void CreateHitboxes(Transform parent, IReadOnlyList<Vector3> points, float width)
    {
        VoxelArrowMovement owner = GetComponentInParent<VoxelArrowMovement>();
        float radius = Mathf.Max(width * hitboxWidthMultiplier * 0.5f, 0.025f);

        for (int i = 0; i < points.Count - 1; i++)
        {
            Vector3 start = points[i];
            Vector3 end = points[i + 1];
            Vector3 segment = end - start;
            float length = segment.magnitude;
            if (length <= 0.0001f)
            {
                continue;
            }

            GameObject hitboxObject = new GameObject($"{HitboxNamePrefix}{i:00}");
            hitboxObject.transform.SetParent(parent, false);
            hitboxObject.transform.localPosition = (start + end) * 0.5f;
            hitboxObject.transform.localRotation = Quaternion.FromToRotation(Vector3.up, segment.normalized);

            CapsuleCollider collider = hitboxObject.AddComponent<CapsuleCollider>();
            collider.isTrigger = true;
            collider.direction = 1;
            collider.radius = radius;
            collider.height = Mathf.Max(length + radius * 2f, radius * 2f);

            VoxelArrowHitbox hitbox = hitboxObject.AddComponent<VoxelArrowHitbox>();
            hitbox.Configure(owner);
        }
    }

    private void ConfigureLineRenderer(LineRenderer lineRenderer, float width)
    {
        lineRenderer.useWorldSpace = false;
        lineRenderer.startWidth = width;
        lineRenderer.endWidth = width;
        lineRenderer.numCapVertices = 6;
        lineRenderer.numCornerVertices = 6;
        lineRenderer.alignment = LineAlignment.View;
        lineRenderer.textureMode = LineTextureMode.Stretch;
        lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
        lineRenderer.receiveShadows = false;

        Material materialInstance = CreateRuntimeLineMaterial();
        lineRenderer.material = materialInstance;
        ApplyColorToLineRenderer(lineRenderer);
    }

    private Material GetArrowMaterial()
    {
        Material material = lineMaterial != null ? lineMaterial : GetFallbackArrowMaterial();
        return material;
    }

    private void ApplyCurrentColor()
    {
        LineRenderer[] renderers = GetComponentsInChildren<LineRenderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            ApplyColorToLineRenderer(renderers[i]);
        }
    }

    private Material CreateRuntimeLineMaterial()
    {
        Material sourceMaterial = GetArrowMaterial();
        Material runtimeMaterial = new Material(sourceMaterial)
        {
            name = $"{sourceMaterial.name}_VoxelArrowRuntime"
        };

        if (runtimeMaterial.HasProperty("_Color"))
        {
            runtimeMaterial.color = currentColor;
        }

        return runtimeMaterial;
    }

    private void ApplyColorToLineRenderer(LineRenderer lineRenderer)
    {
        if (lineRenderer == null)
        {
            return;
        }

        lineRenderer.startColor = currentColor;
        lineRenderer.endColor = currentColor;

        Material runtimeMaterial = lineRenderer.material;
        if (runtimeMaterial != null && runtimeMaterial.HasProperty("_Color"))
        {
            runtimeMaterial.color = currentColor;
        }
    }

    private static Material GetFallbackArrowMaterial()
    {
        if (fallbackArrowMaterial != null)
        {
            return fallbackArrowMaterial;
        }

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Color");
        }

        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        fallbackArrowMaterial = new Material(shader)
        {
            name = "VoxelArrow_FallbackLineMaterial"
        };
        fallbackArrowMaterial.color = Color.black;
        return fallbackArrowMaterial;
    }

    private static void AddSegmentIfValid(List<SurfaceRenderSegment> segments, SurfaceRenderSegment segment)
    {
        if (segment == null || segment.Points.Count < 2)
        {
            return;
        }

        if (!segments.Contains(segment))
        {
            segments.Add(segment);
        }
    }

    private static void AddPointIfDifferent(List<Vector3> points, Vector3 point)
    {
        if (points.Count == 0 || (points[points.Count - 1] - point).sqrMagnitude > 0.000001f)
        {
            points.Add(point);
        }
    }

    private static void DestroyTarget(Object target)
    {
        if (target == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(target);
        }
        else
        {
            DestroyImmediate(target);
        }
    }

    private sealed class SurfaceRenderSegment
    {
        public SurfaceRenderSegment(CubeFaceId faceId)
        {
            FaceId = faceId;
        }

        public CubeFaceId FaceId { get; }
        public List<Vector3> Points { get; } = new List<Vector3>();
    }
}
