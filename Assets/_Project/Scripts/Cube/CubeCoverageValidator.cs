using System.Collections.Generic;

public class CubeCoverageValidator
{
    public bool Validate(CubeLevelData level, out string failedReason)
    {
        failedReason = string.Empty;

        if (level == null)
        {
            failedReason = "Level is null.";
            return false;
        }

        if (level.arrows == null || level.arrows.Count == 0)
        {
            failedReason = "Level has no arrows.";
            return false;
        }

        HashSet<SurfacePointKey> occupiedNodes = new HashSet<SurfacePointKey>();

        for (int arrowIndex = 0; arrowIndex < level.arrows.Count; arrowIndex++)
        {
            CubeArrowData arrow = level.arrows[arrowIndex];
            if (arrow == null || arrow.path == null || arrow.path.points == null)
            {
                failedReason = $"Arrow at index {arrowIndex} has no path.";
                return false;
            }

            for (int pointIndex = 0; pointIndex < arrow.path.points.Count; pointIndex++)
            {
                SurfacePoint point = arrow.path.points[pointIndex];
                if (!CubeSurfaceTopology.IsInside(point, level.gridWidth, level.gridHeight))
                {
                    failedReason = $"{arrow.arrowId} has out-of-bounds point {point}.";
                    return false;
                }

                SurfacePointKey key = new SurfacePointKey(point);
                if (!occupiedNodes.Add(key))
                {
                    failedReason = $"Duplicate occupied node {point}.";
                    return false;
                }
            }
        }

        int expectedNodeCount = level.ExpectedNodeCount;
        if (occupiedNodes.Count != expectedNodeCount)
        {
            failedReason = $"Coverage mismatch. Expected {expectedNodeCount}, got {occupiedNodes.Count}.";
            return false;
        }

        for (int faceIndex = 0; faceIndex < 6; faceIndex++)
        {
            CubeFaceId faceId = (CubeFaceId)faceIndex;
            for (int y = 0; y < level.gridHeight; y++)
            {
                for (int x = 0; x < level.gridWidth; x++)
                {
                    SurfacePointKey key = new SurfacePointKey(new SurfacePoint(faceId, x, y));
                    if (!occupiedNodes.Contains(key))
                    {
                        failedReason = $"Missing node {faceId}({x},{y}).";
                        return false;
                    }
                }
            }
        }

        return true;
    }
}
