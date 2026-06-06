using System.Collections.Generic;
using UnityEngine;

public class CubeCoveragePathGenerator
{
    private const int MaxAttempts = 48;
    private const int MaxBacktrackSteps = 250000;

    private static readonly SurfaceDirection[] Directions =
    {
        SurfaceDirection.Right,
        SurfaceDirection.Left,
        SurfaceDirection.Up,
        SurfaceDirection.Down
    };

    public List<SurfacePoint> Generate(int gridWidth, int gridHeight)
    {
        if (gridWidth <= 0 || gridHeight <= 0)
        {
            return null;
        }

        List<SurfacePoint> validCells = BuildValidCells(gridWidth, gridHeight);
        List<SurfacePoint> starts = new List<SurfacePoint>(validCells);

        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            Shuffle(starts);
            List<SurfacePoint> path = TryBuildPath(validCells, starts[0], gridWidth, gridHeight);
            if (path != null && path.Count == validCells.Count)
            {
                return path;
            }
        }

        return null;
    }

    private List<SurfacePoint> BuildValidCells(int gridWidth, int gridHeight)
    {
        List<SurfacePoint> cells = new List<SurfacePoint>(gridWidth * gridHeight * 6);
        CubeFaceId[] faceIds =
        {
            CubeFaceId.Front,
            CubeFaceId.Right,
            CubeFaceId.Back,
            CubeFaceId.Left,
            CubeFaceId.Top,
            CubeFaceId.Bottom
        };

        for (int faceIndex = 0; faceIndex < faceIds.Length; faceIndex++)
        {
            CubeFaceId faceId = faceIds[faceIndex];
            for (int y = 0; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    cells.Add(new SurfacePoint(faceId, x, y));
                }
            }
        }

        return cells;
    }

    private List<SurfacePoint> TryBuildPath(
        List<SurfacePoint> validCells,
        SurfacePoint startCell,
        int gridWidth,
        int gridHeight)
    {
        HashSet<SurfacePointKey> validKeys = BuildKeySet(validCells);
        List<SurfacePoint> path = new List<SurfacePoint> { startCell };
        HashSet<SurfacePointKey> visitedKeys = new HashSet<SurfacePointKey> { new SurfacePointKey(startCell) };
        Dictionary<SurfacePointKey, List<SurfacePoint>> candidateCache = new Dictionary<SurfacePointKey, List<SurfacePoint>>();
        int backtrackSteps = 0;

        while (path.Count < validCells.Count && backtrackSteps < MaxBacktrackSteps)
        {
            SurfacePoint currentCell = path[path.Count - 1];
            SurfacePointKey currentKey = new SurfacePointKey(currentCell);
            if (!candidateCache.TryGetValue(currentKey, out List<SurfacePoint> candidates))
            {
                candidates = BuildCandidateCells(currentCell, validKeys, visitedKeys, gridWidth, gridHeight);
                candidateCache[currentKey] = candidates;
            }

            bool advanced = false;
            while (candidates.Count > 0)
            {
                SurfacePoint nextCell = candidates[0];
                candidates.RemoveAt(0);

                SurfacePointKey nextKey = new SurfacePointKey(nextCell);
                visitedKeys.Add(nextKey);
                if (!KeepsRemainingCellsConnected(validCells, validKeys, visitedKeys, gridWidth, gridHeight))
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

    private List<SurfacePoint> BuildCandidateCells(
        SurfacePoint currentCell,
        HashSet<SurfacePointKey> validKeys,
        HashSet<SurfacePointKey> visitedKeys,
        int gridWidth,
        int gridHeight)
    {
        List<SurfacePoint> candidates = new List<SurfacePoint>();
        for (int i = 0; i < Directions.Length; i++)
        {
            if (!CubeSurfaceTopology.TryAdvance(currentCell, Directions[i], gridWidth, gridHeight, out SurfacePoint candidate))
            {
                continue;
            }

            SurfacePointKey candidateKey = new SurfacePointKey(candidate);
            if (!validKeys.Contains(candidateKey) || visitedKeys.Contains(candidateKey))
            {
                continue;
            }

            candidates.Add(candidate);
        }

        Shuffle(candidates);
        candidates.Sort((a, b) =>
            CountUnvisitedNeighbors(a, validKeys, visitedKeys, gridWidth, gridHeight).CompareTo(
                CountUnvisitedNeighbors(b, validKeys, visitedKeys, gridWidth, gridHeight)));
        return candidates;
    }

    private int CountUnvisitedNeighbors(
        SurfacePoint cell,
        HashSet<SurfacePointKey> validKeys,
        HashSet<SurfacePointKey> visitedKeys,
        int gridWidth,
        int gridHeight)
    {
        int count = 0;
        for (int i = 0; i < Directions.Length; i++)
        {
            if (!CubeSurfaceTopology.TryAdvance(cell, Directions[i], gridWidth, gridHeight, out SurfacePoint neighbor))
            {
                continue;
            }

            SurfacePointKey neighborKey = new SurfacePointKey(neighbor);
            if (validKeys.Contains(neighborKey) && !visitedKeys.Contains(neighborKey))
            {
                count++;
            }
        }

        return count;
    }

    private bool KeepsRemainingCellsConnected(
        List<SurfacePoint> validCells,
        HashSet<SurfacePointKey> validKeys,
        HashSet<SurfacePointKey> visitedKeys,
        int gridWidth,
        int gridHeight)
    {
        int remainingCount = validCells.Count - visitedKeys.Count;
        if (remainingCount <= 1)
        {
            return true;
        }

        SurfacePoint start = default;
        bool foundStart = false;
        for (int i = 0; i < validCells.Count; i++)
        {
            SurfacePoint cell = validCells[i];
            if (visitedKeys.Contains(new SurfacePointKey(cell)))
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

        Queue<SurfacePoint> queue = new Queue<SurfacePoint>();
        HashSet<SurfacePointKey> reachedKeys = new HashSet<SurfacePointKey> { new SurfacePointKey(start) };
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            SurfacePoint cell = queue.Dequeue();
            for (int i = 0; i < Directions.Length; i++)
            {
                if (!CubeSurfaceTopology.TryAdvance(cell, Directions[i], gridWidth, gridHeight, out SurfacePoint neighbor))
                {
                    continue;
                }

                SurfacePointKey neighborKey = new SurfacePointKey(neighbor);
                if (!validKeys.Contains(neighborKey) ||
                    visitedKeys.Contains(neighborKey) ||
                    reachedKeys.Contains(neighborKey))
                {
                    continue;
                }

                reachedKeys.Add(neighborKey);
                queue.Enqueue(neighbor);
            }
        }

        return reachedKeys.Count == remainingCount;
    }

    private HashSet<SurfacePointKey> BuildKeySet(List<SurfacePoint> cells)
    {
        HashSet<SurfacePointKey> keys = new HashSet<SurfacePointKey>();
        for (int i = 0; i < cells.Count; i++)
        {
            keys.Add(new SurfacePointKey(cells[i]));
        }

        return keys;
    }

    private void Shuffle(List<SurfacePoint> values)
    {
        for (int i = values.Count - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            (values[i], values[swapIndex]) = (values[swapIndex], values[i]);
        }
    }
}
