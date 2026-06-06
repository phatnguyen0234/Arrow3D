using System.Collections.Generic;
using UnityEngine;

public class VoxelCoveragePathGenerator
{
    private const int MaxAttempts = 4;
    private const int MaxBacktrackSteps = 20000;

    public List<VoxelSurfacePoint> Generate(IReadOnlyList<VoxelBlockData> blocks)
    {
        if (blocks == null || blocks.Count == 0)
        {
            return null;
        }

        HashSet<VoxelBlockKey> blockSet = VoxelSurfaceUtility.BuildBlockSet(blocks);
        List<VoxelSurfacePoint> validCells = VoxelSurfaceUtility.GetOuterSurfacePoints(blocks);
        List<VoxelSurfacePoint> starts = new List<VoxelSurfacePoint>(validCells);

        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            Shuffle(starts);
            List<VoxelSurfacePoint> path = TryBuildPath(validCells, starts[0], blockSet);
            if (path != null && path.Count == validCells.Count)
            {
                return path;
            }
        }

        return null;
    }

    private List<VoxelSurfacePoint> TryBuildPath(
        List<VoxelSurfacePoint> validCells,
        VoxelSurfacePoint startCell,
        HashSet<VoxelBlockKey> blockSet)
    {
        HashSet<VoxelSurfacePointKey> validKeys = BuildKeySet(validCells);
        List<VoxelSurfacePoint> path = new List<VoxelSurfacePoint> { startCell };
        HashSet<VoxelSurfacePointKey> visitedKeys = new HashSet<VoxelSurfacePointKey>
        {
            new VoxelSurfacePointKey(startCell)
        };
        Dictionary<VoxelSurfacePointKey, List<VoxelSurfacePoint>> candidateCache =
            new Dictionary<VoxelSurfacePointKey, List<VoxelSurfacePoint>>();
        int backtrackSteps = 0;

        while (path.Count < validCells.Count && backtrackSteps < MaxBacktrackSteps)
        {
            VoxelSurfacePoint currentCell = path[path.Count - 1];
            VoxelSurfacePointKey currentKey = new VoxelSurfacePointKey(currentCell);
            if (!candidateCache.TryGetValue(currentKey, out List<VoxelSurfacePoint> candidates))
            {
                candidates = BuildCandidateCells(currentCell, blockSet, validKeys, visitedKeys);
                candidateCache[currentKey] = candidates;
            }

            bool advanced = false;
            while (candidates.Count > 0)
            {
                VoxelSurfacePoint nextCell = candidates[0];
                candidates.RemoveAt(0);

                VoxelSurfacePointKey nextKey = new VoxelSurfacePointKey(nextCell);
                visitedKeys.Add(nextKey);
                if (!KeepsRemainingCellsConnected(validCells, blockSet, validKeys, visitedKeys))
                {
                    visitedKeys.Remove(nextKey);
                    continue;
                }

                path.Add(nextCell);
                advanced = true;
                break;
            }

            if (advanced)
            {
                continue;
            }

            candidateCache.Remove(currentKey);
            visitedKeys.Remove(currentKey);
            path.RemoveAt(path.Count - 1);
            backtrackSteps++;

            if (path.Count == 0)
            {
                return null;
            }
        }

        return path.Count == validCells.Count ? path : null;
    }

    private List<VoxelSurfacePoint> BuildCandidateCells(
        VoxelSurfacePoint currentCell,
        HashSet<VoxelBlockKey> blockSet,
        HashSet<VoxelSurfacePointKey> validKeys,
        HashSet<VoxelSurfacePointKey> visitedKeys)
    {
        List<VoxelSurfacePoint> candidates = VoxelSurfaceUtility.GetAdjacentSurfacePoints(currentCell, blockSet);
        for (int i = candidates.Count - 1; i >= 0; i--)
        {
            VoxelSurfacePointKey key = new VoxelSurfacePointKey(candidates[i]);
            if (!validKeys.Contains(key) || visitedKeys.Contains(key))
            {
                candidates.RemoveAt(i);
            }
        }

        Shuffle(candidates);
        candidates.Sort((a, b) =>
            CountUnvisitedNeighbors(a, blockSet, validKeys, visitedKeys).CompareTo(
                CountUnvisitedNeighbors(b, blockSet, validKeys, visitedKeys)));
        return candidates;
    }

    private int CountUnvisitedNeighbors(
        VoxelSurfacePoint cell,
        HashSet<VoxelBlockKey> blockSet,
        HashSet<VoxelSurfacePointKey> validKeys,
        HashSet<VoxelSurfacePointKey> visitedKeys)
    {
        int count = 0;
        List<VoxelSurfacePoint> neighbors = VoxelSurfaceUtility.GetAdjacentSurfacePoints(cell, blockSet);
        for (int i = 0; i < neighbors.Count; i++)
        {
            VoxelSurfacePointKey key = new VoxelSurfacePointKey(neighbors[i]);
            if (validKeys.Contains(key) && !visitedKeys.Contains(key))
            {
                count++;
            }
        }

        return count;
    }

    private bool KeepsRemainingCellsConnected(
        List<VoxelSurfacePoint> validCells,
        HashSet<VoxelBlockKey> blockSet,
        HashSet<VoxelSurfacePointKey> validKeys,
        HashSet<VoxelSurfacePointKey> visitedKeys)
    {
        int remainingCount = validCells.Count - visitedKeys.Count;
        if (remainingCount <= 1)
        {
            return true;
        }

        VoxelSurfacePoint start = default;
        bool foundStart = false;
        for (int i = 0; i < validCells.Count; i++)
        {
            VoxelSurfacePoint cell = validCells[i];
            if (visitedKeys.Contains(new VoxelSurfacePointKey(cell)))
            {
                continue;
            }

            start = cell;
            foundStart = true;
            break;
        }

        if (!foundStart)
        {
            return true;
        }

        Queue<VoxelSurfacePoint> queue = new Queue<VoxelSurfacePoint>();
        HashSet<VoxelSurfacePointKey> reachedKeys = new HashSet<VoxelSurfacePointKey>
        {
            new VoxelSurfacePointKey(start)
        };
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            VoxelSurfacePoint cell = queue.Dequeue();
            List<VoxelSurfacePoint> neighbors = VoxelSurfaceUtility.GetAdjacentSurfacePoints(cell, blockSet);
            for (int i = 0; i < neighbors.Count; i++)
            {
                VoxelSurfacePointKey key = new VoxelSurfacePointKey(neighbors[i]);
                if (!validKeys.Contains(key) || visitedKeys.Contains(key) || reachedKeys.Contains(key))
                {
                    continue;
                }

                reachedKeys.Add(key);
                queue.Enqueue(neighbors[i]);
            }
        }

        return reachedKeys.Count == remainingCount;
    }

    private HashSet<VoxelSurfacePointKey> BuildKeySet(List<VoxelSurfacePoint> cells)
    {
        HashSet<VoxelSurfacePointKey> keys = new HashSet<VoxelSurfacePointKey>();
        for (int i = 0; i < cells.Count; i++)
        {
            keys.Add(new VoxelSurfacePointKey(cells[i]));
        }

        return keys;
    }

    private void Shuffle(List<VoxelSurfacePoint> values)
    {
        for (int i = values.Count - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            VoxelSurfacePoint temp = values[i];
            values[i] = values[swapIndex];
            values[swapIndex] = temp;
        }
    }
}
