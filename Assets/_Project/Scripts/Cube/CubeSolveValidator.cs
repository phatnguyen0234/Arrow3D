using System.Collections.Generic;

public class CubeSolveValidator
{
    private const int DefaultMaxSearchedStates = 20000;

    private int searchedStates;
    private int totalAvailableMoves;
    private int forcedSteps;

    public CubeSolveResult Validate(CubeLevelData level, int maxSearchedStates = DefaultMaxSearchedStates)
    {
        if (level == null || level.arrows == null)
        {
            return CubeSolveResult.Fail("Level or arrows are null.", 0);
        }

        searchedStates = 0;
        totalAvailableMoves = 0;
        forcedSteps = 0;

        List<CubeArrowRuntimeState> initialState = CreateInitialState(level);
        bool solved = TrySolve(initialState, level.exitEdges, level.gridWidth, level.gridHeight, maxSearchedStates, 0, out int solvedSteps);

        if (!solved)
        {
            return CubeSolveResult.Fail("No solve path found.", searchedStates);
        }

        float averageAvailableMoves = solvedSteps > 0
            ? (float)totalAvailableMoves / solvedSteps
            : 0f;

        return CubeSolveResult.Pass(solvedSteps, searchedStates, forcedSteps, averageAvailableMoves);
    }

    private bool TrySolve(
        List<CubeArrowRuntimeState> remainingArrows,
        List<CubeExitEdge> exitEdges,
        int gridWidth,
        int gridHeight,
        int maxSearchedStates,
        int depth,
        out int solvedSteps)
    {
        solvedSteps = depth;
        searchedStates++;

        if (searchedStates > maxSearchedStates)
        {
            return false;
        }

        if (remainingArrows.Count == 0)
        {
            return true;
        }

        HashSet<SurfacePointKey> occupiedCells = BuildOccupiedCells(remainingArrows);
        List<int> clearableArrowIndexes = new List<int>();

        for (int i = 0; i < remainingArrows.Count; i++)
        {
            if (CanClear(remainingArrows[i], occupiedCells, exitEdges, gridWidth, gridHeight))
            {
                clearableArrowIndexes.Add(i);
            }
        }

        if (clearableArrowIndexes.Count == 0)
        {
            return false;
        }

        totalAvailableMoves += clearableArrowIndexes.Count;
        if (clearableArrowIndexes.Count == 1)
        {
            forcedSteps++;
        }

        for (int i = 0; i < clearableArrowIndexes.Count; i++)
        {
            int clearableIndex = clearableArrowIndexes[i];
            List<CubeArrowRuntimeState> nextState = CloneWithoutArrow(remainingArrows, clearableIndex);

            if (TrySolve(nextState, exitEdges, gridWidth, gridHeight, maxSearchedStates, depth + 1, out solvedSteps))
            {
                return true;
            }
        }

        return false;
    }

    private bool CanClear(
        CubeArrowRuntimeState arrow,
        HashSet<SurfacePointKey> occupiedCells,
        List<CubeExitEdge> exitEdges,
        int gridWidth,
        int gridHeight)
    {
        if (arrow == null || arrow.cells == null || arrow.cells.Count < 2)
        {
            return false;
        }

        if (!CubeSurfaceTopology.TryGetDirection(
                arrow.cells[arrow.cells.Count - 2],
                arrow.cells[arrow.cells.Count - 1],
                gridWidth,
                gridHeight,
                out SurfaceDirection direction))
        {
            return false;
        }

        List<SurfacePoint> runtimeCells = new List<SurfacePoint>(arrow.cells);
        HashSet<SurfacePointKey> otherOccupiedCells = new HashSet<SurfacePointKey>(occupiedCells);
        for (int i = 0; i < runtimeCells.Count; i++)
        {
            otherOccupiedCells.Remove(new SurfacePointKey(runtimeCells[i]));
        }

        HashSet<SurfacePointKey> visitedHeads = new HashSet<SurfacePointKey>();
        int maxSteps = gridWidth + gridHeight + runtimeCells.Count + 2;

        for (int step = 0; step < maxSteps; step++)
        {
            SurfacePoint head = runtimeCells[runtimeCells.Count - 1];
            SurfacePointKey headKey = new SurfacePointKey(head);
            if (!visitedHeads.Add(headKey) && step > 0)
            {
                return false;
            }

            if (!TryAdvanceOnSameFace(head, direction, gridWidth, gridHeight, out SurfacePoint nextHead))
            {
                return true;
            }

            SurfacePoint tail = runtimeCells[0];
            SurfacePointKey nextHeadKey = new SurfacePointKey(nextHead);
            if (Contains(runtimeCells, nextHead) && !Equals(tail, nextHead))
            {
                return false;
            }

            if (otherOccupiedCells.Contains(nextHeadKey))
            {
                return false;
            }

            runtimeCells.RemoveAt(0);
            runtimeCells.Add(nextHead);
        }

        return false;
    }

    private List<CubeArrowRuntimeState> CreateInitialState(CubeLevelData level)
    {
        List<CubeArrowRuntimeState> states = new List<CubeArrowRuntimeState>();
        for (int i = 0; i < level.arrows.Count; i++)
        {
            CubeArrowData arrow = level.arrows[i];
            if (arrow == null || arrow.path == null || arrow.path.points == null)
            {
                continue;
            }

            states.Add(new CubeArrowRuntimeState(arrow.arrowId, arrow.path.points));
        }

        return states;
    }

    private HashSet<SurfacePointKey> BuildOccupiedCells(List<CubeArrowRuntimeState> arrows)
    {
        HashSet<SurfacePointKey> occupiedCells = new HashSet<SurfacePointKey>();
        for (int arrowIndex = 0; arrowIndex < arrows.Count; arrowIndex++)
        {
            CubeArrowRuntimeState arrow = arrows[arrowIndex];
            for (int cellIndex = 0; cellIndex < arrow.cells.Count; cellIndex++)
            {
                occupiedCells.Add(new SurfacePointKey(arrow.cells[cellIndex]));
            }
        }

        return occupiedCells;
    }

    private List<CubeArrowRuntimeState> CloneWithoutArrow(List<CubeArrowRuntimeState> source, int removeIndex)
    {
        List<CubeArrowRuntimeState> clone = new List<CubeArrowRuntimeState>();
        for (int i = 0; i < source.Count; i++)
        {
            if (i == removeIndex)
            {
                continue;
            }

            clone.Add(source[i].Clone());
        }

        return clone;
    }

    private bool Contains(List<SurfacePoint> cells, SurfacePoint point)
    {
        for (int i = 0; i < cells.Count; i++)
        {
            if (Equals(cells[i], point))
            {
                return true;
            }
        }

        return false;
    }

    private bool Equals(SurfacePoint a, SurfacePoint b)
    {
        return a.faceId == b.faceId && a.x == b.x && a.y == b.y;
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

    private class CubeArrowRuntimeState
    {
        public readonly string arrowId;
        public readonly List<SurfacePoint> cells;

        public CubeArrowRuntimeState(string arrowId, List<SurfacePoint> cells)
        {
            this.arrowId = arrowId;
            this.cells = new List<SurfacePoint>(cells);
        }

        public CubeArrowRuntimeState Clone()
        {
            return new CubeArrowRuntimeState(arrowId, cells);
        }
    }
}
