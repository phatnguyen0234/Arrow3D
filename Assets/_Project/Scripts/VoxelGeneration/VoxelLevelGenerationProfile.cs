public enum VoxelShapeTemplateType
{
    SolidBox,
    OffsetTwinBox,
    CornerLShape,
    StepComposite,
    UBridgeComposite
}

public class VoxelLevelGenerationProfile
{
    public int levelIndex;
    public int startLives = 3;
    public VoxelShapeTemplateType shapeTemplate = VoxelShapeTemplateType.SolidBox;
    public int width = 4;
    public int height = 4;
    public int depth = 4;
    public int secondaryWidth;
    public int secondaryHeight;
    public int secondaryDepth;
    public int secondaryOffsetX;
    public int secondaryOffsetY;
    public int secondaryOffsetZ;
    public int tertiaryWidth;
    public int tertiaryHeight;
    public int tertiaryDepth;
    public int tertiaryOffsetX;
    public int tertiaryOffsetY;
    public int tertiaryOffsetZ;
    public int minArrowLength = 5;
    public int maxArrowLength = 10;
    public float targetSingleFaceRatio = 0.5f;
    public int maxGenerationAttempts = 24;

    public string LevelId => $"voxel_level_{levelIndex:000}";
}
