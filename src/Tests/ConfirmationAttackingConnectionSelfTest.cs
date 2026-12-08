namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         ［攻める石の連絡］自分の石がアタリになる前に連絡する有限捕獲の研究回帰。
///             - CGOS 1710994、1711053、1711088の局面。公式死活の判定には使わない。
///             - 同じ候補が出ても、相手の応手によって捕獲を証明できない例を含む。
///     </pre>
/// </summary>
internal static class ConfirmationAttackingConnectionSelfTest
{
    private sealed record Fixture(int Game, int AttackPly, int Defender, int?[] History,
        int[] LaterCaptured, int Connection, bool ExpectedCapture);

    private static readonly Fixture[] Fixtures =
    [
        new(1710994, 71, 2,
            [
                40, 29, 47, 33, 22, 51, 37, 59, 28, 20, 15, 23,
                14, 24, 25, 38, 10, 21, 31, 42, 39, 56, 55, 58,
                57, 65, 66, 19, 18, 12, 4, 34, 78, 60, 16, 49,
                48, 41, 70, 61, 79, 64, 63, 73, 35, 67, 75, 69,
                76, 45, 44, 54, 77, 46, 3, 62, 27, 53, 43, 72,
                9, 8, 7, 36, 11, 71, 80, 32, 68, 74,
            ],
            [23, 24, 32, 33, 34, 41, 42, 49, 51, 53, 58, 59, 60, 61, 62, 67, 69, 71], 26, false),
        new(1710994, 73, 2,
            [
                40, 29, 47, 33, 22, 51, 37, 59, 28, 20, 15, 23,
                14, 24, 25, 38, 10, 21, 31, 42, 39, 56, 55, 58,
                57, 65, 66, 19, 18, 12, 4, 34, 78, 60, 16, 49,
                48, 41, 70, 61, 79, 64, 63, 73, 35, 67, 75, 69,
                76, 45, 44, 54, 77, 46, 3, 62, 27, 53, 43, 72,
                9, 8, 7, 36, 11, 71, 80, 32, 68, 74, 13, 1,
            ],
            [23, 24, 32, 33, 34, 41, 42, 49, 51, 53, 58, 59, 60, 61, 62, 67, 69, 71], 26, true),
        new(1711053, 76, 1,
            [
                29, 30, 33, 38, 47, 20, 28, 37, 23, 48, 41, 59,
                51, 60, 56, 54, 31, 12, 57, 58, 64, 40, 22, 21,
                43, 6, 24, 61, 13, 4, 19, 10, 15, 5, 68, 67,
                16, 52, 69, 50, 42, 7, 70, 77, 0, 44, 1, 35,
                9, 27, 11, 3, 2, 36, 17, 55, 46, 45, 65, 66,
                8, 26, 78, 62, 76, 63, 71, 75, 73, 72, null, 34,
                14, 39, 77,
            ],
            [8, 13, 14, 15, 16, 17, 22, 23, 24, 31, 33, 41, 42, 43, 51], 53, false),
        new(1711053, 78, 1,
            [
                29, 30, 33, 38, 47, 20, 28, 37, 23, 48, 41, 59,
                51, 60, 56, 54, 31, 12, 57, 58, 64, 40, 22, 21,
                43, 6, 24, 61, 13, 4, 19, 10, 15, 5, 68, 67,
                16, 52, 69, 50, 42, 7, 70, 77, 0, 44, 1, 35,
                9, 27, 11, 3, 2, 36, 17, 55, 46, 45, 65, 66,
                8, 26, 78, 62, 76, 63, 71, 75, 73, 72, null, 34,
                14, 39, 77, 74, 56,
            ],
            [8, 13, 14, 15, 16, 17, 22, 23, 24, 31, 33, 41, 42, 43, 51], 53, true),
        new(1711088, 73, 2,
            [
                41, 29, 22, 33, 39, 57, 11, 59, 38, 49, 42, 21,
                30, 32, 40, 20, 12, 10, 34, 15, 14, 24, 28, 19,
                37, 52, 43, 46, 60, 61, 51, 69, 56, 66, 55, 65,
                64, 68, 53, 70, 74, 50, 75, 67, 62, 16, 71, 0,
                79, 1, 80, 18, 78, 2, 13, 3, 27, 4, 5, 7,
                25, 17, 31, 72, 45, 63, 73, 26, 35, 76, 48, 23,
            ],
            [49, 50, 52, 57, 59, 61, 65, 66, 67, 68, 69, 70, 76], 44, true),
    ];

    internal static void Run(Action<bool, string> check)
    {
        CheckReviewCommand(check);
        CheckNodeLimit(check);
        foreach (var fixture in Fixtures)
        foreach (int symmetry in Enumerable.Range(0, 8))
        foreach (bool flip in new[] { false, true })
        {
            int Map(int point)
            {
                int x = point % 9, y = point / 9;
                if ((symmetry & 1) != 0) x = 8 - x;
                if ((symmetry & 2) != 0) y = 8 - y;
                if ((symmetry & 4) != 0) (x, y) = (y, x);
                return x + 9 * y;
            }

            var board = new Board(9);
            for (int index = 0; index < fixture.History.Length; index++)
            {
                int color = index % 2 + 1;
                int? point = fixture.History[index] is int p ? Map(p) : null;
                check(board.Play(flip ? 3 - color : color, point), "connection fixture move legal");
            }

            int defender = flip ? 3 - fixture.Defender : fixture.Defender;
            int[] target = fixture.LaterCaptured.Select(Map).Where(p => board.At(p % 9, p / 9) == defender).ToArray();
            int[] liberties = target.SelectMany(p => new[] { p % 9 > 0 ? p - 1 : -1,
                p % 9 < 8 ? p + 1 : -1, p - 9, p + 9 })
                .Where(p => p is >= 0 and < 81 && board.At(p % 9, p / 9) == 0).Distinct().ToArray();
            string label = $"connection {fixture.Game}/{fixture.AttackPly}/{symmetry}/{defender}";
            check(board.ResearchAttackingConnections(target, defender, liberties).Contains(Map(fixture.Connection)), label + " candidate");

            var state = ConfirmationKoObservation.FromPositionWithoutKoHistory(board);
            var original = (board.PositionKey, board.MoveCount, board.BlackPrisoners, board.WhitePrisoners, board.ConsecutivePasses);
            var duration = TimeSpan.FromSeconds(2);
            check(board.ResearchProbeTrackedCapture(state, target, defender, 3 - defender, 5, 25000, duration,
                includeApproachAttacks: true).CaptureWithinBound == false, label + " adjacent only");
            check(board.ResearchProbeTrackedCapture(state, target, defender, 3 - defender, 5, 25000, duration,
                includeApproachAttacks: true, includeAttackingConnections: true).CaptureWithinBound == fixture.ExpectedCapture, label + " bounded result");
            check(board.ResearchProbeTrackedCapture(state, target, defender, 3 - defender, 5, 1, duration,
                includeApproachAttacks: true, includeAttackingConnections: true).CaptureWithinBound is null, label + " exhausted budget");
            // 1711088の72手後で打ち切った仮想終局。防御側に初手を渡しても有限捕獲が成立する。
            if (fixture.Game == 1711088)
            {
                check(board.ResearchProbeTrackedCapture(state, target, defender, defender, 6, 25000, duration,
                    includeApproachAttacks: true).CaptureWithinBound == false, label + " defender first, adjacent only");
                check(board.ResearchProbeTrackedCapture(state, target, defender, defender, 6, 25000, duration,
                    includeApproachAttacks: true, includeAttackingConnections: true).CaptureWithinBound == true, label + " defender first, bounded capture");
                check(board.ResearchProbeTrackedCapture(state, target, defender, defender, 6, 1, duration,
                    includeApproachAttacks: true, includeAttackingConnections: true).CaptureWithinBound is null, label + " defender first, exhausted budget");
            }
            check(original == (board.PositionKey, board.MoveCount, board.BlackPrisoners, board.WhitePrisoners, board.ConsecutivePasses), label + " original unchanged");
        }
    }
    private static void CheckNodeLimit(Action<bool, string> check)
    {
        var board = new Board(9);
        const int e5 = 40;
        check(board.Play(1, e5) && board.Play(2, 31) && board.Play(2, 39),
            "confirmation node limit fixture moves legal");

        var state = ConfirmationKoObservation.FromPositionWithoutKoHistory(board);
        var budget = TimeSpan.FromSeconds(2);
        var incomplete = board.ResearchProbeTrackedCapture(state, [e5], 1, 2, 1, 7, budget,
            includeApproachAttacks: true, includeAttackingConnections: true);
        var complete = board.ResearchProbeTrackedCapture(state, [e5], 1, 2, 1, 8, budget,
            includeApproachAttacks: true, includeAttackingConnections: true);
        check(incomplete.CaptureWithinBound is null && incomplete.Nodes == 7,
            "confirmation probe is unresolved when one branch remains");
        check(complete.CaptureWithinBound == false && complete.Nodes == 8,
            "confirmation probe keeps negative result when the last node uses the budget");
    }

    private static void CheckReviewCommand(Action<bool, string> check)
    {
        var fixture = Fixtures.Single(item => item.Game == 1711088);
        const string columns = "ABCDEFGHJ";
        var commands = new List<string> { "1 known_command kfw-research-final-review",
            "2 kfw-research-final-review japanese", "boardsize 9", "komi 7" };
        for (int turn = 0; turn < fixture.History.Length; turn++)
        {
            string color = turn % 2 == 0 ? "b" : "w";
            string point = fixture.History[turn] is int p ? $"{columns[p % 9]}{p / 9 + 1}" : "pass";
            commands.Add($"play {color} {point}");
        }

        commands.AddRange(["play b pass", "play w pass", "3 kfw-final-review japanese",
            "4 kfw-research-final-review japanese", "5 kfw-research-final-review chinese",
            "6 kfw-research-final-review invalid", "7 final_score", "quit"]);
        using var input = new StringReader(string.Join("\n", commands));
        using var output = new StringWriter();
        new GtpEngine().Run(input, output);
        var lines = output.ToString().Split('\n');
        check(lines.Contains("=1 true") && lines.Contains("?2 game not finished; pass twice"),
            "research review advertises support and requires two passes");
        check(lines.Contains("?6 use japanese or chinese") && lines.Contains("=7 W+8"),
            "research review rejects invalid rules and preserves provisional score");

        using var ordinary = ReadResponse("=3 ");
        using var research = ReadResponse("=4 ");
        using var area = ReadResponse("=5 ");
        var regular = ordinary.RootElement;
        var annotated = research.RootElement;
        check(!regular.TryGetProperty("BoundedConnectionCaptures", out _)
              && !area.RootElement.TryGetProperty("BoundedConnectionCaptures", out _),
            "normal review and area review omit capture reference information");
        var evidence = annotated.GetProperty("BoundedConnectionCaptures");
        check(evidence.GetArrayLength() == 1 && evidence[0].GetProperty("Stones").GetArrayLength() == 13
              && evidence[0].GetProperty("ConnectionCandidates")[0].GetInt32() == 44,
            "research review shows the checked capture and J5 as a candidate");
        check(annotated.GetProperty("OfficialResult").ValueKind == System.Text.Json.JsonValueKind.Null
              && annotated.GetProperty("ConfirmedDeadStones").GetInt32() == 0
              && !annotated.GetProperty("DeadStonesRemoved").GetBoolean()
              && annotated.GetProperty("ProvisionalResult").GetString() == regular.GetProperty("ProvisionalResult").GetString(),
            "capture reference does not remove stones or award an official result");

        System.Text.Json.JsonDocument ReadResponse(string prefix) =>
            System.Text.Json.JsonDocument.Parse(lines.Single(line => line.StartsWith(prefix, StringComparison.Ordinal))[prefix.Length..]);
    }

}
