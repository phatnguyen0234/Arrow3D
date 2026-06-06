using TMPro;
using System;
using UnityEngine;
using UnityEngine.UI;

public class VoxelGameplayUIManager : MonoBehaviour
{
    [SerializeField] private Button backButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private VoxelLifeSystem lifeSystem;
    [SerializeField] private Image[] heartImages;
    [SerializeField] private Color activeHeartColor = Color.white;
    [SerializeField] private Color inactiveHeartColor = new Color(1f, 1f, 1f, 0.3f);

    private VoxelLevelFlowController levelFlowController;
    private bool isSubscribedToLivesChanged;

    private void Awake()
    {
        EnsureLevelFlowController();
        EnsureLifeSystem();
        TryAutoAssignReferences();

        if (backButton != null)
        {
            backButton.onClick.RemoveListener(HandleBackClicked);
            backButton.onClick.AddListener(HandleBackClicked);
        }

        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(HandleRestartClicked);
            restartButton.onClick.AddListener(HandleRestartClicked);
        }
    }

    private void Start()
    {
        RefreshUI();
    }

    private void OnEnable()
    {
        EnsureLifeSystem();
        SubscribeToLifeSystem();
        RefreshUI();
    }

    private void OnDisable()
    {
        UnsubscribeFromLifeSystem();
    }

    private void OnDestroy()
    {
        UnsubscribeFromLifeSystem();

        if (backButton != null)
        {
            backButton.onClick.RemoveListener(HandleBackClicked);
        }

        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(HandleRestartClicked);
        }
    }

    public void RefreshUI()
    {
        EnsureLevelFlowController();
        EnsureLifeSystem();

        if (levelFlowController != null && levelText != null)
        {
            levelText.text = $"Level {levelFlowController.GetCurrentLevelIndex() + 1}";
        }

        RefreshHearts();
    }

    public void HandleBackClicked()
    {
        EnsureLevelFlowController();
        if (levelFlowController == null)
        {
            return;
        }

        levelFlowController.BackToHome();
    }

    public void HandleRestartClicked()
    {
        EnsureLevelFlowController();
        if (levelFlowController == null)
        {
            return;
        }

        levelFlowController.RestartCurrentLevel();
    }

    private void EnsureLevelFlowController()
    {
        if (levelFlowController == null)
        {
            levelFlowController = FindObjectOfType<VoxelLevelFlowController>(true);
        }
    }

    private void EnsureLifeSystem()
    {
        if (lifeSystem == null)
        {
            lifeSystem = FindObjectOfType<VoxelLifeSystem>(true);
        }
    }

    private void TryAutoAssignReferences()
    {
        if (backButton == null)
        {
            Transform backTransform = transform.Find("BackButton");
            if (backTransform != null)
            {
                backButton = backTransform.GetComponent<Button>();
            }
        }

        if (restartButton == null)
        {
            Transform restartTransform = transform.Find("RestartButton");
            if (restartTransform != null)
            {
                restartButton = restartTransform.GetComponent<Button>();
            }
        }

        if (levelText == null)
        {
            Transform levelTextTransform = transform.Find("LevelText");
            if (levelTextTransform != null)
            {
                levelText = levelTextTransform.GetComponent<TMP_Text>();
            }
        }

        if (heartImages == null || heartImages.Length == 0)
        {
            Transform heartRowTransform = transform.Find("HeartRow");
            if (heartRowTransform != null)
            {
                int childCount = heartRowTransform.childCount;
                heartImages = new Image[childCount];
                for (int i = 0; i < childCount; i++)
                {
                    heartImages[i] = heartRowTransform.GetChild(i).GetComponent<Image>();
                }
            }
        }
    }

    private void SubscribeToLifeSystem()
    {
        if (isSubscribedToLivesChanged || lifeSystem == null)
        {
            return;
        }

        lifeSystem.LivesChanged += HandleLivesChanged;
        isSubscribedToLivesChanged = true;
    }

    private void UnsubscribeFromLifeSystem()
    {
        if (!isSubscribedToLivesChanged || lifeSystem == null)
        {
            return;
        }

        lifeSystem.LivesChanged -= HandleLivesChanged;
        isSubscribedToLivesChanged = false;
    }

    private void HandleLivesChanged(int currentLives, int maxLives)
    {
        RefreshHearts(currentLives, maxLives);
    }

    private void RefreshHearts()
    {
        if (lifeSystem == null)
        {
            return;
        }

        RefreshHearts(lifeSystem.CurrentLives, lifeSystem.MaxLives);
    }

    private void RefreshHearts(int currentLives, int maxLives)
    {
        if (heartImages == null || heartImages.Length == 0)
        {
            return;
        }

        Array.Sort(heartImages, CompareHeartImages);

        int visibleHeartCount = Mathf.Min(heartImages.Length, Mathf.Max(0, maxLives));
        for (int i = 0; i < heartImages.Length; i++)
        {
            Image heartImage = heartImages[i];
            if (heartImage == null)
            {
                continue;
            }

            bool shouldDisplayHeart = i < visibleHeartCount;
            heartImage.gameObject.SetActive(shouldDisplayHeart);
            if (!shouldDisplayHeart)
            {
                continue;
            }

            heartImage.color = i < currentLives
                ? activeHeartColor
                : BuildDimmedHeartColor(heartImage);
        }
    }

    private Color BuildDimmedHeartColor(Image heartImage)
    {
        Color dimmedColor = inactiveHeartColor;
        if (heartImage != null && heartImage.sprite != null)
        {
            Color baseColor = activeHeartColor;
            dimmedColor = new Color(baseColor.r, baseColor.g, baseColor.b, Mathf.Clamp01(inactiveHeartColor.a));
        }

        if (dimmedColor.a >= activeHeartColor.a)
        {
            dimmedColor.a = Mathf.Clamp01(activeHeartColor.a * 0.3f);
        }

        return dimmedColor;
    }

    private int CompareHeartImages(Image left, Image right)
    {
        if (left == right)
        {
            return 0;
        }

        if (left == null)
        {
            return 1;
        }

        if (right == null)
        {
            return -1;
        }

        return left.transform.GetSiblingIndex().CompareTo(right.transform.GetSiblingIndex());
    }
}
