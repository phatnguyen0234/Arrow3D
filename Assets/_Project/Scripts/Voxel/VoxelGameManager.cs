using System;
using UnityEngine;

public class VoxelGameManager : MonoBehaviour
{
    [SerializeField] private int totalArrows;
    [SerializeField] private int clearedArrows;

    private VoxelLifeSystem lifeSystem;

    public event Action<int, int> ProgressChanged;
    public event Action LevelWon;
    public event Action LevelLost;

    public int TotalArrows => totalArrows;
    public int ClearedArrows => clearedArrows;
    public float Progress01 => totalArrows <= 0 ? 0f : (float)clearedArrows / totalArrows;
    public bool HasWon => totalArrows > 0 && clearedArrows >= totalArrows;
    public bool HasLost { get; private set; }

    private void Awake()
    {
        lifeSystem = FindObjectOfType<VoxelLifeSystem>();
    }

    private void OnEnable()
    {
        if (lifeSystem != null)
        {
            lifeSystem.OutOfLives += HandleOutOfLives;
        }
    }

    private void OnDisable()
    {
        if (lifeSystem != null)
        {
            lifeSystem.OutOfLives -= HandleOutOfLives;
        }
    }

    public void ConfigureLevel(int arrowCount)
    {
        totalArrows = Mathf.Max(0, arrowCount);
        clearedArrows = 0;
        HasLost = false;
        NotifyProgressChanged();
    }

    public void RestoreProgress(int restoredClearedArrows, int restoredTotalArrows)
    {
        totalArrows = Mathf.Max(0, restoredTotalArrows);
        clearedArrows = Mathf.Clamp(restoredClearedArrows, 0, totalArrows);
        HasLost = false;
        NotifyProgressChanged();
    }

    public void RegisterArrowCleared()
    {
        if (HasWon || HasLost)
        {
            return;
        }

        clearedArrows = Mathf.Min(clearedArrows + 1, totalArrows);
        NotifyProgressChanged();

        if (HasWon)
        {
            LevelWon?.Invoke();
        }
    }

    private void NotifyProgressChanged()
    {
        ProgressChanged?.Invoke(clearedArrows, totalArrows);
    }

    private void HandleOutOfLives()
    {
        if (HasWon || HasLost)
        {
            return;
        }

        HasLost = true;
        LevelLost?.Invoke();
    }
}
