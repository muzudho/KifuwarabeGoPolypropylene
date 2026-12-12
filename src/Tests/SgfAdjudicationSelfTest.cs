namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal static class SgfAdjudicationSelfTest
{
    internal static void Run(Action<bool, string> check)
    {
        const string game = "(;FF[4]GM[1]SZ[3:4]AB[ac][bb]AW[bc]C[escaped\\] bracket];B[cc](;W[ab];B[bd])(;W[aa]))";
        var (initial, width, height, firstPly) = SgfAdjudication.Position(game, 0);
        check(width == 3 && height == 4 && firstPly == 0 && initial.At(1, 2) == 2 && initial.At(2, 2) == 0,
            "SGF rectangular initial setup");
        var (final, _, _, lastPly) = SgfAdjudication.Position(game, null);
        check(lastPly == 3 && final.At(1, 2) == 0 && final.At(1, 3) == 1
            && final.At(0, 1) == 2 && final.At(0, 0) == 0 && final.BlackPrisoners == 1,
            "SGF rectangular capture and first variation");
        check(final.Adjudicate(TimeSpan.FromMilliseconds(100)).Groups.Sum(group => group.Stones.Length) == 5,
            "SGF rectangular adjudication covers all stones");

        const string review = "(;SZ[5:3]AB[aa:ea][ab][cb][eb][ac:ec])";
        var (twoEyes, _, _, _) = SgfAdjudication.Position(review, 0);
        check(twoEyes.Adjudicate(TimeSpan.Zero).Groups.Single().Status == "AliveByTwoEyes",
            "SGF compressed setup, rectangular two eyes");

        const string scored = "(;SZ[9]AB[aa];W[cc];B[];W[tt];AE[cc])";
        var (beforeRemoval, _, _, _) = SgfAdjudication.Position(scored, null);
        check(beforeRemoval.At(2, 2) == 2 && beforeRemoval.ConsecutivePasses == 2,
            "SGF last move before recorded scoring edits");

        using var data = new StringWriter();
        using var errors = new StringWriter();
        check(SgfAdjudication.Run(["--adjudicate-sgf", "file.sgf", "-1"], data, errors) == 1
            && data.ToString().Length == 0 && errors.ToString().Contains("Invalid ply"),
            "SGF adjudication reports invalid ply on stderr");
    }
}
