using System.Collections.Generic;

public class VoxelPathCutter
{
    private enum ArrowFaceType
    {
        Any,
        SingleFace,
        MultiFace
    }

    public List<VoxelArrowData> Cut(
        List<VoxelSurfacePoint> fullPath,
        int minArrowLength,
        int maxArrowLength)
    {
        return Cut(fullPath, minArrowLength, maxArrowLength, 0.5f);
    }

    public List<VoxelArrowData> Cut(
        List<VoxelSurfacePoint> fullPath,
        int minArrowLength,
        int maxArrowLength,
        float targetSingleFaceRatio)
    {
        List<VoxelArrowData> arrows = new List<VoxelArrowData>();
        if (fullPath == null || fullPath.Count == 0)
        {
            return arrows;
        }

        int safeMinLength = minArrowLength < 2 ? 2 : minArrowLength;
        int safeMaxLength = maxArrowLength < safeMinLength ? safeMinLength : maxArrowLength;
        float safeSingleFaceRatio = Clamp01(targetSingleFaceRatio);
        int index = 0;
        int arrowIndex = 1;
        int singleFaceCount = 0;
        int multiFaceCount = 0;

        while (index < fullPath.Count)
        {
            ArrowFaceType desiredType = GetDesiredFaceType(
                arrows.Count,
                singleFaceCount,
                multiFaceCount,
                safeSingleFaceRatio);
            VoxelArrowData arrow = CreateBestArrow(
                fullPath,
                index,
                safeMinLength,
                safeMaxLength,
                desiredType,
                arrowIndex);

            if (arrow == null)
            {
                arrow = CreateBestArrow(
                    fullPath,
                    index,
                    safeMinLength,
                    safeMaxLength,
                    ArrowFaceType.Any,
                    arrowIndex);
            }

            if (arrow == null)
            {
                break;
            }

            arrows.Add(arrow);
            if (IsSingleFace(arrow.path))
            {
                singleFaceCount++;
            }
            else
            {
                multiFaceCount++;
            }

            index += arrow.path.Count;
            arrowIndex++;
        }

        if (arrows.Count >= 2 && arrows[arrows.Count - 1].path.Count < safeMinLength)
        {
            VoxelArrowData lastArrow = arrows[arrows.Count - 1];
            VoxelArrowData previousArrow = arrows[arrows.Count - 2];
            previousArrow.path.AddRange(lastArrow.path);
            EnsureSameFaceHead(previousArrow);
            arrows.RemoveAt(arrows.Count - 1);
        }

        return arrows;
    }

    public bool IsSingleFace(IReadOnlyList<VoxelSurfacePoint> path)
    {
        if (path == null || path.Count == 0)
        {
            return false;
        }

        CubeFaceId faceId = path[0].faceId;
        for (int i = 1; i < path.Count; i++)
        {
            if (path[i].faceId != faceId)
            {
                return false;
            }
        }

        return true;
    }

    public bool IsMultiFace(IReadOnlyList<VoxelSurfacePoint> path)
    {
        return CountFaceTransitions(path) > 0;
    }

    public int CountFaceTransitions(IReadOnlyList<VoxelSurfacePoint> path)
    {
        if (path == null || path.Count < 2)
        {
            return 0;
        }

        int transitions = 0;
        for (int i = 1; i < path.Count; i++)
        {
            if (path[i].faceId != path[i - 1].faceId)
            {
                transitions++;
            }
        }

        return transitions;
    }

    private VoxelArrowData CreateBestArrow(
        List<VoxelSurfacePoint> fullPath,
        int startIndex,
        int minLength,
        int maxLength,
        ArrowFaceType desiredType,
        int arrowIndex)
    {
        int remaining = fullPath.Count - startIndex;
        if (remaining <= 0)
        {
            return null;
        }

        int maxCandidateLength = remaining < maxLength ? remaining : maxLength;
        int minCandidateLength = remaining < minLength ? remaining : minLength;
        VoxelArrowData fallbackArrow = null;

        for (int length = maxCandidateLength; length >= minCandidateLength; length--)
        {
            int leftover = remaining - length;
            if (leftover > 0 && leftover < minLength)
            {
                continue;
            }

            VoxelArrowData candidate = CreateArrow(fullPath, startIndex, length, arrowIndex);
            if (!HasSameFaceHead(candidate))
            {
                continue;
            }

            if (fallbackArrow == null)
            {
                fallbackArrow = candidate;
            }
            if (MatchesFaceType(candidate.path, desiredType))
            {
                return candidate;
            }
        }

        return desiredType == ArrowFaceType.Any ? fallbackArrow : null;
    }

    private VoxelArrowData CreateArrow(
        List<VoxelSurfacePoint> fullPath,
        int startIndex,
        int length,
        int arrowIndex)
    {
        VoxelArrowData arrow = new VoxelArrowData
        {
            arrowId = $"VoxelArrow_{arrowIndex:000}",
            path = new List<VoxelSurfacePoint>()
        };

        for (int i = 0; i < length && startIndex + i < fullPath.Count; i++)
        {
            arrow.path.Add(fullPath[startIndex + i]);
        }

        EnsureSameFaceHead(arrow);
        return arrow;
    }

    private ArrowFaceType GetDesiredFaceType(
        int arrowCount,
        int singleFaceCount,
        int multiFaceCount,
        float targetSingleFaceRatio)
    {
        int nextArrowCount = arrowCount + 1;
        int targetSingleCount = RoundToInt(nextArrowCount * targetSingleFaceRatio);
        if (singleFaceCount < targetSingleCount)
        {
            return ArrowFaceType.SingleFace;
        }

        return multiFaceCount <= singleFaceCount ? ArrowFaceType.MultiFace : ArrowFaceType.SingleFace;
    }

    private bool MatchesFaceType(IReadOnlyList<VoxelSurfacePoint> path, ArrowFaceType faceType)
    {
        switch (faceType)
        {
            case ArrowFaceType.SingleFace:
                return IsSingleFace(path);
            case ArrowFaceType.MultiFace:
                return IsMultiFace(path);
            default:
                return true;
        }
    }

    private bool HasSameFaceHead(VoxelArrowData arrow)
    {
        if (arrow == null || arrow.path == null || arrow.path.Count < 2)
        {
            return false;
        }

        VoxelSurfacePoint secondLast = arrow.path[arrow.path.Count - 2];
        VoxelSurfacePoint head = arrow.path[arrow.path.Count - 1];
        return VoxelSurfaceUtility.TryGetMoveDirection(secondLast, head, out _);
    }

    private void EnsureSameFaceHead(VoxelArrowData arrow)
    {
        if (arrow == null || arrow.path == null || arrow.path.Count < 2)
        {
            return;
        }

        VoxelSurfacePoint secondLast = arrow.path[arrow.path.Count - 2];
        VoxelSurfacePoint head = arrow.path[arrow.path.Count - 1];
        if (VoxelSurfaceUtility.TryGetMoveDirection(secondLast, head, out _))
        {
            return;
        }

        VoxelSurfacePoint reversedSecondLast = arrow.path[1];
        VoxelSurfacePoint reversedHead = arrow.path[0];
        if (VoxelSurfaceUtility.TryGetMoveDirection(reversedSecondLast, reversedHead, out _))
        {
            arrow.path.Reverse();
        }
    }

    private float Clamp01(float value)
    {
        if (value < 0f)
        {
            return 0f;
        }

        return value > 1f ? 1f : value;
    }

    private int RoundToInt(float value)
    {
        return (int)(value + 0.5f);
    }
}
