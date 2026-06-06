public class VoxelPathContinuityValidator
{
    public bool Validate(GeneratedVoxelLevel level, out string failedReason)
    {
        failedReason = string.Empty;
        if (level == null || level.arrows == null)
        {
            failedReason = "Level or arrows are null.";
            return false;
        }

        for (int arrowIndex = 0; arrowIndex < level.arrows.Count; arrowIndex++)
        {
            VoxelArrowData arrow = level.arrows[arrowIndex];
            if (arrow == null || !arrow.HasValidPath())
            {
                failedReason = $"Arrow at index {arrowIndex} has invalid path.";
                return false;
            }

            for (int pointIndex = 0; pointIndex < arrow.path.Count - 1; pointIndex++)
            {
                VoxelSurfacePoint from = arrow.path[pointIndex];
                VoxelSurfacePoint to = arrow.path[pointIndex + 1];
                if (!VoxelSurfaceUtility.AreAdjacent(from, to))
                {
                    failedReason = $"{arrow.arrowId} has non-adjacent segment {from} -> {to}.";
                    return false;
                }
            }
        }

        return true;
    }
}
