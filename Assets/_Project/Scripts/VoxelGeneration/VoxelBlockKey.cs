using System;

public readonly struct VoxelBlockKey : IEquatable<VoxelBlockKey>
{
    private readonly int x;
    private readonly int y;
    private readonly int z;

    public VoxelBlockKey(VoxelBlockData block)
    {
        x = block.x;
        y = block.y;
        z = block.z;
    }

    public bool Equals(VoxelBlockKey other)
    {
        return x == other.x && y == other.y && z == other.z;
    }

    public override bool Equals(object obj)
    {
        return obj is VoxelBlockKey other && Equals(other);
    }

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + x;
            hash = hash * 31 + y;
            hash = hash * 31 + z;
            return hash;
        }
    }
}
