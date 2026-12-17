using System.Diagnostics;

namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed record ConnectionDefenseReply(int? AttackerMove, int DefenderMove,
    ConnectionDefenseFinish[]? SecondReplies);
public sealed record ConnectionDefenseFinish(int? AttackerMove, int DefenderMove, int Anchor);
public sealed record ConnectionDefenseEvidence(int DefenderFirstPoint, ConnectionDefenseReply[] AttackerFirstReplies, int Nodes)
{
    public string Model => "bounded-connection-defense-ordinary-simple-ko";
}

public sealed partial class Board
{
    /// <summary>
    ///     <pre>
    ///         ［生きた連への連絡］単純コウ・自殺禁止の検討手順を返す。
    ///             - 9路の盤端と19路全体で、三呼吸点の単石を対象とする。
    ///             - 相手が先でも全合法応手とパスに対し、二着手以内の連絡を確かめる。
    ///             - 連絡先は元の盤ですでに生存が確認された味方の連に限る。
    ///             - 着手後の連でも静的生存の証拠を確かめる。
    ///             - SGFの診断用。死活の分類と採点はそのままにする。
    ///     </pre>
    /// </summary>
    private AdjudicationReport ObserveConnectionDefenses(AdjudicationReport report, Stopwatch watch, TimeSpan budget)
    {
        if (Size != height || Size is not (9 or 19) || watch.Elapsed >= budget) return report;
        var groups = report.Groups.Select(group =>
        {
            int target = group.Stones[0], side = group.Color;
            if (watch.Elapsed >= budget || group.Status != "Unknown" || group.Stones.Length != 1
                || (Size == 9 && Neighbors(target).Count() == 4) || NeighborsOfGroup(target).Count() != 3) return group;
            var anchors = report.Groups.Where(anchor => anchor.Color == side
                && anchor.Status is ("AliveByTwoEyes" or "AliveByStaticRegions")).Select(anchor => anchor.Stones[0]).ToArray();
            if (anchors.Length == 0) return group;
            var evidence = ObserveConnectionDefense(target, side, anchors, watch, budget);
            return evidence is null ? group : group with { ConnectionDefense = evidence };
        }).ToArray();
        return report with { Groups = groups, ElapsedMilliseconds = watch.Elapsed.TotalMilliseconds };
    }

    private ConnectionDefenseEvidence? ObserveConnectionDefense(int target, int side, int[] anchors,
        Stopwatch watch, TimeSpan budget)
    {
        const int nodeLimit = 1400;
        int nodes = 0;
        bool Stopped() => nodes >= nodeLimit || watch.Elapsed >= budget;
        int enemy = 3 - side;
        Board? TryPlay(Board board, int color, int? p)
        {
            if (Stopped()) return null;
            nodes++;
            Board child = board.AdjudicationCopy(sharePosition: true);
            return child.Play(color, p, recordResearchHistory: false) ? child : null;
        }

        IEnumerable<int?> AttackPoints(Board board)
        {
            yield return null;
            for (int p = 0; p < board.cells.Length; p++) if (board.cells[p] == 0) yield return p;
        }

        (int Move, int Anchor)? Connect(Board board)
        {
            if (board.cells[target] != side) return null;
            foreach (int point in board.NeighborsOfGroup(target).Order())
            {
                if (TryPlay(board, side, point) is not { } child) continue;
                var group = child.Group(child.cells, target).stones;
                foreach (int anchor in anchors)
                    if (group.Contains(anchor)
                        && (child.HasTwoSinglePointEyes(group)
                            || child.CertifyStaticLife().Any(cert => cert.Color == side && cert.Stones.Contains(target))))
                        return (point, anchor);
            }
            return null;
        }

        var root = AdjudicationCopy(sharePosition: true);
        if (Connect(root) is not { } defenderFirst) return null;
        var proofs = new List<ConnectionDefenseReply>();
        foreach (int? attack in AttackPoints(root))
        {
            if (Stopped()) return null;
            if (TryPlay(root, enemy, attack) is not { } attacked) continue;
            if (attacked.cells[target] != side) return null;
            if (Connect(attacked) is { } direct)
            {
                proofs.Add(new(attack, direct.Move, null));
                continue;
            }
            // 残り一回でつなぐ候補。相手のアタリを取り返す手も先に調べる。
            var defensivePoints = attacked.NeighborsOfGroup(target).ToHashSet();
            if (attack is int occupied && attacked.cells[occupied] == enemy)
                defensivePoints.UnionWith(attacked.NeighborsOfGroup(occupied));
            ConnectionDefenseReply? proof = null;
            foreach (int defense in defensivePoints.Order())
            {
                if (TryPlay(attacked, side, defense) is not { } defended) continue;
                var replies = new List<ConnectionDefenseFinish>();
                bool complete = true;
                foreach (int? counter in AttackPoints(defended))
                {
                    if (Stopped()) return null;
                    if (TryPlay(defended, enemy, counter) is not { } response) continue;
                    if (Connect(response) is not { } finish) { complete = false; break; }
                    replies.Add(new(counter, finish.Move, finish.Anchor));
                }
                if (complete && replies.Count > 0)
                {
                    proof = new(attack, defense, replies.ToArray());
                    break;
                }
            }
            if (proof is null) return null;
            proofs.Add(proof);
        }
        return Stopped() || proofs.Count == 0 ? null : new(defenderFirst.Move, proofs.ToArray(), nodes);
    }
}