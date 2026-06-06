using System.Collections.Generic;
using UnityEngine;

public class CubeBoardRenderer : MonoBehaviour
{
    [SerializeField] private int gridWidth = 8;
    [SerializeField] private int gridHeight = 8;
    [SerializeField] private float cubeSize = 3f;
    [SerializeField] private float dotSpacing = 0.14f;
    [SerializeField] private float dotScale = 0.025f;
    [SerializeField] private Material faceMaterial;
    [SerializeField] private Material dotMaterial;
    [SerializeField] private bool rebuildOnStart = true;

    private const string GeneratedRootName = "GeneratedCubeBoard";
    private readonly Dictionary<CubeFaceId, CubeBoardFace> facesById = new Dictionary<CubeFaceId, CubeBoardFace>();

    private void Start()
    {
        if (rebuildOnStart)
        {
            Rebuild();
        }
    }

    [ContextMenu("Rebuild Cube Board")]
    public void Rebuild()
    {
        ClearGeneratedBoard();
        facesById.Clear();

        Transform generatedRoot = new GameObject(GeneratedRootName).transform;
        generatedRoot.SetParent(transform, false);

        CreateFace(generatedRoot, CubeFaceId.Front, new Vector3(0f, 0f, 0.5f), Quaternion.identity);
        CreateFace(generatedRoot, CubeFaceId.Back, new Vector3(0f, 0f, -0.5f), Quaternion.Euler(0f, 180f, 0f));
        CreateFace(generatedRoot, CubeFaceId.Left, new Vector3(-0.5f, 0f, 0f), Quaternion.Euler(0f, -90f, 0f));
        CreateFace(generatedRoot, CubeFaceId.Right, new Vector3(0.5f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
        CreateFace(generatedRoot, CubeFaceId.Top, new Vector3(0f, 0.5f, 0f), Quaternion.Euler(-90f, 0f, 0f));
        CreateFace(generatedRoot, CubeFaceId.Bottom, new Vector3(0f, -0.5f, 0f), Quaternion.Euler(90f, 0f, 0f));
    }

    private void CreateFace(Transform parent, CubeFaceId faceId, Vector3 localPosition, Quaternion localRotation)
    {
        GameObject faceObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
        faceObject.name = $"Face_{faceId}";
        faceObject.transform.SetParent(parent, false);
        faceObject.transform.localPosition = localPosition * cubeSize;
        faceObject.transform.localRotation = localRotation;
        faceObject.transform.localScale = Vector3.one * cubeSize;

        if (faceMaterial != null)
        {
            Renderer faceRenderer = faceObject.GetComponent<Renderer>();
            faceRenderer.sharedMaterial = faceMaterial;
        }

        CubeBoardFace face = faceObject.AddComponent<CubeBoardFace>();
        face.Configure(faceId, gridWidth, gridHeight, dotSpacing);
        facesById[faceId] = face;

        CreateDots(faceObject.transform, face);
    }

    public bool TryGetFace(CubeFaceId faceId, out CubeBoardFace face)
    {
        if (facesById.TryGetValue(faceId, out face) && face != null)
        {
            return true;
        }

        CubeBoardFace[] faces = GetComponentsInChildren<CubeBoardFace>(true);
        for (int i = 0; i < faces.Length; i++)
        {
            CubeBoardFace candidate = faces[i];
            if (candidate != null && candidate.FaceId == faceId)
            {
                facesById[faceId] = candidate;
                face = candidate;
                return true;
            }
        }

        face = null;
        return false;
    }

    private void CreateDots(Transform faceTransform, CubeBoardFace face)
    {
        Transform dotRoot = new GameObject("Dots").transform;
        dotRoot.SetParent(faceTransform, false);

        for (int y = 0; y < face.GridHeight; y++)
        {
            for (int x = 0; x < face.GridWidth; x++)
            {
                GameObject dotObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                dotObject.name = $"Dot_{x}_{y}";
                dotObject.transform.SetParent(dotRoot, false);
                dotObject.transform.position = face.GetWorldPosition(x, y);
                dotObject.transform.localScale = Vector3.one * dotScale;

                Collider dotCollider = dotObject.GetComponent<Collider>();
                if (dotCollider != null)
                {
                    DestroyTarget(dotCollider);
                }

                if (dotMaterial != null)
                {
                    Renderer dotRenderer = dotObject.GetComponent<Renderer>();
                    dotRenderer.sharedMaterial = dotMaterial;
                }
            }
        }
    }

    private void ClearGeneratedBoard()
    {
        Transform existingRoot = transform.Find(GeneratedRootName);
        if (existingRoot == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(existingRoot.gameObject);
        }
        else
        {
            DestroyImmediate(existingRoot.gameObject);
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
