using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class VoxelHomeUIManager : MonoBehaviour
{
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private Button primaryButton;
    [SerializeField] private TMP_Text primaryButtonLabel;

    private VoxelLevelFlowController levelFlowController;

    private void Awake()
    {
        EnsureLevelFlowController();
        TryAutoAssignReferences();

        if (primaryButton != null)
        {
            primaryButton.onClick.RemoveListener(HandlePrimaryButtonClicked);
            primaryButton.onClick.AddListener(HandlePrimaryButtonClicked);
        }
    }

    private void Start()
    {
        RefreshUI();
    }

    private void OnEnable()
    {
        RefreshUI();
    }

    private void OnDestroy()
    {
        if (primaryButton != null)
        {
            primaryButton.onClick.RemoveListener(HandlePrimaryButtonClicked);
        }
    }

    public void RefreshUI()
    {
        EnsureLevelFlowController();
        if (levelFlowController == null)
        {
            return;
        }

        if (levelText != null)
        {
            levelText.text = $"Level {levelFlowController.GetCurrentLevelIndex() + 1}";
        }

        if (primaryButtonLabel != null)
        {
            primaryButtonLabel.text = levelFlowController.GetPrimaryActionLabel();
        }
    }

    private void HandlePrimaryButtonClicked()
    {
        EnsureLevelFlowController();
        if (levelFlowController == null)
        {
            return;
        }

        if (levelFlowController.HasInProgressRun())
        {
            levelFlowController.ContinueCurrentRun();
            return;
        }

        levelFlowController.PlayCurrentLevel();
    }

    private void EnsureLevelFlowController()
    {
        if (levelFlowController == null)
        {
            levelFlowController = FindObjectOfType<VoxelLevelFlowController>(true);
        }
    }

    private void TryAutoAssignReferences()
    {
        if (levelText == null)
        {
            Transform levelTextTransform = transform.Find("LevelText");
            if (levelTextTransform != null)
            {
                levelText = levelTextTransform.GetComponent<TMP_Text>();
            }
        }

        if (primaryButton == null)
        {
            Transform primaryButtonTransform = transform.Find("PrimaryButton");
            if (primaryButtonTransform != null)
            {
                primaryButton = primaryButtonTransform.GetComponent<Button>();
            }
        }

        if (primaryButtonLabel == null && primaryButton != null)
        {
            primaryButtonLabel = primaryButton.GetComponentInChildren<TMP_Text>(true);
        }
    }
}
