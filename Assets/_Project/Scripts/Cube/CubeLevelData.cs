using System;
using System.Collections.Generic;

[Serializable]
public class CubeLevelData
{
    public int gridWidth = 8;
    public int gridHeight = 8;
    public List<CubeArrowData> arrows = new List<CubeArrowData>();
    public List<CubeExitEdge> exitEdges = new List<CubeExitEdge>();

    public int ExpectedNodeCount => gridWidth * gridHeight * 6;
}
