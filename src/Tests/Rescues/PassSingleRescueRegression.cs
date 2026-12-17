namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal static class PassSingleRescueRegression
{
    // CGOS第1716665局。黒44手直後のH2はJ2一か所のアタリ。
    private static readonly int[] Moves =
    [
        29, 56, 33, 59, 21, 37, 41, 51, 23, 28, 31,
        10, 49, 58, 39, 43, 11, 25, 13, 19, 16, 15,
        34, 7, 66, 57, 69, 68, 60, 61, 65, 64, 67,
        35, 70, 71, 79, 2, 20, 3, 38, 24, 46, 47,
    ];

    internal static void Run(Action<bool, string> check)
    {
        foreach (int color in new[] { 1, 2 })
        foreach (bool rotate in new[] { false, true })
        {
            var board = new Board(9)
            {
                EnforceResearchMoveLimit = false,
                AvoidFutileEndgameExtensions = true,
                EnableResearchContinuation = true,
                ResearchContinuationMaxPlies = 120
            };
            int Map(int point) => rotate ? 80 - point : point;
            for (int i = 0; i < Moves.Length; i++)
                check(board.Play(i % 2 == 0 ? color : 3 - color, Map(Moves[i])), "CGOS 1716665 replay");

            int rescue = Map(17); // J2
            check(!board.FindSafeSingleStoneRescueMoves(color).Contains(rescue),
                "two liberties do not change the urgent single-stone rescue threshold");
            check(!board.ResearchTiedCandidates(color).Candidates.Contains(rescue)
                && board.ResearchTiedCandidates(color, includePreemptiveRescues: true).Candidates.Contains(rescue),
                "two-liberty rescue is included only in the expanded continuation comparison");
            check(board.Generate(color) == rescue && !board.LastGenerationTimedOut,
                "CGOS 1716665 continuation chooses the single-stone rescue over a pass");
        }
    }
}
