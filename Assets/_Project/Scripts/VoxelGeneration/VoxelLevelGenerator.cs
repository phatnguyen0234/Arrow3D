using System.Collections.Generic;

public class VoxelLevelGenerator
{
    private const int MaxAttempts = 6;
    private const int MinArrowLength = 5;
    private const int MaxArrowLength = 10;
    private const float TargetSingleFaceRatio = 0.5f;

    public GeneratedVoxelLevel GenerateLevel1()
    {
        TryGenerateLevel1(out GeneratedVoxelLevel level, out _);
        return level;
    }

    public bool TryGenerateLevel1(out GeneratedVoxelLevel level, out string failedReason)
    {
        VoxelLevelGenerationProfile profile = VoxelLevelGenerationProfileResolver.Resolve(1);
        if (profile != null)
        {
            return TryGenerateLevel(profile, out level, out failedReason);
        }

        level = new GeneratedVoxelLevel
        {
            levelId = "voxel_level_001",
            startLives = 3
        };

        AddSolidBox(level.blocks, 4, 4, 4);
        VoxelCoveragePathGenerator pathGenerator = new VoxelCoveragePathGenerator();
        VoxelPathCutter pathCutter = new VoxelPathCutter();
        failedReason = "Generation did not run.";

        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            List<VoxelSurfacePoint> fullPath = pathGenerator.Generate(level.blocks);
            if (fullPath == null || fullPath.Count == 0)
            {
                failedReason = "Could not generate a full surface path.";
                continue;
            }

            level.arrows = pathCutter.Cut(fullPath, MinArrowLength, MaxArrowLength, TargetSingleFaceRatio);
            if (VoxelSurfaceUtility.ValidateLevel(level, out failedReason))
            {
                return true;
            }
        }

        level = null;
        failedReason = $"Voxel level generation failed after {MaxAttempts} attempt(s). Last failure: {failedReason}";
        return false;
    }

    public bool TryGenerateLevel(int levelIndex, out GeneratedVoxelLevel level, out string failedReason)
    {
        VoxelLevelGenerationProfile profile = VoxelLevelGenerationProfileResolver.Resolve(levelIndex);
        if (profile == null)
        {
            level = null;
            failedReason = $"No voxel generation profile is defined for level {levelIndex:000}.";
            return false;
        }

        return TryGenerateLevel(profile, out level, out failedReason);
    }

    public bool TryGenerateLevel(VoxelLevelGenerationProfile profile, out GeneratedVoxelLevel level, out string failedReason)
    {
        level = null;
        if (profile == null)
        {
            failedReason = "Voxel level generation profile is null.";
            return false;
        }

        GeneratedVoxelLevel candidate = new GeneratedVoxelLevel
        {
            levelId = profile.LevelId,
            startLives = profile.startLives
        };

        BuildShape(profile, candidate.blocks);
        VoxelCoveragePathGenerator pathGenerator = new VoxelCoveragePathGenerator();
        VoxelPathCutter pathCutter = new VoxelPathCutter();
        failedReason = "Generation did not run.";

        int attempts = profile.maxGenerationAttempts > 0 ? profile.maxGenerationAttempts : MaxAttempts;
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            List<VoxelSurfacePoint> fullPath = pathGenerator.Generate(candidate.blocks);
            if (fullPath == null || fullPath.Count == 0)
            {
                failedReason = "Could not generate a full surface path.";
                continue;
            }

            candidate.arrows = pathCutter.Cut(
                fullPath,
                profile.minArrowLength,
                profile.maxArrowLength,
                profile.targetSingleFaceRatio);

            if (VoxelSurfaceUtility.ValidateLevel(candidate, out failedReason))
            {
                level = candidate;
                return true;
            }
        }

        failedReason = $"Voxel level generation failed after {attempts} attempt(s). Last failure: {failedReason}";
        return false;
    }

    private void BuildShape(VoxelLevelGenerationProfile profile, List<VoxelBlockData> blocks)
    {
        if (profile == null || blocks == null)
        {
            return;
        }

        blocks.Clear();
        HashSet<VoxelBlockKey> uniqueBlocks = new HashSet<VoxelBlockKey>();

        AddBox(uniqueBlocks, blocks, 0, 0, 0, profile.width, profile.height, profile.depth);

        switch (profile.shapeTemplate)
        {
            case VoxelShapeTemplateType.OffsetTwinBox:
            case VoxelShapeTemplateType.CornerLShape:
            case VoxelShapeTemplateType.StepComposite:
                AddBox(
                    uniqueBlocks,
                    blocks,
                    profile.secondaryOffsetX,
                    profile.secondaryOffsetY,
                    profile.secondaryOffsetZ,
                    profile.secondaryWidth,
                    profile.secondaryHeight,
                    profile.secondaryDepth);
                break;
            case VoxelShapeTemplateType.UBridgeComposite:
                AddBox(
                    uniqueBlocks,
                    blocks,
                    profile.secondaryOffsetX,
                    profile.secondaryOffsetY,
                    profile.secondaryOffsetZ,
                    profile.secondaryWidth,
                    profile.secondaryHeight,
                    profile.secondaryDepth);
                AddBox(
                    uniqueBlocks,
                    blocks,
                    profile.tertiaryOffsetX,
                    profile.tertiaryOffsetY,
                    profile.tertiaryOffsetZ,
                    profile.tertiaryWidth,
                    profile.tertiaryHeight,
                    profile.tertiaryDepth);
                break;
        }
    }

    private void AddSolidBox(List<VoxelBlockData> blocks, int width, int height, int depth)
    {
        if (blocks == null)
        {
            return;
        }

        for (int z = 0; z < depth; z++)
        {
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    blocks.Add(new VoxelBlockData(x, y, z));
                }
            }
        }
    }

    private void AddBox(
        HashSet<VoxelBlockKey> uniqueBlocks,
        List<VoxelBlockData> blocks,
        int startX,
        int startY,
        int startZ,
        int width,
        int height,
        int depth)
    {
        if (uniqueBlocks == null || blocks == null || width <= 0 || height <= 0 || depth <= 0)
        {
            return;
        }

        for (int z = 0; z < depth; z++)
        {
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    VoxelBlockData block = new VoxelBlockData(startX + x, startY + y, startZ + z);
                    if (uniqueBlocks.Add(new VoxelBlockKey(block)))
                    {
                        blocks.Add(block);
                    }
                }
            }
        }
    }

}
