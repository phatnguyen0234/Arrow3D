using System;

[Serializable]
public struct SurfacePoint
{
    public CubeFaceId faceId;
    public int x;
    public int y;

    public SurfacePoint(CubeFaceId faceId, int x, int y)
    {
        this.faceId = faceId;
        this.x = x;
        this.y = y;
    }

    public override string ToString()
    {
        return $"{faceId}({x},{y})";
    }
}
