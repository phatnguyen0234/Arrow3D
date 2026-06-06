using System;
using System.Collections.Generic;

[Serializable]
public class CubeArrowPathData
{
    public List<SurfacePoint> points = new List<SurfacePoint>();

    public int Count => points != null ? points.Count : 0;

    public SurfacePoint this[int index] => points[index];

    public bool HasEnoughPoints()
    {
        return points != null && points.Count >= 2;
    }
}
