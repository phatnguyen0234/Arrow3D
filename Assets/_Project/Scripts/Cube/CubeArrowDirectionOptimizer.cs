using System.Collections.Generic;

public class CubeArrowDirectionOptimizer
{
    private readonly CubeArrowDirectionValidator directionValidator = new CubeArrowDirectionValidator();

    public bool TryOptimize(
        IReadOnlyList<CubeArrowData> arrows,
        int gridWidth,
        int gridHeight,
        out string failedReason)
    {
        failedReason = string.Empty;

        if (arrows == null)
        {
            failedReason = "Arrows are null.";
            return false;
        }

        for (int i = 0; i < arrows.Count; i++)
        {
            CubeArrowData arrow = arrows[i];
            if (arrow == null || !arrow.HasValidPath())
            {
                failedReason = $"Arrow at index {i} has invalid path.";
                return false;
            }

            if (directionValidator.ValidateArrow(arrow, gridWidth, gridHeight, out _))
            {
                continue;
            }

            arrow.path.points.Reverse();
            if (directionValidator.ValidateArrow(arrow, gridWidth, gridHeight, out _))
            {
                continue;
            }

            arrow.path.points.Reverse();
            failedReason = $"{arrow.arrowId} cannot be oriented without pointing into its own body.";
            return false;
        }

        return true;
    }
}
