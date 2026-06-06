using System;

[Serializable]
public class CubeArrowData
{
    public string arrowId = "CubeArrow";
    public CubeArrowPathData path = new CubeArrowPathData();

    public bool HasValidPath()
    {
        return path != null && path.HasEnoughPoints();
    }
}
