namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         ［白J2の連絡］CGOS第1714002局の86手目終了を調べる。
///             - 黒J3には白H3で取り返し、次に白J3で生きた右辺の連へつなぐ。
///             - 公式判定と通常採点を変えず、SGF診断へ証拠を出す。
///     </pre>
/// </summary>
internal static class ConnectionDefenseReviewRegression
{
    private const string History =
        "(;GM[1]FF[4]CA[UTF-8]SZ[9]KM[7];B[ac];W[cf];B[gh];W[gd];B[cg];W[fc];B[fb];W[de" +
        "];B[eb];W[ef];B[ab];W[ed];B[ba];W[fg];B[hh];W[gf];B[ce];W[cc];B[eh];W[cd];B[eg" +
        "];W[df];B[ee];W[fe];B[dd];W[dc];B[gc];W[dg];B[fh];W[gg];B[ae];W[ec];B[cb];W[bh" +
        "];B[ah];W[hd];B[gi];W[ch];B[db];W[be];B[da];W[dh];B[ag];W[bg];B[af];W[bf];B[ia" +
        "];W[bi];B[ea];W[ai];B[hg];W[di];B[bb];W[ei];B[bc];W[fi];B[fa];W[ad];B[ii];W[bd" +
        "];B[ge];W[he];B[ah];W[ag];B[af];W[ae];B[hc];W[hf];B[hi];W[id];B[gb];W[ic];B[hb" +
        "];W[ib];B[ga];W[ha];B[];W[ia];B[];W[if];B[];W[ih];B[ig];W[ih];B[];W[])";

    internal static void Run(Action<bool, string> check)
    {
        var (board, width, height, ply) = SgfAdjudication.Position(History, null);
        check(width == 9 && height == 9 && ply == 86, "CGOS 1714002 ending fixture");
        string original = board.PositionKey;
        int moveCount = board.MoveCount;
        foreach (var rules in new[] { AdjudicationRules.Japanese, AdjudicationRules.Chinese })
        {
            var report = board.AdjudicateSgf(TimeSpan.FromSeconds(1), rules);
            var j2 = report.Groups.Single(g => g.Stones.SequenceEqual(new[] { 71 }));
            check(j2.Status == "Unknown" && report.OfficialResult is null, "connection keeps life-and-death classification");
            var proof = j2.ConnectionDefense;
            check(proof is { DefenderFirstPoint: 62 } && proof.AttackerFirstReplies.Length == 13,
                "all opening attacks covered");
            var j3 = proof!.AttackerFirstReplies.Single(r => r.AttackerMove == 62);
            check(j3.DefenderMove == 61 && j3.SecondReplies is { Length: 11 }
                && j3.SecondReplies.All(r => r.DefenderMove == 62 && r.Anchor == 7),
                "J3 answered by H3 then connected after each counter");
            check(board.PositionKey == original && board.MoveCount == moveCount, "research defense preserves original board");
        }
        check(board.AdjudicateSgf(TimeSpan.Zero, AdjudicationRules.Japanese).Groups.All(g => g.ConnectionDefense is null),
            "unread branches do not produce connection evidence");
        check(board.Adjudicate(TimeSpan.FromSeconds(1)).Groups.All(g => g.ConnectionDefense is null),
            "normal adjudication does not attach the SGF diagnostic");
    }
}