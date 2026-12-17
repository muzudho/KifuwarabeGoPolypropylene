namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal static class ThreeLibertyFinalReviewSelfTest
{
    // CGOS第1715229局。終局図のC4を含む黒九石は、白先・黒先とも白三着で捕獲できる。
    internal static void Run(Action<bool, string> check)
    {
        int[] moves =
        [
            47, 50, 29, 30, 33, 20, 57, 38, 28, 39, 23, 37,
            60, 59, 58, 68, 22, 21, 51, 41, 42, 46, 56, 69,
            12, 11, 64, 67, 65, 25, 24, 16, 13, 61, 43, 15,
            19, 10, 72, 34, 73, 9, 3, 70, 44, 14, 27, 5,
            80, 31, 79, 35, -1, 36, 78, 2, 77, 76, 8, 53,
            -1, 4, -1, 32, -1, 52, 42, 66, 51, 55, 33, 75,
            24, 71, 23, 22, 43, 48, 49, 18, -1, 12, -1, 44,
            -1, 60, -1, -1,
        ];
        int[] stones = [47, 49, 56, 57, 58, 64, 65, 72, 73];
        foreach (bool reverse in new[] { false, true })
        {
            int targetColor = reverse ? 2 : 1;
            var board = new Board(9);
            for (int ply = 0; ply < moves.Length; ply++)
            {
                int color = ply % 2 == 0 ? targetColor : 3 - targetColor;
                int? move = moves[ply] < 0 ? null : moves[ply];
                if (!board.Play(color, move))
                    throw new InvalidOperationException($"invalid CGOS 1715229 fixture at ply {ply + 1}");
            }

            string position = board.PositionKey;
            int blackPrisoners = board.BlackPrisoners;
            int whitePrisoners = board.WhitePrisoners;
            foreach (var rules in new[] { AdjudicationRules.Japanese, AdjudicationRules.Chinese })
            {
                double komi = reverse ? -7 : 7;
                var review = board.ReviewFinalScore(komi, rules, TimeSpan.FromSeconds(3));
                var target = review.LifeAndDeath.Groups.Single(group => group.Stones.Contains(47));
                check(target.Color == targetColor && target.Stones.SequenceEqual(stones)
                    && target.Status == "CapturableUnderSimpleKo" && target.StoneStatus == AdjudicationGroup.UndeterminedStone,
                    $"three-liberty nine-stone capture {rules} color {targetColor}");
                double expected = rules == AdjudicationRules.Japanese ? -52 : -59;
                check(review.ProvisionalBlackDifference == (reverse ? -expected : expected)
                    && review.OfficialResult is null && !review.DeadStonesRemoved,
                    $"three-liberty review preserves provisional scoring {rules} color {targetColor}");
            }
            check(board.PositionKey == position && board.MoveCount == moves.Length && board.ConsecutivePasses == 2
                && board.BlackPrisoners == blackPrisoners && board.WhitePrisoners == whitePrisoners,
                $"three-liberty review preserves the original board color {targetColor}");
        }
    }
}
