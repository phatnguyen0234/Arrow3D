using System.Collections.Generic;

public class VoxelCoverageValidator
{
    public bool Validate(GeneratedVoxelLevel level, out string failedReason)
    {
        failedReason = string.Empty;
        if (level == null)
        {
            failedReason = "Level is null.";
            return false;
        }

        if (level.blocks == null || level.blocks.Count == 0)
        {
            failedReason = "Level has no blocks.";
            return false;
        }

        if (level.arrows == null || level.arrows.Count == 0)
        {
            failedReason = "Level has no arrows.";
            return false;
        }

        HashSet<VoxelBlockKey> blockSet = VoxelSurfaceUtility.BuildBlockSet(level.blocks);
        if (blockSet.Count != level.blocks.Count)
        {
            failedReason = "Level has duplicate blocks.";
            return false;
        }

        List<VoxelSurfacePoint> expectedPoints = VoxelSurfaceUtility.GetOuterSurfacePoints(level.blocks);
        HashSet<VoxelSurfacePointKey> expectedKeys = BuildKeySet(expectedPoints);
        HashSet<VoxelSurfacePointKey> usedKeys = new HashSet<VoxelSurfacePointKey>();

        for (int arrowIndex = 0; arrowIndex < level.arrows.Count; arrowIndex++)
        {
            VoxelArrowData arrow = level.arrows[arrowIndex];
            if (arrow == null || !arrow.HasValidPath())
            {
                failedReason = $"Arrow at index {arrowIndex} has invalid path.";
                return false;
            }

            for (int pointIndex = 0; pointIndex < arrow.path.Count; pointIndex++)
            {
                VoxelSurfacePoint point = arrow.path[pointIndex];
                VoxelSurfacePointKey key = new VoxelSurfacePointKey(point);
                if (!VoxelSurfaceUtility.BlockExists(blockSet, point.Block))
                {
                    failedReason = $"{arrow.arrowId} references missing block {point.Block}.";
                    return false;
                }

                if (!VoxelSurfaceUtility.IsOuterFace(blockSet, point))
                {
                    failedReason = $"{arrow.arrowId} references non-outer face {point}.";
                    return false;
                }

                if (!expectedKeys.Contains(key))
                {
                    failedReason = $"{arrow.arrowId} references unexpected surface point {point}.";
                    return false;
                }

                if (!usedKeys.Add(key))
                {
                    failedReason = $"Duplicate occupied surface point {point}.";
                    return false;
                }
            }
        }

        if (usedKeys.Count != expectedKeys.Count)
        {
            failedReason = $"Coverage mismatch. Expected {expectedKeys.Count} surface point(s), got {usedKeys.Count}.";
            return false;
        }

        return true;
    }

    private HashSet<VoxelSurfacePointKey> BuildKeySet(List<VoxelSurfacePoint> points)
    {
        HashSet<VoxelSurfacePointKey> keys = new HashSet<VoxelSurfacePointKey>();
        for (int i = 0; i < points.Count; i++)
        {
            keys.Add(new VoxelSurfacePointKey(points[i]));
        }

        return keys;
    }
}
