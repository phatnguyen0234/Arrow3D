using System.Collections.Generic;

[System.Serializable]
public class VoxelArrowRuntimeSaveData
{
    public string arrowId = string.Empty;
    public bool isCleared;
    public bool hasEverCollided;
    public List<VoxelSurfacePoint> runtimePathPoints = new List<VoxelSurfacePoint>();

    public void SetRuntimePath(IReadOnlyList<VoxelSurfacePoint> pathPoints)
    {
        runtimePathPoints.Clear();
        if (pathPoints == null)
        {
            return;
        }

        for (int i = 0; i < pathPoints.Count; i++)
        {
            runtimePathPoints.Add(pathPoints[i]);
        }
    }
}
