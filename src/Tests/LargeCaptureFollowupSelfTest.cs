namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         ［大石の取り］連絡を選んだあと、アタリと取りまで通常の着手生成で続ける。
///         CGOSの実戦局面を開始点とし、相手の応手は検討用に固定する。
///     </pre>
/// </summary>
internal static class LargeCaptureFollowupSelfTest
{
    private sealed record Fixture(int Game, int Attacker, int?[] History, int?[] Variation, int Captures);

    private static readonly Fixture[] Fixtures =
    [
        new(1711019, 1,
            [
                41, 29, 22, 33, 39, 57, 11, 59, 38, 49, 42, 21,
                30, 32, 40, 20, 12, 10, 34, 15, 14, 24, 28, 19,
                37, 52, 43, 46, 60, 61, 51, 69, 56, 66, 55, 65,
                64, 68, 53, 70, 74, 50, 75, 67, 62, 16, 71, 0,
                79, 1, 80, 18, 78, 2, 13, 3, 27, 4, 5, 7,
                25, 17, 31, 72, 45, 63, 73, 26, 35, 76, 48, 23,
            ],
            [44, null, 77, null, 58], 13),
        new(1711053, 2,
            [
                29, 30, 33, 38, 47, 20, 28, 37, 23, 48, 41, 59,
                51, 60, 56, 54, 31, 12, 57, 58, 64, 40, 22, 21,
                43, 6, 24, 61, 13, 4, 19, 10, 15, 5, 68, 67,
                16, 52, 69, 50, 42, 7, 70, 77, 0, 44, 1, 35,
                9, 27, 11, 3, 2, 36, 17, 55, 46, 45, 65, 66,
                8, 26, 78, 62, 76, 63, 71, 75, 73, 72, null, 34,
                14, 39, 77, 74, 56,
            ],
            [53, 47, 25, 65, 32], 15),
    ];

    internal static void Run(Action<bool, string> check)
    {
        CheckGnugoCountercaptures(check);
        foreach (var fixture in Fixtures)
        {
            var board = new Board(9);
            for (int i = 0; i < fixture.History.Length; i++)
                check(board.Play(i % 2 + 1, fixture.History[i]), $"followup {fixture.Game} history {i+1}");

            int Captures() => fixture.Attacker == 1 ? board.BlackPrisoners : board.WhitePrisoners;
            int before = Captures();
            for (int i = 0; i < fixture.Variation.Length; i++)
            {
                int beforeMove = board.MoveCount;
                if (i % 2 == 0)
                {
                    check(board.Generate(fixture.Attacker) == fixture.Variation[i] && !board.LastGenerationTimedOut,
                        $"followup {fixture.Game} attack {i+1}");
                }
                else check(board.Play(3 - fixture.Attacker, fixture.Variation[i]),
                    $"followup {fixture.Game} defense {i+1}");
                check(board.MoveCount == beforeMove + 1, $"followup {fixture.Game} single move");
            }
            check(Captures() - before == fixture.Captures, $"followup {fixture.Game} target captured");
        }
    }


    private static void CheckGnugoCountercaptures(Action<bool, string> check)
    {
        // CGOS第1711305局。白17石の呼吸点F5・J6は黒の自殺手。
        // F5は黒５石の最後の呼吸点でもあるため、白からは取りになる。
        const int F5 = 41, J6 = 53;
        int?[] moves =
        [
            29, 32, 47, 50, 39, 21, 57, 67, 20, 31, 58, 59,
            23, 14, 42, 24, 33, 52, 51, 60, 10, 66, 56, 65,
            38, 55, 49, 46, 70, 61, 16, 25, 34, 12, 69, 68,
            37, 11, 15, 22, 19, 1, 4, 35, 3, 2, 5, 40,
            6, 64, 13, 23, 8, 26, 9, 36, 80, 27, 0, 28,
            79, 77, 72, 73, 30, 45, 43, 44, 71, 62, 75, 63,
            null, 17, null, 74, null, 76, null, 78, 70, 79, null, 71,
            null, 69,
        ];
        int[] roots = [75, 77, 79, 81, 83, 85, 87];
        var board = new Board(9);
        for (int i = 0; i < moves.Length; i++)
        {
            int ply = i + 1;
            check(board.Play(i % 2 + 1, moves[i]), $"followup 1711305 history {ply}");
            if (ply == 44) CheckEarlyCounterAtari(board, check);
            if (!roots.Contains(ply + 1)) continue;

            var position = board.PositionKey;
            check(!board.Play(1, F5) && !board.Play(1, J6) && board.PositionKey == position,
                $"followup 1711305 both apparent attacks are illegal at {ply + 1}");

            var attack = board.ResearchClone();
            int? selected = attack.Generate(1);
            var replay = board.ResearchClone();
            check(selected != F5 && selected != J6 && replay.Play(1, selected)
                && replay.PositionKey == attack.PositionKey && attack.MoveCount == ply + 1,
                $"followup 1711305 generation applies a single legal move at {ply + 1}");

            int before = attack.WhitePrisoners;
            check(attack.Play(2, F5) && attack.WhitePrisoners - before == 5,
                $"followup 1711305 white still takes five stones at {ply + 1}");
        }
    }

    private static void CheckEarlyCounterAtari(Board board, Action<bool, string> check)
    {
        // 黒45手J5で白J4をアタリにする。白F5のあと、黒J3でJ4を取って呼吸点を作れる。
        const int J5 = 44, F5 = 41, J3 = 26, J4 = 35;
        string position = board.PositionKey;
        check(board.TwoLibertyRescuePoints(1).Contains(J5) && board.PositionKey == position,
            "followup 1711305 counter-atari J5 is a rescue candidate on the original position");

        var line = board.ResearchClone();
        check(line.Generate(1) == J5 && !line.LastGenerationTimedOut && line.Play(2, F5),
            "followup 1711305 plays J5 and accepts the F5 reply");
        int before = line.BlackPrisoners;
        check(line.Play(1, J3) && line.At(J4 % 9, J4 / 9) == 0 && line.BlackPrisoners == before + 1,
            "followup 1711305 J3 captures the separating stone");
    }
}
