namespace KifuwarabeGoPolypropylene.ThinkEngine;
/// <summary>
///     <pre>
///         RinGo戦の402手を再生し、実対局の受信が研究用400手上限で止まらないことを確認。
///         研究盤の既定打切りは既存回帰で維持し、仮想盤への上限設定の引継ぎも確認する。
///     </pre>
/// </summary>
internal static class GtpMoveLimitRegression
{
    internal static void Run(Action<bool, string> check)
    {
        int[] moves = [59,301,73,307,41,52,42,110,43,90,44,173,45,93,46,298,47,205,48,250,49,294,50,197,51,33,72,71,78,181,97,314,111,130,116,203,129,131,135,212,148,168,149,150,154,174,167,186,187,169,193,194,192,191,211,230,210,229,209,228,206,319,225,128,224,263,262,202,268,179,249,309,269,306,281,282,289,310,290,255,291,311,292,293,295,106,296,317,297,104,300,320,308,327,312,331,34,147,166,165,185,204,80,120,81,137,82,275,83,122,84,14,85,88,86,105,87,153,89,70,112,92,113,74,91,109,35,53,54,69,118,119,156,155,175,136,213,190,210,134,211,232,192,279,223,115,245,264,286,252,305,326,321,117,302,340,283,241,324,266,325,285,333,11,332,313,334,10,335,337,336,96,339,341,338,357,4,98,5,258,6,254,7,13,8,12,9,29,17,55,18,121,76,77,94,58,20,39,21,56,0,221,3,214,57,38,108,68,107,161,132,260,151,189,171,247,152,67,133,163,114,66,208,184,148,125,129,166,222,28,227,99,253,27,256,79,257,251,259,240,342,344,347,318,328,348,329,346,349,330,350,312,139,239,138,65,145,103,146,178,164,100,177,200,195,218,183,238,234,351,352,304,233,276,215,159,213,193,140,31,30,26,32,64,141,231,142,19,123,1,144,63,182,23,201,25,24,102,22,101,217,162,236,0,237,277,278,149,220,219,160,172,198,60,40,274,199,180,2,158,351,348,328,188,265,124,143,170,359,322,61,157,176,62,243,273,287,329,299,316,315,196,214,272,36,261,242,207,280,354,226,75,112,288,113,244,111,15,132,267,248,209,355,360,303,341,353,185,360,211,284,356,246,358,270,347,271,345,-1,343,-1,322,340,95,133,341,152,114,-1,16,-1,37,54,72,35,73,36,34,-1,94,-1,126];
        var board = new Board(19) { EnforceResearchMoveLimit = false };
        bool legal = true;
        foreach (var pair in moves.Select((point, i) => (point, i)))
            if (!board.Play(pair.i % 2 + 1, pair.point < 0 ? null : pair.point)) { legal = false; break; }
        check(legal && board.MoveCount == 402 && !board.ReachedMoveLimit, "RinGo 402 moves continue");
        var copy = (Board)typeof(Board).GetMethod("Copy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(board, null)!;
        check(!copy.EnforceResearchMoveLimit && copy.MoveCount == 402, "analysis copy keeps live-game policy");
        string prefix = "boardsize 19\n";
        const string columns = "ABCDEFGHJKLMNOPQRST";
        for (int i = 0; i < moves.Length; i++)
        {
            string vertex = moves[i] < 0 ? "pass" : columns[moves[i] % 19] + (moves[i] / 19 + 1).ToString();
            prefix += $"play {(i % 2 == 0 ? "b" : "w")} {vertex}\n";
        }
        foreach (string command in new[] { "genmove b\n", "cgos-genmove_analyze b\n" })
        {
            var output = new StringWriter();
            new GtpEngine().Run(new StringReader(prefix + command + "quit\n"), output);
            check(!output.ToString().Contains("?"), "GTP accepts RinGo history and next generation");
        }
    }
}
