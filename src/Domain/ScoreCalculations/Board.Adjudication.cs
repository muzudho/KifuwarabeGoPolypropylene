using System.Diagnostics;

namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed partial class Board
{
    internal const int MaximumAdjudicationSeconds = 30;

    /// <summary>
    ///     <pre>
    ///         ［日本ルール死活研究］終局盤面から両方の手番で対抗読みする。
    ///             - 元盤・アゲハマ・履歴は変更せず、各応手を盤面コピーで実行する。
    ///             - 攻撃は対象連の呼吸点、防御は全合法手とパスを検討する。
    ///             - 生存は独立した一目二眼、または反復除去で残る二つ以上のvital領域で確認する。
    ///             - コウ、反復、手数・時間・節点上限、その他は判定保留。
    ///             - 日本ルールの終局後コウ規定・セキ判定の完全実装ではない。
    ///     </pre>
    /// </summary>
    public AdjudicationReport Adjudicate(TimeSpan budget, int maxDepth = 5, int maxNodes = 20000,
        AdjudicationRules rules = AdjudicationRules.Japanese)
        => AdjudicateCore(budget, maxDepth, maxNodes, rules, tryThreeAttackCapture: false);

    internal AdjudicationReport AdjudicateSgf(TimeSpan budget, AdjudicationRules rules,
        Stopwatch? watch = null, Action<AdjudicationReport>? progress = null)
    {
        watch ??= Stopwatch.StartNew();
        var report = AdjudicateCore(budget, maxDepth: 5, maxNodes: 20000, rules,
            tryThreeAttackCapture: false, includeLocalMutualCaptures: true, watch: watch, progress: progress);
        progress?.Invoke(report with { ElapsedMilliseconds = watch.Elapsed.TotalMilliseconds });
        report = ReviewEnclosedEndgame(report, watch, budget);
        progress?.Invoke(report with { ElapsedMilliseconds = watch.Elapsed.TotalMilliseconds });
        report = ObserveConnectionDefenses(report, watch, budget);
        progress?.Invoke(report with { ElapsedMilliseconds = watch.Elapsed.TotalMilliseconds });
        report = ObserveShortCaptures(report, watch, budget);
        var elapsed = watch.Elapsed;
        return report with { BudgetExhausted = report.BudgetExhausted || elapsed >= budget,
            ElapsedMilliseconds = elapsed.TotalMilliseconds };
    }

    private AdjudicationReport AdjudicateCore(TimeSpan budget, int maxDepth, int maxNodes,
        AdjudicationRules rules, bool tryThreeAttackCapture, bool includeLocalMutualCaptures = false,
        Stopwatch? watch = null, Action<AdjudicationReport>? progress = null)
    {
        if (!Enum.IsDefined(rules)) throw new ArgumentOutOfRangeException(nameof(rules));
        if (budget < TimeSpan.Zero || budget > TimeSpan.FromSeconds(MaximumAdjudicationSeconds))
            throw new ArgumentOutOfRangeException(nameof(budget));
        if (maxDepth < 1 || maxDepth > 12) throw new ArgumentOutOfRangeException(nameof(maxDepth));
        if (maxNodes < 1 || maxNodes > 1000000) throw new ArgumentOutOfRangeException(nameof(maxNodes));
        watch ??= Stopwatch.StartNew();
        int nodes = 0;
        bool exhausted = false;
        var reports = new List<AdjudicationGroup>();
        var visited = new HashSet<int>();
        var chains = new List<(int Color, int[] Stones)>();
        for (int p = 0; p < cells.Length; p++)
        {
            if (cells[p] == 0 || visited.Contains(p)) continue;
            int color = cells[p];
            int[] target = Group(cells, p).stones.Order().ToArray();
            visited.UnionWith(target);
            chains.Add((color, target));
        }
        var partial = progress is null ? null : chains.Select(chain =>
            new AdjudicationGroup(chain.Color, chain.Stones, "Unknown", "この時点では判定を保留", 0)
            {
                StoneStatus = AdjudicationGroup.InterruptedStone
            }).ToArray();
        const string model = "static-regions-simple-ko-v2";
        if (partial is not null) progress!(new(rules.ToString(), model, (AdjudicationGroup[])partial.Clone(), false, 0, 0));

        var rootKo = rules == AdjudicationRules.Japanese ? ObserveJapaneseRootKo(chains, watch, budget) : null;
        // 四つの即時応手は、長い捕獲探索で予算を使い切る前に観測する。
        var sharedLibertiesCapture = watch.Elapsed < budget ? ObserveClosedSharedLibertiesCapture(chains) : null;

        // 長い読みの前に、各連の短い取り返しの証拠を集める。
        var replacements = new Dictionary<int, (ImmediateReplacementEvidence? Immediate, ReplacementAfterOfferEvidence? AfterOffer)>();
        if (rules == AdjudicationRules.Japanese)
        {
            foreach (var (color, target) in chains)
            {
                if (watch.Elapsed >= budget) break;
                var evidence = ObserveReplacement(color, target, watch, budget);
                if (evidence.Immediate is not null || evidence.AfterOffer is not null)
                    replacements.Add(target[0], evidence);
            }
        }
        var localMutualCaptures = includeLocalMutualCaptures ? ObserveLocalMutualCaptures(chains, watch, budget) : null;
        var staticLife = CertifyStaticLife().ToDictionary(c => c.Stones[0]);
        var twoEyeWalls = new Dictionary<int, HashSet<int>>();
        foreach (var (_, target) in chains)
        {
            if (!HasTwoSinglePointEyes(target)) continue;
            var wall = target.ToHashSet();
            foreach (int stone in wall) twoEyeWalls[stone] = wall;
        }
        var shallowNodes = new Dictionary<int, int>();
        var shallowCaptures = new Dictionary<int, OneAttackCaptureEvidence>();
        if (maxDepth > 2 && nodes < maxNodes / 5)
        {
            // アタリの連には浅い読みを先に配り、深い読みの節点を残す。
            var candidates = chains.Where(chain => !staticLife.ContainsKey(chain.Stones[0]))
                .Select(chain => (chain.Color, chain.Stones, Liberties: chain.Stones.SelectMany(Neighbors)
                    .Where(point => cells[point] == 0).Distinct().Take(2).ToArray()))
                .Where(chain => chain.Liberties.Length == 1).ToArray();
            if (candidates.Length != 0)
            {
                int perChain = Math.Min(256, (maxNodes / 5) / candidates.Length);
                foreach (var (color, target, liberties) in candidates)
                {
                    if (perChain < 4 || watch.Elapsed >= budget) break;
                    int start = nodes;
                    var replies = new List<OneAttackCaptureReply>();
                    var proof = Probe(color, target, 2, nodes + perChain, replies);
                    if (proof.Captured)
                    {
                        int attackFirstPoint = liberties[0];
                        shallowCaptures.Add(target[0], new(attackFirstPoint)
                        {
                            AttackFirstKoRecapturePoint = proof.AttackFirstKoRecapturePoint,
                            DefenderFirstLegalMoves = replies.Count,
                            DefenderFirstExceptions = replies.Where(reply => reply.AttackerReply != attackFirstPoint
                                || reply.KoRecapturePoint != proof.AttackFirstKoRecapturePoint).ToArray()
                        });
                    }
                    shallowNodes.Add(target[0], nodes - start);
                }
            }
        }
        var adjacentLibertyCaptures = new HashSet<int>();
        if (Size == 9 && height == 9 && maxDepth > 4 && maxNodes >= 2000)
        {
            // 端で隣り合う二呼吸点の浅い読みを、深い読みより先に各連へ配る。
            int ceiling = nodes + maxNodes / 10;
            foreach (var (color, target) in chains)
            {
                if (nodes >= ceiling || watch.Elapsed >= budget) break;
                if (staticLife.ContainsKey(target[0])) continue;
                int[] liberties = target.SelectMany(Neighbors).Where(point => cells[point] == 0)
                    .Distinct().Take(3).ToArray();
                if (liberties.Length != 2 || !Neighbors(liberties[0]).Contains(liberties[1])) continue;
                if (!liberties.All(point => point < Size || point >= Size * (Size - 1)
                        || point % Size == 0 || point % Size == Size - 1)) continue;

                int start = nodes;
                if (Probe(color, target, 5, Math.Min(ceiling, start + 800)).Captured)
                    adjacentLibertyCaptures.Add(target[0]);
                shallowNodes[target[0]] = nodes - start;
            }
        }
        var threeAttackCaptures = new HashSet<int>();
        if (tryThreeAttackCapture && Size == 9 && height == 9 && maxDepth >= 5)
        {
            // 攻撃三着手を、攻撃先手の五手と防御先手の六手で確認する。
            var candidates = chains.Where(chain => !staticLife.ContainsKey(chain.Stones[0])
                && !twoEyeWalls.ContainsKey(chain.Stones[0])
                && NeighborsOfGroup(chain.Stones[0]).Take(4).Count() == 3).ToArray();
            // 先行探索に最大四分の三を配り、残りを他の連と通常探索に残す。
            int ceiling = nodes + (maxNodes - nodes) * 3 / 4;
            for (int index = 0; index < candidates.Length; index++)
            {
                if (nodes >= ceiling || watch.Elapsed >= budget) break;
                var (color, target) = candidates[index];
                int start = nodes;
                int chainCeiling = nodes + (ceiling - nodes) / (candidates.Length - index);
                if (Probe(color, target, 5, chainCeiling, defenderDepthLimit: 6).Captured)
                    threeAttackCaptures.Add(target[0]);
                shallowNodes[target[0]] = nodes - start;
            }
        }
        foreach (var (color, target) in chains)
        {
            int startNodes = nodes;
            string status = "Unknown", reason;
            int[][]? vitalRegions = null;
            OneAttackCaptureEvidence? oneAttackCapture = null;
            string stoneStatus = AdjudicationGroup.UndeterminedStone;
            string? stoneStatusReason = null;
            int[]? closedRegion = null;
            if (twoEyeWalls.ContainsKey(target[0]))
            {
                status = "AliveByTwoEyes";
                stoneStatus = AdjudicationGroup.AliveStone;
                reason = "同じ連に独立した一目の眼が二つある";
            }
            else if (staticLife.TryGetValue(target[0], out var certificate))
            {
                status = "AliveByStaticRegions";
                stoneStatus = AdjudicationGroup.AliveStone;
                reason = "境界連を反復除去しても二つ以上のvital空点領域が残る。自殺禁止下の静的生存十分条件";
                // 公開JSON用の配列を変更されても、盤面キャッシュの証拠を壊さない。
                vitalRegions = certificate.VitalRegions.Select(region => (int[])region.Clone()).ToArray();
            }
            else
            {
                if (watch.Elapsed < budget)
                    closedRegion = FindClosedDeadRegion(color, target, twoEyeWalls);
                bool shallow = shallowCaptures.TryGetValue(target[0], out var shallowEvidence);
                // 防御側がパスを続けると、攻撃の１着手で対象連の呼吸点を減らせるのは最大１つ。
                // 深さ５の攻撃は最大３着手なので、４呼吸点以上の連はこの段階では保留する。
                bool tooManyLiberties = Size == 9 && height == 9 && maxDepth == 5
                    && watch.Elapsed < budget && nodes < maxNodes
                    && target.SelectMany(Neighbors).Where(point => cells[point] == 0).Distinct()
                        .Take(4).Count() == 4;
                var proof = shallow || adjacentLibertyCaptures.Contains(target[0]) || threeAttackCaptures.Contains(target[0]) ? (Captured: true, KoOrCycle: false, AttackFirstKoRecapturePoint: (int?)null)
                    : tooManyLiberties ? (Captured: false, KoOrCycle: false, AttackFirstKoRecapturePoint: (int?)null) : Probe(color, target, maxDepth, maxNodes);
                if (proof.Captured)
                {
                    status = "CapturableUnderSimpleKo";
                    oneAttackCapture = shallowEvidence;
                    reason = "攻撃先手・防御先手の双方で有限捕獲を確認。公式の死石認定ではない";
                }
                else reason = exhausted ? "時間または節点上限"
                    : proof.KoOrCycle ? "コウまたは反復が関係し判定保留"
                    : "探索範囲では確定せず。セキ・生存・死を区別できない";
                if (closedRegion is not null)
                {
                    stoneStatus = AdjudicationGroup.DeadStone;
                    stoneStatusReason = "領域内の全交点が同じ二眼の相手連に接し、取られた跡でも眼を作れない";
                }
                else if (!proof.Captured && watch.Elapsed >= budget)
                {
                    stoneStatus = AdjudicationGroup.InterruptedStone;
                    reason = "時間上限に達したため判定を中断";
                }
            }
            var replacement = replacements.GetValueOrDefault(target[0]);
            var group = new AdjudicationGroup(color, target, status, reason,
                nodes - startNodes + shallowNodes.GetValueOrDefault(target[0]), vitalRegions)
            {
                StoneStatus = stoneStatus,
                StoneStatusReason = stoneStatusReason,
                ClosedDeadRegion = closedRegion,
                ImmediateReplacement = replacement.Immediate,
                ReplacementAfterOffer = replacement.AfterOffer,
                OneAttackCapture = oneAttackCapture
            };
            if (partial is not null)
            {
                partial[reports.Count] = group;
                progress!(new(rules.ToString(), model, (AdjudicationGroup[])partial.Clone(),
                    exhausted, nodes, watch.Elapsed.TotalMilliseconds)
                {
                    ClosedSharedLibertiesCapture = sharedLibertiesCapture,
                    LocalMutualCaptures = localMutualCaptures,
                    JapaneseRootKo = rootKo
                });
            }
            reports.Add(group);
        }
        var mutualCapture = exhausted ? null : ObserveClosedMutualCapture(reports);
        return new(rules.ToString(), model, reports.ToArray(), exhausted, nodes, watch.Elapsed.TotalMilliseconds)
        {
            ClosedMutualCapture = mutualCapture,
            ClosedSharedLibertiesCapture = sharedLibertiesCapture,
            LocalMutualCaptures = localMutualCaptures,
            JapaneseRootKo = rootKo
        };

        (bool Captured, bool KoOrCycle, int? AttackFirstKoRecapturePoint) Probe(int color, int[] target, int depthLimit, int nodeCeiling,
            List<OneAttackCaptureReply>? oneAttackReplies = null, int? defenderDepthLimit = null)
        {
            bool koOrCycle = false;
            int? attackFirstKoRecapturePoint = null;
            (int Point, int? KoRecapturePoint)? lastOnePlyCapture = null;
            var path = new HashSet<string>();
            var provedPositions = defenderDepthLimit.HasValue ? new Dictionary<(string Board, string Previous, int Turn, int Depth), HashSet<string>>() : null;
            HashSet<string>? lastProofPositions = null;
            bool captured = Capture(AdjudicationCopy(sharePosition: true), 3 - color, depthLimit) == true
                && Capture(AdjudicationCopy(sharePosition: true), color, defenderDepthLimit ?? depthLimit) == true;
            return (captured, koOrCycle, attackFirstKoRecapturePoint);

            bool? Capture(Board position, int side, int depth)
            {
                if (watch.Elapsed >= budget || nodes >= maxNodes)
                { exhausted = true; return null; }
                if (nodes >= nodeCeiling) return null;
                int survivor = Array.FindIndex(target, point => position.cells[point] == color);
                if (survivor < 0)
                {
                    nodes++;
                    lastProofPositions = null;
                    return true;
                }
                // 元の連は、伸びたりつながったりしても一部だけ取られて分かれることはない。
                // 単純コウの合法手は直前の盤面にも依存する。
                var memoKey = provedPositions is null ? default
                    : (position.PositionKey, position.previous is null ? "" : Key(position.previous), side, depth);
                if (provedPositions is not null && provedPositions.TryGetValue(memoKey, out var known)
                    // 成功した枝に現れる盤面を保持し、現在の経路に戻る証明は再利用しない。
                    && !known.Overlaps(path))
                {
                    lastProofPositions = known;
                    return true;
                }
                nodes++;
                var stones = position.Group(position.cells, target[survivor]).stones;
                if (position.HasTwoSinglePointEyes(stones)) return false;
                if (depth == 0) return null;
                if (defenderDepthLimit.HasValue)
                {
                    int attacksLeft = (depth + (side != color ? 1 : 0)) / 2;
                    if (stones.SelectMany(position.Neighbors).Where(q => position.cells[q] == 0)
                        .Distinct().Take(attacksLeft + 1).Count() > attacksLeft)
                        return null;
                }
                string key = position.PositionKey + ":" + side;
                if (!path.Add(key)) { koOrCycle = true; return null; }
                try
                {
                    bool attacker = side != color;
                    // 攻撃手を限定しても、成立した強制捕獲は証拠になる。
                    // 不成立から生存・死を逆算してはいけない。
                    IEnumerable<int?> candidates = attacker
                        ? stones.SelectMany(position.Neighbors).Where(q => position.cells[q] == 0)
                            .Distinct().Order().Select(q => (int?)q)
                        : Enumerable.Range(0, cells.Length).Where(q => position.cells[q] == 0)
                            .Select(q => (int?)q).Append(null);
                    bool unknown = false;
                    var proofPositions = provedPositions is null ? null : new HashSet<string> { key };
                    foreach (int? move in candidates)
                    {
                        if (watch.Elapsed >= budget || nodes >= maxNodes)
                        { exhausted = true; return null; }
                        if (nodes >= nodeCeiling) return null;
                        Board next = position.AdjudicationCopy(sharePosition: true);
                        if (!next.Play(side, move, recordResearchHistory: false))
                        {
                            // 単純コウだけで拒否された着手を、通常の非合法手と区別する。
                            if (move is not null && position.previous is not null)
                            {
                                Board withoutKo = position.AdjudicationCopy(sharePosition: true);
                                withoutKo.previous = null;
                                if (withoutKo.Play(side, move, recordResearchHistory: false)) { koOrCycle = true; unknown = true; }
                            }
                            continue;
                        }
                        if (provedPositions is not null && move is int played)
                        {
                            int taken = side == 1 ? next.BlackPrisoners - position.BlackPrisoners
                                : next.WhitePrisoners - position.WhitePrisoners;
                            if (taken == 1 && DetectConfirmationKo(position, next, side, played) is not null)
                            {
                                koOrCycle = true;
                                if (!attacker) return null;
                                unknown = true;
                                continue;
                            }
                        }
                        bool? captured = Capture(next, 3 - side, depth - 1);
                        if (captured == true && proofPositions is not null && lastProofPositions is not null)
                            proofPositions.UnionWith(lastProofPositions);
                        if (attacker && captured == true)
                        {
                            if (oneAttackReplies is not null && move is int capturePoint)
                            {
                                int taken = side == 1 ? next.BlackPrisoners - position.BlackPrisoners
                                    : next.WhitePrisoners - position.WhitePrisoners;
                                int? recapture = taken == 1
                                    && DetectConfirmationKo(position, next, side, capturePoint) is ConfirmationKo ko
                                    ? ko.Low == capturePoint ? ko.High : ko.Low
                                    : null;
                                if (depth == depthLimit) attackFirstKoRecapturePoint = recapture;
                                if (depth == 1) lastOnePlyCapture = (capturePoint, recapture);
                            }
                            if (proofPositions is not null)
                            {
                                provedPositions![memoKey] = proofPositions;
                                lastProofPositions = proofPositions;
                            }
                            return true;
                        }
                        if (!attacker && captured == false) return false;
                        if (oneAttackReplies is not null && depth == depthLimit && captured == true
                            && lastOnePlyCapture is { } reply)
                            oneAttackReplies.Add(new(move, reply.Point) { KoRecapturePoint = reply.KoRecapturePoint });
                        // 防御の一枝が未確認なら、この節点で強制捕獲の証拠は作れない。
                        if (!attacker && captured is null && (defenderDepthLimit.HasValue || Size == 19 && height == 19 && depthLimit == 5 && maxNodes >= 10000))
                            return null;
                        if (captured is null) unknown = true;
                    }
                    if (!unknown && !attacker && proofPositions is not null)
                    {
                        provedPositions![memoKey] = proofPositions;
                        lastProofPositions = proofPositions;
                    }
                    return unknown ? null : !attacker;
                }
                finally { path.Remove(key); }
            }
        }
    }

    // 保守的な死の証明。領域の全交点が同じ二眼の相手連に接するなら、相手は
    // 自分の二眼を保ったまま領域を埋められる。取った跡への打ち直しでも眼はできない。
    private int[]? FindClosedDeadRegion(int color, int[] target, Dictionary<int, HashSet<int>> twoEyeWalls)
    {
        int boundary = target.SelectMany(Neighbors).FirstOrDefault(point => cells[point] == 3 - color
            && twoEyeWalls.ContainsKey(point), -1);
        if (boundary < 0) return null;
        var wall = twoEyeWalls[boundary];
        var visited = new HashSet<int> { target[0] };
        var pending = new Queue<int>();
        pending.Enqueue(target[0]);
        while (pending.TryDequeue(out int point))
        {
            if (cells[point] == 3 - color || !Neighbors(point).Any(wall.Contains)) return null;
            foreach (int next in Neighbors(point))
                if (!wall.Contains(next) && visited.Add(next)) pending.Enqueue(next);
        }
        return visited.Order().ToArray();
    }

    // 時間内に確認できた石と空点の組だけを示す。履歴はこの観測の対象外。
    private JapaneseRootKoObservation? ObserveJapaneseRootKo(List<(int Color, int[] Stones)> chains,
        Stopwatch watch, TimeSpan budget)
    {
        var pairs = new List<CurrentKoPair>();
        foreach (var (_, stones) in chains)
        {
            if (watch.Elapsed >= budget) break;
            if (stones.Length != 1) continue;
            int occupied = stones[0];
            var liberties = Neighbors(occupied).Where(point => cells[point] == 0).ToArray();
            if (liberties.Length != 1) continue;
            int empty = liberties[0];
            if (HasCurrentConfirmationKoShape(new(Math.Min(occupied, empty), Math.Max(occupied, empty))))
                pairs.Add(new(occupied, empty));
        }
        return pairs.Count == 0 ? null : new(pairs.ToArray());
    }

    public FinalScoreReview ReviewFinalScore(double komi, AdjudicationRules rules, TimeSpan budget)
    {
        if (!double.IsFinite(komi)) throw new ArgumentException("invalid komi");
        if (ConsecutivePasses < 2) throw new ArgumentException("game not finished; pass twice");
        int maxNodes = Size == 9 && height == 9 ? 30000 : 20000;
        var life = AdjudicateCore(budget, maxDepth: 5, maxNodes, rules, tryThreeAttackCapture: true);
        // CapturableUnderSimpleKoを日本ルールの死石へ勝手に格上げしない。
        // 現在は原盤をそのまま採点し、生死の検討結果を同じ応答に添える。
        FinalScoreReview review;
        if (rules == AdjudicationRules.Japanese)
        {
            var score = ScoreTerritory(komi);
            review = new(life, score.Difference, score.Result);
        }
        else
        {
            var area = Score(komi);
            review = new(life, area.Difference, area.Result);
        }
        int eyePointsEach = life.ClosedMutualCapture is null ? 0 : 1;
        int sharedPoints = life.ClosedMutualCapture is not null ? 1
            : life.ClosedSharedLibertiesCapture?.SharedLiberties.Length ?? 0;
        if (sharedPoints == 0) return review;
        MutualLifeScoreHypothesis hypothesis;
        if (rules == AdjudicationRules.Japanese)
        {
            var score = ResearchScoreTerritoryWithSeki(komi, life.Groups.Select(group => group.Stones[0]));
            // セキの地を除いた後も、通常の日本式と同じく取られた側から引く。
            hypothesis = new(score.BlackScore, score.WhiteScore, 0, 0, 0);
        }
        else
        {
            double sharedPointsEach = sharedPoints / 2.0;
            double emptyPointsEach = eyePointsEach + sharedPointsEach;
            hypothesis = new(cells.Count(c => c == 1) + emptyPointsEach,
                cells.Count(c => c == 2) + emptyPointsEach + komi, eyePointsEach, eyePointsEach, sharedPointsEach);
        }
        return review with { ScoreIfBothGroupsAreInMutualLife = hypothesis };
    }

    /// <summary>
    ///     <pre>
    ///         黒白一連ずつの全盤で、各一眼と共通の一呼吸点を持つ相互捕獲の形を観測する。
    ///             - 自分の眼か共有点を先に埋める四手すべてで、相手の即時捕獲を確認する。
    ///             - 捕獲後の新生石は読まず、公式の死活は判定しない。
    ///     </pre>
    /// </summary>
    private ClosedMutualCaptureEvidence? ObserveClosedMutualCapture(List<AdjudicationGroup> groups)
    {
        if (groups.Count != 2 || groups[0].Color == groups[1].Color || cells.Count(c => c == 0) != 3)
            return null;
        int black = groups.Single(group => group.Color == 1).Stones[0];
        int white = groups.Single(group => group.Color == 2).Stones[0];
        return ResearchLocalMutualCapture(black, white) is { } evidence
            ? new(evidence.BlackEye, evidence.WhiteEye, evidence.SharedLiberty, evidence.Replies)
            : null;
    }

    /// <summary>
    ///     <pre>
    ///         指定した黒白の連が、一眼ずつと共有呼吸点一つを持つ場合に四つの即時捕獲を確認する。
    ///         実盤の石を残したまま再生する。外側の応手全体や、その後の死活は調べない。
    ///     </pre>
    /// </summary>
    internal (int BlackEye, int WhiteEye, int SharedLiberty, MutualCaptureReply[] Replies)?
        ResearchLocalMutualCapture(int blackAnchor, int whiteAnchor)
    {
        if ((uint)blackAnchor >= (uint)cells.Length || (uint)whiteAnchor >= (uint)cells.Length
            || cells[blackAnchor] != 1 || cells[whiteAnchor] != 2) return null;
        var black = Group(cells, blackAnchor).stones;
        var white = Group(cells, whiteAnchor).stones;
        var blackLiberties = NeighborsOfGroup(blackAnchor).Take(3).ToArray();
        var whiteLiberties = NeighborsOfGroup(whiteAnchor).Take(3).ToArray();
        var common = blackLiberties.Intersect(whiteLiberties).ToArray();
        if (blackLiberties.Length != 2 || whiteLiberties.Length != 2 || common.Length != 1) return null;
        int shared = common[0];
        int blackEye = blackLiberties.Single(p => p != shared);
        int whiteEye = whiteLiberties.Single(p => p != shared);
        if (!Neighbors(blackEye).All(black.Contains) || !Neighbors(whiteEye).All(white.Contains)) return null;
        if (AdjudicationCopy().Play(1, whiteEye) || AdjudicationCopy().Play(2, blackEye)) return null;

        return ObserveMutualCaptureReplies(black, white, (blackEye, shared), (whiteEye, shared)) is { } replies
            ? (blackEye, whiteEye, shared, replies)
            : null;
    }

    /// <summary>
    ///     <pre>
    ///         ［日本ルール死活研究］アタリの一石か二石を取った直後の打って返しを記録する。
    ///             - 取り跡への合法着手で相手着手を含む二石以上を取り返す型に限定する。
    ///             - 新生石の静的生存の証拠がある場合も、元の石の公式死活や得点は決定しない。
    ///     </pre>
    /// </summary>
    private (ImmediateReplacementEvidence? Immediate, ReplacementAfterOfferEvidence? AfterOffer)
        ObserveReplacement(int color, int[] target, Stopwatch watch, TimeSpan budget)
    {
        if (target.Length > 2) return default;
        var liberties = NeighborsOfGroup(target[0]).Take(2).ToArray();
        if (liberties.Length != 1) return default;
        int attack = liberties[0], enemy = 3 - color;

        var attacked = AdjudicationCopy();
        if (!attacked.Play(enemy, attack) || target.Any(p => attacked.cells[p] == color)) return default;
        if (FindReplacementCapture(attacked, color, attack, target) is { } direct)
        {
            int[] newLiberties = direct.Position.NeighborsOfGroup(direct.Point).Order().ToArray();
            return (new(attack, direct.Point, direct.Removed, newLiberties,
                ReplacementVitalRegions(direct.Position, color, direct.Point))
            {
                CertifiedDirectAtariDefenses = ObserveReplacementAtariDefenses(direct.Position, color, direct.Point, newLiberties)
            }, null);
        }
        return (null, target.Length == 2 ? ObserveReplacementAfterOffer(attacked, color, attack, target, watch, budget) : null);
    }

    // 二石の取り跡で一石をアタリに差し出し、パスを含む全合法応手に短い取り返しがあるか調べる。
    // 手を尽くせない場合は証拠を返さない。取り返した石の生存は判定しない。
    private static ReplacementAfterOfferEvidence? ObserveReplacementAfterOffer(
        Board attacked, int color, int attack, int[] target, Stopwatch watch, TimeSpan budget)
    {
        if (attacked.cells.Count(c => c == 0) > 128) return null;
        int enemy = 3 - color;
        foreach (int offer in target)
        {
            var offered = attacked.AdjudicationCopy();
            if (!offered.Play(color, offer) || offered.cells[attack] != enemy) continue;
            int other = target.Single(p => p != offer);
            if (!offered.NeighborsOfGroup(offer).SequenceEqual(new[] { other })) continue;
            var possible = Enumerable.Range(0, offered.cells.Length).Where(p => offered.cells[p] == 0)
                .Select(p => (int?)p).Append(null);
            ReplacementOfferReply? ifTaken = null, ifPasses = null;
            int checkedReplies = 0;
            bool refuted = false;
            foreach (int? reply in possible)
            {
                if (watch.Elapsed >= budget) return null;
                var pressed = offered.AdjudicationCopy();
                if (!pressed.Play(enemy, reply)) continue;
                checkedReplies++;
                if (FindReplacementCapture(pressed, color, attack, target) is not { } ending)
                {
                    refuted = true;
                    break;
                }
                if (pressed.cells[offer] != color)
                    ifTaken = new(reply, ending.Point, ending.Removed);
                if (reply is null)
                    ifPasses = new(null, ending.Point, ending.Removed);
            }
            if (!refuted && ifTaken is not null && ifPasses is not null)
                return new(attack, offer, checkedReplies, ifTaken, ifPasses);
        }
        return null;
    }

    private static (Board Position, int Point, int[] Removed)? FindReplacementCapture(
        Board attacked, int color, int attack, int[] target)
    {
        int enemy = 3 - color;
        if (attacked.cells[attack] != enemy) return null;
        foreach (int reply in target)
        {
            var recaptured = attacked.AdjudicationCopy();
            if (!recaptured.Play(color, reply) || recaptured.cells[attack] != 0) continue;
            int[] removed = Enumerable.Range(0, attacked.cells.Length)
                .Where(p => attacked.cells[p] == enemy && recaptured.cells[p] == 0).ToArray();
            if (removed.Length >= 2) return (recaptured, reply, removed);
        }
        return null;
    }

    // 新生石に直接アタリを掛けた場合だけ、伸びとアタリ石の取りで静的生存になる応手を探す。
    // 他の準備手や長い攻防を含まない局所証拠として返す。
    private static ReplacementAtariDefense[]? ObserveReplacementAtariDefenses(
        Board replacement, int color, int stone, int[] liberties)
    {
        if (liberties.Length != 2) return null;
        var defenses = new List<ReplacementAtariDefense>();
        int enemy = 3 - color;
        foreach (int atari in liberties)
        {
            var pressed = replacement.AdjudicationCopy();
            if (!pressed.Play(enemy, atari) || pressed.cells[stone] != color) continue;
            int[] remaining = pressed.NeighborsOfGroup(stone).Take(2).ToArray();
            if (remaining.Length != 1) continue;
            int[] attackerLiberties = pressed.NeighborsOfGroup(atari).Take(2).ToArray();
            var candidates = attackerLiberties.Length == 1
                ? remaining.Concat(attackerLiberties).Distinct().Order() : remaining.AsEnumerable();
            foreach (int response in candidates)
            {
                var defended = pressed.AdjudicationCopy();
                if (!defended.Play(color, response)
                    || ReplacementVitalRegions(defended, color, stone) is not { } vital) continue;
                defenses.Add(new(atari, response, vital));
                break;
            }
        }
        return defenses.Count == 0 ? null : defenses.ToArray();
    }

    private static int[][]? ReplacementVitalRegions(Board position, int color, int stone)
    {
        return position.CertifyStaticLife()
            .FirstOrDefault(candidate => candidate.Color == color && candidate.Stones.Contains(stone))
            ?.VitalRegions.Select(region => (int[])region.Clone()).ToArray();
    }

    // 終局時の２パス・研究400手上限を、検討盤の着手禁止にはしない。
    private Board AdjudicationCopy(bool sharePosition = false) => new(Size)
    {
        EnforceResearchMoveLimit = false,
        // Probe では着手が盤配列を差し替える。親と子は既存の配列を読むだけ。
        height = height,
        cells = sharePosition ? cells : (int[])cells.Clone(),
        previous = sharePosition ? previous : (int[]?)previous?.Clone(),
        BlackPrisoners = BlackPrisoners, WhitePrisoners = WhitePrisoners
    };

    private bool HasTwoSinglePointEyes(IEnumerable<int> stones)
    {
        var chain = stones.ToHashSet();
        return chain.SelectMany(Neighbors).Where(q => cells[q] == 0).Distinct()
            .Count(q => Neighbors(q).All(chain.Contains)) >= 2;
    }
}
