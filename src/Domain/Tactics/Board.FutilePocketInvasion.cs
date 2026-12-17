namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed partial class Board
{
    // 7～14点の局所捕獲を証明できれば、別の地認識を前提にしない。
    private bool ShouldSkipQuietInvasion(int color, int point, int[] rank, int protectedOwner)
        => !researchUseFixedContinuationPolicy && FillsTrappedChain(color, point)
            || ShouldSkipRememberedReentry(color, point, rank)
            || !researchUseFixedContinuationPolicy && protectedOwner != color && rank[2] == int.MaxValue && rank.Take(8).All(value => value >= 0)
            && IsFutilePocketInvasion(color, point, requireLargePocket: protectedOwner == 0);

    // 第1713846局の白H7。黒G5で区画が分かれ、白J7には外へ出る道がない。
    // 空点がすべて黒の生きた一連に接していれば、黒はその連から順に埋められる。
    // 6～7点内に二子が連結している場合は、区画の全点を二眼の同じ外壁が囲むか確認する。
    // 外へつながる味方の石や、囲いを別の連と分け合う場合は判定を保留する。
    private bool FillsIsolatedSmallPocket(int color, int point, int enemy)
    {
        if (MoveCount < 60 || EffectiveMoveLimit - MoveCount < 12) return false;
        var pocket = new HashSet<int> { point };
        var queue = new Queue<int>();
        queue.Enqueue(point);
        int firstStone = -1;
        int stones = 0;
        while (queue.TryDequeue(out int p))
        {
            if (cells[p] == color)
            {
                if (++stones > 2) return false;
                if (firstStone < 0) firstStone = p;
            }
            else if (!Neighbors(p).Any(q => cells[q] == 3 - color)) return false;
            foreach (int q in Neighbors(p))
                if (cells[q] != 3 - color && pocket.Add(q))
                {
                    if (pocket.Count > 7) return false;
                    queue.Enqueue(q);
                }
        }
        if (stones == 0 || pocket.Count < (stones == 2 ? 6 : 5)
            || cells.Count(c => c == color) <= stones) return false;
        var wall = Group(cells, enemy).stones;
        if (stones == 2 && Group(cells, firstStone).stones.Count != 2) return false;

        // 第1713969局の黒H4。囲いを構成しない白連が盤の反対側に残っていても、
        // 区画の全点と境界が生きている同じ壁に接していれば、囲いの外とはつながらない。
        bool checkBoundary = stones == 2 || wall.Count != cells.Count(c => c == 3 - color);
        if (checkBoundary && (pocket.Any(p => !Neighbors(p).Any(wall.Contains))
            || pocket.SelectMany(Neighbors).Any(p => cells[p] == 3 - color && !wall.Contains(p))))
            return false;

        return wall.SelectMany(Neighbors).Distinct().Count(p => cells[p] == 0
            && !pocket.Contains(p) && Neighbors(p).All(wall.Contains)) >= 2;
    }

    // 直前のパスの有無を問わず、外に二眼を保った相手の一連が囲む場合だけ調べる。
    // 自分の一連の呼吸点すべてが壁に接し、ほかに進める空点がなければ、
    // 自分で一つ埋めても相手が必要とする着手を一つ減らすだけになる。
    internal bool FillsTrappedChain(int color, int point)
    {
        if (Size != 9 || ConsecutivePasses >= 2 || (uint)point >= (uint)cells.Length || cells[point] != 0) return false;
        int friend = Neighbors(point).FirstOrDefault(p => cells[p] == color, -1);
        int enemy = Neighbors(point).FirstOrDefault(p => cells[p] == 3 - color, -1);
        if (enemy < 0) return false;
        if (FillsIsolatedSmallPocket(color, point, enemy)) return true;
        if (ReentersCapturedPocket(color, point, enemy)) return true;
        if (friend < 0) return false;
        var chain = Group(cells, friend).stones;
        var liberties = chain.SelectMany(Neighbors).Where(p => cells[p] == 0).ToHashSet();
        // 第1713768局の黒E3。呼吸点の一つ先にも空点が残る場合を調べる。
        // 盤上の双方が各一連だけで、袋の全点が外の二眼を保つ壁に接するなら、
        // 壁は呼吸点を一つずつ埋められる。別の連の救出やコウ争いは対象外。
        if (chain.Count >= 2 && chain.Count + liberties.Count <= 12
            && cells.Count(c => c == color) == chain.Count)
        {
            var surround = Group(cells, enemy).stones;
            if (cells.Count(c => c == 3 - color) == surround.Count)
            {
                var pocket = chain.ToHashSet();
                var queue = new Queue<int>(chain);
                while (queue.TryDequeue(out int p))
                {
                    if (!Neighbors(p).Any(surround.Contains)) break;
                    foreach (int q in Neighbors(p))
                        if (cells[q] == 0 && pocket.Add(q)) queue.Enqueue(q);
                    if (pocket.Count > 12) break;
                    if (queue.Count == 0 && surround.SelectMany(Neighbors).Distinct().Count(q =>
                        cells[q] == 0 && !pocket.Contains(q) && Neighbors(q).All(surround.Contains)) >= 2)
                        return true;
                }
            }
        }
        if (chain.Count == 1 && liberties.Count >= 2 && cells.Count(c => c == color) == 1
            && Neighbors(point).Any(q => cells[q] == 3 - color && ExtendsIntoLinkedWall(color, point, q)))
            return true;
        if (liberties.Count != 4 || chain.Count + liberties.Count > 12) return false;
        var wall = Group(cells, enemy).stones;
        if (liberties.Any(p => !Neighbors(p).Any(wall.Contains))) return false;
        var region = chain.Union(liberties).ToHashSet();
        if (region.SelectMany(Neighbors).Any(p => !region.Contains(p) && !wall.Contains(p))) return false;
        return wall.SelectMany(Neighbors).Distinct().Count(p => cells[p] == 0
            && !region.Contains(p) && Neighbors(p).All(wall.Contains)) >= 2;
    }

    // 白106手目G3。白14石が取られた囲いに打ち直したあと、さらに中へ打つ例。
    // 区画の全点が二眼を保つ同じ外壁に接していれば、守備側は各空点を順に埋めて取れる。
    // ほかの味方の石を含む攻防や、別の相手の連を取れる場合は対象外。
    private bool ReentersCapturedPocket(int color, int point, int enemy)
    {
        if (MoveCount < 60 || EffectiveMoveLimit - MoveCount < 28 || researchCapturedOwners is null
            || researchCapturedOwners[point] != color || cells.Count(c => c == color) != 1)
            return false;

        var wall = Group(cells, enemy).stones;
        var pocket = new HashSet<int> { point };
        var frontier = new Queue<int>();
        frontier.Enqueue(point);
        bool containsOwnStone = false;
        int capturedIntersections = 0;
        while (frontier.TryDequeue(out int p))
        {
            if (cells[p] == 3 - color || !Neighbors(p).Any(wall.Contains))
                return false;
            containsOwnStone |= cells[p] == color;
            if (researchCapturedOwners[p] == color) capturedIntersections++;
            foreach (int next in Neighbors(p))
            {
                if (wall.Contains(next) || !pocket.Add(next)) continue;
                if (pocket.Count > 14) return false;
                frontier.Enqueue(next);
            }
        }

        return containsOwnStone && capturedIntersections >= 6 && wall.SelectMany(Neighbors).Distinct().Count(p =>
            cells[p] == 0 && !pocket.Contains(p) && Neighbors(p).All(wall.Contains)) >= 2;
    }

    // 第1713831局の白D3。黒の別連D1・D2・E2は、二眼の壁へ一手でつながる。
    // 連絡点が二つ以上あれば一手では両方を塞げない。連絡後に区画の全点が
    // 壁に接する場合だけ、最後の自分の一連をそこへ伸ばす手を見送る。
    private bool ExtendsIntoLinkedWall(int color, int point, int enemy)
    {
        var wall = Group(cells, enemy).stones.ToHashSet();
        // 大きな外壁だけを対象にする。隣接する別連は呼び出し側で別に試す。
        if (wall.Count < 12)
            return false;
        var pocket = new HashSet<int> { point };
        var queue = new Queue<int>();
        queue.Enqueue(point);
        while (queue.TryDequeue(out int p))
            foreach (int q in Neighbors(p))
                if (!wall.Contains(q) && pocket.Add(q))
                {
                    if (pocket.Count > 12) return false;
                    queue.Enqueue(q);
                }
        int inner = pocket.FirstOrDefault(p => cells[p] == 3 - color, -1);
        if (inner < 0) return false;
        var helper = Group(cells, inner).stones.ToHashSet();
        if (helper.Count + wall.Count != cells.Count(c => c == 3 - color)
            || pocket.Count(p => cells[p] == 0 && Neighbors(p).Any(wall.Contains)
                && Neighbors(p).Any(helper.Contains)) < 2)
            return false;
        return pocket.All(p => helper.Contains(p) || Neighbors(p).Any(q => wall.Contains(q) || helper.Contains(q)))
            && wall.SelectMany(Neighbors).Distinct().Count(p => cells[p] == 0
                && !pocket.Contains(p) && Neighbors(p).All(wall.Contains)) >= 2;
    }

    // 第1713838局、黒119手目の後。右下隅から左を u、上を v とする。
    // G1 が外壁から離れた一子。白J2には黒H1、白H1には黒J2、
    // 白F1には黒F2、残る七点には黒F1から外壁を伸ばせば、最大九手で取れる。
    // 単純コウで局所全応手とパスを検査した輪郭に限定する。公式死活には使わない。
    private bool MatchesTenPointCorner(List<int> pocket, int single)
    {
        if (pocket.Count != 10) return false;
        int x = single % Size, y = single / Size;
        bool horizontal = y == 0 || y == Size - 1;
        int along = horizontal ? x : y;
        if (along != 2 && along != Size - 3) return false;
        if (!horizontal && x != 0 && x != Size - 1) return false;
        int du = (along == 2 ? 1 : -1) * (horizontal ? 1 : Size);
        int dv = horizontal ? (y == 0 ? Size : -Size) : (x == 0 ? 1 : -1);
        int corner = single - 2 * du;
        bool Empty(int u, int v) => pocket.Contains(corner + u * du + v * dv);
        return Empty(0, 0) && Empty(1, 0) && Empty(3, 0)
            && Empty(0, 1) && Empty(1, 1) && Empty(2, 1) && Empty(3, 1)
            && Empty(1, 2) && Empty(2, 2) && Empty(2, 3);
    }

    /// <summary>
    ///     <pre>
    ///         ［餡子詰め］相手の生きた一連に囲まれた小さな空間への打ち込み。
    ///
    ///             - 囲いの外の一目眼を残し、壁の局所の呼吸点も保持できるかを読む。
    ///             - 侵入側の局所着手とパスをすべて読み、侵入石を取り切れるときだけ通常候補から外す。
    ///             - コウ・打切り・外に眼を確認できない囲いは保留。地や公式死活の判定には使わない。
    ///     </pre>
    /// </summary>
    internal bool IsFutilePocketInvasion(int color, int point, bool requireLargePocket = false)
    {
        const int ordinaryMaxPocketPoints = 6;
        const int maxPocketPoints = 14;
        const int maxNodes = 512;
        const int maxReplies = 7;
        if ((uint)point >= (uint)cells.Length || cells[point] != 0) return false;

        var pocket = new List<int> { point };
        var boundary = new HashSet<int>();
        int defender = 3 - color;
        for (int i = 0; i < pocket.Count; i++)
        {
            foreach (int neighbor in Neighbors(pocket[i]))
            {
                if (cells[neighbor] == defender) boundary.Add(neighbor);
                else if (cells[neighbor] != 0) return false;
                else if (!pocket.Contains(neighbor))
                {
                    if (pocket.Count == maxPocketPoints) return false;
                    pocket.Add(neighbor);
                }
            }
        }

        if (boundary.Count == 0) return false;
        bool smallUnprotected = requireLargePocket && pocket.Count <= ordinaryMaxPocketPoints;
        if (smallUnprotected && (Size != 9 || pocket.Count >= ordinaryMaxPocketPoints || cells.Contains(color)))
            return false;
        var wall = Group(cells, boundary.First()).stones;
        int isolated = -1;
        if (!boundary.IsSubsetOf(wall))
        {
            if (Size == 19) return CanClearPocketBetweenLivingWalls(color, point, pocket, boundary, wall);
            // 第1713697局の白J5は、H5・J6のどちらからでも二眼の壁につながる。
            // 黒が一方を塞いでももう一方が残り、連絡後は全点が壁に接して眼を作れない。
            // 連絡点は空間の外にもある。壁が一眼だけのときや別の連があるときは保留する。
            if (Size == 9 && pocket.Count is >= 7 and <= 12)
            {
                if (wall.Count == 1)
                    wall = Group(cells, boundary.First(p => !wall.Contains(p))).stones;
                var separate = boundary.Where(p => !wall.Contains(p)).ToArray();
                if (separate.Length != 1) return false;
                int single = separate[0];
                if (Neighbors(single).Any(p => cells[p] != 0)) return false;
                bool TouchesWall(int p) => Neighbors(p).Any(wall.Contains);
                if (!cells.Contains(color) && EffectiveMoveLimit - MoveCount >= 18
                    && MatchesTenPointCorner(pocket, single)
                    && wall.SelectMany(Neighbors).Distinct().Count(p => cells[p] == 0
                        && !pocket.Contains(p) && Neighbors(p).All(wall.Contains)) >= 2)
                    return true;
                if (Neighbors(single).Count(p => cells[p] == 0 && TouchesWall(p)) < 2) return false;
                if (pocket.Any(p => !TouchesWall(p) && !Neighbors(p).Contains(single))) return false;
                return wall.SelectMany(Neighbors).Distinct().Count(p => cells[p] == 0
                    && !pocket.Contains(p) && Neighbors(p).All(wall.Contains)) >= 2;
            }
            // 第1713650局の白G8。外壁と別の相手一石があり、空点だけをたどると囲いを見落とす。
            // 外壁の二眼が残り、別石の呼吸点もすべてこの空間にある場合だけ同じ局所読みを使う。
            if (Size != 9 || pocket.Count >= ordinaryMaxPocketPoints || cells.Contains(color)) return false;
            if (wall.Count == 1)
            {
                int other = boundary.First(p => !wall.Contains(p));
                wall = Group(cells, other).stones;
            }
            var extras = boundary.Where(p => !wall.Contains(p)).ToArray();
            if (extras.Length != 1 || !Neighbors(extras[0]).All(pocket.Contains)) return false;
            if (wall.SelectMany(Neighbors).Distinct()
                .Count(p => cells[p] == 0 && !pocket.Contains(p) && Neighbors(p).All(wall.Contains)) < 2) return false;
            isolated = extras[0];
            pocket.Add(isolated);
        }
        else if (smallUnprotected) return false;
        // 外の一目眼と局所の呼吸点を残す間、外の着手で壁を取ることはできない。
        bool hasOutsideEye = wall.SelectMany(Neighbors)
            .Any(p => cells[p] == 0 && !pocket.Contains(p) && Neighbors(p).All(wall.Contains));
        if (!hasOutsideEye) return false;
        if (pocket.Count > ordinaryMaxPocketPoints)
        {
            // 壁の外の一目眼を残し、伸びた石まで含む壁に局所の呼吸点を
            // 保つと、9路以上での7～9点の全連結形は守備側6手以内で取れる。
            // 10・11・12～13・14点の囲いには、守備側がそれぞれ最長7・8・9・10手を要する。
            // 8路以下では従来どおり、9点以下で全点が最初の壁に直接接する形だけ扱う。
            bool touchesWall = pocket.All(p => Neighbors(p).Any(wall.Contains));
            if (!touchesWall && Size < 9) return false;
            int movesLeft = EffectiveMoveLimit - MoveCount;
            int requiredPlies = pocket.Count switch { 10 => 14, 11 => 16, 12 or 13 => 18, 14 => 20, _ => 0 };
            if (pocket.Count >= 10 && (Size < 9 || movesLeft < requiredPlies)) return false;
            if (movesLeft < 10) return false;
            if (movesLeft < 12 && ((!touchesWall && pocket.Count >= 8)
                || (pocket.Count == 9 && pocket.Any(p => Neighbors(p).Count(pocket.Contains) > 2))))
                return false;
            return Copy().Play(color, point, recordResearchHistory: false);
        }
        var wallLiberties = pocket.Where(p => Neighbors(p).Any(wall.Contains)).ToArray();

        var after = Copy();
        if (!after.Play(color, point, recordResearchHistory: false)) return false;
        if (isolated >= 0 && after.cells[isolated] != defender) return false;
        int nodes = 0;

        bool CanClear(Board position, int turn, int replies)
        {
            CheckGenerationDeadline();
            if (++nodes > maxNodes) return false;
            // 取り返しが成立する枝では、餡子詰めとしない。
            if (isolated >= 0 && position.cells[isolated] != defender) return false;
            // 局所の呼吸点までなくなると、外の一目眼へ打って壁を取れる可能性がある。
            if (!wallLiberties.Any(p => position.cells[p] == 0)) return false;
            if (pocket.All(p => position.cells[p] != color)) return true;
            if (replies == 0 || position.ReachedMoveLimit) return false;

            bool defend = turn == defender;
            IEnumerable<int?> moves = pocket.Select(p => (int?)p);
            // 守備側は眼の外へ出ず、侵入側には局所を変えない手も許す。
            if (!defend) moves = moves.Append(null);
            foreach (int? move in moves)
            {
                if (move is int p && position.cells[p] != 0) continue;
                var next = position.Copy();
                if (!next.Play(turn, move, recordResearchHistory: false)) continue;
                bool cleared = (move is not int q || DetectConfirmationKo(position, next, turn, q) is null)
                    && CanClear(next, 3 - turn, replies - 1);
                if (cleared == defend) return defend;
            }
            return !defend;
        }

        return CanClear(after, defender, maxReplies);
    }
}
