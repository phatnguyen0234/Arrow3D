using System;

[Serializable]
public struct VoxelSurfacePoint
{
    public int blockX;
    public int blockY;
    public int blockZ;
    public CubeFaceId faceId;
    public int u;
    public int v;

    public VoxelSurfacePoint(int blockX, int blockY, int blockZ, CubeFaceId faceId)
        : this(blockX, blockY, blockZ, faceId, 0, 0)
    {
    }

    public VoxelSurfacePoint(int blockX, int blockY, int blockZ, CubeFaceId faceId, int u, int v)
    {
        this.blockX = blockX;
        this.blockY = blockY;
        this.blockZ = blockZ;
        this.faceId = faceId;
        this.u = u;
        this.v = v;
    }

    public VoxelBlockData Block => new VoxelBlockData(blockX, blockY, blockZ);

    public override string ToString()
    {
        return $"Block({blockX},{blockY},{blockZ}).{faceId}";
    }
}
