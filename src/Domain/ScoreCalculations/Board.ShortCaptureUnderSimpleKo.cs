using System.Diagnostics;

namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed record ShortCaptureUnderSimpleKoEvidence(int AttackerFirstPoint, int DefenderFirstLegalMoves, int Nodes, int AtariRescueReplies, int OffLibertyCaptureReplies);

public sealed partial class Board
{
    private AdjudicationReport ObserveShortCaptures(AdjudicationReport report, Stopwatch watch, TimeSpan budget)
    {
        if (Size != 19 || height != 19 || watch.Elapsed >= budget) return report;
        var groups = report.Groups.ToArray();
        var candidates = Enumerable.Range(0, groups.Length).Where(i => groups[i].Status == "Unknown"
            && groups[i].Stones.Length >= 6 && NeighborsOfGroup(groups[i].Stones[0]).Count() == 2)
            .OrderByDescending(i => groups[i].Stones.Length);
        foreach (int i in candidates)
        {
            if (watch.Elapsed >= budget) break;
            var group = groups[i];
            if (ProbeShortCapture(group.Stones[0], group.Color, watch, budget) is { } evidence)
                groups[i] = group with { ShortCaptureUnderSimpleKo = evidence };
        }
        return report with { Groups = groups, ElapsedMilliseconds = watch.Elapsed.TotalMilliseconds };
    }

    private ShortCaptureUnderSimpleKoEvidence? ProbeShortCapture(int target, int color, Stopwatch watch, TimeSpan budget)
    {
        int attacker = 3 - color;
        int nodes = 0;
        int defenderReplies = 0;
        int atariRescueReplies = 0;
        int offLibertyCaptureReplies = 0;
        bool Stopped() => nodes >= 6000 || watch.Elapsed >= budget;
        Board root = AdjudicationCopy(sharePosition: true);
        // 捕獲が成立していれば、元の連にあった一つの座標だけで連の有無が追える。
        int? TryAttack(Board board, int attacks)
        {
            if (Stopped() || attacks == 0) return null;
            foreach (int p in board.NeighborsOfGroup(target).Order())
            {
                if (Stopped()) return null;
                var child = board.AdjudicationCopy(sharePosition: true);
                if (!child.Play(attacker, p, recordResearchHistory: false)) continue;
                if (CanCapture(child, color, attacks - 1)) return p;
            }
            return null;
        }
        bool CanCaptureByPlayingAtariLiberty(Board board, int attacks, int chainColor)
        {
            if (Stopped() || attacks == 0) return false;
            var visited = new HashSet<int>();
            var attempted = new HashSet<int>();
            var targetLiberties = board.NeighborsOfGroup(target).ToHashSet();
            for (int p = 0; p < board.cells.Length; p++)
            {
                if (Stopped()) return false;
                if (board.cells[p] != chainColor || visited.Contains(p)) continue;
                var group = Group(board.cells, p);
                visited.UnionWith(group.stones);
                int[] liberties = group.stones.SelectMany(board.Neighbors)
                    .Where(n => board.cells[n] == 0).Distinct().Take(2).ToArray();
                if (liberties.Length != 1 || targetLiberties.Contains(liberties[0])
                    || !attempted.Add(liberties[0])) continue;
                Board child = board.AdjudicationCopy(sharePosition: true);
                if (child.Play(attacker, liberties[0], recordResearchHistory: false)
                    && CanCapture(child, color, attacks - 1))
                {
                    return true;
                }
            }
            return false;
        }

        IEnumerable<int?> DefenseMoves(Board board, int[] liberties)
        {
            foreach (int p in liberties) yield return p;
            yield return null;
            for (int p = 0; p < board.cells.Length; p++)
                if (board.cells[p] == 0 && !liberties.Contains(p)) yield return p;
        }

        var memo = new Dictionary<(string Current, string? Previous, int Side, int Attacks), bool>();
        bool CanCapture(Board board, int side, int attacks, bool firstDefense = false)
        {
            if (Stopped()) return false;
            var key = (board.PositionKey, board.previous is null ? null : Key(board.previous), side, attacks);
            if (!firstDefense && memo.TryGetValue(key, out bool known)) return known;
            bool captured = Evaluate(board, side, attacks, firstDefense);
            if (!firstDefense && !Stopped()) memo[key] = captured;
            return captured;
        }

        bool Evaluate(Board board, int side, int attacks, bool firstDefense)
        {
            nodes++;
            if (board.cells[target] != color) return true;
            // 防御側がパスし続ければ、攻め一着手で減らせる呼吸点は最大一つ。
            int[] liberties = board.NeighborsOfGroup(target).Order().ToArray();
            if (liberties.Length > attacks) return false;
            if (side == attacker) return TryAttack(board, attacks) is not null;
            foreach (int? move in DefenseMoves(board, liberties))
            {
                if (Stopped()) return false;
                var child = board.AdjudicationCopy(sharePosition: true);
                if (!child.Play(color, move, recordResearchHistory: false)) continue;
                if (firstDefense) defenderReplies++;
                if (CanCapture(child, attacker, attacks)) continue;
                if (!firstDefense) return false;
                // 呼吸点を詰める前に、自分のアタリを受けるか、別の相手の連を取る。
                if (CanCaptureByPlayingAtariLiberty(child, attacks, attacker))
                {
                    atariRescueReplies++;
                    continue;
                }
                if (CanCaptureByPlayingAtariLiberty(child, attacks, color))
                {
                    offLibertyCaptureReplies++;
                    continue;
                }
                return false;
            }
            return true;
        }

        if (TryAttack(root, 3) is not int first || !CanCapture(root, color, 3, firstDefense: true)) return null;
        return new(first, defenderReplies, nodes, atariRescueReplies, offLibertyCaptureReplies);
    }
}
