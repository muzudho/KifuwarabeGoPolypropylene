namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed partial class Board
{
    /// <summary>
    ///     <pre>
    ///         実戦向けの試験候補。連絡・アタリ・取りを同じ候補列に置き、相手の全合法応手から有限捕獲を読む。
    ///         大きな連のみに適用する。保留の場合と、打った直後に自石が取られる場合は加点しない。
    ///     </pre>
    /// </summary>
    private Dictionary<int, int> FindLargeCaptureThreats(int color)
        => ReadLargeCaptureThreats(color, null);

    private Dictionary<int, int> ReadLargeCaptureThreats(int color,
        Dictionary<int, (int[] Stones, int Plies)>? targets)
    {
        var result = new Dictionary<int, int>();
        if (Size != 9 || MoveCount < 40 || researchUseFixedContinuationPolicy) return result;

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var budget = TimeSpan.FromMilliseconds(80);
        var visited = new HashSet<int>();
        var observation = ConfirmationKoObservation.FromPositionWithoutKoHistory(this);
        if (observation.HasUnresolvedLifetime) return result;

        int enemy = 3 - color;
        for (int point = 0; point < cells.Length; point++)
        {
            CheckGenerationDeadline();
            if (stopwatch.Elapsed >= budget) break;
            if (cells[point] != enemy || visited.Contains(point)) continue;
            var group = Group(cells, point).stones;
            visited.UnionWith(group);
            if (group.Count < 12) continue;
            var target = group.Order().ToArray();
            var liberties = NeighborsOfGroup(point).Order().ToArray();
            if (liberties.Length is < 1 or > 2) continue;

            var preparations = ResearchAttackingConnections(target, enemy, liberties).Distinct().ToArray();
            foreach (int move in liberties.Concat(preparations).Distinct())
            {
                CheckGenerationDeadline();
                if (stopwatch.Elapsed >= budget) return result;
                var step = ResearchTrackedConfirmationMove(observation, color, move);
                if (step.Status != ConfirmationTransitionStatus.Advanced || step.Observation!.HasTrackedKo
                    || step.Position!.HasImmediateFriendlyLoss(color)
                    || history.Contains(step.Position.PositionKey)) continue;

                if (target.All(p => step.Position.cells[p] != enemy))
                {
                    result[move] = Math.Max(result.GetValueOrDefault(move), target.Length);
                    continue;
                }
                int remainingPlies;
                if (preparations.Contains(move)) remainingPlies = 4;
                else
                {
                    // 追撃候補は相手の連に残った呼吸点がひとつのアタリに限る。
                    if (step.Position.cells[point] != enemy
                        || step.Position.NeighborsOfGroup(point).Take(2).Count() != 1) continue;
                    remainingPlies = 2;
                }
                var remaining = budget - stopwatch.Elapsed;
                if (remaining <= TimeSpan.Zero) return result;
                var proof = step.Position.ResearchProbeTrackedCapture(step.Observation!, target, enemy,
                    enemy, remainingPlies, 2304, remaining, includeApproachAttacks: true, useOrdinaryPlay: true);
                if (proof.CaptureWithinBound == true && targets is not null
                    && (!targets.TryGetValue(move, out var previousTarget) || previousTarget.Stones.Length < target.Length))
                    targets[move] = (target, remainingPlies);
                if (proof.CaptureWithinBound == true)
                    result[move] = Math.Max(result.GetValueOrDefault(move), target.Length);
            }
        }
        return result;
    }
}
