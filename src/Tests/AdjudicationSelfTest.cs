namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal static class AdjudicationSelfTest
{
    public static void Run(Action<bool, string> check)
    {
        foreach (int own in new[] { 1, 2 })
        {
            // 下辺に二眼。A1とC1が眼、同じ連が両方を囲む。
            var alive = new Board(5);
            foreach (int p in new[] { 1, 5, 6, 7, 3, 8 }) check(alive.Play(own, p), "adjudication alive setup");
            string key = alive.PositionKey; int count = alive.MoveCount;
            var report = alive.Adjudicate(TimeSpan.FromMilliseconds(100));
            check(report.Groups.Single().Status == "AliveByTwoEyes", "adjudication two eyes both colors");
            check(alive.PositionKey == key && alive.MoveCount == count, "adjudication preserves original");
            check(report.OfficialResult is null && report.RequiresAgreement, "adjudication never claims official result");
        }
        // A1の一石をB1/A2/B2が囲む。最後の呼吸点へ逃げても取られる。
        var dead = new Board(3);
        check(dead.Play(1, 0) && dead.Play(2, 1) && dead.Play(2, 4), "adjudication capture setup");
        string before = dead.PositionKey;
        var proof = dead.Adjudicate(TimeSpan.FromSeconds(1), 5, 10000);
        check(proof.Groups.Single(g => g.Color == 1).Status == "CapturableUnderSimpleKo", "adjudication forced capture both turns");
        check(dead.PositionKey == before && dead.BlackPrisoners == 0 && dead.WhitePrisoners == 0, "adjudication preserves prisoners");
        var unknown = new Board(5); unknown.Play(1, 12);
        check(unknown.Adjudicate(TimeSpan.Zero).Groups.Single().Status == "Unknown", "adjudication zero budget unknown");
        check(unknown.Adjudicate(TimeSpan.FromSeconds(1), 1, 1).BudgetExhausted, "adjudication node cap");
        var chinese = unknown.Adjudicate(TimeSpan.Zero, rules: AdjudicationRules.Chinese);
        check(chinese.Rules == "Chinese" && !chinese.RuleSpecificLifeAndSekiComplete, "adjudication explicit rule and incomplete seki");
        // 単純コウの即時取り返しは無条件の死石証拠にしない。
        var ko = new Board(5);
        foreach (int q in new[] { 12, 6, 8, 2 }) check(ko.Play(2, q), "adjudication ko white setup");
        foreach (int q in new[] { 11, 13, 17, 7 }) check(ko.Play(1, q), "adjudication ko black setup");
        var koReport = ko.Adjudicate(TimeSpan.FromSeconds(1), 1);
        var koGroup = koReport.Groups.Single(g => g.Stones.Contains(7));
        check(koGroup.Status == "Unknown" && koGroup.Reason.Contains("コウ"), "adjudication ko stays unresolved");
        using var input = new StringReader("boardsize 5\nkfw-adjudicate japanese\nplay b pass\nplay w pass\nkfw-adjudicate japanese\nkfw-adjudicate chinese\nkfw-adjudicate invalid\nquit\n");
        using var output = new StringWriter();
        new GtpEngine().Run(input, output);
        string exchange = output.ToString();
        check(exchange.Contains("? game not finished"), "adjudication GTP requires two passes");
        check(exchange.Contains("\"Rules\":\"Japanese\"") && exchange.Contains("\"Rules\":\"Chinese\""), "adjudication GTP explicit rules");
        check(exchange.Contains("? use japanese or chinese"), "adjudication GTP rejects unknown rule");
        dead.Play(1, null); dead.Play(2, null);
        var review = dead.ReviewFinalScore(0.5, AdjudicationRules.Japanese, TimeSpan.FromMilliseconds(200));
        check(review.OfficialResult is null && !review.DeadStonesRemoved && review.ConfirmedDeadStones == 0, "review does not promote capture to dead");
        check(review.ProvisionalBlackDifference == dead.ScoreTerritory(0.5).Difference, "review uses original prisoners");
        check(dead.ConsecutivePasses == 2 && dead.PositionKey == before, "review preserves final board");
        var chineseReview = dead.ReviewFinalScore(0.5, AdjudicationRules.Chinese, TimeSpan.Zero);
        check(chineseReview.ProvisionalBlackDifference == dead.Score(0.5).Difference, "review distinguishes area scoring");
        var empty = new Board(5).Adjudicate(TimeSpan.FromMilliseconds(1));
        check(empty.Groups.Length == 0 && empty.OfficialResult is null, "adjudication empty board not a winner");
    }
}
