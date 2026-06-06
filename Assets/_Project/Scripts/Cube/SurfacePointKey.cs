using System;

public readonly struct SurfacePointKey : IEquatable<SurfacePointKey>
{
    public readonly CubeFaceId faceId;
    public readonly int x;
    public readonly int y;

    public SurfacePointKey(SurfacePoint point)
    {
        faceId = point.faceId;
        x = point.x;
        y = point.y;
    }

    public bool Equals(SurfacePointKey other)
    {
        return faceId == other.faceId && x == other.x && y == other.y;
    }

    public override bool Equals(object obj)
    {
        return obj is SurfacePointKey other && Equals(other);
    }

    public override int GetHashCode()
    {
        unchecked
        {
            int hashCode = (int)faceId;
            hashCode = (hashCode * 397) ^ x;
            hashCode = (hashCode * 397) ^ y;
            return hashCode;
        }
    }
}
