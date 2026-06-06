using System.Collections.Generic;

[System.Serializable]
public class VoxelRunSaveData
{
    public bool hasInProgressRun;
    public int levelIndex;
    public int currentLives;
    public int clearedArrows;
    public int totalArrows;
    public List<VoxelArrowRuntimeSaveData> arrows = new List<VoxelArrowRuntimeSaveData>();
}
