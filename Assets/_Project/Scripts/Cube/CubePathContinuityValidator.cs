public class CubePathContinuityValidator
{
    public bool Validate(CubeLevelData level, out string failedReason)
    {
        failedReason = string.Empty;

        if (level == null || level.arrows == null)
        {
            failedReason = "Level or arrows are null.";
            return false;
        }

        for (int arrowIndex = 0; arrowIndex < level.arrows.Count; arrowIndex++)
        {
            CubeArrowData arrow = level.arrows[arrowIndex];
            if (arrow == null || !arrow.HasValidPath())
            {
                failedReason = $"Arrow at index {arrowIndex} has invalid path.";
                return false;
            }

            for (int pointIndex = 0; pointIndex < arrow.path.points.Count - 1; pointIndex++)
            {
                SurfacePoint from = arrow.path.points[pointIndex];
                SurfacePoint to = arrow.path.points[pointIndex + 1];

                if (!CubeSurfaceTopology.AreAdjacent(from, to, level.gridWidth, level.gridHeight))
                {
                    failedReason = $"{arrow.arrowId} has non-adjacent segment {from} -> {to}.";
                    return false;
                }
            }
        }

        return true;
    }
}
