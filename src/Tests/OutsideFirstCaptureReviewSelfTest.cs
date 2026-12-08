namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal static class OutsideFirstCaptureReviewSelfTest
{
    internal static void Run(Action<bool, string> check)
    {
        // GNU Go 戦 1711638。白68手後、呼吸点の外の H1 から中央の白21石を取れる。
        var board = new Board(9);
        int[] moves = [41, 29, 47, 33, 40, 59, 58, 21, 50, 23, 60, 68, 37, 48, 57, 22, 19, 20, 10, 38, 28, 42, 4, 39, 69, 31, 52, 67, 66, 11, 2, 64, 55, 65, 56, 0, 26, 24, 16, 13, 3, 43, 51, 25, 35, 15, 6, 8, 5, 9, 18, 44, 17, 45, 54, 36, 46, 53, 62, 79, 78, 70, 61, 63, 75, 32, 49, 12];
        for (int i = 0; i < moves.Length; i++)
            check(board.Play(i % 2 + 1, moves[i] < 0 ? null : moves[i]), "outside-first game history");
        check(board.Play(1, null) && board.Play(2, null), "outside-first virtual end");
        var position = board.PositionKey;
        var budget = TimeSpan.FromSeconds(2);
        var normal = board.ReviewFinalScore(7, AdjudicationRules.Japanese, budget);
        var research = board.ResearchReviewOutsideFirstCaptures(normal, AdjudicationRules.Japanese, budget);
        check(research.BoundedOutsideFirstCaptures is [{ Color: 2, Stones.Length: 21, AttackerFirstPoint: 7,
            AttackerFirstPlies: 7, DefenderFirstPlies: 8 }], "outside-first capture includes the H1 witness");
        check(research with { BoundedOutsideFirstCaptures = null } == normal && board.PositionKey == position,
            "outside-first evidence preserves the board and ordinary review");
        var chinese = board.ReviewFinalScore(7, AdjudicationRules.Chinese, budget);
        check(board.ResearchReviewOutsideFirstCaptures(chinese, AdjudicationRules.Chinese, budget) == chinese,
            "outside-first research remains Japanese-only");
        check(board.ResearchReviewOutsideFirstCaptures(normal, AdjudicationRules.Japanese, TimeSpan.Zero) == normal,
            "outside-first without a budget leaves review unchanged");
    }
}
