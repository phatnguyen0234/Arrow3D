using System.Collections.Generic;

public class CubeArrowDirectionValidator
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
            if (!ValidateArrow(arrow, level.gridWidth, level.gridHeight, out failedReason))
            {
                return false;
            }
        }

        return true;
    }

    public bool ValidateArrow(CubeArrowData arrow, int gridWidth, int gridHeight, out string failedReason)
    {
        failedReason = string.Empty;

        if (arrow == null || !arrow.HasValidPath())
        {
            failedReason = "Arrow has invalid path.";
            return false;
        }

        List<SurfacePoint> points = arrow.path.points;
        SurfacePoint secondLast = points[points.Count - 2];
        SurfacePoint head = points[points.Count - 1];

        if (!CubeSurfaceTopology.TryGetDirection(secondLast, head, gridWidth, gridHeight, out SurfaceDirection direction))
        {
            failedReason = $"{arrow.arrowId} has invalid head direction.";
            return false;
        }

        HashSet<SurfacePointKey> bodyCells = new HashSet<SurfacePointKey>();
        for (int i = 0; i < points.Count - 1; i++)
        {
            bodyCells.Add(new SurfacePointKey(points[i]));
        }

        SurfacePoint current = head;
        int maxSteps = gridWidth + gridHeight + 2;
        for (int step = 0; step < maxSteps; step++)
        {
            if (!TryAdvanceOnSameFace(current, direction, gridWidth, gridHeight, out SurfacePoint next))
            {
                return true;
            }

            if (bodyCells.Contains(new SurfacePointKey(next)))
            {
                failedReason = $"{arrow.arrowId} points into its own body at {next}.";
                return false;
            }

            current = next;
        }

        return true;
    }

    private bool TryAdvanceOnSameFace(
        SurfacePoint point,
        SurfaceDirection direction,
        int gridWidth,
        int gridHeight,
        out SurfacePoint nextPoint)
    {
        int nextX = point.x;
        int nextY = point.y;

        switch (direction)
        {
            case SurfaceDirection.Right:
                nextX++;
                break;
            case SurfaceDirection.Left:
                nextX--;
                break;
            case SurfaceDirection.Up:
                nextY++;
                break;
            case SurfaceDirection.Down:
                nextY--;
                break;
        }

        if (nextX < 0 || nextX >= gridWidth || nextY < 0 || nextY >= gridHeight)
        {
            nextPoint = point;
            return false;
        }

        nextPoint = new SurfacePoint(point.faceId, nextX, nextY);
        return true;
    }
}
