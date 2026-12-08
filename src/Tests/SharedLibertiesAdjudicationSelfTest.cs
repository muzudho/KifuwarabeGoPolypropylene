namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal static class SharedLibertiesAdjudicationSelfTest
{
    internal static void Run(Action<bool, string> check)
    {
        // 下から A1-D1、A2-D2 の順。B2・C3が共有する呼吸点。
        const string arrangement = "xxoox.ooxx.oxxoo";
        foreach (bool invert in new[] { false, true })
        {
            for (int symmetry = 0; symmetry < 8; symmetry++)
            {
                int Transform(int point)
                {
                    int x = point % 4, y = point / 4;
                    if (symmetry >= 4) x = 3 - x;
                    for (int turn = 0; turn < symmetry % 4; turn++)
                        (x, y) = (3 - y, x);
                    return x + 4 * y;
                }

                var board = new Board(4);
                for (int point = 0; point < arrangement.Length; point++)
                {
                    if (arrangement[point] == '.') continue;
                    int color = arrangement[point] == 'x' ? 1 : 2;
                    if (!board.Play(invert ? 3 - color : color, Transform(point)))
                        throw new InvalidOperationException("shared liberties fixture is not legal");
                }
                if (!board.Play(1, null) || !board.Play(2, null))
                    throw new InvalidOperationException("shared liberties fixture did not end");
                string position = board.PositionKey;
                var japanese = board.ReviewFinalScore(0, AdjudicationRules.Japanese, TimeSpan.FromSeconds(1));
                var chinese = board.ReviewFinalScore(0, AdjudicationRules.Chinese, TimeSpan.FromSeconds(1));
                int[] expected = new[] { Transform(5), Transform(10) }.Order().ToArray();
                foreach (var review in new[] { japanese, chinese })
                {
                    var evidence = review.LifeAndDeath.ClosedSharedLibertiesCapture;
                    check(evidence is not null && evidence.SharedLiberties.SequenceEqual(expected)
                        && evidence.Replies.Select(reply => (reply.FirstColor, reply.FirstPoint, reply.ReplyPoint))
                            .ToHashSet().SetEquals(
                                from color in new[] { 1, 2 }
                                from first in expected
                                select (color, first, expected.Single(p => p != first))),
                        "two shared liberties have four immediate capture replies");
                    check(review.LifeAndDeath.ClosedMutualCapture is null
                        && review.LifeAndDeath.Groups.All(group => group.Status == "Unknown")
                        && review.OfficialResult is null && !review.DeadStonesRemoved,
                        "two shared liberties evidence is separate from official adjudication");
                }
                check(japanese.ScoreIfBothGroupsAreInMutualLife is { BlackPoints: 0, WhitePoints: 0, SharedPointsEach: 0 }
                    && chinese.ScoreIfBothGroupsAreInMutualLife is { BlackPoints: 8, WhitePoints: 8,
                        BlackEyePoints: 0, WhiteEyePoints: 0, SharedPointsEach: 1 },
                    "the scoring hypothesis keeps Japanese and Chinese entries distinct");
                check(position == board.PositionKey && board.BlackPrisoners == 0 && board.WhitePrisoners == 0,
                    "mutual capture hypotheses preserve original board and prisoners");
            }
        }

        var large = new Board(19);
        int[] shared = [27, 47];
        for (int point = 0; point < 19 * 19; point++)
        {
            if (shared.Contains(point)) continue;
            if (!large.Play(point % 19 < 9 ? 1 : 2, point))
                throw new InvalidOperationException("large shared liberties fixture is not legal");
        }
        large.Play(1, null);
        large.Play(2, null);
        var limited = large.Adjudicate(TimeSpan.FromSeconds(1), maxNodes: 1);
        check(limited.BudgetExhausted && limited.ClosedSharedLibertiesCapture is { Replies.Length: 4 },
            "shared liberties retain their four immediate replies when the deep search exhausts its nodes");
        var largeReview = large.ReviewFinalScore(0, AdjudicationRules.Chinese, TimeSpan.FromSeconds(1));
        check(largeReview.ScoreIfBothGroupsAreInMutualLife is { BlackPoints: 171, WhitePoints: 190, SharedPointsEach: 1 }
            && largeReview.OfficialResult is null, "asymmetric large board preserves each side's conditional points");

        var control = new Board(4);
        for (int point = 0; point < arrangement.Length; point++)
        {
            if (point == 10) continue;
            int color = arrangement[point] == 'o' ? 2 : 1;
            if (!control.Play(color, point)) throw new InvalidOperationException("filled liberty fixture is not legal");
        }
        control.Play(1, null);
        control.Play(2, null);
        var negative = control.ReviewFinalScore(0, AdjudicationRules.Japanese, TimeSpan.FromSeconds(1));
        check(negative.LifeAndDeath.ClosedSharedLibertiesCapture is null
            && negative.ScoreIfBothGroupsAreInMutualLife is null, "one shared liberty does not trigger mutual capture");
    }
}
