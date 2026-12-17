namespace KifuwarabeGoPolypropylene.ThinkEngine;
/// <summary>
///     <pre>
///         コウ形の観測と通常着手を区別し、形消失後の保留を勝手に解除しない。
///         ８対称・両色、指定パスの後の消失、形の再出現、コピー元不変を検査する。
///     </pre>
/// </summary>
internal static class ConfirmationKoObservationSelfTest
{
    internal static void Run(Action<bool,string> check)
    {
        RunOrdinaryCaptureProbe(check);
        foreach(int color in new[]{1,2})foreach(int symmetry in Enumerable.Range(0,8))
        {
            int Transform(int p){int x=p%9,y=p/9;if(symmetry>=4)x=8-x;for(int i=0;i<symmetry%4;i++)(x,y)=(8-y,x);return x+9*y;}
            var before=new Board(9);
            foreach(int p in new[]{20,10,12,2})check(before.Play(3-color,Transform(p)),"ko observation enemy fixture");
            foreach(int p in new[]{19,21,29})check(before.Play(color,Transform(p)),"ko observation own fixture");
            var after=before.ResearchClone();check(after.Play(color,Transform(11)),"observation ko capture legal");
            var ko=Board.DetectConfirmationKo(before,after,color,Transform(11));check(ko is not null,"observed pair detected");
            string key=after.PositionKey;int count=after.MoveCount;
            var initialUnknown=ConfirmationKoObservation.FromPositionWithoutKoHistory(after);
            check(initialUnknown.HasUnresolvedLifetime && initialUnknown.Tracks(ko!.Value) && initialUnknown.CanRecapture(3-color,ko.Value) is null,"initial ko geometry without history remains unknown");
            check(after.ResearchDesignatedKoPass(initialUnknown,3-color,ko.Value).Status==ConfirmationTransitionStatus.Unresolved,"designated pass cannot invent missing initial history");
            check(after.ResearchCurrentKoShapes().Contains(ko!.Value),"root shape scan finds known ko");
            check(after.HasCurrentConfirmationKoShape(ko!.Value),"current reversible shape certified");
            check(after.PositionKey==key && after.MoveCount==count,"ko shape observation preserves root");
            var illegal=after.ResearchClone();check(!illegal.Play(3-color,Transform(20)),"ordinary immediate recapture remains illegal");
            string beforeKey=before.PositionKey;int beforeMoves=before.MoveCount;
            var step=before.TryObservedConfirmationMove(new(),color,Transform(11));
            check(step is not null && step.Value.Position.PositionKey==after.PositionKey,"atomic observed capture matches ordinary board");
            check(step!.Value.Observation.CanRecapture(3-color,ko.Value)==false,"atomic capture registers block");
            check(before.PositionKey==beforeKey && before.MoveCount==beforeMoves,"atomic step preserves original board");
            var permission=step.Value.Observation.PassFor(3-color,ko.Value);
            check(step.Value.Position.TryObservedConfirmationMove(permission,3-color,Transform(20)) is null,"observation API never bypasses ordinary ko despite abstract permission");
            var fillStep=step.Value.Position.TryObservedConfirmationMove(step.Value.Observation,color,Transform(20));
            check(fillStep is not null && fillStep.Value.Observation.HasUnresolvedLifetime,"atomic filling always observes disappearing shape");
            check(!step.Value.Observation.HasUnresolvedLifetime,"atomic child leaves parent ledger unchanged");
            check(before.TryObservedConfirmationMove(new(),0,Transform(11)) is null,"invalid atomic color rejected");
            check(before.TryObservedConfirmationMove(new(),color,-1) is null,"invalid atomic point rejected");
            var state=new ConfirmationKoObservation().Captured(3-color,ko.Value).Observe(after);
            check(!state.HasUnresolvedLifetime && state.CanRecapture(3-color,ko.Value)==false,"ordinary observed block retained");
            check(after.ResearchTrackedConfirmationMove(state,3-color,Transform(20)).Status==ConfirmationTransitionStatus.Illegal,"tracked immediate recapture blocked");
            var remote=after.ResearchTrackedConfirmationMove(state,3-color,Transform(80));
            check(remote.Status==ConfirmationTransitionStatus.Advanced,"remote ordinary move advances tracked branch");
            var wait=remote.Position!.ResearchTrackedConfirmationMove(remote.Observation!,color,null);
            check(wait.Status==ConfirmationTransitionStatus.Advanced,"ordinary pass retains tracked branch");
            check(wait.Position!.ResearchTrackedConfirmationMove(wait.Observation!,3-color,Transform(20)).Status==ConfirmationTransitionStatus.Illegal,"remote ko threat and ordinary pass cannot release designated block");
            var designated=after.ResearchDesignatedKoPass(state,3-color,ko.Value);
            check(designated.Status==ConfirmationTransitionStatus.Advanced && designated.Position!.MoveCount==after.MoveCount+1,"designated pass advances board once");
            var answer=designated.Position!.ResearchTrackedConfirmationMove(designated.Observation!,color,null);
            var recapture=answer.Position!.ResearchTrackedConfirmationMove(answer.Observation!,3-color,Transform(20));
            check(recapture.Status==ConfirmationTransitionStatus.Advanced,"designated pass enables later same-ko recapture");
            check(recapture.Observation!.CanRecapture(color,ko.Value)==false,"new capture blocks opponent again");
            check(state.CanRecapture(3-color,ko.Value)==false,"tracked transitions preserve original state");
            check(after.ResearchDesignatedKoPass(state,3-color,new ConfirmationKo(0,1)).Status==ConfirmationTransitionStatus.Illegal,"untracked pair cannot grant permission");
            var passedOnce=after.ResearchTrackedConfirmationMove(state,3-color,null);
            // 空の遠隔パス履歴では二パス停止となるため、非コウの実着手で直前盤を更新する。
            var rootProbe=remote.Position!;
            var deniedProbe=rootProbe.ResearchProbeTrackedCapture(remote.Observation!,new[]{Transform(11)},color,3-color,1,64,TimeSpan.FromSeconds(1));
            check(deniedProbe.CaptureWithinBound!=true,"blocked ledger cannot certify ko capture");
            var captureProbe=answer.Position!.ResearchProbeTrackedCapture(answer.Observation!,new[]{Transform(11)},color,3-color,1,64,TimeSpan.FromSeconds(1));
            check(captureProbe.CaptureWithinBound==true,"released ledger certifies one-ply finite capture");
            check(after.ResearchProbeTrackedCapture(state,new[]{Transform(11)},color,3-color,2,0,TimeSpan.FromSeconds(1)).CaptureWithinBound is null,"zero-node tracked proof is unresolved");
            check(after.PositionKey==key && after.MoveCount==count,"tracked capture probe preserves root");
            var released=state.PassFor(3-color,ko.Value);
            check(released.CanRecapture(3-color,ko.Value)==true && state.CanRecapture(3-color,ko.Value)==false,"specific pass only changes copied ledger");
            var passed=after.ResearchClone();check(passed.Play(color,null),"ordinary pass for shape fixture");
            check(passed.HasCurrentConfirmationKoShape(ko.Value) && !released.Observe(passed).HasUnresolvedLifetime,"pass does not destroy ko shape");
            var far=after.ResearchClone();check(far.Play(3-color,Transform(80)),"distant observation fixture move legal");
            check(far.HasCurrentConfirmationKoShape(ko.Value) && !released.Observe(far).HasUnresolvedLifetime,"unrelated move preserves current shape");
            var filled=after.ResearchClone();check(filled.Play(color,Transform(20)),"ko filling fixture legal");
            check(!filled.ResearchCurrentKoShapes().Contains(ko.Value),"root shape scan drops filled pair");
            check(!filled.HasCurrentConfirmationKoShape(ko.Value),"filled ko no longer certified");
            var unknown=released.Observe(filled);
            check(unknown.HasUnresolvedLifetime && unknown.CanRecapture(3-color,ko.Value) is null,"disappearance after release becomes unknown");
            check(unknown.PassFor(3-color,ko.Value).CanRecapture(3-color,ko.Value) is null,"pass cannot clear unresolved lifetime");
            check(unknown.Observe(after).CanRecapture(3-color,ko.Value) is null,"reappearing pair cannot clear unresolved lifetime");
            check(filled.ResearchTrackedConfirmationMove(unknown,color,null).Status==ConfirmationTransitionStatus.Unresolved,"uncertain lifetime remains explicit unresolved result");
            check(unknown.Key!=released.Key && released.CanRecapture(3-color,ko.Value)==true,"unknown key distinct and parent unchanged");
            check(released.Observe(new Board(19)).HasUnresolvedLifetime,"board size change cannot reuse confirmation scope");
        }
        CheckCaptureProbeBounds(check);
        CheckStepCounters(check);
        CheckTwoKo(check);
        CheckOneStepApproachKo(check);
        CheckApproachKoWithDoubleKo(check);
        CheckPerpetualKo(check);
        CheckDoubleKoSekiPasses(check);
        var board=new Board(9);
        check(!ConfirmationKoObservation.FromPositionWithoutKoHistory(board).HasUnresolvedLifetime,"empty root has no unresolved current ko shapes");
        check(board.ResearchCurrentKoShapes().Length==0,"empty board contains no ko shapes");
        check(!board.HasCurrentConfirmationKoShape(new(-1,2)),"negative observed pair rejected");
        check(!board.HasCurrentConfirmationKoShape(new(2,2)),"degenerate observed pair rejected");
        check(!board.HasCurrentConfirmationKoShape(new(2,81)),"outside observed pair rejected");
    }

    // 日本棋院参考図10を下辺へ写した一手ヨセ劫。全局面の公式判定とは独立に手順を確かめる。
    private static void CheckOneStepApproachKo(Action<bool, string> check)
    {
        var board = new Board(9);
        int[] originalBlack = [0, 4, 10, 11, 12, 13, 18, 19];
        foreach (int p in originalBlack)
            check(board.Play(1, p), "approach ko reference black setup");
        foreach (int p in new[] { 1, 5, 14, 20, 21, 22, 23, 27, 28, 29 })
            check(board.Play(2, p), "approach ko reference white setup");

        string original = board.PositionKey;
        var pair = new ConfirmationKo(0, 9);
        var withoutHistory = ConfirmationKoObservation.FromPositionWithoutKoHistory(board);
        check(withoutHistory.HasUnresolvedLifetimeFor(pair), "reference root shape does not supply confirmation history");
        check(board.ResearchTrackedConfirmationMove(withoutHistory, 2, 9).Status == ConfirmationTransitionStatus.Unresolved,
            "reference root alone does not authorize tracked confirmation");
        var first = board.ResearchTrackedConfirmationMove(new(), 2, 9);
        check(first is { Status: ConfirmationTransitionStatus.Advanced, Position.WhitePrisoners: 1 }
              && first.Observation!.CanRecapture(1, pair) == false, "white A2 captures black A1 and records ko block");

        var ordinary = first.Position!.ResearchTrackedConfirmationMove(first.Observation!, 1, null);
        var ordinaryWhite = ordinary.Position!.ResearchTrackedConfirmationMove(ordinary.Observation!, 2, 2);
        check(ordinaryWhite.Position!.ResearchTrackedConfirmationMove(ordinaryWhite.Observation!, 1, 0)
              .Status == ConfirmationTransitionStatus.Illegal, "ordinary black pass does not release the tracked ko");
        var normalPlay = ordinaryWhite.Position.ResearchClone();
        check(normalPlay.Play(1, 0), "normal play after intermediate moves allows black A1");

        var designated = first.Position.ResearchDesignatedKoPass(first.Observation!, 1, pair);
        var responseBoard = designated.Position!;
        var responseState = designated.Observation!;
        string afterFirst = first.Position.PositionKey;
        var probe = first.Position.ResearchProbeKoPassReplies(first.Observation!, 1, pair, TimeSpan.FromSeconds(5));
        check(probe.Complete && probe.LegalReplies == 64 && probe.Captures.Count == 64,
            "all 64 ordinary white replies after the designated pass have an immediate capture");
        check(probe.Captures.Count(capture => !capture.FilledPair && capture.CapturePoint == 0) == 63
              && probe.Captures.Contains(new(0, 2, FilledPair: true))
              && probe.Captures.Contains(new(null, 0, FilledPair: false)),
            "black A1 retakes except after white A1 fills, when black C1 captures");
        var expired = first.Position.ResearchProbeKoPassReplies(first.Observation!, 1, pair, TimeSpan.Zero);
        check(!expired.Complete && expired.LegalReplies == 0 && expired.Captures.Count == 0,
            "an exhausted budget cannot complete the reply enumeration");
        var untracked = first.Position.ResearchProbeKoPassReplies(new(), 1, pair, TimeSpan.FromSeconds(5));
        check(!untracked.Complete && untracked.LegalReplies == 0 && untracked.Captures.Count == 0,
            "without a known ko the reply enumeration does not start");
        check(first.Position.PositionKey == afterFirst && first.Position.WhitePrisoners == 1
              && first.Observation!.CanRecapture(1, pair) == false,
            "the probe leaves the input board and ko ledger unchanged");
        var whiteFill = responseBoard.ResearchTrackedConfirmationMove(responseState, 2, 0);
        check(whiteFill is { Status: ConfirmationTransitionStatus.Advanced }
              && whiteFill.Observation!.HasUnresolvedLifetimeFor(pair), "white A1 fills the approach ko");
        check(whiteFill.Position!.ResearchTrackedConfirmationMove(whiteFill.Observation!, 1, 2)
              .Status == ConfirmationTransitionStatus.Unresolved, "the filled ko remains unresolved in tracked play");
        var ordinaryFill = whiteFill.Position.ResearchClone();
        check(ordinaryFill.Play(1, 2) && ordinaryFill.BlackPrisoners == 3
              && ordinaryFill.At(0, 0) == 0 && ordinaryFill.At(1, 0) == 0 && ordinaryFill.At(0, 1) == 0,
            "ordinary black C1 captures white A1, B1 and A2 after white fills the ko");
        var fillCapture = whiteFill.Position.ResearchCaptureAfterKoFill(responseState, 1, pair, 2);
        check(fillCapture is { Status: ConfirmationTransitionStatus.Advanced, Position.BlackPrisoners: 3 }
              && fillCapture.Position.PositionKey == ordinaryFill.PositionKey
              && fillCapture.Observation!.HasUnresolvedLifetimeFor(pair),
            "black C1 verifies the capture of the filled pair without restoring its history");
        check(whiteFill.Position.ResearchCaptureAfterKoFill(responseState, 1, pair, 3)
              .Status == ConfirmationTransitionStatus.Illegal, "black D1 does not immediately capture the filled pair");
        check(whiteFill.Position.ResearchCaptureAfterKoFill(whiteFill.Observation!, 1, pair, 2)
              .Status == ConfirmationTransitionStatus.Unresolved, "history already unknown cannot stand in for the pre-fill observation");
        check(fillCapture.Position!.ResearchTrackedConfirmationMove(fillCapture.Observation!, 2, null)
              .Status == ConfirmationTransitionStatus.Unresolved, "the verified capture does not release the full branch");
        var afterDelay = whiteFill.Position.TryObservedConfirmationMove(whiteFill.Observation!, 1, null);
        check(afterDelay!.Value.Position.ResearchCaptureAfterKoFill(responseState, 1, pair, 2)
              .Status == ConfirmationTransitionStatus.Unresolved, "a pass after the fill cannot establish that the last move filled the pair");

        var white = responseBoard.ResearchTrackedConfirmationMove(responseState, 2, 2);
        var retake = white.Position!.ResearchTrackedConfirmationMove(white.Observation!, 1, 0);
        check(retake is { Status: ConfirmationTransitionStatus.Advanced, Position.BlackPrisoners: 1 }
              && retake.Observation!.CanRecapture(2, pair) == false, "black A1 retakes after designated pass and white C1");
        var whitePass = retake.Position!.ResearchTrackedConfirmationMove(retake.Observation!, 2, null);
        var finish = whitePass.Position!.ResearchTrackedConfirmationMove(whitePass.Observation!, 1, 3);
        check(finish is { Status: ConfirmationTransitionStatus.Advanced, Position.BlackPrisoners: 3 }
              && originalBlack.All(p => finish.Position.At(p % 9, p / 9) == 1) && finish.Position.At(3, 0) == 1
              && finish.Position.At(1, 0) == 0 && finish.Position.At(2, 0) == 0, "black D1 captures white B1 and C1");
        check(finish.Observation!.HasUnresolvedLifetimeFor(pair), "reference ending no longer has the tracked ko shape");
        check(board.PositionKey == original && board.BlackPrisoners == 0 && board.WhitePrisoners == 0,
            "reference line leaves the input board and prisoners unchanged");
    }

    // 日本棋院参考図11。一手ヨセ劫と両劫ゼキが離れた隅にある。
    private static void CheckApproachKoWithDoubleKo(Action<bool, string> check)
    {
        var board = new Board(19);
        int[] black = [342, 346, 324, 325, 326, 327, 304, 305, 95, 96, 97, 98, 99,
            80, 57, 61, 39, 42, 43, 19, 20, 21, 24, 1, 5];
        int[] white = [343, 347, 328, 306, 307, 308, 309, 285, 286, 287,
            76, 77, 78, 79, 58, 60, 40, 41, 22, 23, 2, 4];
        foreach (int point in black) check(board.Play(1, point), "reference eleven black setup");
        foreach (int point in white) check(board.Play(2, point), "reference eleven white setup");

        string original = board.PositionKey;
        var upper = new ConfirmationKo(323, 342);
        var lowerOne = new ConfirmationKo(38, 57);
        var lowerTwo = new ConfirmationKo(2, 3);
        var move = board.ResearchTrackedConfirmationMove(new(), 2, 323); // 1 A18
        move = move.Position!.ResearchDesignatedKoPass(move.Observation!, 1, upper); // 2 上隅
        move = move.Position!.ResearchTrackedConfirmationMove(move.Observation!, 2, 344); // 3 C19
        move = move.Position!.ResearchTrackedConfirmationMove(move.Observation!, 1, 342); // 4 A19
        move = move.Position!.ResearchTrackedConfirmationMove(move.Observation!, 2, 38); // 5 A3
        move = move.Position!.ResearchTrackedConfirmationMove(move.Observation!, 1, 3); // 6 D1
        check(move is { Status: ConfirmationTransitionStatus.Advanced, Position.BlackPrisoners: 2,
                Position.WhitePrisoners: 2 } && move.Observation!.Tracks(upper)
              && move.Observation.Tracks(lowerOne) && move.Observation.Tracks(lowerTwo), "reference eleven tracks three ko pairs");
        var wrongPass = move.Position!.ResearchDesignatedKoPass(move.Observation!, 2, lowerTwo);
        check(wrongPass.Observation!.CanRecapture(2, lowerTwo) == true
              && wrongPass.Observation.CanRecapture(2, upper) == false, "lower pass does not release the upper ko");

        var upperProbe = move.Position.ResearchProbeKoPassReplies(move.Observation!, 2, upper, TimeSpan.FromSeconds(5));
        check(upperProbe.Complete && upperProbe.LegalReplies == 312 && upperProbe.Captures.Count == 311,
            "reference eleven upper ko has an ordinary reply without an immediate capture");
        check(upperProbe.Captures.Count(capture => !capture.FilledPair && capture.CapturePoint == 323) == 310
              && upperProbe.Captures.Contains(new(323, 345, FilledPair: true)),
            "black A18 fills the upper ko, and white D19 takes the filled group");
        check(upperProbe.Captures.All(capture => capture.OpponentMove is not (57 or 345)),
            "black cannot retake the lower A4 ko, and black D19 prevents an immediate upper capture");

        move = move.Position!.ResearchDesignatedKoPass(move.Observation!, 2, upper); // 7 上隅
        check(move.Observation!.CanRecapture(2, upper) == true && move.Observation.CanRecapture(2, lowerTwo) == false,
            "upper pass leaves the lower ko block in place");
        move = move.Position!.ResearchTrackedConfirmationMove(move.Observation!, 1, 345); // 8 D19
        check(move is { Status: ConfirmationTransitionStatus.Advanced, Position.BlackPrisoners: 4 }
              && move.Observation!.HasUnresolvedLifetimeFor(upper)
              && !move.Observation.HasUnresolvedLifetimeFor(lowerOne)
              && !move.Observation.HasUnresolvedLifetimeFor(lowerTwo), "upper shape ends and both lower shapes remain known");
        check(move.Position!.ResearchDesignatedKoPass(move.Observation!, 2, lowerTwo)
              .Status == ConfirmationTransitionStatus.Unresolved, "reference eleven identifies where lower confirmation remains held");

        var lowerProbe = move.Position.ResearchProbeKoPassReplies(move.Observation!, 2, lowerTwo, TimeSpan.FromSeconds(5));
        check(!lowerProbe.Complete && lowerProbe.LegalReplies == 0 && lowerProbe.Captures.Count == 0,
            "the lower probe cannot certify all ordinary replies while the upper ko history is unresolved");

        check(move.Position.ResearchKnownKoStep(move.Observation!, 2, upper, pass: true)
              .Status == ConfirmationTransitionStatus.Unresolved, "the lost upper pair cannot be reopened");
        check(move.Position.ResearchKnownKoStep(move.Observation!, 2, lowerTwo, pass: false)
              .Status == ConfirmationTransitionStatus.Illegal, "white cannot retake C1 before designating that pair");
        var whitePass = move.Position.ResearchKnownKoStep(move.Observation!, 2, lowerTwo, pass: true); // 9 下隅
        check(whitePass is { Status: ConfirmationTransitionStatus.Advanced }
              && whitePass.Observation!.CanRecaptureKnownPair(2, lowerTwo) == true
              && whitePass.Observation.CanRecaptureKnownPair(1, lowerOne) == false, "white pass leaves black's other ko blocked");
        var blackPass = whitePass.Position!.ResearchKnownKoStep(whitePass.Observation!, 1, lowerOne, pass: true); // 10 下隅
        var whiteRetake = blackPass.Position!.ResearchKnownKoStep(blackPass.Observation!, 2, lowerTwo, pass: false); // 11 C1
        var blackRetake = whiteRetake.Position!.ResearchKnownKoStep(whiteRetake.Observation!, 1, lowerOne, pass: false); // 12 A4
        check(blackRetake is { Status: ConfirmationTransitionStatus.Advanced, Position.BlackPrisoners: 5,
                Position.WhitePrisoners: 3 } && blackRetake.Observation!.HasUnresolvedLifetimeFor(upper)
              && blackRetake.Observation.CanRecaptureKnownPair(2, lowerOne) == false
              && blackRetake.Observation.CanRecaptureKnownPair(1, lowerTwo) == false,
            "both lower exchanges advance with separate passes and the upper history stays unresolved");
        check(blackRetake.Position!.ResearchTrackedConfirmationMove(blackRetake.Observation!, 2, null).Status
              == ConfirmationTransitionStatus.Unresolved, "validating named pairs does not resume the full branch");

        var ordinary = move.Position.ResearchClone();
        check(ordinary.Play(2, null) && ordinary.Play(1, null), "reference eleven lower passes kept on copy");
        check(ordinary.Play(2, 2) && ordinary.Play(1, 57), "reference eleven lower exchanges replay under ordinary play");
        check(ordinary.BlackPrisoners == 5 && ordinary.WhitePrisoners == 3, "reference eleven all captures checked");
        check(ordinary.PositionKey == blackRetake.Position.PositionKey && ordinary.MoveCount == blackRetake.Position.MoveCount,
            "the board after separate passes matches all twelve reference moves");
        check(board.PositionKey == original && board.BlackPrisoners == 0 && board.WhitePrisoners == 0,
            "reference eleven leaves original untouched");
    }

    // 日本棋院死活例12。万年劫の黒を守る手順と白を守る手順を別々に再生する。
    private static void CheckPerpetualKo(Action<bool, string> check)
    {
        var board = new Board(19);
        string[] diagram = ["o.o.xo", "xoo.xo", "xxxxxo", "oooooo"];
        for (int row = 0; row < diagram.Length; row++)
        for (int col = 0; col < diagram[row].Length; col++)
        {
            char stone = diagram[row][col];
            if (stone != '.')
                check(board.Play(stone == 'x' ? 1 : 2, (18 - row) * 19 + col), "perpetual ko setup");
        }

        const int a19 = 342, b19 = 343, d19 = 345, d18 = 326;
        var pair = new ConfirmationKo(a19, b19);
        var original = board.PositionKey;
        var unknown = ConfirmationKoObservation.FromPositionWithoutKoHistory(board);
        check(unknown.HasUnresolvedLifetimeFor(pair), "the perpetual ko root does not imply recapture permission");

        var whiteAttack = board.ResearchTrackedConfirmationMove(new(), 2, d18);
        var blackCapture = whiteAttack.Position!.ResearchTrackedConfirmationMove(whiteAttack.Observation!, 1, b19);
        check(blackCapture is { Position.BlackPrisoners: 1 }, "black takes white A19 in the first line");
        var whitePass = blackCapture.Position!.ResearchTrackedConfirmationMove(blackCapture.Observation!, 2, null);
        var blackFinish = whitePass.Position!.ResearchTrackedConfirmationMove(whitePass.Observation!, 1, d19);
        check(blackFinish is { Position.BlackPrisoners: 5 }
              && blackFinish.Position.At(1, 17) == 0 && blackFinish.Position.At(2, 17) == 0
              && blackFinish.Position.At(3, 17) == 0 && blackFinish.Position.At(2, 18) == 0,
            "black D19 captures the four inner white stones");

        var blackAttack = board.ResearchTrackedConfirmationMove(new(), 1, b19);
        check(blackAttack is { Position.BlackPrisoners: 1 } && blackAttack.Observation!.CanRecapture(2, pair) == false,
            "black B19 creates an explicit recapture block");
        var ordinaryPass = blackAttack.Position!.ResearchTrackedConfirmationMove(blackAttack.Observation!, 2, null);
        var ordinaryExtension = ordinaryPass.Position!.ResearchTrackedConfirmationMove(ordinaryPass.Observation!, 1, d18);
        check(ordinaryExtension.Position!.ResearchTrackedConfirmationMove(ordinaryExtension.Observation!, 2, a19)
              .Status == ConfirmationTransitionStatus.Illegal, "an ordinary pass does not authorize white A19");

        var afterPassProbe = blackAttack.Position.ResearchProbeKoPassReplies(blackAttack.Observation!, 2, pair,
            TimeSpan.FromSeconds(5));
        check(afterPassProbe.Complete && afterPassProbe.LegalReplies == 341 && afterPassProbe.Captures.Count == 340,
            "the perpetual ko has one ordinary black reply without an immediate white recapture");
        check(afterPassProbe.Captures.All(capture => capture.OpponentMove != a19
              && capture.CapturePoint == a19 && !capture.FilledPair),
            "black A19 fills the pair and leaves no immediate white capture");
        var designated = blackAttack.Position.ResearchDesignatedKoPass(blackAttack.Observation!, 2, pair);
        var blackExtension = designated.Position!.ResearchTrackedConfirmationMove(designated.Observation!, 1, d18);
        var whiteRetake = blackExtension.Position!.ResearchTrackedConfirmationMove(blackExtension.Observation!, 2, a19);
        check(whiteRetake is { Position.WhitePrisoners: 1 } && whiteRetake.Observation!.CanRecapture(1, pair) == false,
            "white A19 retakes after the designated pass");
        var blackPass = whiteRetake.Position!.ResearchDesignatedKoPass(whiteRetake.Observation!, 1, pair);
        var whiteFinish = blackPass.Position!.ResearchTrackedConfirmationMove(blackPass.Observation!, 2, d19);
        check(whiteFinish is { Position.WhitePrisoners: 10 }
              && !whiteFinish.Position.PositionKey.Contains('1')
              && whiteFinish.Observation!.HasUnresolvedLifetimeFor(pair),
            "white D19 takes the nine black stones and ends the known shape");
        check(board.PositionKey == original && board.BlackPrisoners == 0 && board.WhitePrisoners == 0,
            "both perpetual ko lines leave the original board unchanged");
    }

    // 死活例25。通常の単純コウと、終局確認でのコウごとの着手放棄を比較する。
    private static void CheckDoubleKoSekiPasses(Action<bool, string> check)
    {
        var board = new Board(19);
        string[] rows = [".x.xox", "xxxoox", "oxo.ox", ".oooox", "ooxxxx", "xxx..."];
        for (int y = 0; y < rows.Length; y++)
        for (int x = 0; x < rows[y].Length; x++)
        {
            char stone = rows[y][x];
            if (stone != '.')
                check(board.Play(stone == 'x' ? 1 : 2, (18 - y) * 19 + x), "double ko seki setup");
        }

        const int a16 = 285, a17 = 304, c19 = 344, d19 = 345;
        var left = new ConfirmationKo(a16, a17);
        var right = new ConfirmationKo(c19, d19);
        string original = board.PositionKey;

        var black = board.ResearchTrackedConfirmationMove(new(), 1, a16);
        var opened = black.Position!.ResearchTrackedConfirmationMove(black.Observation!, 2, c19);
        var ordinary = opened.Position!.ResearchClone();
        check(ordinary.Play(1, null) && ordinary.Play(2, a17) && ordinary.Play(1, d19)
              && ordinary.PositionKey == original, "the ordinary five-step cycle returns to the same board");

        var ordinaryPass = opened.Position.ResearchTrackedConfirmationMove(opened.Observation!, 1, null);
        check(ordinaryPass.Position!.ResearchTrackedConfirmationMove(ordinaryPass.Observation!, 2, a17)
              .Status == ConfirmationTransitionStatus.Illegal, "ordinary play's legal A17 remains barred in confirmation");

        var wrongBlackPass = opened.Position.ResearchDesignatedKoPass(opened.Observation!, 1, left);
        var whiteAfterWrongPass = wrongBlackPass.Position!.ResearchDesignatedKoPass(wrongBlackPass.Observation!, 2, left);
        check(whiteAfterWrongPass.Position!.ResearchTrackedConfirmationMove(whiteAfterWrongPass.Observation!, 1, d19)
              .Status == ConfirmationTransitionStatus.Illegal, "designating the other pair never unlocks black D19");

        var rightPass = opened.Position.ResearchDesignatedKoPass(opened.Observation!, 1, right);
        var leftPass = rightPass.Position!.ResearchDesignatedKoPass(rightPass.Observation!, 2, left);
        var blackRetake = leftPass.Position!.ResearchTrackedConfirmationMove(leftPass.Observation!, 1, d19);
        var restored = blackRetake.Position!.ResearchTrackedConfirmationMove(blackRetake.Observation!, 2, a17);
        check(restored is { Position.BlackPrisoners: 2, Position.WhitePrisoners: 2 }
              && restored.Position.PositionKey == original, "both named passes permit the six-step cycle");
        check(restored.Observation!.Tracks(left) && restored.Observation.Tracks(right)
              && restored.Observation.CanRecapture(1, left) == false
              && restored.Observation.CanRecapture(2, right) == false,
            "the restored board has new recapture blocks for the opposite colors");
        check(board.PositionKey == original && board.BlackPrisoners == 0 && board.WhitePrisoners == 0,
            "double ko seki probes preserve the original board and prisoners");
    }

    // 同じ盤に二つのコウがあっても、指定パスは相手のコウや相手色を解除しない。
    private static void CheckTwoKo(Action<bool,string> check)
    {
        foreach(int color in new[]{1,2})
        {
            int Point(int p,int offset)=>(p%9+offset)+19*(p/9+offset);
            var board=new Board(19);
            foreach(int offset in new[]{2,10})
            {
                foreach(int p in new[]{20,10,12,2})check(board.Play(3-color,Point(p,offset)),"two ko enemy fixture");
                foreach(int p in new[]{19,21,29})check(board.Play(color,Point(p,offset)),"two ko own fixture");
            }
            var before=board.ResearchClone();
            check(board.Play(color,Point(11,2)),"first ko captured");
            var first=Board.DetectConfirmationKo(before,board,color,Point(11,2));
            before=board.ResearchClone();
            check(board.Play(color,Point(11,10)),"second ko captured");
            var second=Board.DetectConfirmationKo(before,board,color,Point(11,10));
            check(ConfirmationKoObservation.FromPositionWithoutKoHistory(board).HasUnresolvedLifetime,"multiple initial ko history is unresolved");
            check(board.ResearchCurrentKoShapes().OrderBy(k=>k.Low).SequenceEqual(new[]{first!.Value,second!.Value}.OrderBy(k=>k.Low)),"root scan finds exactly both current ko shapes");
            check(first is not null && second is not null && first!=second,"distinct current ko pairs");
            var state=new ConfirmationKoObservation().Captured(3-color,first!.Value).Captured(3-color,second!.Value).Observe(board);
            check(!state.HasUnresolvedLifetime,"two current ko shapes certified");
            check(board.ResearchTrackedConfirmationMove(state,3-color,Point(20,2)).Status==ConfirmationTransitionStatus.Illegal,"first ko blocked despite later second capture");
            var passFirst=board.ResearchDesignatedKoPass(state,3-color,first.Value);
            check(passFirst.Status==ConfirmationTransitionStatus.Advanced,"first designated pass in two-ko branch");
            var answerFirst=passFirst.Position!.ResearchTrackedConfirmationMove(passFirst.Observation!,color,null);
            var retakeFirst=answerFirst.Position!.ResearchTrackedConfirmationMove(answerFirst.Observation!,3-color,Point(20,2));
            check(retakeFirst.Status==ConfirmationTransitionStatus.Advanced,"specified first ko retaken in two-ko branch");
            check(retakeFirst.Position!.ResearchTrackedConfirmationMove(retakeFirst.Observation!,3-color,Point(20,10)).Status==ConfirmationTransitionStatus.Illegal,"first release does not permit second retake");
            var wrongColor=retakeFirst.Position.ResearchDesignatedKoPass(retakeFirst.Observation!,color,second.Value);
            check(wrongColor.Status==ConfirmationTransitionStatus.Advanced,"other-color pass is still a legal pass");
            check(wrongColor.Observation!.CanRecapture(3-color,second.Value)==false,"other-color designated pass leaves target block");
            var passSecond=retakeFirst.Position.ResearchDesignatedKoPass(retakeFirst.Observation!,3-color,second.Value);
            var answerSecond=passSecond.Position!.ResearchTrackedConfirmationMove(passSecond.Observation!,color,null);
            var retakeSecond=answerSecond.Position!.ResearchTrackedConfirmationMove(answerSecond.Observation!,3-color,Point(20,10));
            check(retakeSecond.Status==ConfirmationTransitionStatus.Advanced,"second ko requires and accepts own designated pass");
            check(retakeSecond.Observation!.CanRecapture(color,first.Value)==false && retakeSecond.Observation.CanRecapture(color,second.Value)==false,"both newly captured ko blocks belong to opponent");
            check(state.CanRecapture(3-color,first.Value)==false && state.CanRecapture(3-color,second.Value)==false,"two-ko transition leaves original ledger unchanged");
            var released=state.PassFor(3-color,first.Value);
            check(released.CanRecapture(3-color,first.Value)==true,"specified first ko released");
            check(released.CanRecapture(3-color,second.Value)==false,"other ko remains blocked");
            check(state.PassFor(color,first.Value).CanRecapture(3-color,first.Value)==false,"other color pass cannot release block");
            check(state.CanRecapture(3-color,first.Value)==false,"parent ledger unchanged");
            check(released.Key!=state.Key,"pass ledger changes search key");
            var filled=board.ResearchClone();check(filled.Play(color,Point(20,2)),"first ko filled");
            check(filled.HasCurrentConfirmationKoShape(second.Value),"second shape survives first filling");
            var unknown=released.Observe(filled);
            // 現版は枝全体を保留する。別コウの許可まで証明できたとは扱わない。
            check(unknown.CanRecapture(3-color,first.Value) is null && unknown.CanRecapture(3-color,second.Value) is null,"unknown lifetime conservatively blocks whole branch conclusion");
            check(unknown.PassFor(3-color,second.Value).CanRecapture(3-color,second.Value) is null,"second pass cannot clear branch uncertainty");
            check(unknown.HasUnresolvedLifetimeFor(first.Value) && !unknown.HasUnresolvedLifetimeFor(second.Value),
                "only the disappeared first pair has unresolved lifetime");
            check(unknown.Observe(board).HasUnresolvedLifetimeFor(first.Value)
                  && !unknown.Observe(board).HasUnresolvedLifetimeFor(second.Value),
                "returning geometry leaves only its own pair unresolved");
            var otherFilled = board.ResearchClone();
            check(otherFilled.Play(color, Point(20, 10)), "second ko filled");
            var otherUnknown = released.Observe(otherFilled);
            check(otherUnknown.HasUnresolvedLifetimeFor(second.Value) && !otherUnknown.HasUnresolvedLifetimeFor(first.Value),
                "only the disappeared second pair has unresolved lifetime");
            check(unknown.Key != otherUnknown.Key, "different unresolved pairs have different ledger keys");
            var historyUnknown = ConfirmationKoObservation.FromPositionWithoutKoHistory(board);
            check(historyUnknown.HasUnresolvedLifetimeFor(first.Value) && historyUnknown.HasUnresolvedLifetimeFor(second.Value),
                "both starting pairs lack confirmation history");
            var wrongBoard = released.Observe(new Board(9));
            check(wrongBoard.HasUnresolvedLifetimeFor(first.Value) && wrongBoard.HasUnresolvedLifetimeFor(second.Value),
                "a different board size invalidates both pair histories");
            check(filled.ResearchTrackedConfirmationMove(unknown, color, null).Status == ConfirmationTransitionStatus.Unresolved,
                "pair-specific observation does not let an uncertain branch advance");
        }
    }

    // 一手ごとの検討コピーで履歴計数をリセットすると、二パスを認識できなくなる。
    private static void CheckStepCounters(Action<bool,string> check)
    {
        var root=new Board(9);var first=root.TryObservedConfirmationMove(new(),1,null);
        check(first is not null && first.Value.Position.MoveCount==1 && first.Value.Position.ConsecutivePasses==1,"first observed pass count");
        var second=first!.Value.Position.TryObservedConfirmationMove(first.Value.Observation,2,null);
        check(second is not null && second.Value.Position.MoveCount==2 && second.Value.Position.ConsecutivePasses==2,"observed branch retains two pass counters");
        check(root.MoveCount==0 && root.ConsecutivePasses==0 && first.Value.Position.ConsecutivePasses==1,"counter steps preserve parents");
        var resumed=second!.Value.Position.TryObservedConfirmationMove(second.Value.Observation,1,40);
        check(resumed is not null && resumed.Value.Position.MoveCount==3 && resumed.Value.Position.ConsecutivePasses==0,"analysis after stopped position preserves count and resets pass streak");
        var limited=new Board(9);
        for(int i=0;i<400;i++)check(limited.Play(1,null),"research boundary fixture passes");
        check(!limited.Play(1,40),"ordinary research limit still rejects move");
        var beyond=limited.TryObservedConfirmationMove(new(),1,40);
        check(beyond is not null && beyond.Value.Position.MoveCount==401 && !beyond.Value.Position.EnforceResearchMoveLimit,"confirmation step bypasses only copied research limit");
        check(limited.MoveCount==400 && limited.EnforceResearchMoveLimit && limited.ConsecutivePasses==400,"limit fixture remains unchanged");
    }

    private static void CheckCaptureProbeBounds(Action<bool,string> check)
    {
        foreach(int color in new[]{1,2})
        {
            var board=new Board(9);check(board.Play(color,0) && board.Play(3-color,1),"probe atari fixture");
            var state=ConfirmationKoObservation.FromPositionWithoutKoHistory(board);
            string key=board.PositionKey;int moves=board.MoveCount;
            check(board.ResearchProbeTrackedCapture(state,new[]{0},color,3-color,1,64,TimeSpan.FromSeconds(1)).CaptureWithinBound==true,"ordinary one-liberty capture proven");
            check(board.ResearchProbeTrackedCapture(state,new[]{0},color,3-color,0,64,TimeSpan.FromSeconds(1)).CaptureWithinBound==false,"zero depth is bounded non-proof not life");
            check(board.ResearchProbeTrackedCapture(state,new[]{0},color,3-color,2,64,TimeSpan.Zero).CaptureWithinBound is null,"zero-time probe unresolved");
            check(board.ResearchProbeTrackedCapture(state,new[]{0},color,3-color,2,1,TimeSpan.FromSeconds(1)).CaptureWithinBound is null,"one-node budget cannot invent capture");
            foreach(int[] target in new[]{Array.Empty<int>(),new[]{-1},new[]{81},new[]{2},new[]{1}})
                check(board.ResearchProbeTrackedCapture(state,target,color,3-color,2,64,TimeSpan.FromSeconds(1)).CaptureWithinBound is null,"invalid empty outside or wrong-color target unresolved");
            check(board.ResearchProbeTrackedCapture(state,new[]{0},0,3-color,1,64,TimeSpan.FromSeconds(1)).CaptureWithinBound is null,"invalid probe target color");
            check(board.ResearchProbeTrackedCapture(state,new[]{0},color,0,1,64,TimeSpan.FromSeconds(1)).CaptureWithinBound is null,"invalid probe turn");
            check(board.PositionKey==key && board.MoveCount==moves && board.BlackPrisoners==0 && board.WhitePrisoners==0,"probe boundary checks preserve root and prisoners");
            var alive=new Board(9);int[] targetAlive={73,75,63,64,65,66};
            foreach(int p in targetAlive)check(alive.Play(color,p),"two-eye probe fixture");
            check(alive.ResearchProbeTrackedCapture(new(),targetAlive,color,3-color,2,256,TimeSpan.FromSeconds(1)).CaptureWithinBound!=true,"two-eye chain not falsely captured");
        }
    }

    private static void RunOrdinaryCaptureProbe(Action<bool, string> check)
    {
        TimeSpan budget = TimeSpan.FromSeconds(1);
        foreach (int color in new[] { 1, 2 })
        foreach (int symmetry in Enumerable.Range(0, 8))
        {
            int Transform(int p)
            {
                int x = p % 9, y = p / 9;
                if (symmetry >= 4) x = 8 - x;
                for (int i = 0; i < symmetry % 4; i++) (x, y) = (8 - y, x);
                return x + 9 * y;
            }

            var board = new Board(9);
            int capturingPoint = Transform(11), recapturePoint = Transform(20);
            foreach (int p in new[] { 20, 10, 12, 2 }) board.Play(3 - color, Transform(p));
            foreach (int p in new[] { 19, 21, 29 }) board.Play(color, Transform(p));

            bool? Probe(int depth, int maxNodes = 128) => board.ResearchProbeTrackedCapture(new(),
                [capturingPoint], color, 3 - color, depth, maxNodes, budget, useOrdinaryPlay: true).CaptureWithinBound;

            check(board.Play(color, capturingPoint), "ordinary ko fixture capture legal");
            check(Probe(1) == false, "ordinary probe rejects immediate recapture");
            check(Probe(1, 0) is null, "ordinary probe keeps an exhausted node budget unresolved");
            check(board.Play(3 - color, Transform(80)) && board.Play(color, null), "ordinary ko fixture intervening moves");
            string before = board.PositionKey;
            int count = board.MoveCount;
            check(Probe(1) == true && board.PositionKey == before && board.MoveCount == count,
                "ordinary probe permits a later recapture without changing the input board");
            check(board.ResearchClone().Play(3 - color, recapturePoint), "ordinary probe agrees with the legal recapture");
            check(board.Play(3 - color, null) && Probe(1) is null,
                "ordinary probe does not continue after two passes");
        }

        // 中央の一石には四つの呼吸点。黒がパスしても、白の二着手では取れない。
        var center = new Board(9);
        check(center.Play(1, 40), "ordinary liberty bound center setup");
        var bounded = center.ResearchProbeTrackedCapture(new(), [40], 1, 2, 3, 1, budget,
            includeAllFirstAttacks: true, useOrdinaryPlay: true);
        check(bounded.CaptureWithinBound == false && bounded.Nodes == 1,
            "ordinary liberty bound rules out capture before expanding branches");
        var tracked = center.ResearchProbeTrackedCapture(new(), [40], 1, 2, 3, 1, budget,
            includeAllFirstAttacks: true);
        check(tracked.CaptureWithinBound is null, "tracked confirmation retains its own node budget semantics");

        // A9の黒はA8とB9の二呼吸点。二手で詰め切れるので候補に残す。
        var corner = new Board(9);
        check(corner.Play(1, 0) && corner.Play(2, 2) && corner.Play(2, 10) && corner.Play(2, 18),
            "ordinary liberty equality corner setup");
        var exact = corner.ResearchProbeTrackedCapture(new(), [0], 1, 2, 3, 512, budget,
            includeApproachAttacks: true, includeAllFirstAttacks: true, useOrdinaryPlay: true);
        check(exact.CaptureWithinBound == true && exact.FirstAttackPoint == 1,
            "ordinary liberty equality retains the first capture at a liberty");

        // CGOS第1715178局の71手目まで。左辺を取る途中、右上のコウが生じる枝を含む。
        int[] moves = [29, 22, 33, 39, 51, 38, 57, 56, 41, 58, 59, 20, 30, 31, 21, 12, 28, 11, 48, 47, 49, 65, 19, 14, 24, 40, 50, 66, 67, 10, 15, 5, 32, 75, 64, 23, 55, 46, 16, 6, 37, 76, 34, 7, 43, 17, 0, 9, 35, 77, 26, 68, 8, 69, 17, 1, 58, 61, 36, 53, 79, 52, 45, 44, 18, 73, 54, 60, 70, 71, 63];
        var position = new Board(9);
        for (int i = 0; i < moves.Length; i++)
            check(position.Play(1 + i % 2, moves[i] < 0 ? null : moves[i]), "CGOS 1715178 legal replay");
        const int c9 = 74;
        var points = new[] { 18, 19, 21, 28, 29, 30, 36, 37, 45, 54, 55, 63, 64 };
        var rootObservation = ConfirmationKoObservation.FromPositionWithoutKoHistory(position);
        var step = position.ResearchTrackedConfirmationMove(rootObservation, 2, c9);
        check(step.Status == ConfirmationTransitionStatus.Advanced && !step.Observation!.HasTrackedKo,
            "CGOS 1715178 legal C9 preparation");
        var ordinary = step.Position!.ResearchProbeTrackedCapture(step.Observation!, points, 1, 1, 4, 2304, budget,
            includeApproachAttacks: true, useOrdinaryPlay: true);
        var conservative = step.Position.ResearchProbeTrackedCapture(step.Observation!, points, 1, 1, 4, 2304, budget,
            includeApproachAttacks: true, stopAtKo: true);
        check(ordinary.CaptureWithinBound == true && conservative.CaptureWithinBound is null,
            "CGOS 1715178 remote ko must not prevent an ordinary finite capture proof");
    }
}
