namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         CGOS第1711204局の左上のコウ。コウ形の表示、通常対局の着手と、終局後確認の履歴を分ける。
///     </pre>
/// </summary>
internal static class CgosKoReviewSelfTest
{
    private const int A9 = 72, B9 = 73, B2 = 10, B4 = 28;

    private static readonly int?[] Moves =
    [
        29, 58, 33, 30, 47, 20, 51, 39, 23, 38, 28, 37,
        41, 68, 22, 21, 60, 69, 57, 49, 12, 11, 70, 66,
        56, 13, 43, 31, 65, 46, 64, 74, 19, 14, 24, 15,
        10, 16, 0, 2, 1, 79, 18, 45, 61, 73, 35, 78,
        8, 25, 7, 54, 71, 59, 76, 63, 67, 55, 75, 48,
        72, 73, 53, 36, 80, 4, 6, 27, 74, 9, 19, 77,
        72, 10, 28, 73, 40, 66, 56, 57, 65, 75, 17, 64,
        26, 3, 5, 50, 34, 18, 32, 74, null, null,
    ];

    internal static void Run(Action<bool, string> check)
    {
        var board = new Board(9);
        for (int index = 0; index < Moves.Length; index++)
        {
            int ply = index + 1;
            int color = index % 2 + 1;
            if (ply == 73) CheckOrdinaryAndConfirmationMoves(board, check);
            check(board.Play(color, Moves[index]), $"CGOS ko replay {ply}");
            if (ply is not (61 or 62 or 72 or 73 or 74 or 75 or 76 or 77 or 78 or 94)) continue;

            var end = board.ResearchClone();
            if (ply != 94)
                check(end.Play(1, null) && end.Play(2, null), $"CGOS ko hypothetical passes {ply}");
            var cells = end.PositionKey;
            var prisoners = (end.BlackPrisoners, end.WhitePrisoners);
            var budget = TimeSpan.FromSeconds(1);
            var review = end.ReviewFinalScore(7, AdjudicationRules.Japanese, budget);
            var current = review.LifeAndDeath.JapaneseRootKo;
            CurrentKoPair? expected = ply switch
            {
                72 or 76 or 77 => new(B9, A9),
                73 or 74 or 75 => new(A9, B9),
                _ => null,
            };
            check(expected is null ? current is null :
                current is { Pairs.Length: 1, RecapturePermissionsKnown: false } && current.Pairs[0] == expected,
                $"CGOS ko position and unknown confirmation rights {ply}");
            var chinese = end.ReviewFinalScore(7, AdjudicationRules.Chinese, budget);
            check(chinese.LifeAndDeath.JapaneseRootKo is null, $"CGOS ko Chinese review {ply}");
            check(review.OfficialResult is null && !review.DeadStonesRemoved && review.ConfirmedDeadStones == 0,
                $"CGOS ko review remains provisional {ply}");
            check(end.PositionKey == cells && (end.BlackPrisoners, end.WhitePrisoners) == prisoners,
                $"CGOS ko reviews preserve board {ply}");
            if (ply == 94)
            {
                check(review.ProvisionalResult == "W+24" && end.ConsecutivePasses == 2, "CGOS ko recorded ending");
                check(FirstAttackPoints(review).SequenceEqual(new[] { 29, 47 }),
                    "CGOS terminal C4 and C6 immediate capture in Japanese review");
                check(FirstAttackPoints(chinese).SequenceEqual(new[] { 29, 47 }),
                    "CGOS terminal C4 and C6 immediate capture in Chinese review");
            }
            if (ply == 73)
                check(review.LifeAndDeath.Groups.Single(group => group.Stones.Contains(A9)).OneAttackCapture
                    is { AttackFirstPoint: B9, AttackFirstKoRecapturePoint: A9, DefenderFirstMaxPlies: 2 },
                    "CGOS ko simple capture evidence does not supply confirmation history");
        }
    }

    private static IEnumerable<int> FirstAttackPoints(FinalScoreReview review) =>
        review.LifeAndDeath.Groups.Where(group => group.Color == 1
            && group.OneAttackCapture is { DefenderFirstMaxPlies: 2 })
            .Select(group => group.OneAttackCapture!.AttackFirstPoint).Order();

    private static void CheckOrdinaryAndConfirmationMoves(Board before, Action<bool, string> check)
    {
        var capture = before.TryObservedConfirmationMove(new(), 1, A9);
        check(capture is not null, "CGOS ko observed black A9");
        var state = capture!.Value.Observation;
        var position = capture.Value.Position;
        var pair = new ConfirmationKo(A9, B9);
        check(state.CanRecapture(2, pair) == false, "CGOS ko B9 is blocked in confirmation");
        check(position.ResearchProbeTrackedCapture(state, [A9], 1, 2, 5, 512,
            TimeSpan.FromSeconds(1), stopAtKo: true).CaptureWithinBound is null, "CGOS ko ordinary tactic defers");
        var other = position.ResearchTrackedConfirmationMove(state, 2, B2);
        check(other.Status == ConfirmationTransitionStatus.Advanced, "CGOS ko white B2 is ordinary play");
        var reply = other.Position!.ResearchTrackedConfirmationMove(other.Observation!, 1, B4);
        check(reply.Status == ConfirmationTransitionStatus.Advanced, "CGOS ko black B4 is ordinary play");
        check(reply.Position!.ResearchTrackedConfirmationMove(reply.Observation!, 2, B9).Status ==
              ConfirmationTransitionStatus.Illegal, "CGOS ko B2 and B4 do not grant designated permission");
        check(reply.Position.ResearchClone().Play(2, B9), "CGOS ko ordinary recapture is legal after intervening play");
    }
}
