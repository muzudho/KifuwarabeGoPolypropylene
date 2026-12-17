namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         ［戦術］戦術候補の順位付け・思考時間・着手の一回適用
///         
///             - 個々の戦術番号・条件・例外は、各メソッドの日本語コメントを参照。
///             - 説明と研究根拠は docs-internal/開発/カード台帳.md に記録する。
///             - 同じBoardクラスのファイル分割であり、判定の順番や計算は変更しない。
///     </pre>
/// </summary>
public sealed partial class Board
{
    // 7.5秒で読みを打ち切り、8秒の応答上限に着手適用の余裕を残す。
    public int? Generate(int color) => Generate(color, TimeSpan.FromSeconds(7.5));

    public int? Generate(int color, TimeSpan budget)
        => Generate(color, budget, null);

    // 決定的な中断試験用。通常運転はコールバックを指定しない。
    internal int? Generate(int color, TimeSpan budget, Action<int?>? checkpoint)
    {
        if (color is not (1 or 2)) throw new ArgumentException("invalid color");
        if (budget < TimeSpan.Zero || budget > TimeSpan.FromSeconds(7.5))
            throw new ArgumentException("move budget must be between zero and 7.5 seconds");
        LastGenerationTimedOut = false;
        LastResearchContinuationChoice = null;
        if (ReachedMoveLimit) return null;
        var work = Copy();
        work.PreserveUrgentCaptureOnTimeout = PreserveUrgentCaptureOnTimeout && EnableResearchContinuation;
        work.candidateCheckpoint = checkpoint;
        work.ResearchRanks = ResearchRanks;
        work.history.Clear();
        work.history.UnionWith(history);
        foreach (var item in failedCandidates) work.failedCandidates.Add(item.Key, item.Value);
        work.tacticApplications.AddRange(tacticApplications);
        // 戦訓統計も通常終了までは隔離する。
        work.Lessons.CopyFrom(Lessons);
        var priorDeadline = generationDeadline;
        generationDeadline = System.Diagnostics.Stopwatch.GetTimestamp()
            + (long)(budget.TotalSeconds * System.Diagnostics.Stopwatch.Frequency);
        if (priorDeadline is long parent) generationDeadline = Math.Min(parent, generationDeadline!.Value);
        int? move;
        long fullDeadline = generationDeadline.Value;
        bool reservedCaptureCheckTime = false;
        try
        {
            CheckGenerationDeadline();
            move = work.GenerateCore(color);
            CheckGenerationDeadline();

            if (EnableResearchContinuation && Size == 9 && move is not null)
            {
                if (work.urgentCaptureRoot is not null && work.bestTimedMove is not null
                    && work.bestTimedRank is [0, 0, int.MaxValue, 0, 0, ..])
                {
                    // 継続比較を早めに打ち切り、元の締切まで最大2msを捕獲の確認に使う。
                    reservedCaptureCheckTime = true;
                    generationDeadline = fullDeadline - System.Diagnostics.Stopwatch.Frequency / 500;
                }
                // 比較は実着手前のthisで行い、模擬着手済みの盤を実局面に戻さない。
                var selection = ResearchChooseContinuation(color, ResearchContinuationKomi,
                    ResearchContinuationBudget, ResearchContinuationMaxPlies, ResearchContinuationCheckpoint,
                    includePreemptiveRescues: true);
                LastResearchContinuationChoice = selection;
                ResearchSelectionCheckpoint?.Invoke();
                CheckGenerationDeadline();
                if (selection.AllCompleted && selection.Chosen != move
                    && !(AvoidFutileEndgameExtensions && selection.Chosen is int chosen && FindLivingEndgameWall(color) is not null
                        && ShouldSkipLostEndgameMove(color, chosen, System.Diagnostics.Stopwatch.StartNew())))
                {
                    // 通常の最終検査と戦術記録を共用し、選んだ一手だけを適用する。
                    var replacement = ResearchClone();
                    int? preferred = selection.Chosen;
                    replacement.researchPreferredMove = preferred;
                    replacement.candidateCheckpoint = checkpoint;
                    int? applied;
                    if (preferred is null)
                    {
                        // 比較で選んだパスを、着手前のコピーへ一度だけ適用する。
                        if (!replacement.Play(color, null)) throw new InvalidOperationException("research pass became illegal");
                        applied = null;
                    }
                    else applied = replacement.GenerateCore(color);
                    CheckGenerationDeadline();
                    if (applied != preferred) throw new InvalidOperationException("research selection failed final validation");
                    work = replacement;
                    move = applied;
                }
            }
            CheckGenerationDeadline();
        }
        catch (TimeoutException)
        {
            LastGenerationTimedOut = true;
            LastResearchContinuationChoice = null;
            move = work.bestTimedMove;
            if (reservedCaptureCheckTime && move is int fallback && work.urgentCaptureRoot is { } root)
            {
                generationDeadline = fullDeadline;
                try { move = FindUrgentTimeoutCapture(color, fallback, root) ?? move; }
                catch (TimeoutException) { /* 予算内に確認できなかったら事前検証済みの手を使う。 */ }
            }
        }
        finally { generationDeadline = priorDeadline; }
        if (LastGenerationTimedOut)
        {
            // 読み途中の盤面は捨て、検証済み候補を実盤へ一度だけ適用する。
            if (!Play(color, move)) throw new InvalidOperationException("timed move became illegal");
            return move;
        }
        cells = work.cells;
        endgameWalls = work.endgameWalls;
        researchCapturedOwners = work.researchCapturedOwners;
        previous = work.previous;
        MoveCount = work.MoveCount;
        ConsecutivePasses = work.ConsecutivePasses;
        BlackPrisoners = work.BlackPrisoners;
        WhitePrisoners = work.WhitePrisoners;
        history.Clear(); history.UnionWith(work.history);
        failedCandidates.Clear();
        foreach (var item in work.failedCandidates) failedCandidates.Add(item.Key, item.Value);
        tacticApplications.Clear(); tacticApplications.AddRange(work.tacticApplications);
        Lessons.CopyFrom(work.Lessons);
        return move;
    }

    private static int CompareMoveRanks(int[] left, int[] right)
    {
        for (int i = 0; i < left.Length; i++)
            if (left[i] != right[i]) return left[i].CompareTo(right[i]);
        return 0;
    }

    private void RememberTimedCandidate(int color, int p, int[] rank, int[] protectedOwners, IReadOnlySet<int> plannedCorners,
        Dictionary<int, int> rescues, HashSet<int> invasionCaptures, IReadOnlyList<int> splits, IReadOnlySet<int> singleRescues)
    {
        CheckGenerationDeadline();
        if (bestTimedRank is not null && CompareMoveRanks(rank, bestTimedRank) >= 0) return;
        if (protectedOwners[p] == color || plannedCorners.Contains(p) && !rescues.ContainsKey(p)
            && !invasionCaptures.Contains(p) && !splits.Contains(p) && !singleRescues.Contains(p)) return;
        var trial = Copy();
        if (!trial.Play(color, p)) return;
        string experience = $"{Key(cells)}:{(previous is null ? "" : Key(previous))}:{color}:{p}";
        if (failedCandidates.ContainsKey(experience) || history.Contains(Key(trial.cells)) || IsEye(color, p)) return;
        int captured = cells.Count(c => c == 3 - color) - trial.cells.Count(c => c == 3 - color);
        int lost = trial.StonesLostToImmediateReply(color, p);
        if (captured == 0 && lost > 0 && !trial.HasSafeSnapback(color, p, history)
            || captured > 0 && lost > captured) return;
        CheckGenerationDeadline();
        bestTimedMove = p;
        bestTimedRank = rank;
    }

    private IReadOnlySet<int> PlannedCornerExclusions(int color)
    {
        var planned = FindPlannedCornerPoints(color);
        // 相手のパス直後は、予定地にかかる捕獲も通常の着手検査に通す。
        return ConsecutivePasses == 1
            ? planned.Where(point => !Neighbors(point).Any(stone =>
                cells[stone] == 3 - color && NeighborsOfGroup(stone).Take(2).Count() == 1)).ToHashSet()
            : planned;
    }

    private int? GenerateCore(int color)
    {
        if (color is not (1 or 2)) throw new ArgumentException("invalid color");
        if (ReachedMoveLimit) return null;
        var protectedOwners = ProtectedTerritoryOwners();
        var invasionCaptures = SmallInvasionCapturePoints(color);
        var rescues = AtariRescuePoints(color);
        var twoLibRescues = TwoLibertyRescuePoints(color);
        var twoEyeCompletions = Size == 9 ? FindTwoEyeCompletingMoves(color) : Array.Empty<int>();
        Dictionary<int, (int[] Stones, int Plies)>? captureTargets =
            MoveCount >= 55 && twoEyeCompletions.Count > 0 ? new() : null;
        var largeCaptureThreats = ReadLargeCaptureThreats(color, captureTargets);
        var (deferredEyes, earlyCapture) = captureTargets is null
            ? (new HashSet<int>(), (int?)null)
            : CompareEyeAndCaptureOrder(color, twoEyeCompletions, captureTargets, TimeSpan.FromMilliseconds(35));
        var splits = FindSmallInvasionAtariMoves(color).Concat(FindEdgePocketDefenses(color)).Distinct().ToArray();
        var singleRescues = FindSafeSingleStoneRescueMoves(color);
        // 戦術#23：9路の二眼完成を通常の形回避より優先。既存緊急手と除外検査は維持。
        // 戦術#12: 空盤の初手だけ小目C4を優先し、通常の戦訓検査を通す。
        bool komokuOpening = Size >= 9 && MoveCount == 0 && cells.All(c => c == 0);
        int komoku = 3 * Size + 2;
        // 戦術#24：9/19路序盤は他所の接触だけで空き角への展開を解除しない。緊急順位は維持。
        bool cornerOpening = MoveCount < 8 && (Size is 9 or 19 || !Enumerable.Range(0, cells.Length)
            .Any(p => cells[p] != 0 && Neighbors(p).Any(n => cells[n] == 3 - cells[p])));
        var openCorners = cornerOpening ? FindOpenCornerKomokuMoves() : Array.Empty<int>();
        var plannedCorners = PlannedCornerExclusions(color);
        // 戦術#14: 通常候補は三/四線から。手数だけで解除せず、生きた壁の局所防御は従来順を守る。
        bool expandOpening = Size >= 9
            && !Enumerable.Range(0, cells.Length).Any(q => cells[q] == color && HasRecognizedLife(color, q));
        int LinePenalty(int p)
        {
            int edge = Math.Min(Math.Min(p % Size, Size - 1 - p % Size),
                Math.Min(p / Size, Size - 1 - p / Size));
            return Math.Min(Math.Abs(edge - 2), Math.Abs(edge - 3));
        }
        var skippedInvasions = new HashSet<int>();
        var endgameWatch = AvoidFutileEndgameExtensions && researchPreferredMove is null && !researchUseFixedContinuationPolicy
            && FindLivingEndgameWall(color) is not null
            ? System.Diagnostics.Stopwatch.StartNew() : null;
        if (PreserveUrgentCaptureOnTimeout && Size == 9 && MoveCount >= 40)
            urgentCaptureRoot = new(protectedOwners, plannedCorners, skippedInvasions);
        // 着手できる交点だけを評価する。中断試験のコールバックは従来の順で呼ぶ。
        foreach (int p in Enumerable.Range(0, cells.Length)
            .Where(p => cells[p] == 0 || candidateCheckpoint is not null)
            .Select(p =>
            {
                CheckGenerationDeadline();
                bool ordinary = !rescues.ContainsKey(p) && !invasionCaptures.Contains(p)
                    && !splits.Contains(p) && !singleRescues.Contains(p);
                int Flag(bool value) => value ? 1 : 0;
                int[] rank = [
                    -rescues.GetValueOrDefault(p), -Flag(invasionCaptures.Contains(p)),
                    splits.Contains(p) ? splits.ToList().IndexOf(p) : int.MaxValue,
                    -Flag(singleRescues.Contains(p)),
                    -Flag((twoEyeCompletions.Contains(p) && !deferredEyes.Contains(p)) || p == earlyCapture),
                    -Math.Max(CaptureAndAtariPressure(color, p), largeCaptureThreats.GetValueOrDefault(p)),
                    -Flag(twoLibRescues.Contains(p)),
                    -Flag(ShouldPrioritizeSinglePointEye(color, p, out bool trappedEye)),
                    Flag(ordinary && ((!researchUseFixedContinuationPolicy && trappedEye)
                        || ShouldDeferFutileExtension(color, p) || ShouldDeferImmediateReentry(color, p))),
                    Flag(ordinary && ShouldDeferEmptyTriangle(color, p)),
                    Flag(ordinary && ShouldDeferOneSpaceSplit(color, p)),
                    Flag(ordinary && ShouldDeferExposedSingle(color, p)),
                    Flag(ordinary && ShouldDeferEnclosedExtension(color, p)),
                    -Flag(komokuOpening && p == komoku),
                    openCorners.Contains(p) ? openCorners.ToList().IndexOf(p) : int.MaxValue,
                    Flag(ShouldDeferDumpling(color, p)), expandOpening ? LinePenalty(p) : 0,
                    -Flag(expandOpening && IsOpeningKosumiExpansion(color, p)), p];
                bool skip = ShouldSkipQuietInvasion(color, p, rank, protectedOwners[p])
                    || endgameWatch is not null && ShouldSkipLostEndgameMove(color, p, endgameWatch);
                if (skip) skippedInvasions.Add(p);
                ResearchRanks?.Add(new ResearchMoveRank(p, rank, ordinary));
                // 固定の継続比較は期限切れで枝を破棄するため、代替着手を保存しない。
                if (!skip && (!researchUseFixedContinuationPolicy || candidateCheckpoint is not null))
                    RememberTimedCandidate(color, p, rank, protectedOwners, plannedCorners, rescues, invasionCaptures, splits, singleRescues);
                candidateCheckpoint?.Invoke(bestTimedMove);
                return (point: p, rank);
            })
            .OrderBy(candidate => candidate.point == researchPreferredMove ? 0 : 1)
            .ThenBy(candidate => candidate.rank, Comparer<int[]>.Create(CompareMoveRanks))
            .Select(candidate => candidate.point))
        {
            if (skippedInvasions.Contains(p)) continue;
            if (protectedOwners[p] == color) continue;
            if (plannedCorners.Contains(p) && !rescues.ContainsKey(p)
                && !invasionCaptures.Contains(p) && !splits.Contains(p) && !singleRescues.Contains(p)) continue;
            var trial = Copy();
            if (!trial.Play(color, p)) continue;
            string experience = $"{Key(cells)}:{(previous is null ? "" : Key(previous))}:{color}:{p}";
            if (failedCandidates.TryGetValue(experience, out string? learned))
            {
                Lessons.Avoid(learned);
                continue;
            }
            void Observe(string id, string title)
            {
                Lessons.Observe(id, title);
                Lessons.RecordExample(new(id, Size, Key(cells), color, p));
                failedCandidates[experience] = id;
            }
            if (history.Contains(Key(trial.cells)))
            {
                Observe("repeat-position", "過去の盤面に戻った");
                continue;
            }
            if (IsEye(color, p))
            {
                Observe("fill-eye", "自分の眼を埋めた");
                continue;
            }
            int captured = cells.Count(c => c == 3 - color) - trial.cells.Count(c => c == 3 - color);
            // 取りを伴う場合も、合法な取り返しの損失を観測する。
            // 単純コウで禁止される取り返し、400手目後の存在しない応手は含めない。
            int lost = trial.StonesLostToImmediateReply(color, p);
            bool snapback = captured == 0 && lost > 0 && trial.HasSafeSnapback(color, p, history);
            if (captured == 0 && lost > 0 && !snapback)
            {
                Observe("immediate-capture", "置いた石を次の一手で取られた");
                continue;
            }
            if (captured > 0 && lost > captured)
            {
                Observe("capture-reversal", "石を取った直後に、それより多くの味方を取られた");
                continue;
            }
            int captureAtariPressure = CaptureAndAtariPressure(color, p);
            bool completedTwoEyes = twoEyeCompletions.Contains(p);
            bool formedSinglePointEye = FormsSinglePointEye(color, p);
            Play(color, p);
            if (captureAtariPressure > 0) tacticApplications.Add(new("shared-liberty-pressure", MoveCount, color, p));
            if (completedTwoEyes) tacticApplications.Add(new("complete-two-eyes", MoveCount, color, p));
            if (formedSinglePointEye) tacticApplications.Add(new("form-single-point-eye", MoveCount, color, p));
            if (komokuOpening && p == komoku) tacticApplications.Add(new("komoku-opening", MoveCount, color, p));
            if (!komokuOpening && openCorners.Contains(p)) tacticApplications.Add(new("komoku-corner-plan", MoveCount, color, p));
            if (expandOpening && LinePenalty(p) == 0 && !openCorners.Contains(p)
                && !rescues.ContainsKey(p) && !invasionCaptures.Contains(p) && !splits.Contains(p) && !singleRescues.Contains(p))
                tacticApplications.Add(new("opening-lines", MoveCount, color, p));
            if (twoLibRescues.Contains(p)) tacticApplications.Add(new("rescue-two-lib-chain", MoveCount, color, p));
            if (singleRescues.Contains(p)) tacticApplications.Add(new("safe-single-rescue", MoveCount, color, p));
            if (snapback) tacticApplications.Add(new("resolve-before-pass", MoveCount, color, p));
            if (invasionCaptures.Contains(p)) tacticApplications.Add(new("minimum-invasion-defense", MoveCount, color, p));
            if (rescues.ContainsKey(p)) tacticApplications.Add(new("rescue-atari-chain", MoveCount, color, p));
            if (splits.Contains(p)) tacticApplications.Add(new("split-small-invasion", MoveCount, color, p));
            return p;
        }
        // 自分の地は候補とフォールバックから除外する。残りの合法手がなければパス。
        Play(color, null);
        return null;
    }
}
