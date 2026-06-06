public class CubeSolveResult
{
    public bool isSolvable;
    public string failedReason;
    public int solvedSteps;
    public int searchedStates;
    public int forcedSteps;
    public float averageAvailableMoves;

    public static CubeSolveResult Pass(int solvedSteps, int searchedStates, int forcedSteps, float averageAvailableMoves)
    {
        return new CubeSolveResult
        {
            isSolvable = true,
            solvedSteps = solvedSteps,
            searchedStates = searchedStates,
            forcedSteps = forcedSteps,
            averageAvailableMoves = averageAvailableMoves
        };
    }

    public static CubeSolveResult Fail(string failedReason, int searchedStates)
    {
        return new CubeSolveResult
        {
            isSolvable = false,
            failedReason = failedReason,
            searchedStates = searchedStates
        };
    }
}
