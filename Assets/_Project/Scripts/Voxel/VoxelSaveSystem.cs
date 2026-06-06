using UnityEngine;

public static class VoxelSaveSystem
{
    private const string ProgressSaveKey = "voxel.save.progress";
    private const string RunSaveKey = "voxel.save.run";

    public static VoxelProgressSaveData LoadProgress()
    {
        if (!PlayerPrefs.HasKey(ProgressSaveKey))
        {
            return CreateDefaultProgress();
        }

        string json = PlayerPrefs.GetString(ProgressSaveKey, string.Empty);
        if (string.IsNullOrWhiteSpace(json))
        {
            return CreateDefaultProgress();
        }

        VoxelProgressSaveData data = JsonUtility.FromJson<VoxelProgressSaveData>(json);
        return data ?? CreateDefaultProgress();
    }

    public static void SaveProgress(VoxelProgressSaveData data)
    {
        VoxelProgressSaveData safeData = data ?? CreateDefaultProgress();
        string json = JsonUtility.ToJson(safeData);
        PlayerPrefs.SetString(ProgressSaveKey, json);
        PlayerPrefs.Save();
    }

    public static VoxelRunSaveData LoadRun()
    {
        if (!PlayerPrefs.HasKey(RunSaveKey))
        {
            return CreateDefaultRun();
        }

        string json = PlayerPrefs.GetString(RunSaveKey, string.Empty);
        if (string.IsNullOrWhiteSpace(json))
        {
            return CreateDefaultRun();
        }

        VoxelRunSaveData data = JsonUtility.FromJson<VoxelRunSaveData>(json);
        return data ?? CreateDefaultRun();
    }

    public static void SaveRun(VoxelRunSaveData data)
    {
        VoxelRunSaveData safeData = data ?? CreateDefaultRun();
        string json = JsonUtility.ToJson(safeData);
        PlayerPrefs.SetString(RunSaveKey, json);
        PlayerPrefs.Save();
    }

    public static void ClearRun()
    {
        if (PlayerPrefs.HasKey(RunSaveKey))
        {
            PlayerPrefs.DeleteKey(RunSaveKey);
        }

        PlayerPrefs.Save();
    }

    public static bool HasInProgressRun()
    {
        return LoadRun().hasInProgressRun;
    }

    public static int GetCurrentLevelIndex()
    {
        return Mathf.Max(0, LoadProgress().currentLevelIndex);
    }

    public static VoxelProgressSaveData CreateDefaultProgress()
    {
        return new VoxelProgressSaveData
        {
            currentLevelIndex = 0,
            highestUnlockedLevel = 0
        };
    }

    public static VoxelRunSaveData CreateDefaultRun()
    {
        return new VoxelRunSaveData
        {
            hasInProgressRun = false,
            levelIndex = 0,
            currentLives = 0,
            clearedArrows = 0,
            totalArrows = 0
        };
    }
}
