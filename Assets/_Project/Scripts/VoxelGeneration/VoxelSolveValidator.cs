using System.Collections.Generic;

public class VoxelSolveValidator
{
    private const int DefaultMaxSearchedStates = 20000;

    private int searchedStates;

    public bool Validate(GeneratedVoxelLevel level, out string failedReason, int maxSearchedStates = DefaultMaxSearchedStates)
    {
        failedReason = string.Empty;
        if (level == null || level.arrows == null)
        {
            failedReason = "Level or arrows are null.";
            return false;
        }

        HashSet<VoxelBlockKey> blockSet = VoxelSurfaceUtility.BuildBlockSet(level.blocks);
        searchedStates = 0;

        List<VoxelArrowRuntimeState> initialState = CreateInitialState(level);
        if (TrySolve(initialState, blockSet, maxSearchedStates))
        {
            return true;
        }

        failedReason = searchedStates > maxSearchedStates
            ? $"Voxel solve search exceeded {maxSearchedStates} state(s)."
            : "No solve path found.";
        return false;
    }

    private bool TrySolve(
        List<VoxelArrowRuntimeState> remainingArrows,
        HashSet<VoxelBlockKey> blockSet,
        int maxSearchedStates)
    {
        searchedStates++;
        if (searchedStates > maxSearchedStates)
        {
            return false;
        }

        if (remainingArrows.Count == 0)
        {
            return true;
        }

        for (int i = 0; i < remainingArrows.Count; i++)
        {
            if (TrySimulateClear(remainingArrows, i, blockSet, out List<VoxelArrowRuntimeState> nextState))
            {
                if (TrySolve(nextState, blockSet, maxSearchedStates))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool TrySimulateClear(
        List<VoxelArrowRuntimeState> remainingArrows,
        int movingArrowIndex,
        HashSet<VoxelBlockKey> blockSet,
        out List<VoxelArrowRuntimeState> nextState)
    {
        nextState = null;
        if (remainingArrows == null || movingArrowIndex < 0 || movingArrowIndex >= remainingArrows.Count)
        {
            return false;
        }

        VoxelArrowRuntimeState arrow = remainingArrows[movingArrowIndex];
        if (arrow == null || arrow.path == null || arrow.path.Count < 2)
        {
            return false;
        }

        VoxelSurfacePoint secondLast = arrow.path[arrow.path.Count - 2];
        VoxelSurfacePoint head = arrow.path[arrow.path.Count - 1];
        if (!VoxelSurfaceUtility.TryGetMoveDirection(secondLast, head, out SurfaceDirection direction))
        {
            return false;
        }

        List<VoxelSurfacePoint> runtimePath = new List<VoxelSurfacePoint>(arrow.path.Count);
        for (int i = 0; i < arrow.path.Count; i++)
        {
            runtimePath.Add(arrow.path[i]);
        }

        HashSet<VoxelSurfacePointKey> otherOccupied = BuildOccupiedCellsExcept(remainingArrows, movingArrowIndex);
        int maxSteps = blockSet.Count + runtimePath.Count + 32;

        for (int step = 0; step < maxSteps; step++)
        {
            VoxelSurfacePoint currentHead = runtimePath[runtimePath.Count - 1];
            VoxelSurfacePoint nextHead = VoxelSurfaceUtility.AdvanceOnSameFaceUnchecked(currentHead, direction);
            bool nextHeadOnSurface = VoxelSurfaceUtility.BlockExists(blockSet, nextHead.Block) &&
                                     VoxelSurfaceUtility.IsOuterFace(blockSet, nextHead);

            if (nextHeadOnSurface && otherOccupied.Contains(new VoxelSurfacePointKey(nextHead)))
            {
                return false;
            }

            runtimePath.RemoveAt(0);
            runtimePath.Add(nextHead);

            if (IsFullyOffSurface(runtimePath, blockSet))
            {
                nextState = CloneWithoutArrow(remainingArrows, movingArrowIndex);
                return true;
            }
        }

        return false;
    }

    private List<VoxelArrowRuntimeState> CreateInitialState(GeneratedVoxelLevel level)
    {
        List<VoxelArrowRuntimeState> states = new List<VoxelArrowRuntimeState>();
        for (int i = 0; i < level.arrows.Count; i++)
        {
            VoxelArrowData arrow = level.arrows[i];
            if (arrow == null || arrow.path == null)
            {
                continue;
            }

            states.Add(new VoxelArrowRuntimeState(arrow.arrowId, arrow.path));
        }

        return states;
    }

    private HashSet<VoxelSurfacePointKey> BuildOccupiedCells(List<VoxelArrowRuntimeState> arrows)
    {
        HashSet<VoxelSurfacePointKey> occupied = new HashSet<VoxelSurfacePointKey>();
        for (int arrowIndex = 0; arrowIndex < arrows.Count; arrowIndex++)
        {
            List<VoxelSurfacePoint> path = arrows[arrowIndex].path;
            for (int pointIndex = 0; pointIndex < path.Count; pointIndex++)
            {
                occupied.Add(new VoxelSurfacePointKey(path[pointIndex]));
            }
        }

        return occupied;
    }

    private HashSet<VoxelSurfacePointKey> BuildOccupiedCellsExcept(List<VoxelArrowRuntimeState> arrows, int excludedArrowIndex)
    {
        HashSet<VoxelSurfacePointKey> occupied = new HashSet<VoxelSurfacePointKey>();
        for (int arrowIndex = 0; arrowIndex < arrows.Count; arrowIndex++)
        {
            if (arrowIndex == excludedArrowIndex)
            {
                continue;
            }

            List<VoxelSurfacePoint> path = arrows[arrowIndex].path;
            for (int pointIndex = 0; pointIndex < path.Count; pointIndex++)
            {
                occupied.Add(new VoxelSurfacePointKey(path[pointIndex]));
            }
        }

        return occupied;
    }

    private List<VoxelArrowRuntimeState> CloneWithoutArrow(List<VoxelArrowRuntimeState> source, int removeIndex)
    {
        List<VoxelArrowRuntimeState> clone = new List<VoxelArrowRuntimeState>();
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

    private bool IsFullyOffSurface(List<VoxelSurfacePoint> path, HashSet<VoxelBlockKey> blockSet)
    {
        for (int i = 0; i < path.Count; i++)
        {
            if (VoxelSurfaceUtility.BlockExists(blockSet, path[i].Block) &&
                VoxelSurfaceUtility.IsOuterFace(blockSet, path[i]))
            {
                return false;
            }
        }

        return true;
    }

    private sealed class VoxelArrowRuntimeState
    {
        public readonly string arrowId;
        public readonly List<VoxelSurfacePoint> path;

        public VoxelArrowRuntimeState(string arrowId, IReadOnlyList<VoxelSurfacePoint> sourcePath)
        {
            this.arrowId = arrowId;
            path = new List<VoxelSurfacePoint>();
            if (sourcePath == null)
            {
                return;
            }

            for (int i = 0; i < sourcePath.Count; i++)
            {
                path.Add(sourcePath[i]);
            }
        }

        public VoxelArrowRuntimeState Clone()
        {
            return new VoxelArrowRuntimeState(arrowId, path);
        }
    }
}
