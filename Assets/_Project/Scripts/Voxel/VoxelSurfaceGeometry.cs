using UnityEngine;

public static class VoxelSurfaceGeometry
{
    public const int DefaultFaceResolution = 4;

    public static Vector3 GetFaceNormal(CubeFaceId faceId)
    {
        switch (faceId)
        {
            case CubeFaceId.Front:
                return Vector3.forward;
            case CubeFaceId.Back:
                return Vector3.back;
            case CubeFaceId.Left:
                return Vector3.left;
            case CubeFaceId.Right:
                return Vector3.right;
            case CubeFaceId.Top:
                return Vector3.up;
            case CubeFaceId.Bottom:
                return Vector3.down;
            default:
                return Vector3.zero;
        }
    }

    public static Vector3 GetSurfaceCenter(
        VoxelSurfacePoint point,
        float blockSpacing,
        float surfaceOffset,
        Vector3 levelOffset)
    {
        Vector3 blockCenter = GetBlockCenter(point.blockX, point.blockY, point.blockZ, blockSpacing, levelOffset);
        Vector3 normal = GetFaceNormal(point.faceId);
        float halfExtent = blockSpacing * 0.5f;
        return blockCenter + normal * (halfExtent + surfaceOffset);
    }

    public static Vector3 GetFaceUAxis(CubeFaceId faceId)
    {
        switch (faceId)
        {
            case CubeFaceId.Front:
                return Vector3.right;
            case CubeFaceId.Back:
                return Vector3.left;
            case CubeFaceId.Left:
                return Vector3.forward;
            case CubeFaceId.Right:
                return Vector3.back;
            case CubeFaceId.Top:
            case CubeFaceId.Bottom:
                return Vector3.right;
            default:
                return Vector3.zero;
        }
    }

    public static Vector3 GetFaceVAxis(CubeFaceId faceId)
    {
        switch (faceId)
        {
            case CubeFaceId.Front:
            case CubeFaceId.Back:
            case CubeFaceId.Left:
            case CubeFaceId.Right:
                return Vector3.up;
            case CubeFaceId.Top:
                return Vector3.forward;
            case CubeFaceId.Bottom:
                return Vector3.back;
            default:
                return Vector3.zero;
        }
    }

    public static float GetFaceLocalCoordinate(int index, int resolution)
    {
        if (resolution <= 1)
        {
            return 0f;
        }

        return index / (float)(resolution - 1) - 0.5f;
    }

    public static bool TryGetFaceTurnPoint(
        VoxelSurfacePoint from,
        VoxelSurfacePoint to,
        float blockSpacing,
        float surfaceOffset,
        Vector3 levelOffset,
        out Vector3 turnPoint)
    {
        turnPoint = Vector3.zero;

        if (from.faceId == to.faceId)
        {
            return false;
        }

        if (from.blockX != to.blockX || from.blockY != to.blockY || from.blockZ != to.blockZ)
        {
            return false;
        }

        Vector3 fromNormal = GetFaceNormal(from.faceId);
        Vector3 toNormal = GetFaceNormal(to.faceId);
        if (fromNormal == Vector3.zero || toNormal == Vector3.zero || fromNormal == -toNormal)
        {
            return false;
        }

        Vector3 blockCenter = GetBlockCenter(from.blockX, from.blockY, from.blockZ, blockSpacing, levelOffset);
        float halfExtent = blockSpacing * 0.5f;
        float raisedExtent = halfExtent + surfaceOffset;
        turnPoint = blockCenter + fromNormal * raisedExtent + toNormal * raisedExtent;
        return true;
    }

    public static bool TryGetFaceTransitionPoints(
        VoxelSurfacePoint from,
        VoxelSurfacePoint to,
        float blockSpacing,
        float surfaceOffset,
        Vector3 levelOffset,
        out Vector3 fromEdgePoint,
        out Vector3 toEdgePoint)
    {
        fromEdgePoint = Vector3.zero;
        toEdgePoint = Vector3.zero;

        if (from.faceId == to.faceId)
        {
            return false;
        }

        if (from.blockX != to.blockX || from.blockY != to.blockY || from.blockZ != to.blockZ)
        {
            return false;
        }

        Vector3 fromNormal = GetFaceNormal(from.faceId);
        Vector3 toNormal = GetFaceNormal(to.faceId);
        if (fromNormal == Vector3.zero || toNormal == Vector3.zero || fromNormal == -toNormal)
        {
            return false;
        }

        Vector3 blockCenter = GetBlockCenter(from.blockX, from.blockY, from.blockZ, blockSpacing, levelOffset);
        float halfExtent = blockSpacing * 0.5f;

        Vector3 sharedEdgeBase = blockCenter + fromNormal * halfExtent + toNormal * halfExtent;
        fromEdgePoint = sharedEdgeBase + fromNormal * surfaceOffset;
        toEdgePoint = sharedEdgeBase + toNormal * surfaceOffset;
        return true;
    }

    public static bool TryGetSurfaceTransitionPoints(
        VoxelSurfacePoint from,
        VoxelSurfacePoint to,
        float blockSpacing,
        float surfaceOffset,
        Vector3 levelOffset,
        out Vector3 fromEdgePoint,
        out Vector3 toEdgePoint)
    {
        fromEdgePoint = Vector3.zero;
        toEdgePoint = Vector3.zero;

        if (from.faceId == to.faceId)
        {
            return false;
        }

        Vector3 fromNormal = GetFaceNormal(from.faceId);
        Vector3 toNormal = GetFaceNormal(to.faceId);
        if (fromNormal == Vector3.zero || toNormal == Vector3.zero || fromNormal == -toNormal)
        {
            return false;
        }

        if (!AreNearbyBlocks(from, to))
        {
            return false;
        }

        Vector3 fromCenter = GetBlockCenter(from.blockX, from.blockY, from.blockZ, blockSpacing, levelOffset);
        Vector3 toCenter = GetBlockCenter(to.blockX, to.blockY, to.blockZ, blockSpacing, levelOffset);
        float halfExtent = blockSpacing * 0.5f;

        Vector3 fromPlane = fromCenter + fromNormal * halfExtent;
        Vector3 toPlane = toCenter + toNormal * halfExtent;
        Vector3 fromPosition = GetSurfaceCenter(from, blockSpacing, surfaceOffset, levelOffset);
        Vector3 toPosition = GetSurfaceCenter(to, blockSpacing, surfaceOffset, levelOffset);
        Vector3 edgeBase = (fromPosition + toPosition) * 0.5f;

        edgeBase.x = ResolveTransitionAxis(edgeBase.x, fromPlane.x, toPlane.x, fromNormal.x, toNormal.x, fromPosition.x, toPosition.x);
        edgeBase.y = ResolveTransitionAxis(edgeBase.y, fromPlane.y, toPlane.y, fromNormal.y, toNormal.y, fromPosition.y, toPosition.y);
        edgeBase.z = ResolveTransitionAxis(edgeBase.z, fromPlane.z, toPlane.z, fromNormal.z, toNormal.z, fromPosition.z, toPosition.z);

        fromEdgePoint = edgeBase + fromNormal * surfaceOffset;
        toEdgePoint = edgeBase + toNormal * surfaceOffset;
        return true;
    }

    public static Vector3 GetBlockCenter(
        int blockX,
        int blockY,
        int blockZ,
        float blockSpacing,
        Vector3 levelOffset)
    {
        return new Vector3(blockX, blockY, blockZ) * blockSpacing + levelOffset;
    }

    private static float ResolveTransitionAxis(
        float fallback,
        float fromPlaneValue,
        float toPlaneValue,
        float fromNormalValue,
        float toNormalValue,
        float fromPositionValue,
        float toPositionValue)
    {
        if (Mathf.Abs(fromNormalValue) > 0.5f)
        {
            return fromPlaneValue;
        }

        if (Mathf.Abs(toNormalValue) > 0.5f)
        {
            return toPlaneValue;
        }

        float averagedPosition = (fromPositionValue + toPositionValue) * 0.5f;
        return float.IsNaN(averagedPosition) ? fallback : averagedPosition;
    }

    private static bool AreNearbyBlocks(VoxelSurfacePoint from, VoxelSurfacePoint to)
    {
        return Mathf.Abs(from.blockX - to.blockX) <= 1
            && Mathf.Abs(from.blockY - to.blockY) <= 1
            && Mathf.Abs(from.blockZ - to.blockZ) <= 1;
    }
}
