using UnityEngine;

public class CubeLevelRenderer : MonoBehaviour
{
    private const string ArrowRootName = "RenderedArrows";

    [SerializeField] private CubeBoardRenderer boardRenderer;
    [SerializeField] private int testMinArrowLength = 6;
    [SerializeField] private int testMaxArrowLength = 14;
    [SerializeField] private bool renderManualTestArrowOnStart;
    [SerializeField] private bool generateTestLevelOnStart;

    private Transform arrowRoot;

    private void Awake()
    {
        if (boardRenderer == null)
        {
            boardRenderer = GetComponent<CubeBoardRenderer>();
        }
    }

    private void Start()
    {
        if (generateTestLevelOnStart)
        {
            GenerateAndRenderTestLevel();
            return;
        }

        if (renderManualTestArrowOnStart)
        {
            RenderManualTestArrow();
        }
    }

    public void Render(CubeLevelData level)
    {
        EnsureArrowRoot();
        Clear();

        if (level == null || level.arrows == null || boardRenderer == null)
        {
            return;
        }

        for (int i = 0; i < level.arrows.Count; i++)
        {
            CubeArrowData arrow = level.arrows[i];
            if (arrow == null)
            {
                continue;
            }

            GameObject arrowObject = new GameObject(arrow.arrowId);
            arrowObject.transform.SetParent(arrowRoot, false);
            CubeArrowRenderer arrowRenderer = arrowObject.AddComponent<CubeArrowRenderer>();
            arrowRenderer.Render(arrow, boardRenderer);
        }
    }

    [ContextMenu("Generate And Render Test Level")]
    public void GenerateAndRenderTestLevel()
    {
        if (boardRenderer == null)
        {
            boardRenderer = GetComponent<CubeBoardRenderer>();
        }

        if (boardRenderer == null)
        {
            Debug.LogWarning("CubeLevelRenderer has no CubeBoardRenderer.");
            return;
        }

        boardRenderer.Rebuild();

        CubeLevelGenerator generator = new CubeLevelGenerator();
        if (!generator.TryGenerate(
                8,
                8,
                testMinArrowLength,
                testMaxArrowLength,
                out CubeLevelData level,
                out string failedReason,
                requireSolvable: false))
        {
            Debug.LogWarning($"Cube test level generation failed: {failedReason}");
            return;
        }

        Render(level);
        Debug.Log($"Rendered cube test level with {level.arrows.Count} arrows.");
    }

    [ContextMenu("Render Manual Test Arrow")]
    public void RenderManualTestArrow()
    {
        if (boardRenderer == null)
        {
            boardRenderer = GetComponent<CubeBoardRenderer>();
        }

        if (boardRenderer == null)
        {
            Debug.LogWarning("CubeLevelRenderer has no CubeBoardRenderer.");
            return;
        }

        boardRenderer.Rebuild();

        CubeLevelData level = new CubeLevelData
        {
            gridWidth = 8,
            gridHeight = 8
        };

        CubeArrowData arrow = new CubeArrowData
        {
            arrowId = "Manual_Test_Arrow",
            path = new CubeArrowPathData()
        };

        arrow.path.points.Add(new SurfacePoint(CubeFaceId.Front, 1, 1));
        arrow.path.points.Add(new SurfacePoint(CubeFaceId.Front, 2, 1));
        arrow.path.points.Add(new SurfacePoint(CubeFaceId.Front, 3, 1));
        arrow.path.points.Add(new SurfacePoint(CubeFaceId.Front, 4, 1));
        arrow.path.points.Add(new SurfacePoint(CubeFaceId.Front, 5, 1));

        level.arrows.Add(arrow);

        Render(level);
        Debug.Log("Rendered manual cube test arrow.");
    }

    public void Clear()
    {
        EnsureArrowRoot();

        for (int i = arrowRoot.childCount - 1; i >= 0; i--)
        {
            Transform child = arrowRoot.GetChild(i);
            if (Application.isPlaying)
            {
                Destroy(child.gameObject);
            }
            else
            {
                DestroyImmediate(child.gameObject);
            }
        }
    }

    private void EnsureArrowRoot()
    {
        if (arrowRoot != null)
        {
            return;
        }

        Transform existingRoot = transform.Find(ArrowRootName);
        arrowRoot = existingRoot != null
            ? existingRoot
            : new GameObject(ArrowRootName).transform;
        arrowRoot.SetParent(transform, false);
    }
}
