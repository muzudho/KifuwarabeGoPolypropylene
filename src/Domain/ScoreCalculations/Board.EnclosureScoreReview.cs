using System.Diagnostics;

namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed record BoundedEnclosureCaptureEvidence(int Color, int[] Stones, int[] Region, int[] OutsideEyes)
{
    public int[][]? StaticBoundaryChains { get; init; }
    public int MaxCapturingMoves { get; init; } = 3;
}

public sealed record EnclosureScoreHypothesis(double BlackDifference, BoundedEnclosureCaptureEvidence[] Captures);

public sealed partial class Board
{
    // 有限の局所捕獲を参考欄だけに報告し、対局の盤面と通常採点は変えない。
    internal EnclosureScoreHypothesis? ResearchReviewEnclosedScore(double komi, TimeSpan budget)
    {
        if (Size is not (9 or 19) || ConsecutivePasses < 2 || budget <= TimeSpan.Zero)
            return null;

        const int maxRegion = 12;
        const int maxNodes = 1400;
        var watch = Stopwatch.StartNew();
        var scannedWalls = new HashSet<int>();
        var reportedStones = new HashSet<int>();
        var captures = new List<BoundedEnclosureCaptureEvidence>();
        int nodes = 0;
        bool HasBudget() => watch.Elapsed < budget && nodes < maxNodes;

        for (int anchor = 0; anchor < cells.Length && HasBudget(); anchor++)
        {
            int wallColor = cells[anchor];
            if (wallColor == 0 || !scannedWalls.Add(anchor))
                continue;

            var wall = Group(cells, anchor).stones;
            scannedWalls.UnionWith(wall);
            int[] eyes = wall.SelectMany(Neighbors)
                .Where(point => cells[point] == 0 && Neighbors(point).All(wall.Contains))
                .Distinct().Order().ToArray();
            if (eyes.Length < 2)
                continue;

            int invader = 3 - wallColor;
            var visited = new HashSet<int>();
            for (int startPoint = 0; startPoint < cells.Length && HasBudget(); startPoint++)
            {
                if (cells[startPoint] != invader || !visited.Add(startPoint))
                    continue;

                // 外壁の連だけを固定する。囲いの内側の外壁色の石も合法手順で取られ得る。
                var region = new List<int> { startPoint };
                for (int i = 0; i < region.Count; i++)
                {
                    foreach (int neighbor in Neighbors(region[i]))
                        if (!wall.Contains(neighbor) && visited.Add(neighbor))
                            region.Add(neighbor);
                }

                if (Size == 9 && region.Count > maxRegion)
                    continue;
                int[] outsideEyes = eyes.Where(point => !region.Contains(point)).ToArray();
                if (outsideEyes.Length < 2)
                    continue;

                int[] stones = region.Where(point => cells[point] == invader).Order().ToArray();
                if (stones.Any(reportedStones.Contains))
                    continue;

                if (Size == 19 && region.Count == stones.Length + 2)
                {
                    // 空点二つが外壁につながる囲い。壁を二眼で固定し、
                    // 両手番について一手、次いで二手で取れるかを読む。
                    if (!region.Where(p => cells[p] != invader).All(p =>
                        cells[p] == 0 && Neighbors(p).Any(wall.Contains)))
                        continue;
                    int bound = ReadRegion(1) ? 1 : ReadRegion(2) ? 2 : 0;
                    if (bound == 0)
                        continue;
                    captures.Add(new(invader, stones, region.Order().ToArray(), outsideEyes) { MaxCapturingMoves = bound });
                    reportedStones.UnionWith(stones);
                    continue;
                }

                if (Size != 9)
                {
                    // 外壁には領域の外に二眼がある。内側のすべての連が
                    // 同じ一呼吸点を共有していれば、外壁につなぐ一手で取れる。
                    if (region.Count != stones.Length + 1)
                        continue;
                    int point = region.First(p => cells[p] != invader);
                    if (cells[point] != 0 || !Neighbors(point).Any(wall.Contains))
                        continue;

                    var adjacentChains = new HashSet<int>();
                    foreach (int neighbor in Neighbors(point))
                        if (cells[neighbor] == invader && !adjacentChains.Contains(neighbor))
                            adjacentChains.UnionWith(Group(cells, neighbor).stones);
                    if (adjacentChains.Count != stones.Length)
                        continue;

                    captures.Add(new(invader, stones, region.Order().ToArray(), outsideEyes) { MaxCapturingMoves = 1 });
                    reportedStones.UnionWith(stones);
                    continue;
                }
                // 第1713672局からの検討図。白G4の後はF3・G3・G8・H4が残る。
                // 外に二眼を残した壁へ全空点で直接つなげる場合に限り、一手深く読む。
                // 一つの連とその四呼吸点だけの囲いを対象にし、別連や内部の捨て石を除く。
                bool fourLiberties = region.Count == stones.Length + 4
                    && Group(cells, startPoint).stones.Count == stones.Length
                    && region.Where(p => cells[p] != invader).All(p => cells[p] == 0
                        && Neighbors(p).Any(wall.Contains)
                        && Neighbors(p).Any(q => cells[q] == invader));
                int maxMoves = fourLiberties ? 4 : 3;
                // 第1713800局の白J7。外に二眼を持つ壁から離れた点が一つだけでも、
                // 壁につながる空点から埋めれば、打った石は取られず壁が一つずつ増える。
                // 最後にその一点しか空いていなければ、残る侵入石の唯一の呼吸点なので取れる。
                // 元の一連が残る限り、壁が増える回数は初めの空点数以内。別連や内側の味方石は除く。
                // 二パス後の参考得点に限り、対局中のパスや公式裁定には使わない。
                int emptyCount = region.Count - stones.Length;
                bool thinPocket = emptyCount >= 4
                    && region.All(p => cells[p] == 0 || cells[p] == invader)
                    && region.Count(p => !Neighbors(p).Any(wall.Contains)) <= 1
                    && (stones.Length == 1 || Group(cells, startPoint).stones.Count == stones.Length);
                // 既存の短い捕獲証明があれば、その手数上限を保つ。
                bool read = ReadRegion(maxMoves);
                if (!read && thinPocket)
                    maxMoves = emptyCount;
                if (read || thinPocket)
                {
                    captures.Add(new(invader, stones, region.Order().ToArray(), outsideEyes) { MaxCapturingMoves = maxMoves });
                    reportedStones.UnionWith(stones);
                }

                bool ReadRegion(int maxMoves)
                {
                    var root = AdjudicationCopy(sharePosition: true);
                    return CanClear(root, wallColor, 2 * maxMoves - 1) == true && CanClear(root, invader, 2 * maxMoves) == true;
                }

                bool? CanClear(Board position, int side, int plies)
                {
                    if (!HasBudget()) return null;
                    nodes++;
                    if (wall.Any(point => position.cells[point] != wallColor)) return false;
                    if (region.All(point => position.cells[point] != invader)) return true;
                    if (plies == 0) return false;

                    bool attack = side == wallColor;
                    bool unresolved = false;
                    IEnumerable<int?> moves = region.Where(point => position.cells[point] == 0).Select(point => (int?)point);
                    // 囲いの外の侵入側の手は、局所に対するパスとして扱う。
                    if (!attack)
                        moves = moves.Append(null);

                    foreach (int? move in moves)
                    {
                        if (!HasBudget()) return null;
                        var next = position.AdjudicationCopy(sharePosition: true);
                        if (!next.Play(side, move, recordResearchHistory: false)) continue;
                        if (move is int point && DetectConfirmationKo(position, next, side, point) is not null)
                        {
                            if (!attack) unresolved = true;
                            continue;
                        }
                        bool? result = CanClear(next, 3 - side, plies - 1);
                        if (result == attack) return attack;
                        if (result is null) unresolved = true;
                    }
                    return unresolved ? null : !attack;
                }
            }
        }

        // 1713657の黒65 J3からの検討図。F4・G4を別々の白連が囲む。
        // 各呼吸点が静的生存済みの壁に接するので、壁につないで一つずつ埋められる。
        // 侵入側が自分で埋めても新しい呼吸点は増えない。参考得点だけに反映する。
        if (Size == 9 && HasBudget())
        {
            var live = CertifyStaticLife();
            var examined = new HashSet<int>();
            for (int i = 0; i < cells.Length && HasBudget(); i++)
            {
                if (cells[i] == 0 || !examined.Add(i)) continue;
                var stones = Group(cells, i).stones;
                examined.UnionWith(stones);
                if (stones.Count > 9 || stones.Overlaps(reportedStones)) continue;
                var liberties = stones.SelectMany(Neighbors).Where(p => cells[p] == 0).ToHashSet();
                if (liberties.Count is < 1 or > 3) continue;
                var region = stones.Union(liberties).ToHashSet();
                var rim = region.SelectMany(Neighbors).Except(region).ToHashSet();
                if (rim.Count == 0 || rim.Any(p => cells[p] != 3 - cells[i])) continue;
                var walls = live.Where(c => c.Color == 3 - cells[i] && c.Stones.Any(rim.Contains)).ToArray();
                if (walls.Length < 2 || !rim.IsSubsetOf(walls.SelectMany(c => c.Stones))
                    || liberties.Any(p => !Neighbors(p).Any(rim.Contains))) continue;
                captures.Add(new(cells[i], stones.Order().ToArray(), region.Order().ToArray(), [])
                {
                    StaticBoundaryChains = walls.Select(c => c.Stones.ToArray()).ToArray()
                });
                reportedStones.UnionWith(stones);
            }
        }

        if (captures.Count == 0)
            return null;

        var hypothetical = AdjudicationCopy();
        foreach (var capture in captures)
        {
            foreach (int point in capture.Stones)
                hypothetical.cells[point] = 0;
            if (capture.Color == 1)
                hypothetical.WhitePrisoners += capture.Stones.Length;
            else
                hypothetical.BlackPrisoners += capture.Stones.Length;
        }
        return new(hypothetical.ScoreTerritory(komi).Difference, captures.ToArray());
    }
}
