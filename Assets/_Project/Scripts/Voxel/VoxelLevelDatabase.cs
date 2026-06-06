using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Arrows/Voxel/Voxel Level Database", fileName = "VoxelLevelDatabase")]
public class VoxelLevelDatabase : ScriptableObject
{
    [SerializeField] private List<VoxelLevelConfig> levels = new List<VoxelLevelConfig>();

    public IReadOnlyList<VoxelLevelConfig> Levels => levels;
    public int LevelCount => levels != null ? levels.Count : 0;

    public VoxelLevelConfig GetLevelByIndex(int index)
    {
        if (levels == null || index < 0 || index >= levels.Count)
        {
            return null;
        }

        return levels[index];
    }

    public VoxelLevelConfig GetLevelById(string levelId)
    {
        if (levels == null || string.IsNullOrWhiteSpace(levelId))
        {
            return null;
        }

        for (int i = 0; i < levels.Count; i++)
        {
            VoxelLevelConfig level = levels[i];
            if (level != null && level.LevelId == levelId)
            {
                return level;
            }
        }

        return null;
    }

    public bool AddLevel(VoxelLevelConfig level)
    {
        if (level == null)
        {
            return false;
        }

        if (levels == null)
        {
            levels = new List<VoxelLevelConfig>();
        }

        if (levels.Contains(level))
        {
            return false;
        }

        levels.Add(level);
        return true;
    }

    public bool ReplaceOrAddLevelById(VoxelLevelConfig level)
    {
        if (level == null)
        {
            return false;
        }

        EnsureLevels();
        RemoveNullLevels();

        for (int i = 0; i < levels.Count; i++)
        {
            VoxelLevelConfig existingLevel = levels[i];
            if (existingLevel != null && existingLevel.LevelId == level.LevelId)
            {
                levels[i] = level;
                return true;
            }
        }

        levels.Add(level);
        return true;
    }

    public void SetLevels(IReadOnlyList<VoxelLevelConfig> sourceLevels)
    {
        EnsureLevels();
        levels.Clear();

        if (sourceLevels == null)
        {
            return;
        }

        for (int i = 0; i < sourceLevels.Count; i++)
        {
            VoxelLevelConfig level = sourceLevels[i];
            if (level != null)
            {
                levels.Add(level);
            }
        }
    }

    public void ClearLevels()
    {
        EnsureLevels();
        levels.Clear();
    }

    private void EnsureLevels()
    {
        if (levels == null)
        {
            levels = new List<VoxelLevelConfig>();
        }
    }

    private void RemoveNullLevels()
    {
        EnsureLevels();
        for (int i = levels.Count - 1; i >= 0; i--)
        {
            if (levels[i] == null)
            {
                levels.RemoveAt(i);
            }
        }
    }
}
