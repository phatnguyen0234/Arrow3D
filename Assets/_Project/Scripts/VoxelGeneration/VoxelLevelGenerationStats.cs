using System.Collections.Generic;

public class VoxelLevelGenerationStats
{
    public int arrowCount;
    public int singleFaceArrowCount;
    public int multiFaceArrowCount;
    public int totalPathPointCount;
    public int minPathPointCount;
    public int maxPathPointCount;
    public int faceTransitionCount;

    public string ToSummaryString()
    {
        return $"Arrows={arrowCount}, SingleFace={singleFaceArrowCount}, MultiFace={multiFaceArrowCount}, Points={totalPathPointCount}, LengthRange={minPathPointCount}-{maxPathPointCount}, FaceTransitions={faceTransitionCount}";
    }

    public static VoxelLevelGenerationStats Create(IReadOnlyList<VoxelArrowData> arrows)
    {
        VoxelLevelGenerationStats stats = new VoxelLevelGenerationStats();
        if (arrows == null || arrows.Count == 0)
        {
            return stats;
        }

        stats.minPathPointCount = int.MaxValue;
        for (int i = 0; i < arrows.Count; i++)
        {
            VoxelArrowData arrow = arrows[i];
            if (arrow == null || arrow.path == null || arrow.path.Count == 0)
            {
                continue;
            }

            stats.arrowCount++;
            stats.totalPathPointCount += arrow.path.Count;
            if (arrow.path.Count < stats.minPathPointCount)
            {
                stats.minPathPointCount = arrow.path.Count;
            }

            if (arrow.path.Count > stats.maxPathPointCount)
            {
                stats.maxPathPointCount = arrow.path.Count;
            }

            int transitions = CountFaceTransitions(arrow.path);
            stats.faceTransitionCount += transitions;
            if (transitions == 0)
            {
                stats.singleFaceArrowCount++;
            }
            else
            {
                stats.multiFaceArrowCount++;
            }
        }

        if (stats.minPathPointCount == int.MaxValue)
        {
            stats.minPathPointCount = 0;
        }

        return stats;
    }

    private static int CountFaceTransitions(IReadOnlyList<VoxelSurfacePoint> path)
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
}
