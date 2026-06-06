using System;

public readonly struct VoxelSurfacePointKey : IEquatable<VoxelSurfacePointKey>
{
    private readonly int blockX;
    private readonly int blockY;
    private readonly int blockZ;
    private readonly CubeFaceId faceId;

    public VoxelSurfacePointKey(VoxelSurfacePoint point)
    {
        blockX = point.blockX;
        blockY = point.blockY;
        blockZ = point.blockZ;
        faceId = point.faceId;
    }

    public bool Equals(VoxelSurfacePointKey other)
    {
        return blockX == other.blockX &&
               blockY == other.blockY &&
               blockZ == other.blockZ &&
               faceId == other.faceId;
    }

    public override bool Equals(object obj)
    {
        return obj is VoxelSurfacePointKey other && Equals(other);
    }

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + blockX;
            hash = hash * 31 + blockY;
            hash = hash * 31 + blockZ;
            hash = hash * 31 + (int)faceId;
            return hash;
        }
    }
}
