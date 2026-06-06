public static class VoxelLevelGenerationProfileResolver
{
    public static VoxelLevelGenerationProfile Resolve(int levelIndex)
    {
        switch (levelIndex)
        {
            case 1:
                return new VoxelLevelGenerationProfile
                {
                    levelIndex = 1,
                    width = 3,
                    height = 3,
                    depth = 3,
                    minArrowLength = 4,
                    maxArrowLength = 6,
                    targetSingleFaceRatio = 0.9f,
                    maxGenerationAttempts = 24
                };
            case 2:
                return new VoxelLevelGenerationProfile
                {
                    levelIndex = 2,
                    width = 4,
                    height = 3,
                    depth = 3,
                    minArrowLength = 4,
                    maxArrowLength = 7,
                    targetSingleFaceRatio = 0.85f,
                    maxGenerationAttempts = 32
                };
            case 3:
                return new VoxelLevelGenerationProfile
                {
                    levelIndex = 3,
                    width = 4,
                    height = 4,
                    depth = 3,
                    minArrowLength = 5,
                    maxArrowLength = 8,
                    targetSingleFaceRatio = 0.8f,
                    maxGenerationAttempts = 40
                };
            case 4:
                return new VoxelLevelGenerationProfile
                {
                    levelIndex = 4,
                    width = 4,
                    height = 4,
                    depth = 4,
                    minArrowLength = 5,
                    maxArrowLength = 8,
                    targetSingleFaceRatio = 0.65f,
                    maxGenerationAttempts = 48
                };
            case 5:
                return new VoxelLevelGenerationProfile
                {
                    levelIndex = 5,
                    width = 5,
                    height = 4,
                    depth = 3,
                    minArrowLength = 5,
                    maxArrowLength = 9,
                    targetSingleFaceRatio = 0.6f,
                    maxGenerationAttempts = 56
                };
            case 6:
                return new VoxelLevelGenerationProfile
                {
                    levelIndex = 6,
                    width = 5,
                    height = 4,
                    depth = 4,
                    minArrowLength = 6,
                    maxArrowLength = 10,
                    targetSingleFaceRatio = 0.55f,
                    maxGenerationAttempts = 64
                };
            case 7:
                return new VoxelLevelGenerationProfile
                {
                    levelIndex = 7,
                    shapeTemplate = VoxelShapeTemplateType.OffsetTwinBox,
                    width = 5,
                    height = 5,
                    depth = 4,
                    secondaryWidth = 4,
                    secondaryHeight = 4,
                    secondaryDepth = 4,
                    secondaryOffsetX = 3,
                    secondaryOffsetY = 2,
                    secondaryOffsetZ = 0,
                    minArrowLength = 6,
                    maxArrowLength = 10,
                    targetSingleFaceRatio = 0.4f,
                    maxGenerationAttempts = 72
                };
            case 8:
                return new VoxelLevelGenerationProfile
                {
                    levelIndex = 8,
                    shapeTemplate = VoxelShapeTemplateType.UBridgeComposite,
                    width = 3,
                    height = 5,
                    depth = 4,
                    secondaryWidth = 3,
                    secondaryHeight = 5,
                    secondaryDepth = 4,
                    secondaryOffsetX = 6,
                    secondaryOffsetY = 0,
                    secondaryOffsetZ = 0,
                    tertiaryWidth = 6,
                    tertiaryHeight = 3,
                    tertiaryDepth = 4,
                    tertiaryOffsetX = 1,
                    tertiaryOffsetY = 0,
                    tertiaryOffsetZ = 0,
                    minArrowLength = 6,
                    maxArrowLength = 11,
                    targetSingleFaceRatio = 0.3f,
                    maxGenerationAttempts = 80
                };
            case 9:
                return new VoxelLevelGenerationProfile
                {
                    levelIndex = 9,
                    shapeTemplate = VoxelShapeTemplateType.StepComposite,
                    width = 6,
                    height = 5,
                    depth = 4,
                    secondaryWidth = 5,
                    secondaryHeight = 4,
                    secondaryDepth = 4,
                    secondaryOffsetX = 2,
                    secondaryOffsetY = 2,
                    secondaryOffsetZ = 1,
                    minArrowLength = 7,
                    maxArrowLength = 12,
                    targetSingleFaceRatio = 0.3f,
                    maxGenerationAttempts = 88
                };
            case 10:
                return new VoxelLevelGenerationProfile
                {
                    levelIndex = 10,
                    shapeTemplate = VoxelShapeTemplateType.SolidBox,
                    width = 7,
                    height = 4,
                    depth = 2,
                    minArrowLength = 6,
                    maxArrowLength = 11,
                    targetSingleFaceRatio = 0.55f,
                    maxGenerationAttempts = 96
                };
            default:
                return null;
        }
    }

    public static VoxelLevelGenerationProfile ResolveIntro(int levelIndex)
    {
        return Resolve(levelIndex);
    }
}
