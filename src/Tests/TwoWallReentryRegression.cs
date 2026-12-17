namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         CGOS第1714570局の黒83手目。白二連が囲む十点の取り跡を調べる。
///         黒93手目のC5は、広い取り跡の中央への打ち込みとして候補に残す。
///     </pre>
/// </summary>
internal static class TwoWallReentryRegression
{
    private const string Columns = "ABCDEFGHJ";

    public static void Run(Action<bool, string> check)
    {
        string[] moves = """
            C4 F3 C6 C2 G6 E6 D7 F5 D3 E7 E4 F4 G3 G2 C5 G8
            G7 F8 C3 H3 E3 D8 D5 B8 C7 E2 B2 D2 H5 H7 B3 B7
            B6 B1 H4 G4 G5 C8 F7 F6 E5 A6 F1 A4 E1 G1 D1 C1
            J1 H1 A2 D6 A1 F2 J8 H8 J2 H6 J7 J3 J6 B4 E9 E8
            J5 J4 A9 A8 D9 A7 pass A5 F9 B9 G9 H9 B5 C9 pass J9
            pass A3 H5 J5 pass G5 pass H4 pass H2 pass D4
            """.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        string[] pocket = ["H4", "G5", "H5", "J5", "G6", "J6", "F7", "G7", "J7", "J8"];
        for (int symmetry = 0; symmetry < 8; symmetry++)
        {
            foreach (int owner in new[] { 1, 2 })
            {
                var board = new Board(9);
                AddMoves(board, moves, 0, 82, symmetry, owner, check);
                string key = board.PositionKey;

                foreach (string vertex in pocket)
                    check(board.ShouldDeferImmediateReentry(owner, Transform(vertex, symmetry)),
                        "all ten reentries between the two surrounding chains can be captured");
                check(board.PositionKey == key && board.MoveCount == 82, "capture proof leaves the source position unchanged");

                // 同じ棋譜の続きは、生成したパスを含まない元の局面から再生する。
                var actual = board.ResearchClone();
                check(board.Generate(owner) is null && !board.LastGenerationTimedOut,
                    "two-wall pocket avoids the next reentry and passes without a deadline");
                AddMoves(actual, moves, 82, 92, symmetry, owner, check);
                check(!actual.ShouldDeferImmediateReentry(owner, Transform("C5", symmetry)),
                    "an unproven reentry in a larger pocket stays available");
            }
        }
    }

    private static void AddMoves(Board board, string[] moves, int from, int to, int symmetry, int owner,
        Action<bool, string> check)
    {
        for (int i = from; i < to; i++)
        {
            int side = i % 2 == 0 ? owner : 3 - owner;
            int? point = moves[i] == "pass" ? null : Transform(moves[i], symmetry);
            check(board.Play(side, point), $"CGOS 1714570 recorded move {i + 1} is legal");
        }
    }

    private static int Transform(string vertex, int symmetry)
    {
        int x = Columns.IndexOf(vertex[0]);
        int y = vertex[1] - '1';
        if (symmetry >= 4) x = 8 - x;
        for (int rotation = 0; rotation < symmetry % 4; rotation++)
            (x, y) = (y, 8 - x);
        return x + 9 * y;
    }
}
