namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal static class FutileAtariExtensionRegression
{
    // CGOS第1716656局の黒73手目まで。白H5は黒J5一石をアタリにする。
    private static readonly int[] Moves =
    [
        40, 29, 30, 33, 38, 47, 23, 51, 58, 20, 37, 21, 48, 42, 13,
        22, 32, 59, 24, 56, 66, 31, 39, 64, 68, 50, 69, 65, 46, 34,
        41, 10, 12, 11, 28, 52, 25, 70, 60, 61, 44, 0, 1, 9, 5,
        2, 3, 7, 16, 6, 15, 35, 79, 26, 78, 17, 8, 7, 71, 62,
        80, 76, 67, 75, 55, 63, 74, 73, 57, 8, 6, 54, 45,
    ];

    internal static void Run(Action<bool, string> check)
    {
        foreach (int firstColor in new[] { 1, 2 })
        {
            var board = new Board(9)
            {
                EnforceResearchMoveLimit = false,
                AvoidFutileEndgameExtensions = true,
                EnableResearchContinuation = true,
                ResearchContinuationMaxPlies = 120
            };
            int side = firstColor;
            foreach (int move in Moves)
            {
                check(board.Play(side, move), "CGOS 1716656 replay");
                side = 3 - side;
            }

            const int futileAtari = 43; // H5
            const int outside = 19; // B3
            check(board.ShouldDeferFutileExtension(side, futileAtari),
                "CGOS 1716656 atari against a single stone does not prevent the forced loss");
            check(!board.ShouldDeferFutileExtension(side, outside),
                "CGOS 1716656 keeps the outside move available");
            check(board.Generate(side) == outside && !board.LastGenerationTimedOut,
                "CGOS 1716656 chooses B3 over the futile H5 atari");
        }
    }
}
