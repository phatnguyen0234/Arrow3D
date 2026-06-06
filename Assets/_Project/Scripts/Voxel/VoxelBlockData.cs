using System;

[Serializable]
public struct VoxelBlockData
{
    public int x;
    public int y;
    public int z;

    public VoxelBlockData(int x, int y, int z)
    {
        this.x = x;
        this.y = y;
        this.z = z;
    }

    public override string ToString()
    {
        return $"Block({x},{y},{z})";
    }
}
