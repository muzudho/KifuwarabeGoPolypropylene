namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal static class PreemptiveRescueRegression
{
    internal static void Run(Action<bool, string> check)
    {
        // klent戦の白36手目と黒39手目。
        CheckCase([50,29,33,47,23,21,68,31,32,39,57,42,41,51,60,56,13,58,59,64,61,52,12,19,25,10,11,15,24,65,34,53,45,14,22], 2, 20, [6, 16]);
        CheckCase([29,50,33,47,21,42,23,57,31,43,60,59,38,46,49,58,39,37,48,28,20,19,51,41,65,56,10,9,66,67,13,25,34,35,32,69,61,68], 1, 11, [64, 74]);
        check(new Board(19).ResearchPreemptiveRescuePoints(1, 0, TimeSpan.FromSeconds(1)).Length == 0,
            "preemptive rescue bitboard is limited to nine lines");

        // リーグ第4局の黒55手目。J4の先回りは盤の向きや色に依存しない。
        int[] leagueOpening = [29, 33, 47, 51, 57, 41, 21, 31, 49, 22, 59, 30, 60, 14, 20, 10, 24, 11, 23, 12, 38, 13, 70, 15, 25, 16, 52, 42, 19, 34, 26, 64, 56, 55, 58, 65, 39, 40, 66, 46, 43, 68, 61, 67, 37, 69, 0, 1, 17, 3, 8, 5, 7, 9];
        for (int reflection = 0; reflection < 8; reflection++)
        for (int color = 1; color <= 2; color++)
        {
            int Map(int point)
            {
                int x = point % 9, y = point / 9;
                if ((reflection & 1) != 0) x = 8 - x;
                if ((reflection & 2) != 0) y = 8 - y;
                if ((reflection & 4) != 0) (x, y) = (y, x);
                return y * 9 + x;
            }

            var board = new Board(9) { EnableResearchContinuation = true };
            for (int ply = 0; ply < leagueOpening.Length; ply++)
            {
                int side = ply % 2 == 0 ? color : 3 - color;
                if (!board.Play(side, Map(leagueOpening[ply])))
                    throw new InvalidOperationException($"illegal league fixture at {ply + 1}");
            }

            string key = board.PositionKey;
            check(board.ResearchPreemptiveRescuePoints(color, Map(18), TimeSpan.FromSeconds(3), largeOnly: true)
                    .SequenceEqual([Map(35)]),
                "three-liberty rescue of the league chain survives reflection and color swap");
            check(board.MoveCount == leagueOpening.Length && board.PositionKey == key,
                "large preemptive proof does not play on the real board");
            if (reflection == 0 && color == 1)
                check(board.Generate(color) == Map(35), "the overfull league tie compares and selects J4");
        }

        void CheckCase(int?[] moves, int color, int baseline, int[] candidates)
        {
            var board = new Board(9);
            for (int ply = 0; ply < moves.Length; ply++)
                if (!board.Play(1 + ply % 2, moves[ply]))
                    throw new InvalidOperationException($"illegal klent fixture at {ply + 1}");

            string key = board.PositionKey;
            int black = board.BlackPrisoners, white = board.WhitePrisoners;
            check(board.ResearchPreemptiveRescuePoints(color, baseline, TimeSpan.FromSeconds(3)).SequenceEqual(candidates),
                "the short capture proof identifies the klent rescue candidates");
            check(board.ResearchPreemptiveRescuePoints(color, baseline, TimeSpan.Zero).Length == 0,
                "zero probe time adds no rescue candidates");

            var deadline = typeof(Board).GetField("generationDeadline",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
            object? prior = deadline.GetValue(null);
            try
            {
                deadline.SetValue(null, (long?)0);
                check(board.ResearchPreemptiveRescuePoints(color, baseline, TimeSpan.FromSeconds(3)).Length == 0,
                    "expired parent cannot be extended by preemptive proof");
                check(Equals(deadline.GetValue(null), (long?)0), "preemptive proof does not change the parent deadline");
            }
            finally { deadline.SetValue(null, prior); }

            var checkOnly = board.ResearchChooseContinuation(color, 7, TimeSpan.Zero, 120,
                includePreemptiveRescues: true);
            check(checkOnly.Chosen == baseline && !checkOnly.AllCompleted,
                "zero continuation budget keeps the original move");
            check(board.PositionKey == key && board.MoveCount == moves.Length
                && board.BlackPrisoners == black && board.WhitePrisoners == white,
                "preemptive proof preserves the board, move count and prisoners");
        }
    }
}
