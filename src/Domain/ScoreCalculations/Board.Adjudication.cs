using System.Diagnostics;

namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed partial class Board
{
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
    {
        if (!Enum.IsDefined(rules)) throw new ArgumentOutOfRangeException(nameof(rules));
        if (budget < TimeSpan.Zero || budget > TimeSpan.FromSeconds(30))
            throw new ArgumentOutOfRangeException(nameof(budget));
        if (maxDepth < 1 || maxDepth > 12) throw new ArgumentOutOfRangeException(nameof(maxDepth));
        if (maxNodes < 1 || maxNodes > 1000000) throw new ArgumentOutOfRangeException(nameof(maxNodes));
        var watch = Stopwatch.StartNew();
        int nodes = 0;
        bool exhausted = false;
        var reports = new List<AdjudicationGroup>();
        var visited = new HashSet<int>();
        var staticLife = CertifyStaticLife().ToDictionary(c => c.Stones[0]);
        for (int p = 0; p < cells.Length; p++)
        {
            if (cells[p] == 0 || visited.Contains(p)) continue;
            int color = cells[p];
            int[] target = Group(cells, p).stones.Order().ToArray();
            visited.UnionWith(target);
            int startNodes = nodes;
            string status = "Unknown", reason;
            int[][]? vitalRegions = null;
            if (HasTwoSinglePointEyes(target))
            {
                status = "AliveByTwoEyes";
                reason = "同じ連に独立した一目の眼が二つある";
            }
            else if (staticLife.TryGetValue(target[0], out var certificate))
            {
                status = "AliveByStaticRegions";
                reason = "境界連を反復除去しても二つ以上のvital空点領域が残る。自殺禁止下の静的生存十分条件";
                vitalRegions = certificate.VitalRegions;
            }
            else
            {
                bool koOrCycle = false;
                var path = new HashSet<string>();
                bool? attackerFirst = Capture(AdjudicationCopy(), 3 - color, maxDepth);
                bool? defenderFirst = attackerFirst == true
                    ? Capture(AdjudicationCopy(), color, maxDepth) : null;
                if (attackerFirst == true && defenderFirst == true)
                {
                    status = "CapturableUnderSimpleKo";
                    reason = "攻撃先手・防御先手の双方で有限捕獲を確認。公式の死石認定ではない";
                }
                else reason = exhausted ? "時間または節点上限"
                    : koOrCycle ? "コウまたは反復が関係し判定保留"
                    : "探索範囲では確定せず。セキ・生存・死を区別できない";

                bool? Capture(Board position, int side, int depth)
                {
                    if (watch.Elapsed >= budget || nodes >= maxNodes)
                    { exhausted = true; return null; }
                    nodes++;
                    if (target.All(q => position.cells[q] != color)) return true;
                    if (position.HasTwoSinglePointEyes(position.Group(position.cells, target.First(q => position.cells[q] == color)).stones))
                        return false;
                    if (depth == 0) return null;
                    string key = position.PositionKey + ":" + side;
                    if (!path.Add(key)) { koOrCycle = true; return null; }
                    try
                    {
                        bool attacker = side != color;
                        // 攻撃手を限定しても、成立した強制捕獲は証拠になる。
                        // 不成立から生存・死を逆算してはいけない。
                        IEnumerable<int?> candidates = attacker
                            ? target.Where(q => position.cells[q] == color)
                                .SelectMany(q => position.Group(position.cells, q).stones)
                                .SelectMany(position.Neighbors).Where(q => position.cells[q] == 0)
                                .Distinct().Order().Select(q => (int?)q)
                            : Enumerable.Range(0, cells.Length).Where(q => position.cells[q] == 0)
                                .Select(q => (int?)q).Append(null);
                        bool unknown = false;
                        foreach (int? move in candidates)
                        {
                            if (watch.Elapsed >= budget || nodes >= maxNodes)
                            { exhausted = true; return null; }
                            Board next = position.AdjudicationCopy();
                            if (!next.Play(side, move))
                            {
                                // 単純コウだけで拒否された着手を、通常の非合法手と区別する。
                                if (move is not null && position.previous is not null)
                                {
                                    Board withoutKo = position.AdjudicationCopy();
                                    withoutKo.previous = null;
                                    if (withoutKo.Play(side, move)) { koOrCycle = true; unknown = true; }
                                }
                                continue;
                            }
                            bool? captured = Capture(next, 3 - side, depth - 1);
                            if (attacker && captured == true) return true;
                            if (!attacker && captured == false) return false;
                            if (captured is null) unknown = true;
                        }
                        return unknown ? null : !attacker;
                    }
                    finally { path.Remove(key); }
                }
            }
            reports.Add(new(color, target, status, reason, nodes - startNodes, vitalRegions));
        }
        return new(rules.ToString(), "static-regions-simple-ko-v2", reports.ToArray(), exhausted, nodes, watch.Elapsed.TotalMilliseconds);
    }

    public FinalScoreReview ReviewFinalScore(double komi, AdjudicationRules rules, TimeSpan budget)
    {
        if (!double.IsFinite(komi)) throw new ArgumentException("invalid komi");
        if (ConsecutivePasses < 2) throw new ArgumentException("game not finished; pass twice");
        var life = Adjudicate(budget, rules: rules);
        // CapturableUnderSimpleKoを日本ルールの死石へ勝手に格上げしない。
        // 現在は原盤をそのまま採点し、生死の検討結果を同じ応答に添える。
        if (rules == AdjudicationRules.Japanese)
        {
            var score = ScoreTerritory(komi);
            return new(life, score.Difference, score.Result);
        }
        var area = Score(komi);
        return new(life, area.Difference, area.Result);
    }

    // 終局時の２パス・研究400手上限を、検討盤の着手禁止にはしない。
    private Board AdjudicationCopy() => new(Size)
    {
        EnforceResearchMoveLimit = false,
        cells = (int[])cells.Clone(), previous = previous is null ? null : (int[])previous.Clone(),
        BlackPrisoners = BlackPrisoners, WhitePrisoners = WhitePrisoners
    };

    private bool HasTwoSinglePointEyes(IEnumerable<int> stones)
    {
        var chain = stones.ToHashSet();
        return chain.SelectMany(Neighbors).Where(q => cells[q] == 0).Distinct()
            .Count(q => Neighbors(q).All(chain.Contains)) >= 2;
    }
}
