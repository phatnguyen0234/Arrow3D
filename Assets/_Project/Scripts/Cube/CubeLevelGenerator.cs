using System.Collections.Generic;

public class CubeLevelGenerator
{
    private const int MaxGenerationAttempts = 8;

    private readonly CubeCoveragePathGenerator coveragePathGenerator = new CubeCoveragePathGenerator();
    private readonly CubePathCutter pathCutter = new CubePathCutter();
    private readonly CubeCoverageValidator coverageValidator = new CubeCoverageValidator();
    private readonly CubePathContinuityValidator continuityValidator = new CubePathContinuityValidator();
    private readonly CubeArrowDirectionOptimizer directionOptimizer = new CubeArrowDirectionOptimizer();
    private readonly CubeArrowDirectionValidator directionValidator = new CubeArrowDirectionValidator();
    private readonly CubeSolveValidator solveValidator = new CubeSolveValidator();

    public bool TryGenerate(
        int gridWidth,
        int gridHeight,
        int minArrowLength,
        int maxArrowLength,
        out CubeLevelData level,
        out string failedReason,
        bool requireSolvable = true)
    {
        level = new CubeLevelData
        {
            gridWidth = gridWidth,
            gridHeight = gridHeight,
            arrows = new List<CubeArrowData>(),
            exitEdges = CreateDefaultExitEdges()
        };

        failedReason = string.Empty;

        for (int attempt = 0; attempt < MaxGenerationAttempts; attempt++)
        {
            CubeLevelData candidateLevel = new CubeLevelData
            {
                gridWidth = gridWidth,
                gridHeight = gridHeight,
                arrows = new List<CubeArrowData>(),
                exitEdges = CreateDefaultExitEdges()
            };

            if (TryGenerateCandidate(candidateLevel, minArrowLength, maxArrowLength, requireSolvable, out failedReason))
            {
                level = candidateLevel;
                return true;
            }
        }

        failedReason = $"Cube level generation failed after {MaxGenerationAttempts} attempt(s). Last failure: {failedReason}";
        return false;
    }

    private bool TryGenerateCandidate(
        CubeLevelData level,
        int minArrowLength,
        int maxArrowLength,
        bool requireSolvable,
        out string failedReason)
    {
        failedReason = string.Empty;

        List<SurfacePoint> fullPath = coveragePathGenerator.Generate(level.gridWidth, level.gridHeight);
        if (fullPath == null || fullPath.Count == 0)
        {
            failedReason = "Coverage path generation failed.";
            return false;
        }

        level.arrows = pathCutter.Cut(fullPath, minArrowLength, maxArrowLength);

        if (!coverageValidator.Validate(level, out failedReason))
        {
            return false;
        }

        if (!continuityValidator.Validate(level, out failedReason))
        {
            return false;
        }

        if (!directionOptimizer.TryOptimize(level.arrows, level.gridWidth, level.gridHeight, out failedReason))
        {
            return false;
        }

        if (!directionValidator.Validate(level, out failedReason))
        {
            return false;
        }

        if (!requireSolvable)
        {
            return true;
        }

        CubeSolveResult solveResult = solveValidator.Validate(level);
        if (solveResult.isSolvable)
        {
            return true;
        }

        failedReason = solveResult.failedReason;
        return false;
    }

    private List<CubeExitEdge> CreateDefaultExitEdges()
    {
        return new List<CubeExitEdge>
        {
            new CubeExitEdge(CubeFaceId.Front, SurfaceDirection.Left),
            new CubeExitEdge(CubeFaceId.Front, SurfaceDirection.Right),
            new CubeExitEdge(CubeFaceId.Right, SurfaceDirection.Right),
            new CubeExitEdge(CubeFaceId.Back, SurfaceDirection.Right),
            new CubeExitEdge(CubeFaceId.Left, SurfaceDirection.Left),
            new CubeExitEdge(CubeFaceId.Top, SurfaceDirection.Up),
            new CubeExitEdge(CubeFaceId.Bottom, SurfaceDirection.Down)
        };
    }
}
