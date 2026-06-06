using System.Collections.Generic;

public static class VoxelSurfaceUtility
{
    private static readonly CubeFaceId[] FaceIds =
    {
        CubeFaceId.Front,
        CubeFaceId.Back,
        CubeFaceId.Left,
        CubeFaceId.Right,
        CubeFaceId.Top,
        CubeFaceId.Bottom
    };

    private static readonly SurfaceDirection[] Directions =
    {
        SurfaceDirection.Up,
        SurfaceDirection.Down,
        SurfaceDirection.Left,
        SurfaceDirection.Right
    };

    public static HashSet<VoxelBlockKey> BuildBlockSet(IReadOnlyList<VoxelBlockData> blocks)
    {
        HashSet<VoxelBlockKey> blockSet = new HashSet<VoxelBlockKey>();
        if (blocks == null)
        {
            return blockSet;
        }

        for (int i = 0; i < blocks.Count; i++)
        {
            blockSet.Add(new VoxelBlockKey(blocks[i]));
        }

        return blockSet;
    }

    public static bool BlockExists(HashSet<VoxelBlockKey> blockSet, VoxelBlockData block)
    {
        return blockSet != null && blockSet.Contains(new VoxelBlockKey(block));
    }

    public static bool IsOuterFace(HashSet<VoxelBlockKey> blockSet, VoxelSurfacePoint point)
    {
        if (blockSet == null)
        {
            return false;
        }

        VoxelBlockData block = point.Block;
        if (!BlockExists(blockSet, block))
        {
            return false;
        }

        VoxelBlockData neighbor = GetNeighborBlock(block, point.faceId);
        return !BlockExists(blockSet, neighbor);
    }

    public static List<VoxelSurfacePoint> GetOuterSurfacePoints(IReadOnlyList<VoxelBlockData> blocks)
    {
        List<VoxelSurfacePoint> points = new List<VoxelSurfacePoint>();
        HashSet<VoxelBlockKey> blockSet = BuildBlockSet(blocks);
        if (blocks == null)
        {
            return points;
        }

        for (int blockIndex = 0; blockIndex < blocks.Count; blockIndex++)
        {
            VoxelBlockData block = blocks[blockIndex];
            for (int faceIndex = 0; faceIndex < FaceIds.Length; faceIndex++)
            {
                VoxelSurfacePoint point = new VoxelSurfacePoint(block.x, block.y, block.z, FaceIds[faceIndex]);
                if (IsOuterFace(blockSet, point))
                {
                    points.Add(point);
                }
            }
        }

        return points;
    }

    public static List<VoxelSurfacePoint> GetAdjacentSurfacePoints(
        VoxelSurfacePoint point,
        HashSet<VoxelBlockKey> blockSet)
    {
        List<VoxelSurfacePoint> points = new List<VoxelSurfacePoint>();
        if (blockSet == null || !IsOuterFace(blockSet, point))
        {
            return points;
        }

        for (int i = 0; i < Directions.Length; i++)
        {
            if (TryAdvanceOnSameFace(point, Directions[i], blockSet, out VoxelSurfacePoint adjacentPoint))
            {
                points.Add(adjacentPoint);
            }
        }

        AddFaceTurnNeighbors(point, blockSet, points);
        return points;
    }

    public static bool TryGetMoveDirection(
        VoxelSurfacePoint from,
        VoxelSurfacePoint to,
        out SurfaceDirection direction)
    {
        direction = SurfaceDirection.Up;
        if (from.faceId != to.faceId)
        {
            return false;
        }

        for (int i = 0; i < Directions.Length; i++)
        {
            VoxelSurfacePoint candidate = AdvanceOnSameFaceUnchecked(from, Directions[i]);
            if (AreSamePoint(candidate, to))
            {
                direction = Directions[i];
                return true;
            }
        }

        return false;
    }

    public static bool TryAdvanceOnSameFace(
        VoxelSurfacePoint point,
        SurfaceDirection direction,
        HashSet<VoxelBlockKey> blockSet,
        out VoxelSurfacePoint nextPoint)
    {
        VoxelSurfacePoint candidate = AdvanceOnSameFaceUnchecked(point, direction);
        if (!BlockExists(blockSet, candidate.Block) || !IsOuterFace(blockSet, candidate))
        {
            nextPoint = point;
            return false;
        }

        nextPoint = candidate;
        return true;
    }

    public static VoxelSurfacePoint AdvanceOnSameFaceUnchecked(
        VoxelSurfacePoint point,
        SurfaceDirection direction)
    {
        VoxelBlockData block = GetSameFaceNeighborBlock(point.Block, point.faceId, direction);
        return new VoxelSurfacePoint(block.x, block.y, block.z, point.faceId);
    }

    public static bool ValidateLevel(GeneratedVoxelLevel level, out string failedReason)
    {
        return new VoxelCoverageValidator().Validate(level, out failedReason) &&
               new VoxelPathContinuityValidator().Validate(level, out failedReason) &&
               new VoxelArrowDirectionValidator().Validate(level, out failedReason) &&
               new VoxelSolveValidator().Validate(level, out failedReason);
    }

    public static bool AreAdjacent(VoxelSurfacePoint from, VoxelSurfacePoint to)
    {
        if (from.faceId == to.faceId)
        {
            for (int i = 0; i < Directions.Length; i++)
            {
                if (AreSamePoint(AdvanceOnSameFaceUnchecked(from, Directions[i]), to))
                {
                    return true;
                }
            }

            return false;
        }

        return from.blockX == to.blockX &&
               from.blockY == to.blockY &&
               from.blockZ == to.blockZ &&
               !AreOppositeFaces(from.faceId, to.faceId);
    }

    private static void AddFaceTurnNeighbors(
        VoxelSurfacePoint point,
        HashSet<VoxelBlockKey> blockSet,
        List<VoxelSurfacePoint> points)
    {
        for (int i = 0; i < FaceIds.Length; i++)
        {
            CubeFaceId faceId = FaceIds[i];
            if (faceId == point.faceId || AreOppositeFaces(faceId, point.faceId))
            {
                continue;
            }

            VoxelSurfacePoint candidate = new VoxelSurfacePoint(point.blockX, point.blockY, point.blockZ, faceId);
            if (IsOuterFace(blockSet, candidate))
            {
                points.Add(candidate);
            }
        }
    }

    private static bool AreSamePoint(VoxelSurfacePoint a, VoxelSurfacePoint b)
    {
        return a.blockX == b.blockX &&
               a.blockY == b.blockY &&
               a.blockZ == b.blockZ &&
               a.faceId == b.faceId;
    }

    private static bool AreOppositeFaces(CubeFaceId a, CubeFaceId b)
    {
        return (a == CubeFaceId.Left && b == CubeFaceId.Right) ||
               (a == CubeFaceId.Right && b == CubeFaceId.Left) ||
               (a == CubeFaceId.Top && b == CubeFaceId.Bottom) ||
               (a == CubeFaceId.Bottom && b == CubeFaceId.Top) ||
               (a == CubeFaceId.Front && b == CubeFaceId.Back) ||
               (a == CubeFaceId.Back && b == CubeFaceId.Front);
    }

    private static VoxelBlockData GetNeighborBlock(VoxelBlockData block, CubeFaceId faceId)
    {
        switch (faceId)
        {
            case CubeFaceId.Right:
                return new VoxelBlockData(block.x + 1, block.y, block.z);
            case CubeFaceId.Left:
                return new VoxelBlockData(block.x - 1, block.y, block.z);
            case CubeFaceId.Top:
                return new VoxelBlockData(block.x, block.y + 1, block.z);
            case CubeFaceId.Bottom:
                return new VoxelBlockData(block.x, block.y - 1, block.z);
            case CubeFaceId.Front:
                return new VoxelBlockData(block.x, block.y, block.z + 1);
            case CubeFaceId.Back:
                return new VoxelBlockData(block.x, block.y, block.z - 1);
            default:
                return block;
        }
    }

    private static VoxelBlockData GetSameFaceNeighborBlock(
        VoxelBlockData block,
        CubeFaceId faceId,
        SurfaceDirection direction)
    {
        switch (faceId)
        {
            case CubeFaceId.Top:
            case CubeFaceId.Bottom:
                switch (direction)
                {
                    case SurfaceDirection.Right:
                        return new VoxelBlockData(block.x + 1, block.y, block.z);
                    case SurfaceDirection.Left:
                        return new VoxelBlockData(block.x - 1, block.y, block.z);
                    case SurfaceDirection.Up:
                        return new VoxelBlockData(block.x, block.y, block.z + 1);
                    case SurfaceDirection.Down:
                        return new VoxelBlockData(block.x, block.y, block.z - 1);
                }
                break;
            case CubeFaceId.Front:
            case CubeFaceId.Back:
                switch (direction)
                {
                    case SurfaceDirection.Right:
                        return new VoxelBlockData(block.x + 1, block.y, block.z);
                    case SurfaceDirection.Left:
                        return new VoxelBlockData(block.x - 1, block.y, block.z);
                    case SurfaceDirection.Up:
                        return new VoxelBlockData(block.x, block.y + 1, block.z);
                    case SurfaceDirection.Down:
                        return new VoxelBlockData(block.x, block.y - 1, block.z);
                }
                break;
            case CubeFaceId.Left:
            case CubeFaceId.Right:
                switch (direction)
                {
                    case SurfaceDirection.Right:
                        return new VoxelBlockData(block.x, block.y, block.z + 1);
                    case SurfaceDirection.Left:
                        return new VoxelBlockData(block.x, block.y, block.z - 1);
                    case SurfaceDirection.Up:
                        return new VoxelBlockData(block.x, block.y + 1, block.z);
                    case SurfaceDirection.Down:
                        return new VoxelBlockData(block.x, block.y - 1, block.z);
                }
                break;
        }

        return block;
    }
}
