namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         第1713722局の白72手目から分岐した検討譜。
///         白のパスに応じて終えた場合と、黒が自陣に打ち続けた場合を比べる。
///         死石の除去は研究用の仮説で、公式の裁定には使わない。
///     </pre>
/// </summary>
internal static class EnclosurePassComparisonTest
{
    internal static void Run(Action<bool, string> check)
    {
        VerifyProvisionalRankingReversal(check);
        VerifyJointEnclosureReview(check);
        const string prefix = "E5 C4 D3 G4 C3 C6 F3 G6 G3 D7 E7 F6 F7 D4 E6 C5 E4 G5 H8 G7 F8 B2 B3 C2 A5 B4 A4 D2 E2 H3 H2 H4 J3 H7 G8 A1 J7 B1 J6 D1 J2 G1 A3 G2 F2 E9 A6 C7 D8 B7 C8 B8 B9 J4 F1 J5 H6 A7 C9 F9 E8 PASS J8 PASS F4 G9 H9 PASS H1 A8 A9 ";
        foreach (bool reverse in new[] { false, true })
        {
            Compare("H5 D9 PASS F5 G5 A2 G4 J4 G6 H4 G7 B6 H5 J5 PASS D5 PASS D6 PASS B5 C7 C4 C6 C5 B7 A7 PASS A8 PASS E1 PASS C1 C2 A1 PASS B1 PASS D2 PASS B2 PASS F6 PASS H7 PASS D7 PASS B8 PASS PASS", 98, 14, 66, 21, 42);
            Compare("PASS D9 PASS H5 PASS B6 E1 F5 G6 A2 G5 C1 G4 A1 G7 B1 H4 C2 J4 D5 J5 H3 PASS B5 PASS D6 C7 C4 C6 C5 B7 A7 PASS A8 PASS F6 PASS H7 PASS D7 PASS B8 PASS PASS", 104, 10, 65, 24, 43);
            Compare("D5 D9 E1 A2 PASS C1 PASS B1 D1 C2 D6 B6 PASS B5 C6 C4 C5 H5 C7 F5 D7 D6 B7 A7 G6 H4 G5 A8 G7 E1 PASS D2 PASS D5 PASS B8 PASS G4 PASS F6 PASS H7 PASS PASS", 102, 9, 67, 24, 44);

            void Compare(string branch, int stop, int trapped, int expectedLead, int territory, int lost)
            {
                string[] moves = (prefix + branch).Split(' ');
                int sign = reverse ? -1 : 1;
                int defender = reverse ? 2 : 1;
                int invader = 3 - defender;
                int komi = sign * 7;
                var stopped = Replay(stop);
                check(stopped.ConsecutivePasses == 1 && stopped.Play(defender, null), "answer the pass");
                var score = stopped.ScoreTerritory(komi);
                var key = stopped.PositionKey;
                var review = stopped.ResearchReviewEnclosedScore(komi, TimeSpan.FromSeconds(1));
                check(review is not null && review.BlackDifference == sign * expectedLead
                    && review.Captures.All(c => c.Color == invader)
                    && review.Captures.SelectMany(c => c.Stones).Distinct().Count() == trapped,
                    "joint removal after early passes " + moves[71]);
                check(stopped.PositionKey == key && stopped.ScoreTerritory(komi) == score
                    && stopped.ConsecutivePasses == 2, "hypothesis leaves actual prisoners intact");

                var end = Replay(moves.Length);
                var japan = end.ScoreTerritory(komi);
                check(end.ConsecutivePasses == 2 && japan.Difference == sign * (territory + lost - 7)
                    && (reverse ? japan.WhitePrisoners : japan.BlackPrisoners) == lost
                    && (reverse ? japan.WhiteTerritory : japan.BlackTerritory) == territory,
                    "subtract captured stones once " + moves[71]);
                check(end.Score(komi).Difference == sign * 74, "area ignores prisoners");
                // 双方が自分の得点を失う。黒は埋めた地、白は追加で取られた石の数だけ減る。
                int netCost = 0;
                for (int i = stop; i < moves.Length; i++)
                    if (moves[i] != "PASS") netCost += i % 2 == 0 ? 1 : -1;
                check(expectedLead - sign * japan.Difference == netCost, "cost of continuing");

                Board Replay(int count)
                {
                    var b = new Board(9);
                    for (int i = 0; i < count; i++)
                    {
                        string move = moves[i];
                        int? point = move == "PASS" ? null : "ABCDEFGHJ".IndexOf(move[0]) + 9 * (move[1] - '1');
                        check(b.Play(i % 2 == 0 ? defender : invader, point), "replay pass comparison");
                    }
                    return b;
                }
            }
        }
    }

    // 第1713800局の黒91手目の直後から、双方がパスする検討図。
    private static void VerifyJointEnclosureReview(Action<bool, string> check)
    {
        const string line = "E5 C4 E3 G4 C6 G6 B5 F7 B4 C3 G2 F3 F2 G3 H3 C5 B2 D3 E4 G5 D5 C7 B7 E7 D7 C8 D8 B3 A3 D2 E1 H4 G9 G7 H2 E6 D6 F5 H8 H7 H9 B8 A8 B9 J4 E8 D9 G8 E9 A6 J5 B6 F9 A7 D1 J7 A4 J6 H5 A9 A2 J1 H1 A5 C2 J8 F4 J9 F8 C9 E2 B1 C1 PASS J2 PASS J3 PASS H6 PASS D4 PASS A1 PASS F6 G5 G6 G4 G3 J7 J8 PASS PASS";
        foreach (bool reverse in new[] { false, true })
        {
            var board = new Board(9);
            var moves = line.Split(' ');
            int defender = reverse ? 2 : 1;
            int sign = reverse ? -1 : 1;
            double komi = sign * 7;
            for (int i = 0; i < moves.Length; i++)
            {
                string move = moves[i];
                int? point = move == "PASS" ? null : "ABCDEFGHJ".IndexOf(move[0]) + 9 * (move[1] - '1');
                check(board.Play(i % 2 == 0 ? defender : 3 - defender, point), "1713800 legal continuation");
                if (i == moves.Length - 2)
                    check(board.ResearchReviewJointEnclosedScore(komi, TimeSpan.FromSeconds(1)) is null,
                        "joint enclosure review requires two passes");
            }

            var before = board.ScoreTerritory(komi);
            var position = board.PositionKey;
            var review = board.ResearchReviewJointEnclosedScore(komi, TimeSpan.FromSeconds(1));
            check(review is not null && before.Difference == sign * 27 && review.BlackDifference == sign * 43
                && review.Captures.Length == 1 && review.Captures[0].Color == 3 - defender
                && review.Captures[0].Stones.SequenceEqual(new[] { 33, 42, 62 }),
                "1713800 joint capture removes only G4, G5 and J7");
            check(board.ResearchReviewJointEnclosedScore(komi, TimeSpan.Zero) is null
                && board.ScoreTerritory(komi) == before && board.PositionKey == position && board.ConsecutivePasses == 2,
                "joint enclosure budget and original score");
        }
    }

    // 第1713903局の白90手目。二パスの盤に残った死に石で、候補間の点差が逆転する。
    private static void VerifyProvisionalRankingReversal(Action<bool, string> check)
    {
        const string prefix = "G7 C4 E5 G4 E3 C6 D7 D3 G2 F3 F2 G3 E4 C5 H3 C7 D8 F7 F8 E7 E8 F6 G5 H4 H2 G6 H5 J4 F5 H6 G8 B8 D2 C3 C2 C8 B3 B4 B2 B6 A4 H7 H8 A1 A5 B1 C9 C1 D1 J1 H1 A8 B9 A7 D6 J5 E6 A6 D4 J6 J3 A9 D9 J9 J8 PASS A3 PASS E2 F1 H9 B5 J7 PASS D5 PASS F4 PASS A2 PASS E1 PASS G1 PASS J2 PASS B7 C6 C7 ";
        foreach (bool reverse in new[] { false, true })
        {
            Compare("C5 B5 B8 B6 A7 A9 PASS A6 PASS C8 PASS PASS", 49, 62, ["A7", "B8", "C5", "C6"]);
            Compare("PASS B5 A8 B6 B8 A7 PASS A9 PASS C8 PASS PASS", 54, 61, ["C6"]);

            void Compare(string branch, int rawLead, int adjustedLead, string[] dead)
            {
                string[] moves = (prefix + branch).Split(' ');
                int sign = reverse ? -1 : 1;
                int defender = reverse ? 2 : 1;
                var board = new Board(9);
                for (int i = 0; i < moves.Length; i++)
                {
                    string move = moves[i];
                    int? point = move == "PASS" ? null : ToPoint(move);
                    check(board.Play(i % 2 == 0 ? defender : 3 - defender, point), "1713903 legal continuation");
                }

                double komi = sign * 7;
                var provisional = board.ScoreTerritory(komi);
                string position = board.PositionKey;
                check(board.ConsecutivePasses == 2 && provisional.Difference == sign * rawLead,
                    "1713903 unadjusted score");
                var review = board.ResearchReviewEnclosedScore(komi, TimeSpan.FromSeconds(1));
                check(review is not null && review.BlackDifference == sign * adjustedLead
                    && review.Captures.All(capture => capture.Color == 3 - defender)
                    && review.Captures.SelectMany(capture => capture.Stones).Order()
                        .SequenceEqual(dead.Select(ToPoint).Order()),
                    "1713903 adjusted score and trapped stones");
                check(board.PositionKey == position && board.ScoreTerritory(komi) == provisional,
                    "1713903 review preserves board and prisoners");
            }
        }

        static int ToPoint(string vertex) => "ABCDEFGHJ".IndexOf(vertex[0]) + 9 * (vertex[1] - '1');
    }

}
