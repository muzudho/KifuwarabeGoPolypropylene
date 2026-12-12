using System.Diagnostics;

namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed record CountercaptureReply(int? Defense, int Response);

public sealed record BoundedCountercaptureEvidence(int Color, int[] Stones, CountercaptureReply[] Replies)
{
    public string Model => "bounded-countercapture-simple-ko";
    public int AttackerFirstMaxMoves => 2;
    public int DefenderFirstMaxMoves => 3;
}

public sealed partial class Board
{
    // 公式結果と暫定得点から独立した、探索を終えた証拠だけを返す。
    internal FinalScoreReview ResearchReviewFinalScoreWithCountercaptures(double komi, AdjudicationRules rules,
        TimeSpan countercaptureBudget)
    {
        var review = ResearchReviewFinalScoreWithConnections(komi, rules,
            TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(150));
        if (countercaptureBudget <= TimeSpan.Zero) return review;

        var watch = Stopwatch.StartNew();
        var groups = review.LifeAndDeath.Groups;
        var indices = new int[cells.Length];
        var liberties = new int[groups.Length][];
        var adjacent = new HashSet<int>[groups.Length];
        for (int i = 0; i < groups.Length; i++)
        {
            foreach (int p in groups[i].Stones) indices[p] = i;
            liberties[i] = groups[i].Stones.SelectMany(Neighbors).Where(p => cells[p] == 0)
                .Distinct().Take(3).ToArray();
        }
        for (int i = 0; i < groups.Length; i++)
            adjacent[i] = groups[i].Stones.SelectMany(Neighbors)
                .Where(p => cells[p] == 3 - groups[i].Color).Select(p => indices[p]).ToHashSet();

        var evidence = new List<BoundedCountercaptureEvidence>();
        for (int target = 0; target < groups.Length; target++)
        {
            var remaining = countercaptureBudget - watch.Elapsed;
            if (remaining <= TimeSpan.Zero) break;
            var group = groups[target];
            if (group.Status != "Unknown" || liberties[target].Length != 2) continue;

            // 読み始める前に、別連を取り返してアタリを解消できそうな配置に限る。
            if (!adjacent[target].Any(attacker => liberties[attacker].Length <= 2
                && adjacent[attacker].Any(other => other != target
                    && (liberties[other].Length == 1 || (liberties[other].Length == 2
                        && liberties[other].Intersect(liberties[attacker]).Any()))))) continue;

            if (ResearchCountercapture(group.Stones[0], remaining) is { } replies)
                evidence.Add(new(group.Color, (int[])group.Stones.Clone(), replies));
        }
        if (evidence.Count != 0) review = review with { BoundedCountercaptures = evidence.ToArray() };
        review = ResearchReviewOutsideFirstCaptures(review, rules, TimeSpan.FromMilliseconds(250));
        review = ResearchReviewConnectionRaces(review, rules, TimeSpan.FromMilliseconds(50));
        return rules == AdjudicationRules.Japanese
            ? review with
            {
                ScoreIfEnclosedStonesAreRemoved = ResearchReviewEnclosedScore(komi, TimeSpan.FromMilliseconds(80)),
                ScoreIfJointlyCapturableStonesAreRemoved = ResearchReviewJointEnclosedScore(komi, TimeSpan.FromMilliseconds(80))
            }
            : review;
    }

    // 短い追撃の範囲外の着手を参考欄に限って調べる。採点は変更しない。
    internal FinalScoreReview ResearchReviewOutsideFirstCaptures(FinalScoreReview review,
        AdjudicationRules rules, TimeSpan budget)
    {
        if (Size != 9 || rules != AdjudicationRules.Japanese || budget <= TimeSpan.Zero)
            return review;
        var watch = Stopwatch.StartNew();
        var targets = review.LifeAndDeath.Groups.Where(group => group.Status == "Unknown" && group.Stones.Length >= 12)
            .Select(group => (Group: group, Liberties: NeighborsOfGroup(group.Stones[0]).Take(4).ToArray()))
            .Where(target => target.Liberties.Length == 3).ToArray();
        if (targets.Length == 0 || ResearchCurrentKoShapes().Any()) return review;
        var observation = ConfirmationKoObservation.FromPositionWithoutKoHistory(this);
        var evidence = new List<BoundedOutsideFirstCaptureEvidence>();
        const int attackerPlies = 7, defenderPlies = 8, nodesPerProbe = 12000;
        foreach (var (group, liberties) in targets)
        {
            if (watch.Elapsed >= budget) break;
            var attack = Probe(3 - group.Color, attackerPlies);
            if (attack.CaptureWithinBound != true || attack.FirstAttackPoint is not int first
                || liberties.Contains(first)) continue;
            var defense = Probe(group.Color, defenderPlies);
            if (defense.CaptureWithinBound != true) continue;
            evidence.Add(new(group.Color, (int[])group.Stones.Clone(),
                first, attackerPlies, defenderPlies, attack.Nodes, defense.Nodes));

            ConfirmationCaptureProbeResult Probe(int side, int plies)
            {
                TimeSpan remaining = budget - watch.Elapsed;
                if (remaining <= TimeSpan.Zero) return new(null, 0, "time budget");
                return ResearchProbeTrackedCapture(observation, group.Stones, group.Color, side, plies,
                    nodesPerProbe, remaining, stopAtKo: true, includeAllFirstAttacks: true);
            }
        }
        return evidence.Count == 0 ? review : review with { BoundedOutsideFirstCaptures = evidence.ToArray() };
    }

    // 二呼吸点の連について、両手番の短い強制捕獲を調べる。
    internal CountercaptureReply[]? ResearchCountercapture(int anchor, TimeSpan budget)
    {
        var watch = Stopwatch.StartNew();
        int defender = cells[anchor], attacker = 3 - defender;
        int tries = 0;
        var countercaptures = new List<CountercaptureReply>();

        int[] Liberties(Board board, int point) => board.NeighborsOfGroup(point).Take(3).Order().ToArray();

        IEnumerable<int?> DefenseMoves(Board board) =>
            Enumerable.Range(0, board.cells.Length).Where(p => board.cells[p] == 0)
                .Select(p => (int?)p).Prepend(null);

        Board? Play(Board position, int color, int? point)
        {
            if (++tries > 30000 || watch.Elapsed >= budget) throw new TimeoutException();
            var result = position.AdjudicationCopy();
            return result.Play(color, point) ? result : null;
        }

        bool TakeImmediately(Board position)
        {
            if (position.cells[anchor] != defender) return true;
            int[] liberties = Liberties(position, anchor);
            return liberties.Length == 1 && Play(position, attacker, liberties[0]) is { } taken
                && taken.cells[anchor] != defender;
        }

        bool TakeInTwoAttacks(Board position)
        {
            if (position.cells[anchor] != defender) return true;
            foreach (int point in Liberties(position, anchor))
            {
                if (Play(position, attacker, point) is not { } attacked) continue;
                if (attacked.cells[anchor] != defender) return true;
                if (DefenseMoves(attacked).All(move => Play(attacked, defender, move) is not { } defended
                                                      || TakeImmediately(defended))) return true;
            }
            return false;
        }

        IEnumerable<int> CountercapturePoints(Board position)
        {
            var target = position.Group(position.cells, anchor).stones;
            var examinedAttackers = new HashSet<int>();
            var examinedDefenders = new HashSet<int>(target);
            foreach (int neighbor in target.SelectMany(position.Neighbors))
            {
                if (position.cells[neighbor] != attacker || !examinedAttackers.Add(neighbor)) continue;
                var pressured = position.Group(position.cells, neighbor).stones;
                examinedAttackers.UnionWith(pressured);
                if (Liberties(position, neighbor).Length != 1) continue;
                foreach (int victim in pressured.SelectMany(position.Neighbors))
                {
                    if (position.cells[victim] != defender || !examinedDefenders.Add(victim)) continue;
                    examinedDefenders.UnionWith(position.Group(position.cells, victim).stones);
                    int[] liberties = Liberties(position, victim);
                    if (liberties.Length == 1) yield return liberties[0];
                }
            }
        }

        try
        {
            if (!TakeInTwoAttacks(this)) return null;
            foreach (int? defense in DefenseMoves(this))
            {
                if (Play(this, defender, defense) is not { } defended || TakeInTwoAttacks(defended)) continue;

                int? counter = null;
                foreach (int point in CountercapturePoints(defended).Distinct().Order())
                {
                    if (Play(defended, attacker, point) is not { } captured) continue;
                    if (!DefenseMoves(captured).All(move => Play(captured, defender, move) is not { } reply
                                                          || TakeInTwoAttacks(reply))) continue;
                    counter = point;
                    break;
                }
                if (!counter.HasValue) return null;
                countercaptures.Add(new(defense, counter.Value));
            }
        }
        catch (TimeoutException) { return null; }

        return countercaptures.Count > 0 ? countercaptures.ToArray() : null;
    }
}
