using System.Collections.Generic;
using UnityEngine;

public static class VoxelLevelAssetConverter
{
    public static VoxelLevelConfig CreateLevelAsset(GeneratedVoxelLevel generatedLevel)
    {
        if (generatedLevel == null)
        {
            return null;
        }

        VoxelLevelConfig levelAsset = ScriptableObject.CreateInstance<VoxelLevelConfig>();
        levelAsset.SetLevelId(generatedLevel.levelId);
        levelAsset.SetStartLives(generatedLevel.startLives);
        levelAsset.SetBlocks(generatedLevel.blocks);
        levelAsset.SetArrows(ConvertArrows(generatedLevel.arrows));
        return levelAsset;
    }

    private static List<VoxelArrowData> ConvertArrows(IReadOnlyList<VoxelArrowData> sourceArrows)
    {
        List<VoxelArrowData> arrows = new List<VoxelArrowData>();
        if (sourceArrows == null)
        {
            return arrows;
        }

        for (int i = 0; i < sourceArrows.Count; i++)
        {
            VoxelArrowData sourceArrow = sourceArrows[i];
            if (sourceArrow == null)
            {
                continue;
            }

            VoxelArrowData copiedArrow = new VoxelArrowData
            {
                arrowId = sourceArrow.arrowId
            };
            copiedArrow.SetPath(sourceArrow.path);
            arrows.Add(copiedArrow);
        }

        return arrows;
    }
}
