using System.Diagnostics;

namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed record BoundedConnectionCaptureEvidence(int Color, int[] Stones, int[] ConnectionCandidates,
    int AttackerFirstDepth, int DefenderFirstDepth, int AttackerFirstNodes, int DefenderFirstNodes)
{
    public string Model => "tracked-confirmation-bounded-capture";
}

public sealed partial class Board
{
    // 追加の有限捕獲は参考情報として添え、採点と既存の連の状態を変更しない。
    internal FinalScoreReview ResearchReviewFinalScoreWithConnections(double komi, AdjudicationRules rules,
        TimeSpan reviewBudget, TimeSpan evidenceBudget)
    {
        if (evidenceBudget < TimeSpan.Zero || evidenceBudget > TimeSpan.FromSeconds(1))
            throw new ArgumentOutOfRangeException(nameof(evidenceBudget));

        var review = ReviewFinalScore(komi, rules, reviewBudget);
        if (rules != AdjudicationRules.Japanese || evidenceBudget == TimeSpan.Zero)
            return review;

        var watch = Stopwatch.StartNew();
        var unknownGroups = review.LifeAndDeath.Groups.Where(group => group.Status == "Unknown").ToArray();
        if (unknownGroups.Length == 0 || ResearchCurrentKoShapes().Any())
            return review;

        const int attackerDepth = 5, defenderDepth = 6, maxNodesPerProbe = 2304;
        var evidence = new List<BoundedConnectionCaptureEvidence>();
        var observation = ConfirmationKoObservation.FromPositionWithoutKoHistory(this);
        foreach (var group in unknownGroups)
        {
            if (watch.Elapsed >= evidenceBudget) break;
            int[] liberties = group.Stones.SelectMany(Neighbors).Where(p => cells[p] == 0).Distinct().ToArray();
            int[] candidates = ResearchAttackingConnections(group.Stones, group.Color, liberties).Distinct().Order().ToArray();
            if (candidates.Length == 0) continue;

            var attackerFirst = Probe(3 - group.Color, attackerDepth);
            if (attackerFirst.CaptureWithinBound != true) continue;
            var defenderFirst = Probe(group.Color, defenderDepth);
            if (defenderFirst.CaptureWithinBound != true) continue;

            evidence.Add(new(group.Color, (int[])group.Stones.Clone(), candidates, attackerDepth,
                defenderDepth, attackerFirst.Nodes, defenderFirst.Nodes));

            ConfirmationCaptureProbeResult Probe(int side, int depth) =>
                ResearchProbeTrackedCapture(observation, group.Stones, group.Color, side, depth,
                    maxNodesPerProbe, RemainingEvidenceBudget(),
                    includeApproachAttacks: true, includeAttackingConnections: true);
        }

        TimeSpan RemainingEvidenceBudget()
        {
            TimeSpan remaining = evidenceBudget - watch.Elapsed;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        return evidence.Count == 0 ? review : review with { BoundedConnectionCaptures = evidence.ToArray() };
    }
}
