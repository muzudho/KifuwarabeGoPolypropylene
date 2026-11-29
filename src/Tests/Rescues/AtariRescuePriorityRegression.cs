namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         ［戦術#47］KojiGo戦の黒247手目前を完全履歴で再現する。
///         A10の連絡救出を優先せず、先にB11を取るA11の救出は維持する。
///         八対称・色反転と判定前後の盤面不変を確認する。生存保証のテストではない。
///     </pre>
/// </summary>
internal static class AtariRescuePriorityRegression
{
    internal static void Run(Action<bool, string> check)
    {
        int[] moves = [59,288,73,300,41,52,42,91,43,92,44,263,45,154,46,49,47,249,48,312,50,68,51,33,71,72,54,30,53,70,69,89,78,88,97,93,110,186,111,112,116,176,135,155,148,183,149,206,174,236,173,175,187,188,205,168,167,185,211,213,212,232,224,153,225,226,250,231,230,268,262,281,269,270,282,301,287,251,289,307,290,296,291,122,292,275,293,294,297,278,298,279,299,280,306,327,313,314,315,332,319,320,36,150,80,120,81,325,82,104,83,86,84,337,85,134,109,90,283,115,118,96,131,77,137,156,172,58,20,132,130,136,21,29,194,195,193,191,192,28,242,245,248,267,264,244,276,220,295,277,257,256,302,321,324,27,328,343,329,229,210,247,330,305,331,313,334,336,333,26,338,316,335,317,318,339,357,354,0,353,3,253,4,352,334,308,315,25,5,6,11,24,10,34,9,8,12,144,13,74,14,15,17,117,38,98,56,99,57,55,35,100,16,32,75,31,11,113,10,350,12,79,13,60,40,67,76,66,95,65,105,64,106,124,87,114,107,108,127,103,146,126,152,164,157,209];
        var method = typeof(Board).GetMethod("AtariRescuePoints",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        for (int symmetry = 0; symmetry < 8; symmetry++)
        foreach (bool swap in new[] { false, true })
        {
            int Map(int p)
            {
                int x = p % 19, y = p / 19;
                if (symmetry >= 4) x = 18 - x;
                for (int i = 0; i < symmetry % 4; i++) (x, y) = (y, 18 - x);
                return y * 19 + x;
            }
            var board = new Board(19);
            bool legal = true;
            for (int i = 0; i < moves.Length; i++)
            {
                int color = i % 2 == 0 ? 1 : 2;
                if (swap) color = 3 - color;
                if (!board.Play(color, moves[i] < 0 ? null : Map(moves[i]))) { legal = false; break; }
            }
            check(legal, "KojiGo atari rescue complete history legal");
            string before = board.PositionKey;
            int count = board.MoveCount;
            var choices = (Dictionary<int, int>)method.Invoke(board, new object[] { swap ? 2 : 1 })!;
            check(!choices.ContainsKey(Map(171)), "doomed A10 loses rescue priority");
            check(choices.ContainsKey(Map(190)), "capturing A11 retains rescue priority");
            check(board.PositionKey == before && board.MoveCount == count, "rescue classification preserves board");
        }
    }
}
