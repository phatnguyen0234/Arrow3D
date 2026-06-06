using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Arrows/Voxel/Voxel Level Config", fileName = "VoxelLevelConfig")]
public class VoxelLevelConfig : ScriptableObject
{
    [SerializeField] private string levelId = "voxel_level_001";
    [SerializeField] private int startLives = 3;
    [SerializeField] private List<VoxelBlockData> blocks = new List<VoxelBlockData>();
    [SerializeField] private List<VoxelArrowData> arrows = new List<VoxelArrowData>();

    public string LevelId => levelId;
    public int StartLives => startLives;
    public IReadOnlyList<VoxelBlockData> Blocks => blocks;
    public IReadOnlyList<VoxelArrowData> Arrows => arrows;

    public void SetLevelId(string value)
    {
        levelId = string.IsNullOrWhiteSpace(value) ? "voxel_level_001" : value;
    }

    public void SetStartLives(int lives)
    {
        startLives = Mathf.Max(1, lives);
    }

    public void SetBlocks(IReadOnlyList<VoxelBlockData> sourceBlocks)
    {
        if (blocks == null)
        {
            blocks = new List<VoxelBlockData>();
        }
        else
        {
            blocks.Clear();
        }

        if (sourceBlocks == null)
        {
            return;
        }

        for (int i = 0; i < sourceBlocks.Count; i++)
        {
            blocks.Add(sourceBlocks[i]);
        }
    }

    public void SetArrows(IReadOnlyList<VoxelArrowData> sourceArrows)
    {
        if (arrows == null)
        {
            arrows = new List<VoxelArrowData>();
        }
        else
        {
            arrows.Clear();
        }

        if (sourceArrows == null)
        {
            return;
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
    }
}
