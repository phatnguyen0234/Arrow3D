using System.Collections.Generic;

public class CubePathCutter
{
    public List<CubeArrowData> Cut(
        List<SurfacePoint> fullPath,
        int minArrowLength,
        int maxArrowLength)
    {
        List<CubeArrowData> arrows = new List<CubeArrowData>();

        if (fullPath == null || fullPath.Count == 0)
        {
            return arrows;
        }

        int safeMinLength = minArrowLength < 2 ? 2 : minArrowLength;
        int safeMaxLength = maxArrowLength < safeMinLength ? safeMinLength : maxArrowLength;
        int index = 0;
        int arrowIndex = 1;

        while (index < fullPath.Count)
        {
            int remaining = fullPath.Count - index;
            int length = safeMaxLength;

            if (remaining <= safeMaxLength)
            {
                length = remaining;
            }
            else if (remaining - safeMaxLength < safeMinLength)
            {
                length = remaining - safeMinLength;
            }

            if (length < safeMinLength && remaining != length)
            {
                length = remaining;
            }

            CubeArrowData arrow = new CubeArrowData
            {
                arrowId = $"CubeArrow_{arrowIndex:00}",
                path = new CubeArrowPathData()
            };

            for (int i = 0; i < length && index < fullPath.Count; i++)
            {
                arrow.path.points.Add(fullPath[index]);
                index++;
            }

            arrows.Add(arrow);
            arrowIndex++;
        }

        if (arrows.Count >= 2 && arrows[arrows.Count - 1].path.Count < safeMinLength)
        {
            CubeArrowData lastArrow = arrows[arrows.Count - 1];
            CubeArrowData previousArrow = arrows[arrows.Count - 2];
            previousArrow.path.points.AddRange(lastArrow.path.points);
            arrows.RemoveAt(arrows.Count - 1);
        }

        return arrows;
    }
}
