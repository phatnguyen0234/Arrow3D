using System;
using UnityEngine;

public class VoxelLifeSystem : MonoBehaviour
{
    [SerializeField] private int maxLives = 3;
    [SerializeField] private int currentLives;

    public event Action<int, int> LivesChanged;
    public event Action OutOfLives;

    public int MaxLives => maxLives;
    public int CurrentLives => currentLives;
    public bool HasLivesRemaining => currentLives > 0;

    private void Awake()
    {
        ResetLives();
    }

    public void SetMaxLives(int lives)
    {
        maxLives = Mathf.Max(0, lives);
    }

    public void ResetLives()
    {
        currentLives = Mathf.Max(0, maxLives);
        NotifyLivesChanged();
    }

    public void RestoreLives(int lives)
    {
        currentLives = Mathf.Clamp(lives, 0, maxLives);
        NotifyLivesChanged();
    }

    public void LoseLife()
    {
        if (currentLives <= 0)
        {
            return;
        }

        currentLives--;
        NotifyLivesChanged();

        if (currentLives <= 0)
        {
            OutOfLives?.Invoke();
        }
    }

    private void NotifyLivesChanged()
    {
        LivesChanged?.Invoke(currentLives, maxLives);
    }
}
