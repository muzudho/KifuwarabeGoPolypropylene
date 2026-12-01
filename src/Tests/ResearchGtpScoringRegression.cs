namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal static class ResearchGtpScoringRegression
{
    public static void Run(Action<bool,string> check)
    {
        foreach (var scenario in new[] { (Size:9, Rule:ScoringRules.Japanese, Enabled:true),
            (Size:9, Rule:ScoringRules.PureGo, Enabled:false), (Size:19, Rule:ScoringRules.Japanese, Enabled:false) })
        {
            var engine = new GtpEngine(7.5, scenario.Rule, enableResearchContinuation:true);
            var output = new StringWriter();
            engine.Run(new StringReader($"boardsize {scenario.Size}\nkomi 6.5\ngenmove b\n"), output);
            var board = (Board)typeof(GtpEngine).GetField("board", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(engine)!;
            check(!output.ToString().Contains('?') && board.MoveCount == 1, "research GTP generates one legal move");
            check(board.EnableResearchContinuation == scenario.Enabled, "research GTP limits territory rollout to Japanese 9-road");
            check(board.ResearchContinuationKomi == 6.5 && board.ResearchContinuationMaxPlies == 120, "research GTP forwards actual komi and selected horizon");
        }
    }
}
