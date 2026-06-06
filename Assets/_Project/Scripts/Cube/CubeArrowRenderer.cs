using System.Collections.Generic;
using UnityEngine;

public class CubeArrowRenderer : MonoBehaviour
{
    private const string BodyRootName = "BodySegments";
    private const string ArrowHeadName = "ArrowHead";

    [SerializeField] private float lineWidth = 0.035f;
    [SerializeField] private float arrowHeadLength = 0.12f;
    [SerializeField] private float arrowHeadAngle = 28f;
    [SerializeField] private int cornerVertices = 6;
    [SerializeField] private int endCapVertices = 6;
    [SerializeField] private Color normalColor = new Color(0.09f, 0.11f, 0.25f, 1f);
    [SerializeField] private Material lineMaterial;

    private readonly List<LineRenderer> bodyRenderers = new List<LineRenderer>();
    private LineRenderer arrowHeadRenderer;
    private Transform bodyRoot;

    public void Render(CubeArrowData arrow, CubeBoardRenderer boardRenderer)
    {
        Clear();
        EnsureRoots();

        if (arrow == null || !arrow.HasValidPath() || boardRenderer == null)
        {
            return;
        }

        RenderBody(arrow.path.points, boardRenderer);
        RenderArrowHead(arrow.path.points, boardRenderer);
    }

    public void Clear()
    {
        if (bodyRoot != null)
        {
            DestroyChildren(bodyRoot);
        }

        for (int i = bodyRenderers.Count - 1; i >= 0; i--)
        {
            LineRenderer renderer = bodyRenderers[i];
            if (renderer != null)
            {
                DestroyTarget(renderer.gameObject);
            }
        }

        bodyRenderers.Clear();

        if (arrowHeadRenderer != null)
        {
            arrowHeadRenderer.positionCount = 0;
        }
    }

    private void RenderBody(IReadOnlyList<SurfacePoint> points, CubeBoardRenderer boardRenderer)
    {
        List<Vector3> currentSegment = new List<Vector3>();
        CubeBoardFace currentFace = null;

        for (int i = 0; i < points.Count; i++)
        {
            SurfacePoint point = points[i];
            if (!boardRenderer.TryGetFace(point.faceId, out CubeBoardFace face))
            {
                FlushSegment(currentSegment, currentFace);
                currentSegment.Clear();
                currentFace = null;
                continue;
            }

            if (currentFace != null && face.FaceId != currentFace.FaceId)
            {
                FlushSegment(currentSegment, currentFace);
                currentSegment.Clear();
            }

            currentFace = face;
            currentSegment.Add(face.GetLocalSurfacePosition(point.x, point.y));
        }

        FlushSegment(currentSegment, currentFace);
    }

    private void RenderArrowHead(IReadOnlyList<SurfacePoint> points, CubeBoardRenderer boardRenderer)
    {
        if (points == null || points.Count < 2 || arrowHeadRenderer == null)
        {
            return;
        }

        SurfacePoint previousPoint = points[points.Count - 2];
        SurfacePoint headPoint = points[points.Count - 1];

        if (!boardRenderer.TryGetFace(headPoint.faceId, out CubeBoardFace headFace))
        {
            return;
        }

        if (!CubeSurfaceTopology.TryGetDirection(
                previousPoint,
                headPoint,
                headFace.GridWidth,
                headFace.GridHeight,
                out SurfaceDirection surfaceDirection))
        {
            return;
        }

        Vector3 headLocal = headFace.GetLocalSurfacePosition(headPoint.x, headPoint.y);
        Vector3 direction = ToLocalDirection(surfaceDirection);
        if (direction == Vector3.zero)
        {
            return;
        }

        Vector3 leftWing = Quaternion.AngleAxis(arrowHeadAngle, Vector3.forward) * (-direction) * arrowHeadLength;
        Vector3 rightWing = Quaternion.AngleAxis(-arrowHeadAngle, Vector3.forward) * (-direction) * arrowHeadLength;

        arrowHeadRenderer.transform.SetParent(headFace.transform, false);

        ConfigureLineRenderer(arrowHeadRenderer);
        arrowHeadRenderer.positionCount = 3;
        arrowHeadRenderer.SetPosition(0, headLocal + leftWing);
        arrowHeadRenderer.SetPosition(1, headLocal);
        arrowHeadRenderer.SetPosition(2, headLocal + rightWing);
    }

    private void FlushSegment(List<Vector3> segment, CubeBoardFace face)
    {
        if (segment == null || segment.Count < 2 || face == null)
        {
            return;
        }

        LineRenderer renderer = CreateBodyRenderer(face);
        renderer.positionCount = segment.Count;
        for (int i = 0; i < segment.Count; i++)
        {
            renderer.SetPosition(i, segment[i]);
        }
    }

    private LineRenderer CreateBodyRenderer(CubeBoardFace face)
    {
        GameObject segmentObject = new GameObject($"BodySegment_{bodyRenderers.Count}");
        segmentObject.transform.SetParent(face.transform, false);
        LineRenderer renderer = segmentObject.AddComponent<LineRenderer>();
        ConfigureLineRenderer(renderer);
        bodyRenderers.Add(renderer);
        return renderer;
    }

    private void EnsureRoots()
    {
        if (bodyRoot == null)
        {
            Transform existingBodyRoot = transform.Find(BodyRootName);
            bodyRoot = existingBodyRoot != null
                ? existingBodyRoot
                : new GameObject(BodyRootName).transform;
            bodyRoot.SetParent(transform, false);
        }

        if (arrowHeadRenderer == null)
        {
            Transform existingArrowHead = transform.Find(ArrowHeadName);
            GameObject arrowHeadObject = existingArrowHead != null
                ? existingArrowHead.gameObject
                : new GameObject(ArrowHeadName);
            arrowHeadObject.transform.SetParent(transform, false);
            arrowHeadRenderer = arrowHeadObject.GetComponent<LineRenderer>();
            if (arrowHeadRenderer == null)
            {
                arrowHeadRenderer = arrowHeadObject.AddComponent<LineRenderer>();
            }
        }
    }

    private void ConfigureLineRenderer(LineRenderer renderer)
    {
        renderer.useWorldSpace = false;
        renderer.loop = false;
        renderer.startWidth = lineWidth;
        renderer.endWidth = lineWidth;
        renderer.numCornerVertices = cornerVertices;
        renderer.numCapVertices = endCapVertices;
        renderer.startColor = normalColor;
        renderer.endColor = normalColor;

        if (lineMaterial != null)
        {
            renderer.material = lineMaterial;
        }
    }

    private Vector3 ToLocalDirection(SurfaceDirection direction)
    {
        switch (direction)
        {
            case SurfaceDirection.Right:
                return Vector3.right;
            case SurfaceDirection.Left:
                return Vector3.left;
            case SurfaceDirection.Up:
                return Vector3.up;
            case SurfaceDirection.Down:
                return Vector3.down;
            default:
                return Vector3.zero;
        }
    }

    private void DestroyChildren(Transform root)
    {
        for (int i = root.childCount - 1; i >= 0; i--)
        {
            Transform child = root.GetChild(i);
            DestroyTarget(child.gameObject);
        }
    }

    private void DestroyTarget(Object target)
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
}
