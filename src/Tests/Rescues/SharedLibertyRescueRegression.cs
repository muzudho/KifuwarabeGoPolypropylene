namespace KifuwarabeGoPolypropylene.ThinkEngine;
/// <summary>
///     <pre>
///         同じ二呼吸点を共有する二つの小連の救出候補を、Maru戦の履歴で比較する。
///         338手目は三呼吸点、340手目だけ限定救出、342手目は既に遅い。
///         八対称・色反転と盤面不変を確認する。短い救出を生存保証とはしない。
///     </pre>
/// </summary>
internal static class SharedLibertyRescueRegression
{
    internal static void Run(Action<bool, string> check)
    {
        int[] moves = [288,59,72,301,318,41,281,42,282,43,51,44,192,45,300,46,309,47,294,48,167,49,218,50,70,53,73,52,71,54,136,78,121,97,124,110,87,91,116,129,92,135,117,148,168,154,115,155,138,187,186,193,212,206,169,205,185,211,231,230,250,243,191,244,249,269,264,268,248,287,204,290,308,289,307,291,310,292,330,293,312,295,313,296,276,297,306,298,277,299,319,311,332,320,302,36,69,80,256,81,118,82,274,83,188,84,104,85,103,86,105,89,68,88,125,112,107,93,150,74,120,131,130,111,284,149,90,108,126,156,232,137,100,99,101,172,229,194,109,127,128,146,147,207,209,213,222,223,203,245,225,226,208,224,317,261,278,321,337,324,316,305,247,325,328,326,260,327,348,333,280,279,259,334,350,335,314,315,336,4,352,5,347,6,354,7,356,8,165,145,353,296,315,297,298,9,303,10,240,11,257,12,239,32,242,14,262,263,184,15,238,16,220,18,202,56,200,76,182,95,164,144,143,102,163,114,127,133,190,152,178,157,158,170,181,151,161,252,283,251,210,233,132,113,189,132,236,254,255,266,171,285,246,322,227,342,225,205,206,224,141,243,140,244,263,245,198,226,207,357,223,224,134,243,179,244,216,245,205,338,226,243,340,244,196,341,98,360,139,359,33,34,214,339,153,145,215,195,24,235,25,89,26,123,27,334,28,23,29,30,79,25,22,0,67,1,66,2,65,3,21,19,20,38,64,39,63,40,60,57,159,61,62,77,234,253,273,96,270,119,272];
        foreach (var example in new[] { (Ply: 338, Point: 270, Expected: false), (Ply: 340, Point: 271, Expected: true), (Ply: 342, Point: 271, Expected: false) })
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
            var board = new Board(19); bool legal = true;
            for (int i = 0; i < example.Ply - 1; i++)
            {
                int color = i % 2 == 0 ? 1 : 2;
                if (swap) color = 3 - color;
                if (!board.Play(color, moves[i] < 0 ? null : Map(moves[i]))) { legal = false; break; }
            }
            check(legal, "shared-liberty complete history legal");
            string before = board.PositionKey; int count = board.MoveCount;
            var choices = board.TwoLibertyRescuePoints(swap ? 1 : 2);
            check(choices.Contains(Map(example.Point)) == example.Expected, "shared-liberty rescue classification");
            check(board.PositionKey == before && board.MoveCount == count, "shared-liberty preserves board");
        }
    }
}
