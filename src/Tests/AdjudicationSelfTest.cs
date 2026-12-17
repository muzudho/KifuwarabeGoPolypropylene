namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal static class AdjudicationSelfTest
{
    // 日本棋院第八条の参考図。この検査では公式のセキ指定を採点の入力とする。
    private static void CheckArticleEightTerritory(Action<bool, string> check)
    {
        static Board Setup(string[] rows)
        {
            var board = new Board(19);
            for (int row = 0; row < rows.Length; row++)
            for (int col = 0; col < rows[row].Length; col++)
            {
                char stone = rows[row][col];
                if (stone != '.' && !board.Play(stone == 'x' ? 1 : 2, (18 - row) * 19 + col))
                    throw new InvalidOperationException("invalid Article 8 fixture");
            }
            return board;
        }

        var thirteen = Setup(["o.oxxxo", "ooox.xo", ".xxxxoo", "xxxooo.", "oooo..."]);
        var original = thirteen.PositionKey;
        var local = thirteen.ResearchLocalMutualCapture(345, 342);
        check(local is { BlackEye: 327, WhiteEye: 343, SharedLiberty: 304, Replies.Length: 4 }
              && local.Value.Replies.Select(reply => (reply.FirstColor, reply.FirstPoint, reply.ReplyPoint))
                .SequenceEqual(new[] { (1, 327, 304), (1, 304, 327), (2, 343, 304), (2, 304, 343) }),
            "Article 8 diagram 13 proves four local captures while outside white stones are present");
        check(thirteen.PositionKey == original && thirteen.ResearchLocalMutualCapture(342, 345) is null,
            "local capture checks keep the original board and reject anchors of the wrong color");
        foreach (var rules in new[] { AdjudicationRules.Japanese, AdjudicationRules.Chinese })
        {
            var observed = thirteen.AdjudicateSgf(TimeSpan.FromSeconds(1), rules);
            check(observed.LocalMutualCaptures is [{ BlackEye: 327, WhiteEye: 343, SharedLiberty: 304 } localObservation]
                  && localObservation.Replies.SequenceEqual(local!.Value.Replies),
                "SGF diagnostics report all four local responses in Article 8 diagram 13");
            check(thirteen.Adjudicate(TimeSpan.Zero, rules: rules).LocalMutualCaptures is null,
                "ordinary adjudication does not add local shared-liberty diagnostics");
        }
        var beforeThirteen = thirteen.ScoreTerritory(0);
        var afterThirteen = thirteen.ResearchScoreTerritoryWithSeki(0, [342, 345]);
        check(beforeThirteen.BlackTerritory - afterThirteen.BlackTerritory == 1
              && beforeThirteen.WhiteTerritory - afterThirteen.WhiteTerritory == 1,
            "Article 8 diagram 13 excludes one seki eye each");

        var fifteen = Setup(["ooxx..xo", "oxx.xxxo", "ooxxoooo", "oo.xo...", ".oxxo...",
            "oooox...", ".oxxx...", "oox.....", "xxx....."]);
        check(fifteen.ResearchLocalMutualCapture(344, 342) is null,
            "a shared dame alone does not establish four local mutual captures");
        check(fifteen.AdjudicateSgf(TimeSpan.FromSeconds(1), AdjudicationRules.Japanese).LocalMutualCaptures is null,
            "SGF diagnostics do not report four local captures in Article 8 diagram 15");
        var provisional = fifteen.ScoreTerritory(0);
        var beforeFilling = fifteen.ResearchScoreTerritoryWithSeki(0, [342, 344]);
        check(provisional.BlackTerritory - beforeFilling.BlackTerritory == 3
              && provisional.WhiteTerritory - beforeFilling.WhiteTerritory == 2,
            "Article 8 diagram 15 excludes three black and two white points before dame filling");

        foreach (int color in new[] { 1, 2 })
        {
            var afterFilling = fifteen.ResearchClone();
            check(afterFilling.Play(color, 287) && afterFilling.BlackPrisoners == 0 && afterFilling.WhitePrisoners == 0,
                "the shared dame C16 is legal for either side without capture");
            var scored = afterFilling.ResearchScoreTerritoryWithSeki(0, []);
            check(scored.BlackTerritory - beforeFilling.BlackTerritory == 3
                  && scored.WhiteTerritory - beforeFilling.WhiteTerritory == 2,
                "with the dame filled and the seki marks cleared, both sets of eyes count");
        }
    }

    // CGOS 1711397。左上５石の有限捕獲が、盤の向きで保留になった実戦終局図。
    private static void CheckFuegoAdjacentEdgeLiberties(Action<bool, string> check)
    {
        int[] moves =
        [
            40, 29, 47, 33, 22, 51, 59, 21, 12, 20, 31, 32,
            37, 38, 60, 48, 56, 42, 39, 57, 66, 10, 15, 25,
            52, 67, 58, 34, 16, 19, 14, 70, 61, 64, 65, 55,
            46, 0, 69, 68, 79, 1, 76, 18, 77, 4, 13, 3,
            5, 2, 71, 54, 45, 73, 27, 74, 75, 8, 17, 26,
            7, -1, -1,
        ];
        for (int transform = 0; transform < 8; transform++)
        {
            var board = new Board(9);
            for (int ply = 0; ply < moves.Length; ply++)
            {
                int? move = moves[ply] < 0 ? null : Transform(moves[ply], transform);
                if (!board.Play(1 + ply % 2, move))
                    throw new InvalidOperationException($"invalid Fuego game fixture at ply {ply + 1}");
            }
            string original = board.PositionKey;
            int anchor = Transform(54, transform);
            foreach (var rules in new[] { AdjudicationRules.Japanese, AdjudicationRules.Chinese })
            {
                var review = board.ReviewFinalScore(7, rules, TimeSpan.FromSeconds(2));
                var target = review.LifeAndDeath.Groups.Single(group => group.Stones.Contains(anchor));
                check(target is { Color: 2, Status: "CapturableUnderSimpleKo", Stones.Length: 5, OneAttackCapture: null },
                    $"Fuego five-stone finite capture {rules} symmetry {transform}");
                var wideChain = review.LifeAndDeath.Groups.Single(group => group.Stones.Contains(Transform(25, transform)));
                check(wideChain is { Color: 2, Stones.Length: 7, Status: "Unknown", Nodes: 0 }
                      && !review.LifeAndDeath.BudgetExhausted,
                    $"Fuego wide chain stays unresolved without consuming the capture budget {rules} symmetry {transform}");
                check(review.ProvisionalBlackDifference == (rules == AdjudicationRules.Japanese ? 2 : 3)
                      && review.OfficialResult is null && review.ConfirmedDeadStones == 0 && !review.DeadStonesRemoved,
                    $"Fuego provisional scoring {rules} symmetry {transform}");
            }
            check(board.PositionKey == original, $"Fuego adjudication does not change board symmetry {transform}");
        }

        static int Transform(int point, int transform)
        {
            int x = point % 9;
            int y = point / 9;
            if ((transform & 4) != 0) x = 8 - x;
            for (int turn = 0; turn < (transform & 3); turn++) (x, y) = (8 - y, x);
            return y * 9 + x;
        }
    }

    // 第1712639局から打ち継いだ117手の終局図。F4を含む白六石はD2だけのアタリ。
    private static void CheckGnuGoF4TerminalCapture(Action<bool, string> check)
    {
        int[] moves =
        [
            51, 29, 47, 33, 49, 21, 43, 23, 25, 41, 50, 31,
            15, 56, 57, 38, 46, 60, 69, 59, 61, 68, 70, 65,
            55, 66, 67, 77, 76, 13, 18, 20, 10, 19, 27, 34,
            35, 64, 75, 0, 1, 3, 24, 7, 14, 16, 11, 17,
            26, 2, 39, 12, 9, 80, 6, 63, 30, 73, 54, 53,
            44, -1, 40, 32, 37, -1, 58, -1, 28, -1, 48, 22,
            42, 62, 71, -1, 78, -1, 74, -1, 79, 68, 59, -1,
            77, -1, 52, -1, 5, -1, 4, 20, 21, 32, 8, 23,
            29, 33, 19, 41, 7, 22, 72, 13, 31, 65, 63, 64,
            73, -1, 34, -1, 56, -1, 66, -1, -1,
        ];
        int[] stones = [13, 22, 23, 32, 33, 41];
        for (int transform = 0; transform < 8; transform++)
        for (int attacker = 1; attacker <= 2; attacker++)
        {
            int defender = 3 - attacker;
            var board = new Board(9);
            for (int ply = 0; ply < moves.Length; ply++)
            {
                int? move = moves[ply] < 0 ? null : Transform(moves[ply], transform);
                if (!board.Play(ply % 2 == 0 ? attacker : defender, move))
                    throw new InvalidOperationException($"invalid GNU Go F4 fixture at ply {ply + 1}");
            }

            var original = board.PositionKey;
            int[] expected = stones.Select(point => Transform(point, transform)).Order().ToArray();
            int atari = Transform(12, transform); // D2
            int extensionLiberty = Transform(3, transform); // D1
            double komi = attacker == 1 ? 7 : -7;
            foreach (var rules in new[] { AdjudicationRules.Japanese, AdjudicationRules.Chinese })
            {
                var review = board.ReviewFinalScore(komi, rules, TimeSpan.FromSeconds(2));
                var target = review.LifeAndDeath.Groups.Single(group => group.Stones.Contains(expected[0]));
                check(target.Color == defender && target.Stones.Order().SequenceEqual(expected)
                      && target.Status == "CapturableUnderSimpleKo" && target.OneAttackCapture?.AttackFirstPoint == atari,
                    $"GNU Go F4 six-stone capture {rules} symmetry {transform} attacker {attacker}");
                check(target.OneAttackCapture is { DefenderFirstLegalMoves: 12, DefenderFirstExceptions.Length: 1 }
                      && target.OneAttackCapture.DefenderFirstExceptions[0] == new OneAttackCaptureReply(atari, extensionLiberty),
                    $"GNU Go F4 defender-first reply evidence {rules} symmetry {transform} attacker {attacker}");
                check(review.ProvisionalBlackDifference == (attacker == 1 ? 1 : -1)
                      * (rules == AdjudicationRules.Japanese ? 44 : 59)
                      && review.OfficialResult is null && review.ConfirmedDeadStones == 0 && !review.DeadStonesRemoved,
                    $"GNU Go F4 adjudication keeps provisional score {rules} symmetry {transform} attacker {attacker}");
            }
            check(board.PositionKey == original && board.MoveCount == moves.Length,
                $"GNU Go F4 adjudication keeps board symmetry {transform} attacker {attacker}");

            var extension = board.ResearchClone();
            int before = attacker == 1 ? extension.BlackPrisoners : extension.WhitePrisoners;
            check(extension.Play(defender, atari) && extension.Play(attacker, extensionLiberty)
                  && (attacker == 1 ? extension.BlackPrisoners : extension.WhitePrisoners) - before == 7,
                $"GNU Go F4 D2 extension is captured at D1 symmetry {transform} attacker {attacker}");
        }

        static int Transform(int point, int transform)
        {
            int x = point % 9;
            int y = point / 9;
            if ((transform & 4) != 0) x = 8 - x;
            for (int turn = 0; turn < (transform & 3); turn++) (x, y) = (8 - y, x);
            return y * 9 + x;
        }
    }

    private static void CheckResearchCountercapture(Action<bool, string> check)
    {
        // マヨイ碁戦の終局図。白J19に黒G17と別連を取ってからF12の白連を攻める。
        int[] moves =
        [
            300, 59, 72, 287, 289, 41, 66, 42, 111, 43, 231, 44, 51, 45,
            263, 46, 155, 47, 294, 48, 184, 49, 308, 50, 32, 53, 71, 52,
            33, 54, 34, 73, 92, 78, 249, 97, 318, 110, 129, 91, 89, 116,
            181, 130, 131, 149, 150, 135, 109, 148, 128, 154, 192, 173, 193, 174,
            175, 186, 147, 187, 93, 224, 222, 225, 262, 230, 248, 211, 210, 212,
            213, 250, 229, 268, 305, 281, 280, 282, 283, 301, 320, 302, 303, 321,
            340, 290, 270, 291, 312, 292, 255, 293, 313, 296, 274, 295, 276, 297,
            259, 298, 322, 282, 140, 299, 337, 301, 281, 306, 324, 35, 17, 80,
            123, 81, 138, 82, 172, 83, 152, 84, 105, 85, 31, 86, 106, 87,
            88, 118, 137, 166, 165, 169, 245, 204, 203, 207, 136, 242, 241, 251,
            269, 232, 252, 233, 234, 214, 253, 261, 260, 325, 326, 327, 328, 329,
            346, 330, 331, 333, 332, 334, 335, 336, 317, 339, 30, 338, 319, 4,
            185, 5, 114, 6, 95, 7, 57, 20, 39, 21, 19, 3, 1, 8,
            10, 9, 29, 13, 28, 12, 16, 14, 151, 37, 121, 18, 36, 56,
            153, 75, 223, 243, 205, 94, 113, 107, 126, 119, 120, 170, 189, 176,
            195, 215, 196, 216, 236, 157, 156, 190, 76, 191, 267, 286, 285, 208,
            227, 188, 244, 209, 133, 228, 344, 247, 101, 254, 235, 257, 277, 256,
            275, 258, 239, 265, 226, 206, 204, 264, 68, 67, 69, 65, 103, 102,
            104, 342, 347, 323, 77, 58, 0, 355, 316, 354, 314, 315, 162, 356,
            115, 96, 353, 352, 351, 134, 38, 360, 359, 145, 144, 146, 167, 127,
            125, 164, 2, 108, 266, 183, 163, 202, 198, 221, 79, 240, 27, 141,
            26, 122, 160, 142, -1, 143, -1, 159, 161, 178, 197, 218, 217, 232,
            201, 220, 98, 117, -1, 251, 99, 100, 139, 60, -1, 22, -1, 24,
            -1, 179, -1, 180, 199, 215, -1, 214, -1, 219, -1, 182, -1, 200,
            177, 124, -1, 158, -1, 104, -1, 106, -1, 125, -1, 161, -1, 194,
            175, 120, 238, 237, 138, 121, 156, 137, -1, 139, -1, 233, -1, 25,
            -1, 40, -1, 171, -1, 76, -1, 95, -1, 114, -1, 133, -1, 152,
            64, 63, 155, 136, 98, 194, -1, 156, 175, 79, 163, 99, 162, 194,
            212, 181, -1, 144, -1, 175, 61, 62, 39, 38, -1, 353, -1, 271,
            -1, 273, -1, 272, -1, 278, -1, 309, -1, 311, -1, 348, -1, 349,
            -1, 357, -1, -1,
        ];
        var board = new Board(19) { EnforceResearchMoveLimit = false };
        for (int ply = 0; ply < moves.Length; ply++)
            if (!board.Play(1 + ply % 2, moves[ply] < 0 ? null : moves[ply]))
                throw new InvalidOperationException($"illegal MayoiGo fixture at ply {ply + 1}");

        string before = board.PositionKey;
        var replies = board.ResearchCountercapture(214, TimeSpan.FromSeconds(3));
        check(replies is { Length: 1 } && replies[0] == new CountercaptureReply(350, 310),
            "MayoiGo F12 capture requires G17 after White J19");
        check(board.PositionKey == before && board.ConsecutivePasses == 2,
            "countercapture research keeps the original finished board");
    }

    // GNU Go戦の検討。二パス後に残った白八石は三つの呼吸点を持つ。
    private static void CheckGnuGoA7TerminalCapture(Action<bool, string> check)
    {
        string[] moves = """
            E5 C4 E3 G4 G6 C6 H5 D7 H4 D3 D4 C3 E2 G3 F7 F5 E6 C5 E8 G5 C8 C7 B1 F3 B7 B2 D1 H2 E4 B5
            D8 H3 F6 H8 H7 G8 J8 F8 F9 B3 A4 D2 C1 F2 J3 F1 E1 G1 J2 H1 F4 A2 B6 A1 A5 A9 B8 A8 B9 J6
            J7 J5 J4 H9 G7 D6 E7 A7 D9 D5 H6 B4 A6 PASS C2 PASS A3 C3 A1 D3 J1 C4 B3 C5 J9 C6 G9 D6
            G2 G3 H1 F3 F1 G4 D2 G5 F2 B4 H2 PASS H3 PASS F5 D5 PASS PASS
            """.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        const string columns = "ABCDEFGHJ";
        int[] target = [20, 21, 28, 29, 38, 39, 47, 48];
        foreach (bool reverse in new[] { false, true })
        {
            var board = new Board(9);
            for (int move = 0; move < moves.Length; move++)
            {
                string vertex = moves[move];
                int color = move % 2 == 0 ? 1 : 2;
                int? point = vertex == "PASS" ? null : (vertex[1] - '1') * 9 + columns.IndexOf(vertex[0]);
                check(board.Play(reverse ? 3 - color : color, point), "A7 comparison game replays legally");
            }

            string before = board.PositionKey;
            int blackPrisoners = board.BlackPrisoners, whitePrisoners = board.WhitePrisoners;
            foreach (var rule in new[] { AdjudicationRules.Japanese, AdjudicationRules.Chinese })
            {
                var review = board.ReviewFinalScore(reverse ? -7 : 7, rule, TimeSpan.FromSeconds(2));
                var group = review.LifeAndDeath.Groups.Single(group => group.Stones.SequenceEqual(target));
                double expected = rule == AdjudicationRules.Japanese ? 51 : 55;
                check(group.Color == (reverse ? 1 : 2) && group.Status == "CapturableUnderSimpleKo"
                    && group.OneAttackCapture is null && group.Nodes <= 4000,
                    "three-attack terminal proof includes both starting players");
                check(review.ProvisionalBlackDifference == (reverse ? -expected : expected)
                    && review.OfficialResult is null && !review.DeadStonesRemoved && review.ConfirmedDeadStones == 0,
                    "A7 capture evidence leaves provisional score and official result unchanged");
            }
            check(board.PositionKey == before && board.MoveCount == moves.Length && board.ConsecutivePasses == 2
                && board.BlackPrisoners == blackPrisoners && board.WhitePrisoners == whitePrisoners,
                "A7 terminal review preserves the original game");
        }
    }

    public static void Run(Action<bool, string> check)
    {
        CheckArticleEightTerritory(check);
        CheckFuegoAdjacentEdgeLiberties(check);
        CheckGnuGoF4TerminalCapture(check);
        CheckGnuGoA7TerminalCapture(check);
        ThreeLibertyFinalReviewSelfTest.Run(check);
        SharedLibertiesAdjudicationSelfTest.Run(check);
        CheckResearchCountercapture(check);
        foreach (int own in new[] { 1, 2 })
        {
            // 下辺に二眼。A1とC1が眼、同じ連が両方を囲む。
            var alive = new Board(5);
            foreach (int p in new[] { 1, 5, 6, 7, 3, 8 }) check(alive.Play(own, p), "adjudication alive setup");
            string key = alive.PositionKey; int count = alive.MoveCount;
            var report = alive.Adjudicate(TimeSpan.FromMilliseconds(100));
            check(report.Groups.Single().Status == "AliveByTwoEyes", "adjudication two eyes both colors");
            check(alive.PositionKey == key && alive.MoveCount == count, "adjudication preserves original");
            check(report.OfficialResult is null && report.RequiresAgreement, "adjudication never claims official result");
        }
        // A1の一石をB1/A2/B2が囲む。最後の呼吸点へ逃げても取られる。
        var dead = new Board(3);
        check(dead.Play(1, 0) && dead.Play(2, 1) && dead.Play(2, 4), "adjudication capture setup");
        string before = dead.PositionKey;
        var proof = dead.Adjudicate(TimeSpan.FromSeconds(1), 5, 10000);
        check(proof.Groups.Single(g => g.Color == 1).Status == "CapturableUnderSimpleKo", "adjudication forced capture both turns");
        check(dead.PositionKey == before && dead.BlackPrisoners == 0 && dead.WhitePrisoners == 0, "adjudication preserves prisoners");
        var unknown = new Board(5); unknown.Play(1, 12);
        check(unknown.Adjudicate(TimeSpan.Zero).Groups.Single().Status == "Unknown", "adjudication zero budget unknown");
        check(unknown.Adjudicate(TimeSpan.FromSeconds(1), 1, 1).BudgetExhausted, "adjudication node cap");
        var chinese = unknown.Adjudicate(TimeSpan.Zero, rules: AdjudicationRules.Chinese);
        check(chinese.Rules == "Chinese" && !chinese.RuleSpecificLifeAndSekiComplete, "adjudication explicit rule and incomplete seki");
        // 単純コウの即時取り返しは無条件の死石証拠にしない。
        var ko = new Board(5);
        foreach (int q in new[] { 12, 6, 8, 2 }) check(ko.Play(2, q), "adjudication ko white setup");
        foreach (int q in new[] { 11, 13, 17, 7 }) check(ko.Play(1, q), "adjudication ko black setup");
        var koReport = ko.Adjudicate(TimeSpan.FromSeconds(1), 1);
        var koGroup = koReport.Groups.Single(g => g.Stones.Contains(7));
        check(koGroup.Status == "Unknown" && koGroup.Reason.Contains("コウ"), "adjudication ko stays unresolved");
        using var input = new StringReader("boardsize 5\nkfw-adjudicate japanese\nplay b pass\nplay w pass\nkfw-adjudicate japanese\nkfw-adjudicate chinese\nkfw-adjudicate invalid\nquit\n");
        using var output = new StringWriter();
        new GtpEngine().Run(input, output);
        string exchange = output.ToString();
        check(exchange.Contains("? game not finished"), "adjudication GTP requires two passes");
        check(exchange.Contains("\"Rules\":\"Japanese\"") && exchange.Contains("\"Rules\":\"Chinese\""), "adjudication GTP explicit rules");
        check(exchange.Contains("? use japanese or chinese"), "adjudication GTP rejects unknown rule");
        dead.Play(1, null); dead.Play(2, null);
        var review = dead.ReviewFinalScore(0.5, AdjudicationRules.Japanese, TimeSpan.FromMilliseconds(200));
        check(review.OfficialResult is null && !review.DeadStonesRemoved && review.ConfirmedDeadStones == 0, "review does not promote capture to dead");
        check(review.ProvisionalBlackDifference == dead.ScoreTerritory(0.5).Difference, "review uses original prisoners");
        check(dead.ConsecutivePasses == 2 && dead.PositionKey == before, "review preserves final board");
        var chineseReview = dead.ReviewFinalScore(0.5, AdjudicationRules.Chinese, TimeSpan.Zero);
        check(chineseReview.ProvisionalBlackDifference == dead.Score(0.5).Difference, "review distinguishes area scoring");
        // ４路全盤の一眼ずつと共有点。色別の仮得点は差だけでなく内訳も比較する。
        foreach (bool swap in new[] { false, true })
        foreach (bool captured in new[] { false, true })
        {
            var sharedEye = new Board(4);
            // A1 に相手の石を先置きし、B1・A2 で取る。終局図を変えずにアゲハマだけを変える。
            if (captured)
                check(sharedEye.Play(swap ? 1 : 2, 0), "A1 before surrounding it");
            int blackLost = captured && swap ? 1 : 0;
            int whiteLost = captured && !swap ? 1 : 0;
            for (int p = 0; p < 16; p++)
            {
                if (p is 0 or 2 or 10) continue;
                int side = p is 1 or 4 or 5 ? 1 : 2;
                check(sharedEye.Play(swap ? 3 - side : side, p), "closed mutual capture fixture legal");
            }
            string boardBefore = sharedEye.PositionKey;
            check(sharedEye.Play(1, null) && sharedEye.Play(2, null), "closed mutual capture fixture ends");
            var japanese = sharedEye.ReviewFinalScore(6.5, AdjudicationRules.Japanese, TimeSpan.FromSeconds(1));
            var area = sharedEye.ReviewFinalScore(0, AdjudicationRules.Chinese, TimeSpan.FromSeconds(1));
            check(japanese.LifeAndDeath.ClosedMutualCapture is { SharedLiberty: 2, Replies.Length: 4 },
                "closed mutual capture has four immediate reply proofs");
            check(japanese.ScoreIfBothGroupsAreInMutualLife is
                    { BlackEyePoints: 0, WhiteEyePoints: 0, SharedPointsEach: 0 } jp
                  && jp.BlackPoints == -blackLost && jp.WhitePoints == 6.5 - whiteLost,
                "Japanese seki excludes eyes and deducts each captured stone from its owner");
            check(area.ScoreIfBothGroupsAreInMutualLife is { BlackEyePoints: 1, WhiteEyePoints: 1, SharedPointsEach: 0.5 }
                  && area.ScoreIfBothGroupsAreInMutualLife.BlackPoints == (swap ? 11.5 : 4.5)
                  && area.ScoreIfBothGroupsAreInMutualLife.WhitePoints == (swap ? 4.5 : 11.5),
                "Chinese hypothesis counts each eye and splits the shared point");
            check(japanese.OfficialResult is null && area.OfficialResult is null && sharedEye.PositionKey == boardBefore
                  && sharedEye.ConsecutivePasses == 2 && sharedEye.BlackPrisoners == whiteLost && sharedEye.WhitePrisoners == blackLost,
                "mutual capture observations do not change the final board or declare a result");
        }
        check(review.ScoreIfBothGroupsAreInMutualLife is null && review.LifeAndDeath.ClosedMutualCapture is null,
            "ordinary capture proof does not imply mutual life");

        // 第1713508局のB5分岐。白の二連が残った状態で終局した。
        string[] unsettledEnding =
        [
            ".xxx...x.", "...xxxxxx", ".x.x.ox.x", ".xxxxoooo", "xxoxxxxxo",
            "x.ooxx.x.", "xx..x..xx", "xxxxxxxxx", "...xx.xx.",
        ];
        foreach (bool flip in new[] { false, true })
        {
            var enclosure = new Board(9);
            int Color(int color) => flip ? 3 - color : color;
            for (int color = 1; color <= 2; color++)
            {
                for (int y = 0; y < 9; y++)
                for (int x = 0; x < 9; x++)
                    if (unsettledEnding[y][x] == (color == 1 ? 'x' : 'o'))
                        check(enclosure.Play(Color(color), (8 - y) * 9 + x), "enclosure replay setup legal");
            }
            var singleEye = enclosure.ResearchClone();
            check(singleEye.Play(Color(1), 5) && singleEye.Play(Color(1), 8), "outside-eye negative setup");
            check(singleEye.Play(1, null) && singleEye.Play(2, null), "outside-eye negative ends");
            check(singleEye.ResearchReviewEnclosedScore(0, TimeSpan.FromSeconds(1)) is null,
                "a one-eye enclosure is left without a correction");

            check(enclosure.ResearchReviewEnclosedScore(0, TimeSpan.FromSeconds(1)) is null,
                "enclosure score requires two passes");
            check(enclosure.Play(1, null) && enclosure.Play(2, null), "enclosure replay ends");
            var unchanged = enclosure.ScoreTerritory(0);
            string original = enclosure.PositionKey;
            var corrected = enclosure.ResearchReviewEnclosedScore(0, TimeSpan.FromSeconds(1));
            check(corrected is not null && corrected.Captures.Length == 2
                && corrected.Captures.Sum(capture => capture.Stones.Length) == 9
                && corrected.Captures.All(capture => capture.Color == Color(2) && capture.OutsideEyes.Length == 3)
                && corrected.BlackDifference - unchanged.Difference == (flip ? -24 : 24),
                "enclosure hypothesis removes only the nine enclosed stones");
            check(enclosure.PositionKey == original && enclosure.ScoreTerritory(0) == unchanged
                && enclosure.ConsecutivePasses == 2, "enclosure analysis preserves the board and prisoners");
        }

        // 第1713480局の検討分岐。白C4は壁の内側にあり、外壁と連結していない。
        string[] innerWallStoneEnding =
        [
            ".o.oooooo", "ooooo.o.o", "o...ooooo", "oooo.oo.o", "o.xxooooo",
            "o.oxo..o.", "oo..o..oo", "oooooo..o", "o.o..oo.o",
        ];
        foreach (bool flip in new[] { false, true })
        {
            var enclosure = new Board(9);
            for (int color = 1; color <= 2; color++)
            for (int y = 0; y < 9; y++)
            for (int x = 0; x < 9; x++)
                if (innerWallStoneEnding[y][x] == (color == 1 ? 'x' : 'o'))
                    check(enclosure.Play(flip ? 3 - color : color, (8 - y) * 9 + x),
                        "enclosure with a loose interior wall-colored stone: legal setup");

            check(enclosure.Play(1, null) && enclosure.Play(2, null), "loose interior stone enclosure ends");
            var unchanged = enclosure.ScoreTerritory(0);
            string original = enclosure.PositionKey;
            var corrected = enclosure.ResearchReviewEnclosedScore(0, TimeSpan.FromSeconds(1));
            check(corrected is { Captures.Length: 1 }
                && corrected.Captures[0].Color == (flip ? 2 : 1)
                && corrected.Captures[0].Region.Contains(29) // C4 は探索領域に含めて着手で取られ得る。
                && corrected.Captures[0].Stones.SequenceEqual(new[] { 30, 38, 39 })
                && corrected.BlackDifference - unchanged.Difference == (flip ? 10 : -10),
                "only the three invaders are removed from the enclosure hypothesis");
            check(enclosure.PositionKey == original && enclosure.ScoreTerritory(0) == unchanged
                && enclosure.ConsecutivePasses == 2, "the interior stone and actual prisoners are preserved");
        }

        // 1713672の黒85 F6から実戦と分岐。白86 G6、黒87 F7からの検討手順。
        foreach (bool reverse in new[] { false, true })
        {
            var sample = new Board(9);
            string[] moves = "E5 C4 C6 G4 E3 G6 B5 F7 B4 C3 G2 F3 F2 G3 H3 C5 B2 D3 E4 G5 D5 C7 B7 E7 D7 C8 D8 B3 A3 D2 E1 H4 G9 G7 H2 E6 D6 F5 H8 H7 H9 B8 A8 B9 J4 E8 D9 G8 E9 A6 J5 B6 F9 A7 D1 J7 A4 J6 H5 A9 A2 J1 H1 A5 C2 J8 J9 F4 F8 C9 E2 B1 C1 PASS J2 PASS J3 PASS H6 PASS D4 PASS A1 PASS F6 G6 F7 G5 J7 G7 H7 F4 F5 G4 PASS PASS".Split(' ');
            for (int i = 0; i < moves.Length; i++)
            {
                string move = moves[i];
                int? at = move == "PASS" ? null : "ABCDEFGHJ".IndexOf(move[0]) + (move[1] - '1') * 9;
                int color = i % 2 + 1;
                check(sample.Play(reverse ? 3 - color : color, at), "four liberties replay");
            }
            double komi = reverse ? -7 : 7;
            var fourBase = sample.ScoreTerritory(komi);
            string key = sample.PositionKey;
            var fourReview = sample.ResearchReviewEnclosedScore(komi, TimeSpan.FromSeconds(1));
            check(fourReview is { Captures.Length: 1 }
                && fourReview.Captures[0].Stones.SequenceEqual(new[] { 32, 33, 42, 51, 60 })
                && fourReview.Captures[0].MaxCapturingMoves == 4
                && fourReview.BlackDifference == (reverse ? -44 : 44), "four liberties score hypothesis");
            check(fourBase.Difference == (reverse ? -30 : 30) && sample.ScoreTerritory(komi) == fourBase
                && sample.PositionKey == key && sample.ConsecutivePasses == 2, "preserve original four liberties score");
        }

        // 実戦からの比較手順。B2 の一石を残して双方パス。外壁に全点が接する8点の袋。
        foreach (bool reverse in new[] { false, true })
        {
            var sample = new Board(9);
            string[] moves = "D5 C4 D4 G4 E6 G6 D3 D7 E7 F3 G7 F5 F7 C3 D2 E3 D6 C5 C2 C6 C7 D8 B7 B2 H7 H8 B6 B3 B5 H6 E8 F6 C1 H5 C8 D9 C9 G8 E9 F8 J7 A1 J6 B1 D9 A3 G2 G3 H3 E4 A7 H1 A6 G1 J1 E2 J3 E1 A5 D1 D7 F1 H9 J2 F2 H2 G2 F2 A9 F9 B9 J8 A8 H4 J4 J5 J4 J3 G9 J9 G9 E5 H9 PASS G8 PASS F9 PASS A4 PASS J8 PASS B4 PASS A2 B2 A3 PASS PASS".Split(' ');
            for (int i = 0; i < moves.Length; i++)
            {
                string move = moves[i];
                int? at = move == "PASS" ? null : "ABCDEFGHJ".IndexOf(move[0]) + (move[1] - '1') * 9;
                int color = i % 2 + 1;
                check(sample.Play(reverse ? 3 - color : color, at), "thin pocket replay");
            }
            double komi = reverse ? -7 : 7;
            var originalScore = sample.ScoreTerritory(komi);
            string originalKey = sample.PositionKey;
            var reviewThin = sample.ResearchReviewEnclosedScore(komi, TimeSpan.FromSeconds(1));
            check(reviewThin is { Captures.Length: 1 }
                && reviewThin.Captures[0].Stones.SequenceEqual(new[] { 10 })
                && reviewThin.Captures[0].MaxCapturingMoves == 7
                && reviewThin.BlackDifference == (reverse ? -9 : 9), "thin pocket B2 score hypothesis");
            check(sample.ScoreTerritory(komi) == originalScore && sample.PositionKey == originalKey
                && sample.ConsecutivePasses == 2, "thin pocket does not change game");
        }

        // 第1713800局の白90 J7の直後に双方パスした仮定。11点の中でJ7だけが外壁から離れる。
        // 対照図は同じ連にA1・C4の二眼を持つ。壁から離れた点を二つまで許すと誤認する。
        foreach (bool reverse in new[] { false, true })
        foreach (bool alive in new[] { false, true })
        {
            string[] rows = alive
                ? ["oooooooo.", "ooooooo.o", "ooooooooo", "ooooooooo", "oxxoooooo", "ox.xooooo", "oxxxooooo", "xxooooooo", ".xooooooo"]
                : ["oooxxxxx.", ".oox.x.x.", "o.ox....o", "ooxx.xxx.", "ox.xx.oxx", "xx.xxxo.x", "x...x.xxx", "xxx.xxxxx", "x.xxx..x."];
            var sample = new Board(9);
            for (int c = 1; c <= 2; c++)
            for (int i = 0; i < 81; i++)
                if (rows[8 - i / 9][i % 9] == (c == 1 ? 'x' : 'o'))
                    check(sample.Play(reverse ? 3 - c : c, i), "one interior point fixture");
            check(sample.Play(1, null) && sample.Play(2, null), "one interior point passes");
            var key = sample.PositionKey;
            var beforeScore = sample.ScoreTerritory(7);
            var result = sample.ResearchReviewEnclosedScore(7, TimeSpan.FromSeconds(1));
            if (alive)
                check(result is null, "A1 and C4 are two independent eyes");
            else
                check(result is not null && result.Captures.Any(c => c.Stones.SequenceEqual(new[] { 62 })
                    && c.Region.Length == 11 && c.MaxCapturingMoves <= 10), "J7 in the eleven point pocket");
            check(sample.PositionKey == key && sample.ScoreTerritory(7) == beforeScore,
                "interior point review preserves score and board");
        }

        // 2026年12月2日 GNU Go戦の白110手目パス後の配置。黒もパスしたと仮定する。
        // G3・G4の二石が伸びても、黒は外壁に直結する空点を最大六つ埋めれば取れる。
        foreach (bool reverse in new[] { false, true })
        {
            var sample = new Board(9);
            string[] rows = [".xx.xxx.x", ".xxxx...x", "xxx.xxxxx", "xx.xxxxx.", "xx.xx.xx.", "xxxxxxoxx", "xx.xx.o.x", "..x.xxx.x", ".xxxx...x"];
            for (int c = 1; c <= 2; c++)
            for (int i = 0; i < 81; i++)
                if (rows[8 - i / 9][i % 9] == (c == 1 ? 'x' : 'o'))
                    check(sample.Play(reverse ? 3 - c : c, i), "two-stone pocket setup");
            check(sample.Play(1, null) && sample.Play(2, null), "two-stone pocket passes");
            var pocketKey = sample.PositionKey;
            var pocketBefore = sample.ScoreTerritory(0);
            var pocketReview = sample.ResearchReviewEnclosedScore(0, TimeSpan.FromSeconds(1));
            check(pocketReview is { Captures.Length: 1 }
                && pocketReview.Captures[0].Stones.SequenceEqual(new[] { 24, 33 })
                && pocketReview.Captures[0].MaxCapturingMoves == 6
                && pocketReview.BlackDifference == pocketBefore.Difference + (reverse ? -10 : 10),
                "G3 G4 opens eight points and adds two prisoners");
            check(sample.PositionKey == pocketKey && sample.ScoreTerritory(0) == pocketBefore,
                "two-stone pocket review leaves game intact");
        }

        // 第1713722局から分岐した102手の検討図。右下の黒4石はJ1とG1・G2の二つの空所で生きる。
        foreach (bool reverse in new[] { false, true })
        foreach (bool fewer in new[] { false, true })
        {
            var sample = new Board(9);
            string[] rows = ["bbbb...b.", "..bbbbbbb", "..b.bbo.b", "bbbbb.obb", "bbo.bbobo",
                "b.obbbooo", "bbbb.bb.b", "b...bb.bb", ".bbb.b.b."];
            for (int c = 1; c <= 2; c++)
            for (int i = 0; i < 81; i++)
                if (rows[8 - i / 9][i % 9] == (c == 1 ? 'b' : 'o'))
                    check(sample.Play(reverse ? 3 - c : c, i), "side chain setup");
            if (fewer) check(sample.Play(reverse ? 1 : 2, 15), "G2 breaks the lower eye");
            check(sample.Play(1, null) && sample.Play(2, null), "side chain passes");
            var original = sample.PositionKey;
            var score = sample.ScoreTerritory(0);
            var result = sample.ResearchReviewEnclosedScore(0, TimeSpan.FromSeconds(1));
            var target = result?.Captures.SingleOrDefault(c => c.Stones.Contains(42));
            if (fewer)
                check(target is null, "uncertified lower group keeps right side undecided");
            else
                check(target is { Stones.Length: 7, MaxCapturingMoves: 3, StaticBoundaryChains.Length: 2 }
                    && target.StaticBoundaryChains.Any(chain => chain.SequenceEqual(new[] { 7, 16, 17, 26 }))
                    && result!.BlackDifference == (reverse ? -41 : 41), "right seven stones and left two");
            check(sample.PositionKey == original && sample.ScoreTerritory(0) == score
                && sample.ConsecutivePasses == 2, "side chain review keeps board");
        }

        // 1713657の比較局（実戦とは異なる）。別々の白連に囲まれた黒F4・G4。
        foreach (bool reverse in new[] { false, true })
        {
            var sample = new Board(9);
            string[] rows = ["oooo.o.oo", "obbooooo.", "oobbbbooo", "bob.boooo", "bbbbo.ooo",
                "b.bbobb.o", "bbbbo.oo.", "oooboooo.", ".o.oo..oo"];
            for (int c = 1; c <= 2; c++)
            for (int i = 0; i < 81; i++)
                if (rows[8 - i / 9][i % 9] == (c == 1 ? 'b' : 'o'))
                    check(sample.Play(reverse ? 3 - c : c, i), "shared walls setup");
            check(sample.ResearchReviewEnclosedScore(0, TimeSpan.FromSeconds(1)) is null,
                "shared walls require two passes");
            // E9・G9・J8を白で埋めると上の壁の独立生存を確認できない。
            var uncertain = sample.ResearchClone();
            foreach (int at in new[] { 76, 78, 71 })
                check(uncertain.Play(reverse ? 1 : 2, at), "remove supporting regions");
            check(uncertain.Play(1, null) && uncertain.Play(2, null), "uncertain passes");
            check(uncertain.ResearchReviewEnclosedScore(0, TimeSpan.FromSeconds(1)) is null,
                "one uncertified wall prevents the shared hypothesis");
            check(sample.Play(1, null) && sample.Play(2, null), "shared walls passes");
            var sharedBase = sample.ScoreTerritory(0);
            var hypothesis = sample.ResearchReviewEnclosedScore(0, TimeSpan.FromSeconds(1));
            check(hypothesis is { Captures.Length: 1 }
                && hypothesis.Captures[0].Stones.SequenceEqual(new[] {32,33})
                && hypothesis.Captures[0].StaticBoundaryChains?.Length == 2
                && hypothesis.BlackDifference - sharedBase.Difference == (reverse ? 7 : -7)
                && sample.ScoreTerritory(0) == sharedBase, "shared walls hypothesis only");
        }

        // セキの仮指定が離れた連の目を消したり、共有の空点を二重に減算したりしない。
        var mixed = new Board(9);
        foreach (int p in new[] { 1, 9, 10, 11, 3, 12, 7, 16, 17 })
            check(mixed.Play(1, p), "marked seki black setup");
        foreach (int p in new[] { 79, 71, 70, 69, 77, 68 })
            check(mixed.Play(2, p), "marked seki white setup");
        var mixedKey = mixed.PositionKey;
        var baseline = mixed.ScoreTerritory(6.5);
        check(baseline is { BlackTerritory: 3, WhiteTerritory: 2 }, "local eyes coexist with a neutral region");
        check(mixed.ResearchScoreTerritoryWithSeki(6.5, []) == baseline, "no seki marks preserve provisional territory");
        check(mixed.ResearchScoreTerritoryWithSeki(6.5, [1, 9]) is
              { BlackTerritory: 1, WhiteTerritory: 2, Komi: 6.5 }, "multiple anchors in one seki group exclude its eyes only once");
        check(mixed.ResearchScoreTerritoryWithSeki(6.5, [1, 79]) is
              { BlackTerritory: 1, WhiteTerritory: 0, Komi: 6.5 }, "both marked seki groups exclude their eyes");
        check(mixed.PositionKey == mixedKey && mixed.Score(6.5) is { Black: 12, White: 8 },
              "Japanese seki hypothesis leaves the board and the Chinese area score untouched");
        var rejected = false;
        try
        {
            mixed.ResearchScoreTerritoryWithSeki(6.5, [0]);
        }
        catch (ArgumentOutOfRangeException)
        {
            rejected = true;
        }
        check(rejected, "seki anchor must be an occupied point");
        // 日本棋院参考図7-1を上辺から下辺に移した局所形。白A1、黒B1の打って返し。
        // 7-2は黒二石を失った直後に取り返せず、今回の一往復の検査には当てはまらない。
        foreach (bool twoStones in new[] { false, true })
        {
            var replacementBoard = new Board(9);
            foreach (int p in new[] { 1, 18, 19, 20, 11 })
                check(replacementBoard.Play(1, p), "snapback replacement black setup");
            if (twoStones) check(replacementBoard.Play(1, 0), "two-stone reference setup");
            foreach (int p in new[] { 2, 3, 9, 12 })
                check(replacementBoard.Play(2, p), "snapback replacement white setup");
            if (!twoStones) check(replacementBoard.Play(2, 10), "one-stone reference setup");
            check(replacementBoard.Play(1, null) && replacementBoard.Play(2, null), "snapback reference ends");
            string originalReplacement = replacementBoard.PositionKey;
            var result = replacementBoard.ReviewFinalScore(0, AdjudicationRules.Japanese, TimeSpan.FromSeconds(1));
            var replacement = result.LifeAndDeath.Groups.Single(group => group.Stones.Contains(1)).ImmediateReplacement;
            if (twoStones)
            {
                check(replacement is null, "later snapback is outside immediate observation");
                var offer = result.LifeAndDeath.Groups.Single(group => group.Stones.Contains(1)).ReplacementAfterOffer;
                check(offer is { OpponentCapture: 10, OfferedStone: 1, LegalOpponentReplies: 72 }
                      && offer.IfOfferIsCaptured is { OpponentReply: 0, Response: 1 }
                      && offer.IfOfferIsCaptured.RecapturedOpponents.SequenceEqual(new[] { 0, 9, 10 })
                      && offer.IfOpponentPasses is { OpponentReply: null, Response: 0 }
                      && offer.IfOpponentPasses.RecapturedOpponents.SequenceEqual(new[] { 9, 10 }),
                    "B1 handles all legal replies to the offer including capture and pass");
            }
            else
            {
                check(replacement is { OpponentCapture: 0, ReplacementMove: 1, VitalRegions: null }
                      && replacement.RecapturedOpponents.SequenceEqual(new[] { 0, 9, 10 })
                      && replacement.ReplacementLiberties.SequenceEqual(new[] { 0, 10 }),
                    "snapback evidence records the replacement without claiming static life");
                var defenses = replacement?.CertifiedDirectAtariDefenses;
                check(defenses is { Length: 2 }
                      && defenses.Select(defense => defense.OpponentAtari).SequenceEqual(new[] { 0, 10 })
                      && defenses.All(defense => defense.Response == 9 && defense.VitalRegions.Length == 2
                          && defense.VitalRegions[0].SequenceEqual(new[] { 0 })
                          && defense.VitalRegions[1].SequenceEqual(new[] { 10 })),
                    "A2 after either direct atari certifies the replacement through shared eyes");
                var areaReplacement = replacementBoard.ReviewFinalScore(0, AdjudicationRules.Chinese, TimeSpan.FromSeconds(1));
                check(areaReplacement.LifeAndDeath.Groups.All(group => group.ImmediateReplacement is null),
                    "Japanese replacement evidence leaves the Chinese review untouched");
            }
            check(result.OfficialResult is null && replacementBoard.PositionKey == originalReplacement
                  && replacementBoard.ConsecutivePasses == 2 && replacementBoard.BlackPrisoners == 0
                  && replacementBoard.WhitePrisoners == 0, "replacement research preserves the original game");
        }
        // 参考図7-3では５石を取り返すが、直接アタリへの限定応手に静的生存の証拠はない。
        var interior = new Board(9);
        foreach (int p in new[] { 11, 12, 13, 14, 19, 23, 28, 31, 37, 38, 39 })
            check(interior.Play(1, p), "interior replacement black setup");
        foreach (int p in new[] { 15, 20, 21, 24, 29, 30, 32, 40, 41 })
            check(interior.Play(2, p), "interior replacement white setup");
        check(interior.Play(1, null) && interior.Play(2, null), "interior replacement fixture ends");
        var interiorReview = interior.ReviewFinalScore(0, AdjudicationRules.Japanese, TimeSpan.FromSeconds(1));
        var interiorEvidence = interiorReview.LifeAndDeath.Groups.Single(group => group.Stones.Contains(31)).ImmediateReplacement;
        check(interiorEvidence is { OpponentCapture: 22, ReplacementMove: 31, VitalRegions: null,
                    CertifiedDirectAtariDefenses: null }
              && interiorEvidence.RecapturedOpponents.SequenceEqual(new[] { 20, 21, 22, 29, 30 }),
            "interior snapback records capture while direct-atari survival remains unproven");
        var cappedInterior = interior.Adjudicate(TimeSpan.FromSeconds(1), maxNodes: 1);
        check(cappedInterior.BudgetExhausted && cappedInterior.Groups.Single(group => group.Stones.Contains(31))
                  .ImmediateReplacement?.OpponentCapture == 22,
            "a deep-search node cap does not suppress the separate immediate replacement observation");
        // 日本棋院参考図9。下辺へ写した盤で白A2が黒A1を取り、コウ形となる。
        var referenceKo = new Board(9);
        foreach (int p in new[] { 0, 3, 10, 11, 12, 18, 19 })
            check(referenceKo.Play(1, p), "reference nine black setup");
        foreach (int p in new[] { 1, 4, 13, 20, 21, 22, 27, 28, 29 })
            check(referenceKo.Play(2, p), "reference nine white setup");
        var initialKo = referenceKo.Adjudicate(TimeSpan.FromSeconds(1), maxNodes: 1).JapaneseRootKo;
        check(initialKo is { Pairs.Length: 1, RecapturePermissionsKnown: false }
              && initialKo.Pairs[0] == new CurrentKoPair(0, 9), "reference nine reports original occupied and empty points");
        check(referenceKo.Play(2, 9) && referenceKo.WhitePrisoners == 1,
            "reference nine white A2 captures black A1");
        check(referenceKo.Play(1, null) && referenceKo.Play(2, null), "reference nine review ends by two passes");
        string afterKoCapture = referenceKo.PositionKey;
        var jpKoReview = referenceKo.ReviewFinalScore(0, AdjudicationRules.Japanese, TimeSpan.FromSeconds(1));
        var jpKo = jpKoReview.LifeAndDeath.JapaneseRootKo;
        var cnKo = referenceKo.ReviewFinalScore(0, AdjudicationRules.Chinese, TimeSpan.FromSeconds(1)).LifeAndDeath.JapaneseRootKo;
        check(jpKo is { Pairs.Length: 1, RecapturePermissionsKnown: false }
              && jpKo.Pairs[0] == new CurrentKoPair(9, 0), "reference nine reports the reversed pair without claiming recapture history");
        check(cnKo is null && referenceKo.Adjudicate(TimeSpan.Zero).JapaneseRootKo is null,
            "root ko observation respects rule and time budget");
        check(jpKoReview.OfficialResult is null && !jpKoReview.DeadStonesRemoved
              && referenceKo.PositionKey == afterKoCapture && referenceKo.WhitePrisoners == 1
              && referenceKo.ConsecutivePasses == 2, "root ko observation preserves the position and scoring");
        var empty = new Board(5).Adjudicate(TimeSpan.FromMilliseconds(1));
        check(empty.Groups.Length == 0 && empty.OfficialResult is null, "adjudication empty board not a winner");
    }
}
