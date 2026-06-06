using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VoxelLevelFlowController : MonoBehaviour
{
    [SerializeField] private int fallbackLevelCount = 10;
    [SerializeField] private GameObject homeRoot;
    [SerializeField] private GameObject gameplayRoot;
    [SerializeField] private GameObject voxelLevelRoot;
    [SerializeField] private VoxelLevelBuilder levelBuilder;
    [SerializeField] private VoxelLevelLoader levelLoader;
    [SerializeField] private VoxelLifeSystem lifeSystem;
    [SerializeField] private VoxelGameManager gameManager;
    [SerializeField] private VoxelHomeUIManager homeUIManager;
    [SerializeField] private VoxelGameplayUIManager gameplayUIManager;
    [SerializeField] private float resultDisplayDuration = 0.8f;

    private readonly List<VoxelArrowMovement> subscribedArrows = new List<VoxelArrowMovement>();

    private bool suppressAutoSave;
    private bool isResolvingRunEnd;

    public int GetCurrentLevelIndex()
    {
        return NormalizeLevelIndex(VoxelSaveSystem.GetCurrentLevelIndex());
    }

    public bool HasInProgressRun()
    {
        return VoxelSaveSystem.HasInProgressRun();
    }

    public string GetPrimaryActionLabel()
    {
        return HasInProgressRun() ? "Continue" : "Play";
    }

    private void Awake()
    {
        EnsureReferences();
    }

    private void Start()
    {
        NormalizeCompletedRunState();
        ShowHome();
        RefreshUI();
    }

    private void OnEnable()
    {
        SubscribeToCoreSystems();
        RefreshUI();
    }

    private void OnDisable()
    {
        UnsubscribeFromCoreSystems();
        UnsubscribeFromArrows();
    }

    public void PlayCurrentLevel()
    {
        NormalizeCompletedRunState();

        int levelIndex = GetCurrentLevelIndex();
        VoxelSaveSystem.ClearRun();
        BuildFreshLevel(levelIndex);
        StartFreshRun(levelIndex);
        ShowGameplay();
        SaveCurrentRunState();
        RefreshUI();
    }

    public void ContinueCurrentRun()
    {
        NormalizeCompletedRunState();

        VoxelRunSaveData runData = VoxelSaveSystem.LoadRun();
        if (!runData.hasInProgressRun)
        {
            PlayCurrentLevel();
            return;
        }

        runData.levelIndex = NormalizeLevelIndex(runData.levelIndex);
        BuildAndRestoreLevel(runData);
        ShowGameplay();
        RefreshUI();
    }

    public void RestartCurrentLevel()
    {
        VoxelRunSaveData runData = VoxelSaveSystem.LoadRun();
        int levelIndex = runData.hasInProgressRun ? NormalizeLevelIndex(runData.levelIndex) : GetCurrentLevelIndex();
        VoxelSaveSystem.ClearRun();
        BuildFreshLevel(levelIndex);
        StartFreshRun(levelIndex);
        ShowGameplay();
        SaveCurrentRunState();
        RefreshUI();
    }

    public void BackToHome()
    {
        if (isResolvingRunEnd)
        {
            return;
        }

        SaveCurrentRunState();
        ShowHome();
        RefreshUI();
    }

    private void BuildFreshLevel(int levelIndex)
    {
        suppressAutoSave = true;
        EnsureReferences();
        UnsubscribeFromArrows();

        VoxelLevelLoader.SetRuntimeLevelIndex(levelIndex);
        if (levelBuilder != null)
        {
            levelBuilder.Build();
        }

        VoxelLevelConfig level = levelLoader != null ? levelLoader.LoadLevel() : null;
        if (level != null)
        {
            if (lifeSystem != null)
            {
                lifeSystem.SetMaxLives(level.StartLives);
                lifeSystem.ResetLives();
            }

            if (gameManager != null)
            {
                gameManager.ConfigureLevel(level.Arrows != null ? level.Arrows.Count : 0);
            }
        }
        else
        {
            if (lifeSystem != null)
            {
                lifeSystem.SetMaxLives(3);
                lifeSystem.ResetLives();
            }

            if (gameManager != null)
            {
                gameManager.ConfigureLevel(0);
            }
        }

        SubscribeToArrows();
        suppressAutoSave = false;
    }

    private void BuildAndRestoreLevel(VoxelRunSaveData runData)
    {
        if (runData == null)
        {
            return;
        }

        BuildFreshLevel(runData.levelIndex);
        RestoreRunState(runData);
    }

    private void SubscribeToCoreSystems()
    {
        EnsureReferences();

        if (gameManager != null)
        {
            gameManager.LevelWon -= HandleLevelWon;
            gameManager.LevelWon += HandleLevelWon;
            gameManager.LevelLost -= HandleLevelLost;
            gameManager.LevelLost += HandleLevelLost;
            gameManager.ProgressChanged -= HandleProgressChanged;
            gameManager.ProgressChanged += HandleProgressChanged;
        }

        if (lifeSystem != null)
        {
            lifeSystem.LivesChanged -= HandleLivesChanged;
            lifeSystem.LivesChanged += HandleLivesChanged;
        }
    }

    private void UnsubscribeFromCoreSystems()
    {
        if (gameManager != null)
        {
            gameManager.LevelWon -= HandleLevelWon;
            gameManager.LevelLost -= HandleLevelLost;
            gameManager.ProgressChanged -= HandleProgressChanged;
        }

        if (lifeSystem != null)
        {
            lifeSystem.LivesChanged -= HandleLivesChanged;
        }
    }

    private void SubscribeToArrows()
    {
        EnsureReferences();
        UnsubscribeFromArrows();

        if (levelBuilder == null)
        {
            return;
        }

        IReadOnlyList<VoxelArrowMovement> spawnedArrows = levelBuilder.GetSpawnedArrows();
        if (spawnedArrows == null)
        {
            return;
        }

        for (int i = 0; i < spawnedArrows.Count; i++)
        {
            VoxelArrowMovement arrow = spawnedArrows[i];
            if (arrow == null)
            {
                continue;
            }

            arrow.CollisionOccurred += HandleArrowCollision;
            arrow.ArrowCleared += HandleArrowCleared;
            subscribedArrows.Add(arrow);
        }
    }

    private void UnsubscribeFromArrows()
    {
        for (int i = 0; i < subscribedArrows.Count; i++)
        {
            VoxelArrowMovement arrow = subscribedArrows[i];
            if (arrow == null)
            {
                continue;
            }

            arrow.CollisionOccurred -= HandleArrowCollision;
            arrow.ArrowCleared -= HandleArrowCleared;
        }

        subscribedArrows.Clear();
    }

    private void HandleArrowCollision(VoxelArrowMovement arrow)
    {
        if (isResolvingRunEnd || gameManager == null || gameManager.HasWon || gameManager.HasLost)
        {
            return;
        }

        if (lifeSystem != null)
        {
            lifeSystem.LoseLife();
        }
    }

    private void HandleArrowCleared(VoxelArrowMovement arrow)
    {
        if (isResolvingRunEnd || gameManager == null)
        {
            return;
        }

        gameManager.RegisterArrowCleared();
    }

    private void HandleLevelWon()
    {
        if (isResolvingRunEnd)
        {
            return;
        }

        StartCoroutine(ResolveRunEnd(true));
    }

    private void HandleLevelLost()
    {
        if (isResolvingRunEnd)
        {
            return;
        }

        StartCoroutine(ResolveRunEnd(false));
    }

    private IEnumerator ResolveRunEnd(bool hasWon)
    {
        isResolvingRunEnd = true;

        if (hasWon)
        {
            VoxelProgressSaveData progressData = VoxelSaveSystem.LoadProgress();
            int nextLevelIndex = WrapLevelIndex(NormalizeLevelIndex(progressData.currentLevelIndex) + 1);
            progressData.currentLevelIndex = nextLevelIndex;
            progressData.highestUnlockedLevel = Mathf.Max(progressData.highestUnlockedLevel, nextLevelIndex);
            VoxelSaveSystem.SaveProgress(progressData);
        }

        VoxelSaveSystem.ClearRun();

        yield return new WaitForSeconds(resultDisplayDuration);

        ShowHome();
        isResolvingRunEnd = false;
        RefreshUI();
    }

    private void HandleLivesChanged(int currentLives, int maxLives)
    {
        RefreshUI();
        SaveCurrentRunState();
    }

    private void HandleProgressChanged(int clearedArrows, int totalArrows)
    {
        if (totalArrows > 0 && clearedArrows >= totalArrows)
        {
            HandleLevelWon();
            return;
        }

        SaveCurrentRunState();
    }

    private void RefreshUI()
    {
        if (homeUIManager != null)
        {
            homeUIManager.RefreshUI();
        }

        if (gameplayUIManager != null)
        {
            gameplayUIManager.RefreshUI();
        }
    }

    private void ShowHome()
    {
        if (homeRoot != null)
        {
            homeRoot.SetActive(true);
        }

        if (gameplayRoot != null)
        {
            gameplayRoot.SetActive(false);
        }

        if (voxelLevelRoot != null)
        {
            voxelLevelRoot.SetActive(false);
        }
    }

    private void ShowGameplay()
    {
        if (homeRoot != null)
        {
            homeRoot.SetActive(false);
        }

        if (gameplayRoot != null)
        {
            gameplayRoot.SetActive(true);
        }

        if (voxelLevelRoot != null)
        {
            voxelLevelRoot.SetActive(true);
        }
    }

    private void EnsureReferences()
    {
        if (homeRoot == null)
        {
            homeRoot = FindSceneObjectByName("HomeRoot");
        }

        if (gameplayRoot == null)
        {
            gameplayRoot = FindSceneObjectByName("GameplayRoot");
        }

        if (voxelLevelRoot == null)
        {
            voxelLevelRoot = FindSceneObjectByName("VoxelLevelRoot");
        }

        if (levelBuilder == null)
        {
            levelBuilder = FindObjectOfType<VoxelLevelBuilder>(true);
        }

        if (levelLoader == null)
        {
            levelLoader = FindObjectOfType<VoxelLevelLoader>(true);
        }

        if (lifeSystem == null)
        {
            lifeSystem = FindObjectOfType<VoxelLifeSystem>(true);
        }

        if (gameManager == null)
        {
            gameManager = FindObjectOfType<VoxelGameManager>(true);
        }

        if (homeUIManager == null)
        {
            homeUIManager = FindObjectOfType<VoxelHomeUIManager>(true);
        }

        if (gameplayUIManager == null)
        {
            gameplayUIManager = FindObjectOfType<VoxelGameplayUIManager>(true);
        }
    }

    private GameObject FindSceneObjectByName(string objectName)
    {
        if (string.IsNullOrWhiteSpace(objectName))
        {
            return null;
        }

        GameObject directMatch = GameObject.Find(objectName);
        if (directMatch != null)
        {
            return directMatch;
        }

        GameObject[] allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < allObjects.Length; i++)
        {
            GameObject candidate = allObjects[i];
            if (candidate == null)
            {
                continue;
            }

            if (!candidate.scene.IsValid() || candidate.scene != gameObject.scene)
            {
                continue;
            }

            if (candidate.name == objectName)
            {
                return candidate;
            }
        }

        return null;
    }

    private int NormalizeLevelIndex(int levelIndex)
    {
        int levelCount = GetAvailableLevelCount();
        if (levelCount <= 0)
        {
            return Mathf.Max(0, levelIndex);
        }

        if (levelIndex < 0)
        {
            return 0;
        }

        return levelIndex % levelCount;
    }

    private int WrapLevelIndex(int nextLevelIndex)
    {
        int levelCount = GetAvailableLevelCount();
        if (levelCount <= 0)
        {
            return Mathf.Max(0, nextLevelIndex);
        }

        if (nextLevelIndex < 0)
        {
            return 0;
        }

        return nextLevelIndex % levelCount;
    }

    private int GetAvailableLevelCount()
    {
        EnsureReferences();

        if (levelLoader != null)
        {
            int configuredCount = levelLoader.GetLevelCount();
            if (configuredCount > 0)
            {
                return configuredCount;
            }
        }

        return Mathf.Max(1, fallbackLevelCount);
    }

    public void SaveCurrentRunState()
    {
        if (suppressAutoSave || isResolvingRunEnd)
        {
            return;
        }

        if (!VoxelSaveSystem.HasInProgressRun())
        {
            return;
        }

        EnsureReferences();
        if (levelBuilder == null || lifeSystem == null || gameManager == null || levelLoader == null)
        {
            return;
        }

        if (gameplayRoot != null && !gameplayRoot.activeInHierarchy)
        {
            return;
        }

        if (gameManager.HasWon || gameManager.HasLost)
        {
            return;
        }

        VoxelRunSaveData runData = new VoxelRunSaveData
        {
            hasInProgressRun = true,
            levelIndex = levelLoader.GetResolvedLevelIndex(),
            currentLives = lifeSystem.CurrentLives,
            clearedArrows = gameManager.ClearedArrows,
            totalArrows = gameManager.TotalArrows
        };

        IReadOnlyList<VoxelArrowMovement> spawnedArrows = levelBuilder.GetSpawnedArrows();
        for (int i = 0; i < spawnedArrows.Count; i++)
        {
            VoxelArrowMovement arrow = spawnedArrows[i];
            if (arrow == null)
            {
                continue;
            }

            VoxelArrowRuntimeSaveData arrowData = new VoxelArrowRuntimeSaveData
            {
                arrowId = arrow.ArrowId,
                isCleared = false,
                hasEverCollided = arrow.HasEverCollided
            };
            arrowData.SetRuntimePath(arrow.GetRuntimePathCopy());
            runData.arrows.Add(arrowData);
        }

        VoxelSaveSystem.SaveRun(runData);
    }

    private void RestoreRunState(VoxelRunSaveData runData)
    {
        suppressAutoSave = true;
        EnsureReferences();
        if (runData == null || !runData.hasInProgressRun || levelBuilder == null || lifeSystem == null || gameManager == null)
        {
            suppressAutoSave = false;
            return;
        }

        lifeSystem.RestoreLives(runData.currentLives);
        gameManager.RestoreProgress(runData.clearedArrows, runData.totalArrows);

        IReadOnlyList<VoxelArrowMovement> spawnedArrows = levelBuilder.GetSpawnedArrows();
        Dictionary<string, VoxelArrowRuntimeSaveData> savedArrowsById = new Dictionary<string, VoxelArrowRuntimeSaveData>();
        for (int i = 0; i < runData.arrows.Count; i++)
        {
            VoxelArrowRuntimeSaveData arrowData = runData.arrows[i];
            if (arrowData == null || string.IsNullOrWhiteSpace(arrowData.arrowId))
            {
                continue;
            }

            savedArrowsById[arrowData.arrowId] = arrowData;
        }

        for (int i = spawnedArrows.Count - 1; i >= 0; i--)
        {
            VoxelArrowMovement arrow = spawnedArrows[i];
            if (arrow == null)
            {
                continue;
            }

            if (!savedArrowsById.TryGetValue(arrow.ArrowId, out VoxelArrowRuntimeSaveData arrowData))
            {
                Destroy(arrow.gameObject);
                continue;
            }

            if (arrowData.isCleared)
            {
                Destroy(arrow.gameObject);
                continue;
            }

            arrow.RestoreRuntimeState(arrowData.runtimePathPoints, arrowData.hasEverCollided);
        }

        levelBuilder.RebuildOccupancyFromSpawnedArrows();
        suppressAutoSave = false;
    }

    private void StartFreshRun(int levelIndex)
    {
        VoxelRunSaveData runData = VoxelSaveSystem.CreateDefaultRun();
        runData.hasInProgressRun = true;
        runData.levelIndex = NormalizeLevelIndex(levelIndex);
        VoxelSaveSystem.SaveRun(runData);
    }

    private void NormalizeCompletedRunState()
    {
        if (isResolvingRunEnd)
        {
            return;
        }

        VoxelRunSaveData runData = VoxelSaveSystem.LoadRun();
        if (!runData.hasInProgressRun)
        {
            return;
        }

        if (runData.totalArrows <= 0 || runData.clearedArrows < runData.totalArrows)
        {
            return;
        }

        VoxelProgressSaveData progressData = VoxelSaveSystem.LoadProgress();
        int nextLevelIndex = WrapLevelIndex(NormalizeLevelIndex(runData.levelIndex) + 1);
        progressData.currentLevelIndex = nextLevelIndex;
        progressData.highestUnlockedLevel = Mathf.Max(progressData.highestUnlockedLevel, nextLevelIndex);
        VoxelSaveSystem.SaveProgress(progressData);
        VoxelSaveSystem.ClearRun();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            SaveCurrentRunState();
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            SaveCurrentRunState();
        }
    }
}
