public static class CubeSurfaceTopology
{
    public static bool TryAdvance(
        SurfacePoint point,
        SurfaceDirection direction,
        int width,
        int height,
        out SurfacePoint nextPoint)
    {
        nextPoint = point;

        if (width <= 0 || height <= 0 || !IsInside(point, width, height))
        {
            return false;
        }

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

        if (nextX >= 0 && nextX < width && nextY >= 0 && nextY < height)
        {
            nextPoint = new SurfacePoint(point.faceId, nextX, nextY);
            return true;
        }

        return TryAdvanceAcrossEdge(point, direction, width, height, out nextPoint);
    }

    public static bool AreAdjacent(SurfacePoint from, SurfacePoint to, int width, int height)
    {
        if (!IsInside(from, width, height) || !IsInside(to, width, height))
        {
            return false;
        }

        return (TryAdvance(from, SurfaceDirection.Up, width, height, out SurfacePoint up) && Equals(up, to)) ||
               (TryAdvance(from, SurfaceDirection.Down, width, height, out SurfacePoint down) && Equals(down, to)) ||
               (TryAdvance(from, SurfaceDirection.Left, width, height, out SurfacePoint left) && Equals(left, to)) ||
               (TryAdvance(from, SurfaceDirection.Right, width, height, out SurfacePoint right) && Equals(right, to));
    }

    public static bool TryGetDirection(SurfacePoint from, SurfacePoint to, int width, int height, out SurfaceDirection direction)
    {
        if (TryAdvance(from, SurfaceDirection.Up, width, height, out SurfacePoint up) && Equals(up, to))
        {
            direction = SurfaceDirection.Up;
            return true;
        }

        if (TryAdvance(from, SurfaceDirection.Down, width, height, out SurfacePoint down) && Equals(down, to))
        {
            direction = SurfaceDirection.Down;
            return true;
        }

        if (TryAdvance(from, SurfaceDirection.Left, width, height, out SurfacePoint left) && Equals(left, to))
        {
            direction = SurfaceDirection.Left;
            return true;
        }

        if (TryAdvance(from, SurfaceDirection.Right, width, height, out SurfacePoint right) && Equals(right, to))
        {
            direction = SurfaceDirection.Right;
            return true;
        }

        direction = SurfaceDirection.Up;
        return false;
    }

    public static bool IsInside(SurfacePoint point, int width, int height)
    {
        return point.x >= 0 && point.x < width && point.y >= 0 && point.y < height;
    }

    private static bool TryAdvanceAcrossEdge(
        SurfacePoint point,
        SurfaceDirection direction,
        int width,
        int height,
        out SurfacePoint nextPoint)
    {
        nextPoint = point;
        int maxX = width - 1;
        int maxY = height - 1;

        switch (point.faceId)
        {
            case CubeFaceId.Front:
                return AdvanceFromFront(point, direction, maxX, maxY, out nextPoint);
            case CubeFaceId.Right:
                return AdvanceFromRight(point, direction, maxX, maxY, out nextPoint);
            case CubeFaceId.Back:
                return AdvanceFromBack(point, direction, maxX, maxY, out nextPoint);
            case CubeFaceId.Left:
                return AdvanceFromLeft(point, direction, maxX, maxY, out nextPoint);
            case CubeFaceId.Top:
                return AdvanceFromTop(point, direction, maxX, maxY, out nextPoint);
            case CubeFaceId.Bottom:
                return AdvanceFromBottom(point, direction, maxX, maxY, out nextPoint);
            default:
                return false;
        }
    }

    private static bool AdvanceFromFront(SurfacePoint point, SurfaceDirection direction, int maxX, int maxY, out SurfacePoint nextPoint)
    {
        switch (direction)
        {
            case SurfaceDirection.Right:
                nextPoint = new SurfacePoint(CubeFaceId.Right, 0, point.y);
                return true;
            case SurfaceDirection.Left:
                nextPoint = new SurfacePoint(CubeFaceId.Left, maxX, point.y);
                return true;
            case SurfaceDirection.Up:
                nextPoint = new SurfacePoint(CubeFaceId.Top, point.x, 0);
                return true;
            case SurfaceDirection.Down:
                nextPoint = new SurfacePoint(CubeFaceId.Bottom, point.x, maxY);
                return true;
            default:
                nextPoint = point;
                return false;
        }
    }

    private static bool AdvanceFromRight(SurfacePoint point, SurfaceDirection direction, int maxX, int maxY, out SurfacePoint nextPoint)
    {
        switch (direction)
        {
            case SurfaceDirection.Right:
                nextPoint = new SurfacePoint(CubeFaceId.Back, 0, point.y);
                return true;
            case SurfaceDirection.Left:
                nextPoint = new SurfacePoint(CubeFaceId.Front, maxX, point.y);
                return true;
            case SurfaceDirection.Up:
                nextPoint = new SurfacePoint(CubeFaceId.Top, maxX, point.x);
                return true;
            case SurfaceDirection.Down:
                nextPoint = new SurfacePoint(CubeFaceId.Bottom, maxX, maxX - point.x);
                return true;
            default:
                nextPoint = point;
                return false;
        }
    }

    private static bool AdvanceFromBack(SurfacePoint point, SurfaceDirection direction, int maxX, int maxY, out SurfacePoint nextPoint)
    {
        switch (direction)
        {
            case SurfaceDirection.Right:
                nextPoint = new SurfacePoint(CubeFaceId.Left, 0, point.y);
                return true;
            case SurfaceDirection.Left:
                nextPoint = new SurfacePoint(CubeFaceId.Right, maxX, point.y);
                return true;
            case SurfaceDirection.Up:
                nextPoint = new SurfacePoint(CubeFaceId.Top, maxX - point.x, maxY);
                return true;
            case SurfaceDirection.Down:
                nextPoint = new SurfacePoint(CubeFaceId.Bottom, maxX - point.x, 0);
                return true;
            default:
                nextPoint = point;
                return false;
        }
    }

    private static bool AdvanceFromLeft(SurfacePoint point, SurfaceDirection direction, int maxX, int maxY, out SurfacePoint nextPoint)
    {
        switch (direction)
        {
            case SurfaceDirection.Right:
                nextPoint = new SurfacePoint(CubeFaceId.Front, 0, point.y);
                return true;
            case SurfaceDirection.Left:
                nextPoint = new SurfacePoint(CubeFaceId.Back, maxX, point.y);
                return true;
            case SurfaceDirection.Up:
                nextPoint = new SurfacePoint(CubeFaceId.Top, 0, maxX - point.x);
                return true;
            case SurfaceDirection.Down:
                nextPoint = new SurfacePoint(CubeFaceId.Bottom, 0, point.x);
                return true;
            default:
                nextPoint = point;
                return false;
        }
    }

    private static bool AdvanceFromTop(SurfacePoint point, SurfaceDirection direction, int maxX, int maxY, out SurfacePoint nextPoint)
    {
        switch (direction)
        {
            case SurfaceDirection.Right:
                nextPoint = new SurfacePoint(CubeFaceId.Right, point.y, maxY);
                return true;
            case SurfaceDirection.Left:
                nextPoint = new SurfacePoint(CubeFaceId.Left, maxX - point.y, maxY);
                return true;
            case SurfaceDirection.Up:
                nextPoint = new SurfacePoint(CubeFaceId.Back, maxX - point.x, maxY);
                return true;
            case SurfaceDirection.Down:
                nextPoint = new SurfacePoint(CubeFaceId.Front, point.x, maxY);
                return true;
            default:
                nextPoint = point;
                return false;
        }
    }

    private static bool AdvanceFromBottom(SurfacePoint point, SurfaceDirection direction, int maxX, int maxY, out SurfacePoint nextPoint)
    {
        switch (direction)
        {
            case SurfaceDirection.Right:
                nextPoint = new SurfacePoint(CubeFaceId.Right, maxX - point.y, 0);
                return true;
            case SurfaceDirection.Left:
                nextPoint = new SurfacePoint(CubeFaceId.Left, point.y, 0);
                return true;
            case SurfaceDirection.Up:
                nextPoint = new SurfacePoint(CubeFaceId.Front, point.x, 0);
                return true;
            case SurfaceDirection.Down:
                nextPoint = new SurfacePoint(CubeFaceId.Back, maxX - point.x, 0);
                return true;
            default:
                nextPoint = point;
                return false;
        }
    }

    private static bool Equals(SurfacePoint a, SurfacePoint b)
    {
        return a.faceId == b.faceId && a.x == b.x && a.y == b.y;
    }
}
