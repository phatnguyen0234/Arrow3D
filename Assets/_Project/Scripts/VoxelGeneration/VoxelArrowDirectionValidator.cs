using System.Collections.Generic;

public class VoxelArrowDirectionValidator
{
    public bool Validate(GeneratedVoxelLevel level, out string failedReason)
    {
        failedReason = string.Empty;
        if (level == null || level.arrows == null)
        {
            failedReason = "Level or arrows are null.";
            return false;
        }

        HashSet<VoxelBlockKey> blockSet = VoxelSurfaceUtility.BuildBlockSet(level.blocks);
        for (int arrowIndex = 0; arrowIndex < level.arrows.Count; arrowIndex++)
        {
            VoxelArrowData arrow = level.arrows[arrowIndex];
            if (arrow == null || !arrow.HasValidPath())
            {
                failedReason = $"Arrow at index {arrowIndex} has invalid path.";
                return false;
            }

            VoxelSurfacePoint secondLast = arrow.path[arrow.path.Count - 2];
            VoxelSurfacePoint head = arrow.path[arrow.path.Count - 1];
            if (!VoxelSurfaceUtility.TryGetMoveDirection(secondLast, head, out SurfaceDirection direction))
            {
                failedReason = $"{arrow.arrowId} cannot infer same-face escape direction from {secondLast} -> {head}.";
                return false;
            }

            HashSet<VoxelSurfacePointKey> ownBodyKeys = new HashSet<VoxelSurfacePointKey>();
            for (int pointIndex = 0; pointIndex < arrow.path.Count - 1; pointIndex++)
            {
                ownBodyKeys.Add(new VoxelSurfacePointKey(arrow.path[pointIndex]));
            }

            VoxelSurfacePoint current = head;
            while (VoxelSurfaceUtility.TryAdvanceOnSameFace(current, direction, blockSet, out VoxelSurfacePoint next))
            {
                if (ownBodyKeys.Contains(new VoxelSurfacePointKey(next)))
                {
                    failedReason = $"{arrow.arrowId} points into its own body at {next}.";
                    return false;
                }

                current = next;
            }
        }

        return true;
    }
}
