namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal static class SeparateReentryRegression
{
    internal static void Run(Action<bool, string> check)
    {
        CheckCase("20261211-gnugo-1713800@92", "E5 C4 E3 G4 C6 G6 B5 F7 B4 C3 G2 F3 F2 G3 H3 C5 B2 D3 E4 G5 D5 C7 B7 E7 D7 C8 D8 B3 A3 D2 E1 H4 G9 G7 H2 E6 D6 F5 H8 H7 H9 B8 A8 B9 J4 E8 D9 G8 E9 A6 J5 B6 F9 A7 D1 J7 A4 J6 H5 A9 A2 J1 H1 A5 C2 J8 F4 J9 F8 C9 E2 B1 C1 PASS J2 PASS J3 PASS H6 PASS D4 PASS A1 PASS F6 G5 G6 G4 G3 J7 J8", 2, "E7", true, check);
        CheckCase("20261211-gnugo-1713800@92", "E5 C4 E3 G4 C6 G6 B5 F7 B4 C3 G2 F3 F2 G3 H3 C5 B2 D3 E4 G5 D5 C7 B7 E7 D7 C8 D8 B3 A3 D2 E1 H4 G9 G7 H2 E6 D6 F5 H8 H7 H9 B8 A8 B9 J4 E8 D9 G8 E9 A6 J5 B6 F9 A7 D1 J7 A4 J6 H5 A9 A2 J1 H1 A5 C2 J8 F4 J9 F8 C9 E2 B1 C1 PASS J2 PASS J3 PASS H6 PASS D4 PASS A1 PASS F6 G5 G6 G4 G3 J7 J8", 2, "G7", true, check);
        CheckCase("20261212-gnugo-1713880@92", "E5 C4 D3 G4 C3 C6 F3 G6 G3 D7 E7 F6 F7 D4 E6 C5 E4 G5 H8 G7 F8 B2 B3 C2 A5 B4 A4 D2 E2 H3 H2 H4 J3 H7 G8 A1 J7 B1 J6 D1 J2 G1 A3 G2 F2 E9 A6 C7 D8 B7 C8 B8 B9 J4 F1 J5 H6 A7 C9 F9 E8 PASS J8 PASS F4 G9 H9 PASS H1 A8 A9 D5 B6 E1 A2 PASS C1 PASS D2 PASS D1 PASS D9 PASS D6 PASS F5 PASS B5 C7 B7", 2, "C4", true, check);
        CheckCase("20261212-gnugo-1713880@92", "E5 C4 D3 G4 C3 C6 F3 G6 G3 D7 E7 F6 F7 D4 E6 C5 E4 G5 H8 G7 F8 B2 B3 C2 A5 B4 A4 D2 E2 H3 H2 H4 J3 H7 G8 A1 J7 B1 J6 D1 J2 G1 A3 G2 F2 E9 A6 C7 D8 B7 C8 B8 B9 J4 F1 J5 H6 A7 C9 F9 E8 PASS J8 PASS F4 G9 H9 PASS H1 A8 A9 D5 B6 E1 A2 PASS C1 PASS D2 PASS D1 PASS D9 PASS D6 PASS F5 PASS B5 C7 B7", 2, "C5", true, check);
        CheckCase("20261212-gnugo-1714079@114", "F6 C4 D3 G4 C3 C6 G2 D5 F4 D7 E7 F3 G3 G6 G5 H4 H5 E3 E4 E2 B3 G7 E8 F7 E6 B4 C8 D4 B7 E5 F5 D2 C2 B5 F2 H3 H2 B6 C7 D6 D8 H8 H6 H7 F8 A1 E1 B1 C1 J1 J2 A4 A6 A3 B2 A2 D1 J7 J6 J4 J3 A8 B8 A9 A7 H9 G8 G9 F9 E2 E3 G1 B9 D9 H1 PASS C9 PASS E9 PASS A5 PASS J5 H4 H3 PASS G4 PASS J4 PASS D2 PASS F1 PASS J9 PASS J8 G7 H8 PASS H7 PASS G6 PASS F7 PASS C5 D5 C6 D4 D6 A1 A2", 2, "B4", true, check);
        CheckCase("20261208-gnugo-1712147@91", "C4 G6 G4 E3 C6 E5 D7 H5 D3 E2 F4 E4 E6 B1 F7 G7 C5 G8 C3 D9 C7 E8 B8 F6 E7 B9 D5 C9 B3 F8 C8 B2 D2 D1 B5 A2 F1 E1 A3 D8 A4 A8 J7 A7 J6 J5 J9 C2 A5 A9 A6 B7 H8 H7 J8 H6 D4 B6 PASS F2 G1 G2 H1 H2 H4 F5 H3 J3 J4 G3 J2 G5 PASS H9 J8 H8 J3 J7 F9 E9 PASS G9 PASS J9 PASS F3 PASS J1 J3 J2", 1, "H4", true, check);
        CheckCase("20261210-gnugo-1712912@94", "E5 C4 C7 G4 E3 G6 F7 D3 G7 F3 E4 D6 C5 G5 D4 E7 E6 D7 B7 C6 B5 C3 E2 F6 F8 B6 A6 H7 H8 H6 H1 G3 E8 D8 D2 C8 B8 B2 B4 H3 J7 H2 G1 C2 B3 A1 D5 B1 A3 J2 J4 J9 D9 J1 J6 A9 B9 PASS H9 PASS J8 PASS H4 PASS J5 H5 F2 G2 F1 PASS C9 D7 D6 PASS G8 D8 E7 C1 C8 D1 B6 PASS A8 PASS F5 PASS F4 PASS J3 G6 H6 G3 G5", 2, "H2", false, check);
        CheckCase("20261211-gnugo-1713672@90", "E5 C4 C6 G4 E3 G6 B5 F7 B4 C3 G2 F3 F2 G3 H3 C5 B2 D3 E4 G5 D5 C7 B7 E7 D7 C8 D8 B3 A3 D2 E1 H4 G9 G7 H2 E6 D6 F5 H8 H7 H9 B8 A8 B9 J4 E8 D9 G8 E9 A6 J5 B6 F9 A7 D1 J7 A4 J6 H5 A9 A2 J1 H1 A5 C2 J8 J9 F4 F8 C9 E2 B1 C1 PASS J2 PASS J3 PASS H6 PASS D4 PASS A1 PASS F6 J7 F7 G4 G5", 2, "G7", true, check);
    }

    private static void CheckCase(string name, string history, int side, string candidate,
        bool expected, Action<bool, string> check)
    {
        var board = new Board(9) { EnforceResearchMoveLimit = false };
        int color = 1;
        foreach (string action in history.Split(' '))
        {
            int? point = action == "PASS" ? null : Vertex(action);
            check(board.Play(color, point), name + " SGF replay");
            color = 3 - color;
        }

        string position = board.PositionKey;
        int turns = board.MoveCount;
        int blackPrisoners = board.BlackPrisoners;
        int whitePrisoners = board.WhitePrisoners;
        check(color == side, name + " side to play");
        check(board.ShouldDeferImmediateReentry(side, Vertex(candidate)) == expected, name + " finite reentry reading");
        check(board.PositionKey == position && board.MoveCount == turns
            && board.BlackPrisoners == blackPrisoners && board.WhitePrisoners == whitePrisoners,
            name + " original board unchanged");
    }

    private static int Vertex(string point) => (point[1] - '1') * 9 + "ABCDEFGHJ".IndexOf(point[0]);
}
