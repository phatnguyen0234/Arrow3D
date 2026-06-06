using UnityEditor;
using UnityEngine;

public static class VoxelLevelGenerationTestMenu
{
    private const string OutputFolder = "Assets/_Project/Data/VoxelLevels";
    private const string IntroOutputFolder = OutputFolder + "/GeneratedIntro";
    private const string TestLevelAssetPath = OutputFolder + "/Voxel_Level_001.asset";
    private const string MainDatabaseAssetPath = OutputFolder + "/VoxelLevelDatabase_Main.asset";

    [MenuItem("Tools/Arrows/Voxel/Generate Test Voxel Level Asset")]
    private static void GenerateTestVoxelLevelAsset()
    {
        if (!TryCreateTestLevelAsset(out VoxelLevelConfig levelAsset, out GeneratedVoxelLevel generatedLevel))
        {
            return;
        }

        VoxelLevelDatabase database = GetSelectedDatabaseOrMainDatabase();
        if (database != null && database.ReplaceOrAddLevelById(levelAsset))
        {
            EditorUtility.SetDirty(database);
            Debug.Log($"[VoxelLevelGeneration] Upserted '{levelAsset.LevelId}' into database '{database.name}'.");
        }

        SaveAndSelect(levelAsset);
        LogGeneratedLevel(TestLevelAssetPath, generatedLevel);
    }

    [MenuItem("Tools/Arrows/Voxel/Generate Test Voxel Level And Reset Main Database")]
    private static void GenerateTestVoxelLevelAndResetMainDatabase()
    {
        if (!TryCreateTestLevelAsset(out VoxelLevelConfig levelAsset, out GeneratedVoxelLevel generatedLevel))
        {
            return;
        }

        VoxelLevelDatabase database = GetOrCreateMainDatabase();
        if (database == null)
        {
            return;
        }

        database.SetLevels(new[] { levelAsset });
        EditorUtility.SetDirty(database);

        SaveAndSelect(levelAsset);
        Debug.Log($"[VoxelLevelGeneration] Reset '{database.name}' to '{levelAsset.LevelId}'.");
        LogGeneratedLevel(TestLevelAssetPath, generatedLevel);
    }

    [MenuItem("Tools/Arrows/Voxel/Generate Intro Levels 001-003 (Assets Only)")]
    private static void GenerateIntroLevelsAssetsOnly()
    {
        GenerateAssetOnlyRange(1, 3, "intro");
    }

    [MenuItem("Tools/Arrows/Voxel/Generate Transition Levels 004-006 (Assets Only)")]
    private static void GenerateTransitionLevelsAssetsOnly()
    {
        GenerateAssetOnlyRange(4, 6, "transition");
    }

    [MenuItem("Tools/Arrows/Voxel/Generate Challenge Levels 007-010 (Assets Only)")]
    private static void GenerateChallengeLevelsAssetsOnly()
    {
        GenerateAssetOnlyRange(7, 10, "challenge");
    }

    private static void GenerateAssetOnlyRange(int startLevelIndex, int endLevelIndex, string label)
    {
        VoxelLevelGenerator generator = new VoxelLevelGenerator();
        EnsureFolderExists(IntroOutputFolder);
        int generatedCount = 0;

        for (int levelIndex = startLevelIndex; levelIndex <= endLevelIndex; levelIndex++)
        {
            if (!generator.TryGenerateLevel(levelIndex, out GeneratedVoxelLevel generatedLevel, out string failedReason))
            {
                Debug.LogWarning($"[VoxelLevelGeneration] {label} level {levelIndex:000} generation failed: {failedReason}");
                continue;
            }

            VoxelLevelConfig levelAsset = VoxelLevelAssetConverter.CreateLevelAsset(generatedLevel);
            if (levelAsset == null)
            {
                Debug.LogWarning($"[VoxelLevelGeneration] {label} level {levelIndex:000} could not be converted into an asset.");
                continue;
            }

            string assetPath = $"{IntroOutputFolder}/Voxel_Level_{levelIndex:000}.asset";
            AssetDatabase.DeleteAsset(assetPath);
            AssetDatabase.CreateAsset(levelAsset, assetPath);
            generatedCount++;

            Debug.Log($"[VoxelLevelGeneration] Generated {label} level {levelIndex:000} at '{assetPath}'. {generatedLevel.Stats.ToSummaryString()}.");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[VoxelLevelGeneration] {label} batch complete. Generated {generatedCount}/{endLevelIndex - startLevelIndex + 1} asset(s). Existing databases were not modified.");
    }

    private static bool TryCreateTestLevelAsset(
        out VoxelLevelConfig levelAsset,
        out GeneratedVoxelLevel generatedLevel)
    {
        levelAsset = null;
        generatedLevel = null;

        VoxelLevelGenerator generator = new VoxelLevelGenerator();
        if (!generator.TryGenerateLevel1(out generatedLevel, out string failedReason))
        {
            Debug.LogWarning($"[VoxelLevelGeneration] Test level generation failed: {failedReason}");
            return false;
        }

        levelAsset = VoxelLevelAssetConverter.CreateLevelAsset(generatedLevel);
        if (levelAsset == null)
        {
            Debug.LogWarning("[VoxelLevelGeneration] Could not convert generated voxel level into an asset.");
            return false;
        }

        EnsureOutputFolderExists();
        AssetDatabase.DeleteAsset(TestLevelAssetPath);
        AssetDatabase.CreateAsset(levelAsset, TestLevelAssetPath);
        return true;
    }

    private static VoxelLevelDatabase GetSelectedDatabaseOrMainDatabase()
    {
        VoxelLevelDatabase selectedDatabase = Selection.activeObject as VoxelLevelDatabase;
        return selectedDatabase != null ? selectedDatabase : GetOrCreateMainDatabase();
    }

    private static VoxelLevelDatabase GetOrCreateMainDatabase()
    {
        EnsureOutputFolderExists();
        VoxelLevelDatabase database = AssetDatabase.LoadAssetAtPath<VoxelLevelDatabase>(MainDatabaseAssetPath);
        if (database != null)
        {
            return database;
        }

        Object existingAsset = AssetDatabase.LoadAssetAtPath<Object>(MainDatabaseAssetPath);
        if (existingAsset != null)
        {
            Debug.LogWarning($"[VoxelLevelGeneration] Asset at '{MainDatabaseAssetPath}' is '{existingAsset.GetType().Name}', not VoxelLevelDatabase.");
            return null;
        }

        database = ScriptableObject.CreateInstance<VoxelLevelDatabase>();
        AssetDatabase.CreateAsset(database, MainDatabaseAssetPath);
        Debug.Log($"[VoxelLevelGeneration] Created main database at '{MainDatabaseAssetPath}'.");
        return database;
    }

    private static void SaveAndSelect(VoxelLevelConfig levelAsset)
    {
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = levelAsset;
    }

    private static void LogGeneratedLevel(string assetPath, GeneratedVoxelLevel generatedLevel)
    {
        string stats = generatedLevel != null ? generatedLevel.Stats.ToSummaryString() : "No stats";
        Debug.Log($"[VoxelLevelGeneration] Generated '{assetPath}' with {generatedLevel.BlockCount} block(s). {stats}.");
    }

    private static void EnsureOutputFolderExists()
    {
        EnsureFolderExists(OutputFolder);
    }

    private static void EnsureFolderExists(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }

        string[] parts = folderPath.Split('/');
        string currentPath = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string nextPath = $"{currentPath}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(nextPath))
            {
                AssetDatabase.CreateFolder(currentPath, parts[i]);
            }

            currentPath = nextPath;
        }
    }
}
