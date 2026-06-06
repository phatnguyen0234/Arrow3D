using System.Collections.Generic;

public class GeneratedVoxelLevel
{
    public string levelId = "voxel_level_001";
    public int startLives = 3;
    public List<VoxelBlockData> blocks = new List<VoxelBlockData>();
    public List<VoxelArrowData> arrows = new List<VoxelArrowData>();

    public int BlockCount => blocks != null ? blocks.Count : 0;
    public int ArrowCount => arrows != null ? arrows.Count : 0;
    public VoxelLevelGenerationStats Stats => VoxelLevelGenerationStats.Create(arrows);
}
