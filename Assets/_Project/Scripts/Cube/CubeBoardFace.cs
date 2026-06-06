using UnityEngine;

public class CubeBoardFace : MonoBehaviour
{
    [SerializeField] private CubeFaceId faceId;
    [SerializeField] private int gridWidth = 6;
    [SerializeField] private int gridHeight = 6;
    [SerializeField] private float dotSpacing = 0.14f;
    [SerializeField] private float surfaceOffset = 0.01f;

    public CubeFaceId FaceId => faceId;
    public int GridWidth => gridWidth;
    public int GridHeight => gridHeight;

    public void Configure(CubeFaceId runtimeFaceId, int runtimeGridWidth, int runtimeGridHeight, float runtimeDotSpacing)
    {
        faceId = runtimeFaceId;
        gridWidth = Mathf.Max(1, runtimeGridWidth);
        gridHeight = Mathf.Max(1, runtimeGridHeight);
        dotSpacing = Mathf.Max(0.01f, runtimeDotSpacing);
    }

    public Vector3 GetWorldPosition(int x, int y)
    {
        return transform.TransformPoint(GetLocalSurfacePosition(x, y));
    }

    public Vector3 GetLocalSurfacePosition(int x, int y)
    {
        float centeredX = (x - ((gridWidth - 1) * 0.5f)) * dotSpacing;
        float centeredY = (y - ((gridHeight - 1) * 0.5f)) * dotSpacing;
        return new Vector3(centeredX, centeredY, -surfaceOffset);
    }
}
