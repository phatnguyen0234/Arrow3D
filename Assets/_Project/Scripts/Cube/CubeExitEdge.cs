using System;

[Serializable]
public struct CubeExitEdge
{
    public CubeFaceId faceId;
    public SurfaceDirection direction;

    public CubeExitEdge(CubeFaceId faceId, SurfaceDirection direction)
    {
        this.faceId = faceId;
        this.direction = direction;
    }
}
