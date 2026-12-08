using System.Diagnostics;

namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed record ConnectionRaceEvidence(int AttackingColor, int[] AttackerStones, int[] DefenderStones,
    int Connection, int DefenseFirstPoint, int CountercapturePoint, int[] CountercapturedStones)
{
    public string Model => "bounded-connection-race-no-ko";
    public int AttackerMaxMoves => 2;
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DefenseCaptureEvidence? ImmediateCaptureOfDefense { get; init; }
}

public sealed record DefenseCaptureEvidence(int Point, int[] Stones);

public sealed partial class Board
{
    /// <summary>
    ///     <pre>
    ///         同じ二呼吸点だけを持つ黒白の連を調べる。
    ///         攻め先で連絡して取れる手と、守り先で外から詰める応手を、採点と独立して示す。
    ///         コウ、時間切れ、手順を再現できない枝は参考欄に出さない。
    ///     </pre>
    /// </summary>
    internal FinalScoreReview ResearchReviewConnectionRaces(FinalScoreReview review, AdjudicationRules rules,
        TimeSpan budget)
    {
        if (Size != 19 || rules != AdjudicationRules.Japanese || budget <= TimeSpan.Zero) return review;

        var watch = Stopwatch.StartNew();
        var pairs = review.LifeAndDeath.Groups
            .Where(group => group.Stones.Length > 1 && group.Status == "Unknown")
            .Select(group => (Group: group, Liberties: NeighborsOfGroup(group.Stones[0]).Take(3).Order().ToArray()))
            .Where(item => item.Liberties.Length == 2)
            .ToLookup(item => (item.Liberties[0], item.Liberties[1]), item => item.Group);
        if (!pairs.Any(pair => pair.Any(group => group.Color == 1) && pair.Any(group => group.Color == 2))
            || ResearchCurrentKoShapes().Any()) return review;

        var observation = ConfirmationKoObservation.FromPositionWithoutKoHistory(this);
        var evidence = new List<ConnectionRaceEvidence>();
        foreach (var pair in pairs)
        foreach (var defender in pair)
        foreach (var attacker in pair.Where(group => group.Color != defender.Color))
        {
            if (watch.Elapsed >= budget)
                return evidence.Count == 0 ? review : review with { BoundedConnectionRaces = evidence.ToArray() };
            int a = pair.Key.Item1, b = pair.Key.Item2;
            bool Joins(int point) => Neighbors(point)
                .Any(neighbor => cells[neighbor] == attacker.Color && !attacker.Stones.Contains(neighbor));
            if (!Joins(a) && !Joins(b)) continue;

            var attack = Probe(attacker.Color, 3);
            if (attack.CaptureWithinBound != true || attack.FirstAttackPoint is not int connection
                || (connection != a && connection != b) || !Joins(connection)) continue;
            var defense = Probe(defender.Color, 4);
            if (defense.CaptureWithinBound != false || defense.FirstDefensePoint is not int defensePoint
                || defensePoint == a || defensePoint == b) continue;

            int counter = connection == a ? b : a;
            var afterDefense = AdjudicationCopy().ResearchTrackedConfirmationMove(observation, defender.Color, defensePoint);
            if (!WithoutKo(afterDefense)) continue;
            var afterConnection = afterDefense.Position!.ResearchTrackedConfirmationMove(afterDefense.Observation!, attacker.Color, connection);
            if (!WithoutKo(afterConnection)) continue;
            var afterCounter = afterConnection.Position!.ResearchTrackedConfirmationMove(afterConnection.Observation!, defender.Color, counter);
            if (!WithoutKo(afterCounter) || attacker.Stones.Any(point => afterCounter.Position!.cells[point] == attacker.Color))
                continue;
            int[] captures = Enumerable.Range(0, cells.Length).Where(point =>
                afterConnection.Position!.cells[point] == attacker.Color && afterCounter.Position!.cells[point] != attacker.Color).ToArray();
            evidence.Add(new(attacker.Color, (int[])attacker.Stones.Clone(), (int[])defender.Stones.Clone(),
                connection, defensePoint, counter, captures)
            {
                ImmediateCaptureOfDefense = ReadImmediateCaptureOfDefense(afterDefense, defender.Color, defensePoint)
            });

            ConfirmationCaptureProbeResult Probe(int side, int plies)
            {
                TimeSpan remaining = budget - watch.Elapsed;
                return remaining <= TimeSpan.Zero ? new(null, 0, "time budget")
                    : ResearchProbeTrackedCapture(observation, defender.Stones, defender.Color, side, plies,
                        3000, remaining, stopAtKo: true, includeAllFirstAttacks: true);
            }
        }
        return evidence.Count == 0 ? review : review with { BoundedConnectionRaces = evidence.ToArray() };
    }

    // 対抗手自体を捕獲できる別の応手も示す。二手先の取り返しから着手の優劣は決めない。
    private static DefenseCaptureEvidence? ReadImmediateCaptureOfDefense(ConfirmationTransitionResult defense,
        int color, int placed)
    {
        var position = defense.Position!;
        var liberties = position.NeighborsOfGroup(placed).Take(2).ToArray();
        if (liberties.Length != 1) return null;
        int reply = liberties[0];
        var response = position.ResearchTrackedConfirmationMove(defense.Observation!, 3 - color, reply);
        if (!WithoutKo(response) || response.Position!.cells[placed] == color) return null;
        return new(reply, Enumerable.Range(0, position.cells.Length).Where(point =>
            position.cells[point] == color && response.Position!.cells[point] != color).ToArray());
    }

    private static bool WithoutKo(ConfirmationTransitionResult result) =>
        result is { Status: ConfirmationTransitionStatus.Advanced, Observation.HasTrackedKo: false };
}
