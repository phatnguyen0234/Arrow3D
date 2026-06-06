using System.Collections.Generic;
using UnityEngine;

public class VoxelLevelBuilder : MonoBehaviour
{
    private enum BlockVisualMode
    {
        OuterShellMesh,
        BoundsCube,
        IndividualBlocks
    }

    private const string BlockRootName = "VoxelBlocks";
    private const string ArrowRootName = "VoxelArrows";
    private const string OccupancyManagerName = "VoxelArrowOccupancyManager";

    [Header("Level")]
    [SerializeField] private VoxelLevelLoader levelLoader;
    [SerializeField] private VoxelLevelConfig levelConfig;
    [SerializeField] private bool buildOnStart = true;

    [Header("Blocks")]
    [SerializeField] private GameObject blockPrefab;
    [SerializeField] private Material blockMaterial;
    [SerializeField] private Transform blockRoot;
    [SerializeField] private BlockVisualMode blockVisualMode = BlockVisualMode.OuterShellMesh;
    [SerializeField] private float blockSpacing = 0.25f;
    [SerializeField] private bool centerLevel = true;

    [Header("Arrows")]
    [SerializeField] private Transform arrowRoot;
    [SerializeField] private float surfaceOffset = 0.06f;
    [SerializeField] private float arrowLineWidth = 0.14f;
    [SerializeField] private float arrowHeadLength = 0.09f;
    [SerializeField] private float arrowHeadAngle = 28f;
    [SerializeField] private Color arrowColor = new Color(0.02f, 0.025f, 0.04f, 1f);
    [SerializeField] private Material arrowMaterial;

    private VoxelArrowOccupancyManager occupancyManager;
    private readonly List<VoxelArrowMovement> spawnedArrows = new List<VoxelArrowMovement>();

    private void Start()
    {
        if (buildOnStart)
        {
            Build();
        }
    }

    [ContextMenu("Build Voxel Level")]
    public void Build()
    {
        VoxelLevelConfig level = ResolveLevel();
        if (level == null)
        {
            Debug.LogWarning("VoxelLevelBuilder could not resolve a VoxelLevelConfig.");
            return;
        }

        EnsureRoots();
        ClearRoot(blockRoot);
        ClearRoot(arrowRoot);
        spawnedArrows.Clear();
        EnsureOccupancyManager();
        occupancyManager.ClearAll();

        Vector3 levelOffset = centerLevel ? CalculateLevelOffset(level) : Vector3.zero;
        SpawnBlocks(level, levelOffset);
        RenderArrows(level, levelOffset);
    }

    private VoxelLevelConfig ResolveLevel()
    {
        if (levelLoader == null)
        {
            levelLoader = GetComponent<VoxelLevelLoader>();
        }

        if (levelLoader != null && levelLoader.HasLevelDatabase())
        {
            VoxelLevelConfig databaseLevel = levelLoader.LoadLevel();
            if (databaseLevel != null)
            {
                return databaseLevel;
            }
        }

        return levelConfig;
    }

    private void SpawnBlocks(VoxelLevelConfig level, Vector3 levelOffset)
    {
        if (blockVisualMode == BlockVisualMode.OuterShellMesh)
        {
            SpawnOuterShellMesh(level, levelOffset);
            return;
        }

        if (blockPrefab == null)
        {
            Debug.LogWarning("VoxelLevelBuilder has no block prefab assigned.");
            return;
        }

        if (blockVisualMode == BlockVisualMode.BoundsCube)
        {
            SpawnBoundsBlock(level, levelOffset);
            return;
        }

        for (int i = 0; i < level.Blocks.Count; i++)
        {
            VoxelBlockData block = level.Blocks[i];
            GameObject blockObject = Instantiate(blockPrefab, blockRoot);
            blockObject.name = $"Block_{block.x}_{block.y}_{block.z}";
            blockObject.transform.localPosition = VoxelSurfaceGeometry.GetBlockCenter(
                block.x,
                block.y,
                block.z,
                blockSpacing,
                levelOffset);
            blockObject.transform.localRotation = Quaternion.identity;
            blockObject.transform.localScale = Vector3.one * blockSpacing;
        }
    }

    private void SpawnOuterShellMesh(VoxelLevelConfig level, Vector3 levelOffset)
    {
        if (level == null || level.Blocks == null || level.Blocks.Count == 0)
        {
            return;
        }

        HashSet<VoxelBlockKey> blockSet = VoxelSurfaceUtility.BuildBlockSet(level.Blocks);
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        List<Vector3> normals = new List<Vector3>();

        for (int i = 0; i < level.Blocks.Count; i++)
        {
            VoxelBlockData block = level.Blocks[i];
            AddOuterFaceIfNeeded(block, CubeFaceId.Front, blockSet, levelOffset, vertices, triangles, normals);
            AddOuterFaceIfNeeded(block, CubeFaceId.Back, blockSet, levelOffset, vertices, triangles, normals);
            AddOuterFaceIfNeeded(block, CubeFaceId.Left, blockSet, levelOffset, vertices, triangles, normals);
            AddOuterFaceIfNeeded(block, CubeFaceId.Right, blockSet, levelOffset, vertices, triangles, normals);
            AddOuterFaceIfNeeded(block, CubeFaceId.Top, blockSet, levelOffset, vertices, triangles, normals);
            AddOuterFaceIfNeeded(block, CubeFaceId.Bottom, blockSet, levelOffset, vertices, triangles, normals);
        }

        if (vertices.Count == 0)
        {
            return;
        }

        Mesh mesh = new Mesh
        {
            name = "VoxelOuterShellMesh"
        };

        if (vertices.Count > 65000)
        {
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        }

        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.SetNormals(normals);
        mesh.RecalculateBounds();

        GameObject shellObject = new GameObject("VoxelOuterShell");
        shellObject.transform.SetParent(blockRoot, false);

        MeshFilter meshFilter = shellObject.AddComponent<MeshFilter>();
        meshFilter.sharedMesh = mesh;

        MeshRenderer meshRenderer = shellObject.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = GetOuterShellMaterial();

        MeshCollider meshCollider = shellObject.AddComponent<MeshCollider>();
        meshCollider.sharedMesh = mesh;
    }

    private void AddOuterFaceIfNeeded(
        VoxelBlockData block,
        CubeFaceId faceId,
        HashSet<VoxelBlockKey> blockSet,
        Vector3 levelOffset,
        List<Vector3> vertices,
        List<int> triangles,
        List<Vector3> normals)
    {
        VoxelSurfacePoint point = new VoxelSurfacePoint(block.x, block.y, block.z, faceId);
        if (!VoxelSurfaceUtility.IsOuterFace(blockSet, point))
        {
            return;
        }

        AddFaceQuad(block, faceId, levelOffset, vertices, triangles, normals);
    }

    private void AddFaceQuad(
        VoxelBlockData block,
        CubeFaceId faceId,
        Vector3 levelOffset,
        List<Vector3> vertices,
        List<int> triangles,
        List<Vector3> normals)
    {
        Vector3 center = VoxelSurfaceGeometry.GetBlockCenter(block.x, block.y, block.z, blockSpacing, levelOffset);
        float half = blockSpacing * 0.5f;

        Vector3 normal = VoxelSurfaceGeometry.GetFaceNormal(faceId);
        Vector3 uAxis = VoxelSurfaceGeometry.GetFaceUAxis(faceId);
        Vector3 vAxis = VoxelSurfaceGeometry.GetFaceVAxis(faceId);
        if (normal == Vector3.zero || uAxis == Vector3.zero || vAxis == Vector3.zero)
        {
            return;
        }

        Vector3 faceCenter = center + normal * half;
        Vector3 u = uAxis * half;
        Vector3 v = vAxis * half;

        Vector3 bottomLeft = faceCenter - u - v;
        Vector3 bottomRight = faceCenter + u - v;
        Vector3 topRight = faceCenter + u + v;
        Vector3 topLeft = faceCenter - u + v;

        int startIndex = vertices.Count;
        vertices.Add(bottomLeft);
        vertices.Add(topLeft);
        vertices.Add(topRight);
        vertices.Add(bottomRight);

        normals.Add(normal);
        normals.Add(normal);
        normals.Add(normal);
        normals.Add(normal);

        triangles.Add(startIndex);
        triangles.Add(startIndex + 1);
        triangles.Add(startIndex + 2);
        triangles.Add(startIndex);
        triangles.Add(startIndex + 2);
        triangles.Add(startIndex + 3);

        // Keep prototype faces visible from both sides while the player freely rotates the shape.
        triangles.Add(startIndex);
        triangles.Add(startIndex + 2);
        triangles.Add(startIndex + 1);
        triangles.Add(startIndex);
        triangles.Add(startIndex + 3);
        triangles.Add(startIndex + 2);
    }

    private Material GetOuterShellMaterial()
    {
        Material material = blockMaterial != null
            ? new Material(blockMaterial)
            : new Material(Shader.Find("Standard"));

        material.name = blockMaterial != null
            ? $"{blockMaterial.name}_RuntimeOuterShell"
            : "Runtime_VoxelOuterShell_Mat";

        material.color = new Color(0.96f, 0.98f, 1f, 1f);
        ForceOpaqueMaterial(material);

        return material;
    }

    private void ForceOpaqueMaterial(Material material)
    {
        if (material == null)
        {
            return;
        }

        material.SetFloat("_Mode", 0f);
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
        material.SetInt("_ZWrite", 1);
        material.DisableKeyword("_ALPHATEST_ON");
        material.DisableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = -1;
    }

    private void SpawnBoundsBlock(VoxelLevelConfig level, Vector3 levelOffset)
    {
        if (!TryGetBlockBounds(
            level,
            out int minX,
            out int minY,
            out int minZ,
            out int maxX,
            out int maxY,
            out int maxZ))
        {
            return;
        }

        GameObject blockObject = Instantiate(blockPrefab, blockRoot);
        blockObject.name = "VoxelBounds";
        blockObject.transform.localPosition = new Vector3(
            (minX + maxX) * 0.5f,
            (minY + maxY) * 0.5f,
            (minZ + maxZ) * 0.5f) * blockSpacing + levelOffset;
        blockObject.transform.localRotation = Quaternion.identity;
        blockObject.transform.localScale = new Vector3(
            maxX - minX + 1,
            maxY - minY + 1,
            maxZ - minZ + 1) * blockSpacing;
    }

    private void RenderArrows(VoxelLevelConfig level, Vector3 levelOffset)
    {
        List<VoxelArrowMovement> spawnedMovements = new List<VoxelArrowMovement>();

        for (int i = 0; i < level.Arrows.Count; i++)
        {
            VoxelArrowData arrow = level.Arrows[i];
            if (arrow == null || !arrow.HasValidPath())
            {
                continue;
            }

            GameObject arrowObject = new GameObject(string.IsNullOrWhiteSpace(arrow.arrowId)
                ? $"VoxelArrow_{i + 1:000}"
                : arrow.arrowId);
            arrowObject.transform.SetParent(arrowRoot, false);

            VoxelArrowRenderer renderer = arrowObject.AddComponent<VoxelArrowRenderer>();
            renderer.Configure(arrowLineWidth, arrowHeadLength, arrowHeadAngle, arrowColor, arrowMaterial);

            VoxelArrowMovement movement = arrowObject.AddComponent<VoxelArrowMovement>();
            movement.Configure(arrow, renderer, occupancyManager, level.Blocks, blockSpacing, surfaceOffset, levelOffset);
            spawnedMovements.Add(movement);
            spawnedArrows.Add(movement);
        }

        for (int i = 0; i < spawnedMovements.Count; i++)
        {
            if (!occupancyManager.RegisterArrowPath(spawnedMovements[i], spawnedMovements[i].GetRuntimePath()))
            {
                Debug.LogWarning($"Failed to register initial occupancy for {spawnedMovements[i].name}.");
            }
        }
    }

    public IReadOnlyList<VoxelArrowMovement> GetSpawnedArrows()
    {
        return spawnedArrows;
    }

    public void RebuildOccupancyFromSpawnedArrows()
    {
        EnsureOccupancyManager();
        occupancyManager.ClearAll();

        for (int i = 0; i < spawnedArrows.Count; i++)
        {
            VoxelArrowMovement arrow = spawnedArrows[i];
            if (arrow == null)
            {
                continue;
            }

            occupancyManager.RegisterArrowPath(arrow, arrow.GetRuntimePath());
        }
    }

    private Vector3 CalculateLevelOffset(VoxelLevelConfig level)
    {
        if (!TryGetBlockBounds(
            level,
            out int minX,
            out int minY,
            out int minZ,
            out int maxX,
            out int maxY,
            out int maxZ))
        {
            return Vector3.zero;
        }

        Vector3 center = new Vector3(
            (minX + maxX) * 0.5f,
            (minY + maxY) * 0.5f,
            (minZ + maxZ) * 0.5f) * blockSpacing;
        return -center;
    }

    private bool TryGetBlockBounds(
        VoxelLevelConfig level,
        out int minX,
        out int minY,
        out int minZ,
        out int maxX,
        out int maxY,
        out int maxZ)
    {
        minX = 0;
        minY = 0;
        minZ = 0;
        maxX = 0;
        maxY = 0;
        maxZ = 0;

        if (level == null || level.Blocks == null || level.Blocks.Count == 0)
        {
            return false;
        }

        VoxelBlockData first = level.Blocks[0];
        minX = first.x;
        minY = first.y;
        minZ = first.z;
        maxX = first.x;
        maxY = first.y;
        maxZ = first.z;

        for (int i = 1; i < level.Blocks.Count; i++)
        {
            VoxelBlockData block = level.Blocks[i];
            minX = Mathf.Min(minX, block.x);
            minY = Mathf.Min(minY, block.y);
            minZ = Mathf.Min(minZ, block.z);
            maxX = Mathf.Max(maxX, block.x);
            maxY = Mathf.Max(maxY, block.y);
            maxZ = Mathf.Max(maxZ, block.z);
        }

        return true;
    }

    private void EnsureRoots()
    {
        if (blockRoot == null)
        {
            Transform existingBlockRoot = transform.Find(BlockRootName);
            blockRoot = existingBlockRoot != null
                ? existingBlockRoot
                : new GameObject(BlockRootName).transform;
            blockRoot.SetParent(transform, false);
        }

        if (arrowRoot == null)
        {
            Transform existingArrowRoot = transform.Find(ArrowRootName);
            arrowRoot = existingArrowRoot != null
                ? existingArrowRoot
                : new GameObject(ArrowRootName).transform;
            arrowRoot.SetParent(transform, false);
        }
    }

    private void EnsureOccupancyManager()
    {
        if (occupancyManager != null)
        {
            return;
        }

        occupancyManager = GetComponentInChildren<VoxelArrowOccupancyManager>();
        if (occupancyManager != null)
        {
            occupancyManager.name = OccupancyManagerName;
            return;
        }

        GameObject occupancyObject = new GameObject(OccupancyManagerName);
        occupancyObject.transform.SetParent(transform, false);
        occupancyManager = occupancyObject.AddComponent<VoxelArrowOccupancyManager>();
    }

    private void ClearRoot(Transform root)
    {
        if (root == null)
        {
            return;
        }

        for (int i = root.childCount - 1; i >= 0; i--)
        {
            DestroyTarget(root.GetChild(i).gameObject);
        }
    }

    private void DestroyTarget(Object target)
    {
        if (target == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(target);
        }
        else
        {
            DestroyImmediate(target);
        }
    }
}
