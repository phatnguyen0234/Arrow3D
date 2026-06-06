using System;
using System.Collections.Generic;

[Serializable]
public class VoxelArrowData
{
    public string arrowId = "VoxelArrow";
    public List<VoxelSurfacePoint> path = new List<VoxelSurfacePoint>();

    public int PointCount => path != null ? path.Count : 0;

    public bool HasValidPath()
    {
        return path != null && path.Count >= 2;
    }

    public void SetPath(IReadOnlyList<VoxelSurfacePoint> points)
    {
        if (path == null)
        {
            path = new List<VoxelSurfacePoint>();
        }
        else
        {
            path.Clear();
        }

        if (points == null)
        {
            return;
        }

        for (int i = 0; i < points.Count; i++)
        {
            path.Add(points[i]);
        }
    }
}
