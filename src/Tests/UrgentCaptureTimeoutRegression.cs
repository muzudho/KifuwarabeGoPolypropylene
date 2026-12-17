namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal static class UrgentCaptureTimeoutRegression
{
    // 同じ第13局で、手順を入れ替えても元の取りが残る76手目と、取りが消える78手目を照合。
    private static readonly int[] RecordedMoves = [
        144, 59, 136, 67, 138, 43, 142, 79, 54, 99, 96, 83, 56, 47, 68, 103, 14, 63, 30, 113, 94, 115, 106, 119, 34, 21, 126, 23, 146, 111, 52, 25, -1, 29, 36, 27, 124, 133, 128, 93, 4, 77, 130, 97, 148, 1, 150, 3, 140, 7, 156, 11, -1, 13, 72, 105, 18, 75, 38, 135, 158, 49, -1, 33, 84, 87, 50, 31, 108, 17, 152, 15, -1, 91, -1, 41, 160
    ];

    public static void Run(Action<bool, string> check)
    {
        Compare(76, 20, 77, check);
        Compare(78, 35, 35, check);
        using var output = new StringWriter();
        new GtpEngine().Run(new StringReader(
            "1 kfw-get-option PreserveUrgentCaptureOnTimeout\n"
            + "2 kfw-set-option PreserveUrgentCaptureOnTimeout true\n"
            + "3 kfw-get-option PreserveUrgentCaptureOnTimeout\n"
            + "4 play B D4\n"
            + "5 kfw-set-option PreserveUrgentCaptureOnTimeout false\n"
            + "6 clear_board\n"
            + "7 kfw-set-option PreserveUrgentCaptureOnTimeout false\n"
            + "8 kfw-get-option PreserveUrgentCaptureOnTimeout\n"), output);
        string replies = output.ToString();
        check(replies.Contains("=1 false\n") && replies.Contains("=3 true\n")
            && replies.Contains("?5 ") && replies.Contains("=8 false\n"),
            "urgent capture option defaults off and changes before a game");
    }

    private static void Compare(int ply, int fallback, int expected, Action<bool, string> check)
    {
        foreach (bool enabled in new[] { false, true })
        {
            var board = new Board(9)
            {
                EnforceResearchMoveLimit = false,
                EnableResearchContinuation = true,
                ResearchContinuationKomi = 7,
                PreserveUrgentCaptureOnTimeout = enabled
            };
            foreach (int code in RecordedMoves.Take(ply - 1))
            {
                int color = code < 0 ? -code : code % 2 + 1;
                int? point = code < 0 ? null : code / 2;
                if (!board.Play(color, point))
                    throw new InvalidOperationException($"Illegal recorded move at {board.MoveCount + 1}");
            }
            board.ResearchSelectionCheckpoint = () => throw new TimeoutException();
            int? chosen = board.Generate(2, TimeSpan.FromSeconds(3));
            check(chosen == (enabled ? expected : fallback) && board.LastGenerationTimedOut
                && board.MoveCount == ply, $"urgent capture fallback at ply {ply}, enabled {enabled}");
        }
    }
}