using UnityEngine;

public class VoxelLevelLoader : MonoBehaviour
{
    private static bool hasRuntimeLevelIndex;
    private static int runtimeLevelIndex;

    [SerializeField] private VoxelLevelDatabase levelDatabase;
    [SerializeField] private int levelIndex;
    [SerializeField] private string levelId;
    [SerializeField] private bool useLevelId;

    public static void SetRuntimeLevelIndex(int requestedLevelIndex)
    {
        hasRuntimeLevelIndex = true;
        runtimeLevelIndex = Mathf.Max(0, requestedLevelIndex);
    }

    public static void ClearRuntimeLevelRequest()
    {
        hasRuntimeLevelIndex = false;
        runtimeLevelIndex = 0;
    }

    public int GetResolvedLevelIndex()
    {
        return hasRuntimeLevelIndex ? runtimeLevelIndex : levelIndex;
    }

    public int GetLevelCount()
    {
        return levelDatabase != null ? levelDatabase.LevelCount : 0;
    }

    public bool HasLevelDatabase()
    {
        return levelDatabase != null;
    }

    public VoxelLevelConfig LoadLevel()
    {
        if (levelDatabase == null)
        {
            Debug.LogWarning("VoxelLevelLoader has no VoxelLevelDatabase assigned.");
            return null;
        }

        VoxelLevelConfig loadedLevel = useLevelId
            ? levelDatabase.GetLevelById(levelId)
            : levelDatabase.GetLevelByIndex(GetResolvedLevelIndex());

        if (loadedLevel == null)
        {
            Debug.LogWarning("VoxelLevelLoader could not find the requested level.");
        }

        return loadedLevel;
    }
}
