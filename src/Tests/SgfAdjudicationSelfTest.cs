namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal static class SgfAdjudicationSelfTest
{
    internal static void Run(Action<bool, string> check)
    {
        const string game = "(;FF[4]GM[1]SZ[3:4]AB[ac][bb]AW[bc]C[escaped\\] bracket];B[cc](;W[ab];B[bd])(;W[aa]))";
        var (initial, width, height, firstPly) = SgfAdjudication.Position(game, 0);
        check(width == 3 && height == 4 && firstPly == 0 && initial.At(1, 2) == 2 && initial.At(2, 2) == 0,
            "SGF rectangular initial setup");
        var (final, _, _, lastPly) = SgfAdjudication.Position(game, null);
        check(lastPly == 3 && final.At(1, 2) == 0 && final.At(1, 3) == 1
            && final.At(0, 1) == 2 && final.At(0, 0) == 0 && final.BlackPrisoners == 1,
            "SGF rectangular capture and first variation");
        check(final.Adjudicate(TimeSpan.FromMilliseconds(100)).Groups.Sum(group => group.Stones.Length) == 5,
            "SGF rectangular adjudication covers all stones");

        const string review = "(;SZ[5:3]AB[aa:ea][ab][cb][eb][ac:ec])";
        var (twoEyes, _, _, _) = SgfAdjudication.Position(review, 0);
        check(twoEyes.Adjudicate(TimeSpan.Zero).Groups.Single().Status == "AliveByTwoEyes",
            "SGF compressed setup, rectangular two eyes");

        const string scored = "(;SZ[9]AB[aa];W[cc];B[];W[tt];AE[cc])";
        var (beforeRemoval, _, _, _) = SgfAdjudication.Position(scored, null);
        check(beforeRemoval.At(2, 2) == 2 && beforeRemoval.ConsecutivePasses == 2,
            "SGF last move before recorded scoring edits");

        // Published local-league game, 2026-12-13, after White 92.
        const string enclosedEndgame = "(;GM[1]SZ[9]RU[Chinese]"
            + ";B[ai];W[gf];B[ge];W[cd];B[cg];W[gd];B[be];W[fg];B[ib];W[dc];B[gc];W[ed];B[hd];W[fd];B[ba];W[ef];B[ii];W[de]"
            + ";B[ec];W[dg];B[ci];W[fc];B[eb];W[cb];B[he];W[bh];B[ig];W[ch];B[db];W[cc];B[gg];W[ce];B[hh];W[dh];B[eh];W[fh]"
            + ";B[hc];W[bb];B[gh];W[hf];B[eg];W[ee];B[ei];W[cf];B[bg];W[bd];B[bc];W[fb];B[ac];W[bf];B[ag];W[gb];B[ae];W[hb]"
            + ";B[hg];W[bi];B[ah];W[di];B[ie];W[af];B[ff];W[fi];B[if];W[ad];B[cg];W[bg];B[hf];W[ab];B[ga];W[aa];B[be];W[ae]"
            + ";B[eh];W[ca];B[ea];W[da];B[ih];W[fa];B[gf];W[ha];B[db];W[eb];B[id];W[gi];B[ag];W[ah];B[ei];W[eg];B[ei];W[eh]"
            + ";B[ac];W[bc])";
        var (enclosed, _, _, ply) = SgfAdjudication.Position(enclosedEndgame, 92);
        string position = enclosed.PositionKey;
        var analysis = enclosed.AdjudicateSgf(TimeSpan.FromSeconds(1), AdjudicationRules.Chinese);
        check(ply == 92 && analysis.OfficialResult is null
            && analysis.Groups.Single(group => group.Color == 2) is
                { Status: "AliveByTwoEyes", StoneStatus: AdjudicationGroup.AliveStone, Stones.Length: 44 }
            && analysis.Groups.Where(group => group.Color == 1 && group.Status == "CapturableUnderSimpleKo")
                .Select(group => group.Stones.Length).Order().SequenceEqual(new[] { 1, 18 })
            && analysis.Groups.Where(group => group.Color == 1)
                .All(group => group.StoneStatus == AdjudicationGroup.UndeterminedStone),
            "SGF enclosed endgame confirms both black chains can be captured and white has two eyes");
        check(enclosed.Adjudicate(TimeSpan.Zero, rules: AdjudicationRules.Chinese).Groups.Where(group => group.Color == 1)
            .All(group => group.StoneStatus == AdjudicationGroup.InterruptedStone), "time limit reports interrupted stones");

        const string deadInPocket = "(;SZ[5]AW[ba][ca][da][ab:eb][ac][bc][dc][ec][ad][bd][dd][ed][ae:ee]AB[cc])";
        var (pocket, _, _, _) = SgfAdjudication.Position(deadInPocket, 0);
        var pocketReview = pocket.AdjudicateSgf(TimeSpan.FromSeconds(1), AdjudicationRules.Chinese);
        check(pocketReview.Groups.Single(group => group.Color == 1).StoneStatus == AdjudicationGroup.DeadStone
            && pocketReview.Groups.Where(group => group.Color == 2).All(group => group.StoneStatus == AdjudicationGroup.AliveStone),
            "a one-liberty stone is dead when the living wall borders every point of the pocket even after capture");
        var limitedPocket = pocket.Adjudicate(TimeSpan.FromSeconds(1), maxDepth: 1, maxNodes: 1)
            .Groups.Single(group => group.Color == 1);
        check(limitedPocket.Status == "Unknown" && limitedPocket.StoneStatus == AdjudicationGroup.DeadStone
            && limitedPocket.StoneStatusReason?.Contains("二眼の相手連") == true && limitedPocket.Reason.Contains("上限"),
            "bounded capture and static dead stone status have separate reasons");
        const string sixPointPocket = "(;GM[1]SZ[9]AB[da][ea][fa][ga][ha][db][fb][hb][dc][cd][dd][fd][gd][hd][be][de][ee][he][ie][af][bf][df][ef][ff][if][ag][eg][hg][ig][ah][bh][ch][eh][fh][gh][hh][ih][ai][ci][di][ei][hi]AW[aa][ba][ca][bb][cb][ac][cc][ad][bd][ae][ge];W[])";
        var (sixPoint, _, _, _) = SgfAdjudication.Position(sixPointPocket, null);
        var localCapture = sixPoint.AdjudicateSgf(TimeSpan.FromSeconds(2), AdjudicationRules.Japanese);
        check(localCapture.Groups.Single(group => group.Stones.Contains(4 * 9 + 6)) is
            { Status: "CapturableUnderSimpleKo", StoneStatus: AdjudicationGroup.DeadStone }
            && localCapture.OfficialResult is null,
            "CGOS 1715971: the six-point enclosure allows a bounded local capture with global replies");
        check(enclosed.PositionKey == position && enclosed.MoveCount == 92, "SGF enclosed capture review preserves the position");
        var certifiedWall = enclosed.FindLivingEndgameWall(1);
        check(certifiedWall is not null, "enclosed review certifies the white wall");
        int? move = enclosed.Generate(1);
        check(move is null && !enclosed.LastGenerationTimedOut && enclosed.PositionKey == position
            && enclosed.MoveCount == 93 && enclosed.ConsecutivePasses == 1,
            "move generation passes when every pointless extension of the enclosed black chains is capturable");
        check(ReferenceEquals(enclosed.FindLivingEndgameWall(1), certifiedWall), "life certificate survives generation and pass");
        check(enclosed.Play(1, 17 + 9) && ReferenceEquals(enclosed.FindLivingEndgameWall(1), certifiedWall),
            "life certificate is reused after an opposing move outside the eyes");
        if (certifiedWall is not null)
            check(enclosed.Play(2, certifiedWall.FirstEye) && !ReferenceEquals(enclosed.FindLivingEndgameWall(1), certifiedWall),
                "filling a certified eye invalidates its old certificate");

        var (comparison, _, _, _) = SgfAdjudication.Position(enclosedEndgame, 92);
        var certificateBeforeSetup = comparison.FindLivingEndgameWall(1);
        comparison.ApplySgfSetup(new Dictionary<int, int>());
        check(!ReferenceEquals(comparison.FindLivingEndgameWall(1), certificateBeforeSetup), "SGF setup clears retained certificates");
        comparison.AvoidFutileEndgameExtensions = false;
        int? otherMove = comparison.Generate(1);
        check(otherMove is not null && !comparison.LastGenerationTimedOut, "strategy 51 off leaves ordinary endgame move selection available");

        using var data = new StringWriter();
        using var errors = new StringWriter();
        check(SgfAdjudication.Run(["--adjudicate-sgf", "file.sgf", "-1"], data, errors) == 1
            && data.ToString().Length == 0 && errors.ToString().Contains("Invalid ply"),
            "SGF adjudication reports invalid ply on stderr");

        string fixture = Path.GetTempFileName();
        try
        {
            File.WriteAllText(fixture, enclosedEndgame);
            data.GetStringBuilder().Clear();
            errors.GetStringBuilder().Clear();
            int exit = SgfAdjudication.Run(["--adjudicate-sgf", fixture, "last", "chinese", "--timeout", "0"], data, errors);
            using var timed = System.Text.Json.JsonDocument.Parse(data.ToString());
            var result = timed.RootElement;
            var locations = result.GetProperty("Locations").EnumerateArray().ToArray();
            check(exit == 0 && errors.ToString().Length == 0 && result.GetProperty("TimedOut").GetBoolean()
                && result.GetProperty("TimeoutSeconds").GetDouble() == 0
                && locations.Any(group => group.GetProperty("StoneStatus").GetString() == AdjudicationGroup.AliveStone)
                && locations.Any(group => group.GetProperty("StoneStatus").GetString() == AdjudicationGroup.InterruptedStone),
                "SGF zero timeout returns confirmed life and interrupted groups in partial JSON");

            data.GetStringBuilder().Clear();
            errors.GetStringBuilder().Clear();
            exit = SgfAdjudication.Run(["--adjudicate-sgf", fixture, "last", "--timeout", "0.25"], data, errors);
            using var fractional = System.Text.Json.JsonDocument.Parse(data.ToString());
            check(exit == 0 && fractional.RootElement.GetProperty("TimeoutSeconds").GetDouble() == 0.25,
                "SGF accepts fractional seconds without an explicit rules argument");

            string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            try
            {
                data.GetStringBuilder().Clear();
                errors.GetStringBuilder().Clear();
                string[] args = ["--adjudicate-sgf", fixture, "last", "--timeout", "0,10.0,30.0", "--output-dir", directory];
                exit = SgfAdjudication.Run(args, data, errors);
                using var manifest = System.Text.Json.JsonDocument.Parse(data.ToString());
                string[] files = manifest.RootElement.GetProperty("Files").EnumerateArray()
                    .Select(file => file.GetString()!).ToArray();
                using var start = System.Text.Json.JsonDocument.Parse(File.ReadAllText(files[0]));
                using var middle = System.Text.Json.JsonDocument.Parse(File.ReadAllText(files[1]));
                using var end = System.Text.Json.JsonDocument.Parse(File.ReadAllText(files[2]));
                check(exit == 0 && errors.ToString().Length == 0
                    && files.Select(Path.GetFileName).SequenceEqual(["checkpoint-0s.json", "checkpoint-10s.json", "checkpoint-30s.json"])
                    && !start.RootElement.GetProperty("SearchCompleted").GetBoolean()
                    && start.RootElement.GetProperty("Locations").GetArrayLength() == locations.Length
                    && start.RootElement.GetProperty("Locations").EnumerateArray().All(group =>
                        group.GetProperty("StoneStatus").GetString() == AdjudicationGroup.InterruptedStone),
                    "SGF zero-second checkpoint contains all pending groups without future evidence");
                check(middle.RootElement.GetProperty("SearchCompleted").GetBoolean()
                    && end.RootElement.GetProperty("SearchCompleted").GetBoolean()
                    && !end.RootElement.GetProperty("TimedOut").GetBoolean()
                    && middle.RootElement.GetProperty("Review").GetRawText() == end.RootElement.GetProperty("Review").GetRawText(),
                    "SGF writes the same completed review to later checkpoints");
                data.GetStringBuilder().Clear();
                errors.GetStringBuilder().Clear();
                check(SgfAdjudication.Run(args, data, errors) == 1 && errors.ToString().Contains("already exists"),
                    "SGF checkpoint files are not overwritten");
                args[4] = "10,3";
                errors.GetStringBuilder().Clear();
                check(SgfAdjudication.Run(args, data, errors) == 1 && errors.ToString().Contains("strictly increasing"),
                    "SGF rejects unordered checkpoints");
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    foreach (string file in Directory.EnumerateFiles(directory)) File.Delete(file);
                    Directory.Delete(directory);
                }
            }

            foreach (string invalid in new[] { "NaN", "Infinity", "-0.1", "30.01" })
            {
                data.GetStringBuilder().Clear();
                errors.GetStringBuilder().Clear();
                check(SgfAdjudication.Run(["--adjudicate-sgf", fixture, "last", "--timeout", invalid], data, errors) == 1
                    && data.ToString().Length == 0 && errors.ToString().Contains("Timeout must"), "SGF rejects timeout " + invalid);
            }
        }
        finally { File.Delete(fixture); }
    }
}
