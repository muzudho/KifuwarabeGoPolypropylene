using System.Diagnostics;

namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed partial class Board
{
    public bool AvoidFutileEndgameExtensions { get; set; } = ResearchSettings.DefaultAvoidFutileEndgameExtensions;

    internal sealed record LivingEndgameWall(int Anchor, int StoneCount, int FirstEye, int SecondEye)
    {
        public bool UsesEye(int point) => point == FirstEye || point == SecondEye;
    }

    private (LivingEndgameWall? Black, LivingEndgameWall? White) endgameWalls;

    internal LivingEndgameWall? FindLivingEndgameWall(int defender)
    {
        if (Size != 9 || height != 9) return null;
        int attacker = 3 - defender;
        int wallSize = 0, empty = 0;
        foreach (int stone in cells)
        {
            if (stone == attacker) wallSize++;
            else if (stone == 0) empty++;
        }
        if (empty > 18 || wallSize == 0) return null;

        ref LivingEndgameWall? known = ref (attacker == 1 ? ref endgameWalls.Black : ref endgameWalls.White);
        // The two protected eyes keep the certified stones alive across legal moves.
        // Play invalidates this certificate if either eye is filled. Setup changes clear both.
        if (known is not null && known.StoneCount == wallSize) return known;
        int anchor = known?.Anchor ?? Array.IndexOf(cells, attacker);
        var stones = Group(cells, anchor).stones;
        if (stones.Count != wallSize) return null;
        if (known is not null) return known = known with { StoneCount = wallSize };
        int[] eyes = stones.SelectMany(Neighbors).Where(point => cells[point] == 0).Distinct()
            .Where(point => Neighbors(point).All(stones.Contains)).Take(2).ToArray();
        return eyes.Length == 2 ? known = new(anchor, wallSize, eyes[0], eyes[1]) : null;
    }

    // A positive result is a finite proof. A branch that reaches a bound is left unresolved.
    private bool CanCaptureInEnclosedEndgame(int defender, int[] targets, int first, Stopwatch watch, TimeSpan budget,
        IReadOnlySet<string> earlierPositions, out int visitedNodes, int[]? attackRegion = null)
    {
        int attacker = 3 - defender;
        const int maxNodes = 12000;
        int nodes = 0;
        var path = new HashSet<string> { PositionKey };
        bool result = Capture(AdjudicationCopy(sharePosition: true), first, 4);
        visitedNodes = nodes;
        return result;

        bool Capture(Board position, int side, int attacks)
        {
            int occupied = Array.FindIndex(targets, point => position.cells[point] == defender);
            if (occupied < 0) return true;
            if (attacks == 0 || ++nodes > maxNodes || watch.Elapsed >= budget) return false;
            int[] liberties = position.NeighborsOfGroup(targets[occupied]).Order().ToArray();
            // The defender can pass. Even then each attack can fill only one liberty.
            if (liberties.Length > attacks) return false;

            if (side == attacker)
            {
                // Prefer direct attacks, then allow moves elsewhere such as closing the neighboring chain's exit.
                var candidates = attackRegion ?? Enumerable.Range(0, position.cells.Length);
                IEnumerable<int> moves = liberties.Where(point => attackRegion is null || attackRegion.Contains(point))
                    .Concat(candidates.Where(point => position.cells[point] == 0 && !liberties.Contains(point)));
                foreach (int point in moves)
                {
                    if (watch.Elapsed >= budget || nodes > maxNodes) return false;
                    Board next = position.AdjudicationCopy(sharePosition: true);
                    if (!next.Play(attacker, point, recordResearchHistory: false)) continue;
                    string key = next.PositionKey;
                    if (earlierPositions.Contains(key) || !path.Add(key)) continue;
                    bool captured = Capture(next, defender, attacks - 1);
                    path.Remove(key);
                    if (captured) return true;
                }
                return false;
            }

            // Pass is a defense, as is every other legal move on the board.
            Board pass = position.AdjudicationCopy(sharePosition: true);
            if (pass.Play(defender, null, recordResearchHistory: false) && !Capture(pass, attacker, attacks)) return false;
            for (int point = 0; point < position.cells.Length; point++)
            {
                if (position.cells[point] != 0) continue;
                if (watch.Elapsed >= budget || nodes > maxNodes) return false;
                Board next = position.AdjudicationCopy(sharePosition: true);
                // Allow all simple-ko defenses. Attacks also respect the recorded positional history.
                if (!next.Play(defender, point, recordResearchHistory: false)) continue;
                string key = next.PositionKey;
                bool added = path.Add(key);
                bool captured = Capture(next, attacker, attacks);
                if (added) path.Remove(key);
                if (!captured) return false;
            }
            return true;
        }
    }

    private AdjudicationReport ReviewEnclosedEndgame(AdjudicationReport report, Stopwatch watch, TimeSpan budget)
    {
        int totalNodes = report.Nodes;
        var groups = report.Groups.Select(group =>
        {
            if (group.Status != "Unknown" || watch.Elapsed >= budget) return group;
            // 二眼の壁に全交点が接する小領域では、攻めを囲いの内側に限って再検討する。
            // 防御側は盤全体へ着手できる。局所で取れなかった場合は従来の判定を保つ。
            int[]? attackRegion = group.ClosedDeadRegion is { Length: <= 6 } region ? region : null;
            if (attackRegion is null && FindLivingEndgameWall(group.Color) is null) return group;
            int defendNodes = 0;
            bool captured = CanCaptureInEnclosedEndgame(group.Color, group.Stones, 3 - group.Color, watch, budget, history, out int attackNodes, attackRegion)
                && CanCaptureInEnclosedEndgame(group.Color, group.Stones, group.Color, watch, budget, history, out defendNodes, attackRegion);
            totalNodes += attackNodes + defendNodes;
            var reviewed = group with { Nodes = group.Nodes + attackNodes + defendNodes };
            if (captured) return reviewed with
            {
                Status = "CapturableUnderSimpleKo",
                Reason = attackRegion is null
                    ? "生きた一連に囲まれた終盤で、両手番の全防御に対し四着手以内の捕獲を確認"
                    : "二眼の連に接する囲いの内側への攻めで、両手番の全防御に対し攻め側の四着手以内の捕獲を確認"
            };
            return watch.Elapsed >= budget && reviewed.StoneStatus == AdjudicationGroup.UndeterminedStone
                ? reviewed with { StoneStatus = AdjudicationGroup.InterruptedStone, Reason = "時間上限に達したため判定を中断" }
                : reviewed;
        }).ToArray();
        return report with { Groups = groups, Nodes = totalNodes,
            BudgetExhausted = report.BudgetExhausted || watch.Elapsed >= budget, ElapsedMilliseconds = watch.Elapsed.TotalMilliseconds };
    }

    private bool ShouldSkipLostEndgameMove(int color, int point, Stopwatch watch)
    {
        var budget = TimeSpan.FromMilliseconds(300);
        if (cells[point] != 0 || watch.Elapsed >= budget) return false;
        Board trial = Copy();
        if (!trial.Play(color, point, recordResearchHistory: false)) return false;
        int captured = color == 1 ? trial.BlackPrisoners - BlackPrisoners : trial.WhitePrisoners - WhitePrisoners;
        if (captured != 0) return false;
        var targets = Enumerable.Range(0, trial.cells.Length).Where(p => trial.cells[p] == color).ToArray();
        return trial.CanCaptureInEnclosedEndgame(color, targets, 3 - color, watch, budget, history, out _);
    }
}
