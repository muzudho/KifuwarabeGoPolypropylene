namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         ［戦術］アタリ・二呼吸点の救出と取り返しの安全確認
///         
///             - 個々の戦術番号・条件・例外は、各メソッドの日本語コメントを参照。
///             - 説明と研究根拠は docs-internal/開発/カード台帳.md に記録する。
///             - 同じBoardクラスのファイル分割であり、判定の順番や計算は変更しない。
///     </pre>
/// </summary>
public sealed partial class Board
{
    // 戦術#9: 候補抽出のみ。二呼吸点の小連を三呼吸点以上へ伸ばす。
    // 三呼吸点は生きの証明ではなく、着手優先・地保護には使わない。
    public IReadOnlyList<int> FindPreAtariEscapeMoves(int color)
    {
        if (color is not (1 or 2)) throw new ArgumentException("invalid color");
        // 着手直後の相手応手まで400手内で検査できる局面に限る。
        if (IsFinished || MoveCount >= EffectiveMoveLimit - 1) return Array.Empty<int>();
        var result = new HashSet<int>(); var seen = new HashSet<int>();
        var owners = ProtectedTerritoryOwners();
        for (int p = 0; p < cells.Length; p++)
        {
            if (cells[p] != color || seen.Contains(p)) continue;
            var group = Group(cells, p).stones; seen.UnionWith(group);
            if (group.Count > 3 || HasTwoEyesWithSupport(color, p)) continue;
            var liberties = NeighborsOfGroup(p).Take(3).ToArray();
            if (liberties.Length != 2) continue;
            foreach (int candidate in liberties)
            {
                if (owners[candidate] == color || IsEye(color, candidate)) continue;
                var trial = Copy();
                if (!trial.Play(color, candidate) || history.Contains(trial.PositionKey)
                    || trial.NeighborsOfGroup(p).Take(3).Count() < 3
                    || trial.StonesLostToImmediateReply(color, candidate) > 0) continue;
                result.Add(candidate);
            }
        }
        return result.Order().ToArray();
    }
    // 戦術#9の限定候補。既に基礎二眼の味方へ連絡して確認済みとなる伸びだけ。
    // 全盤の利益・他連の安全は保証せず、Generateの優先には使わない。
    public IReadOnlyList<int> FindPreAtariLivingConnectionMoves(int color)
    {
        var result = new List<int>();
        foreach (int candidate in FindPreAtariEscapeMoves(color))
        {
            if (!Neighbors(candidate).Any(n => cells[n] == color && HasRecognizedLife(color, n))) continue;
            var trial = Copy();
            if (trial.Play(color, candidate) && trial.HasTwoEyesWithSupport(color, candidate)) result.Add(candidate);
        }
        return result;
    }

    // 戦術#5: 今すぐ取られる複数石を、安全な二呼吸点以上へ救出する。
    // 戦術#42/#45：二呼吸点の連に三手捕獲の脅威がある場合の限定救出。
    // 攻めは対象連の呼吸点、防御は全合法手とパス。探索打切りは不明として採用しない。
    // 三手の脅威を解消しても、無条件の生存を保証するものではない。
    internal HashSet<int> TwoLibertyRescuePoints(int color)
    {
        var result = new HashSet<int>();
        if ((Size != 9 && Size != 19) || IsFinished) return result;
        Board Clone(Board b) { var c = b.Copy(); c.history.UnionWith(b.history); return c; }
        (bool forced, bool cutoff) Read(Board root, int anchor, HashSet<int> original)
        {
            int nodes = 0; bool cutoff = false;
            bool Search(Board b, int side, int depth)
            {
                if (++nodes > 512) { cutoff = true; return false; }
                if (original.All(p => b.cells[p] != color)) return true;
                if (depth == 0 || b.IsFinished || b.cells[anchor] != color) return false;
                int?[] moves = side == color
                    ? Enumerable.Range(0, b.cells.Length).Select(p => (int?)p).Append(null).ToArray()
                    : b.NeighborsOfGroup(anchor).Distinct().Order().Select(p => (int?)p).ToArray();
                bool any = false;
                foreach (int? p in moves)
                {
                    var next = Clone(b);
                    if (!next.Play(side, p)) continue;
                    any = true;
                    bool captured = Search(next, 3 - side, depth - 1);
                    if (side != color && captured) return true;
                    if (side == color && !captured) return false;
                }
                return side == color && any;
            }
            bool forced = Search(root, 3 - color, 3);
            return (forced, cutoff);
        }
        var seen = new HashSet<int>();
        for (int anchor = 0; anchor < cells.Length; anchor++)
        {
            if (cells[anchor] != color || seen.Contains(anchor)) continue;
            var group = Group(cells, anchor).stones; seen.UnionWith(group);
            // 19路は大連7～32石、または同じ二呼吸点を共有する複数小連の合計7～32石。
            // 別々の連の眼を足さず、二呼吸点の一致と実際の連絡を後段で確認する。
            if (group.Count > (Size == 19 ? 32 : 6) || HasRecognizedLife(color, anchor)) continue;
            var liberties = NeighborsOfGroup(anchor).Distinct().Take(3).ToArray();
            if (liberties.Length != 2) continue;
            bool sharedSmallChains = Size == 19 && group.Count < 7;
            if (sharedSmallChains)
            {
                var aggregate = new HashSet<int>(group);
                foreach (int other in liberties.SelectMany(Neighbors).Distinct())
                {
                    if (cells[other] != color || aggregate.Contains(other)) continue;
                    var otherGroup = Group(cells, other).stones;
                    if (otherGroup.Count >= 7 || HasRecognizedLife(color, other)) continue;
                    if (NeighborsOfGroup(other).Distinct().ToHashSet().SetEquals(liberties)) aggregate.UnionWith(otherGroup);
                }
                if (aggregate.Count < 7 || aggregate.Count > 32) continue;
                group = aggregate;
                seen.UnionWith(group);
            }
            else if (group.Count < (Size == 19 ? 7 : 2)) continue;
            var threat = Read(this, anchor, group);
            if (!threat.forced || threat.cutoff) continue;
            var candidates = liberties.AsEnumerable();
            if (Size == 9)
            {
                // 隣接する相手石のアタリを利用して、新しい呼吸点を作る。
                var opponentChains = new HashSet<int>();
                var countercapturePoints = new HashSet<int>();
                foreach (int opponent in group.SelectMany(Neighbors))
                {
                    if (cells[opponent] != 3 - color || opponentChains.Contains(opponent)) continue;
                    var chain = Group(cells, opponent).stones;
                    opponentChains.UnionWith(chain);
                    var opponentLiberties = NeighborsOfGroup(opponent).Distinct().Take(3).ToArray();
                    if (opponentLiberties.Length != 2) continue;
                    int shared = opponentLiberties.Count(liberties.Contains);
                    if (shared == 1) countercapturePoints.Add(opponentLiberties.Single(p => !liberties.Contains(p)));
                    // 呼吸点を共有しない場合は隣接する一石だけを候補にし、下の読みで確認する。
                    if (shared == 0 && chain.Count == 1) countercapturePoints.UnionWith(opponentLiberties);
                }
                candidates = candidates.Concat(countercapturePoints.Order());
            }
            foreach (int candidate in candidates)
            {
                var after = Clone(this);
                if (!after.Play(color, candidate) || after.cells[anchor] != color
                    || after.StonesLostToImmediateReply(color, candidate) != 0) continue;
                if (sharedSmallChains && !group.IsSubsetOf(Group(after.cells, anchor).stones)) continue;
                var saved = Read(after, anchor, group);
                if (!saved.forced && !saved.cutoff) result.Add(candidate);
            }
        }
        return result;
    }
    private Dictionary<int, int> AtariRescuePoints(int color)
    {
        // 攻めは対象連の呼吸点、防御は全合法手とパス。512ノード打切りは未確認。
        bool RescueStillCaptured(Board root, int anchor, HashSet<int> original)
        {
            int nodes = 0; bool cutoff = false;
            Board Clone(Board b) { var n = b.Copy(); n.history.UnionWith(b.history); return n; }
            bool Search(Board b, int side, int depth)
            {
                if (++nodes > 512) { cutoff = true; return false; }
                if (original.All(q => b.cells[q] != color)) return true;
                if (depth == 0 || b.IsFinished || b.cells[anchor] != color) return false;
                int?[] moves = side == color
                    ? Enumerable.Range(0, b.cells.Length).Select(q => (int?)q).Append(null).ToArray()
                    : b.NeighborsOfGroup(anchor).Distinct().Order().Select(q => (int?)q).ToArray();
                bool any = false;
                foreach (int? q in moves)
                {
                    var next = Clone(b);
                    if (!next.Play(side, q)) continue;
                    any = true;
                    bool captured = Search(next, 3 - side, depth - 1);
                    if (side != color && captured) return true;
                    if (side == color && !captured) return false;
                }
                return side == color && any;
            }
            bool forced = Search(root, 3 - color, 3);
            return forced && !cutoff;
        }
        var result = new Dictionary<int, int>(); var seen = new HashSet<int>();
        for (int p = 0; p < cells.Length; p++)
        {
            if (cells[p] != color || seen.Contains(p)) continue;
            var group = Group(cells, p).stones; seen.UnionWith(group);
            if (group.Count < 2) continue;
            var liberties = group.SelectMany(Neighbors).Where(n => cells[n] == 0).Distinct().Take(2).ToArray();
            if (liberties.Length != 1) continue;
            var threat = Copy();
            if (!threat.Play(3 - color, liberties[0]) || threat.cells[p] != 0) continue;
            var candidates = new HashSet<int> { liberties[0] };
            foreach (int enemy in group.SelectMany(Neighbors).Where(n => cells[n] == 3 - color).Distinct())
            {
                var enemyLiberties = NeighborsOfGroup(enemy).Take(2).ToArray();
                if (enemyLiberties.Length == 1) candidates.Add(enemyLiberties[0]);
            }
            foreach (int candidate in candidates)
            {
                var trial = Copy();
                if (!trial.Play(color, candidate) || trial.cells[p] != color
                    || trial.NeighborsOfGroup(p).Take(2).Count() < 2
                    || trial.StonesLostToImmediateReply(color, candidate) > 0) continue;
                // 戦術#47：大連を二呼吸点へつないでも三手捕獲が残るなら、救出の優先を付けない。
                // 19路の7～32石だけ。捕獲・二眼・三呼吸点回復・探索打切りは従来の扱いを保つ。
                if (Size == 19 && group.Count is >= 7 and <= 32
                    && trial.NeighborsOfGroup(p).Distinct().Take(3).Count() == 2
                    && trial.cells.Count(c => c == 3 - color) == cells.Count(c => c == 3 - color)
                    && !trial.HasRecognizedLife(color, p) && RescueStillCaptured(trial, p, group)) continue;
                result[candidate] = Math.Max(result.GetValueOrDefault(candidate), group.Count);
            }
        }
        return result;
    }

    // 戦術#15: 単石は三呼吸点以上へ回復し、他の味方も直後に取られない場合だけ救う。
    internal IReadOnlySet<int> FindSafeSingleStoneRescueMoves(int color, int minimumLiberties = 3)
    {
        if (color is not (1 or 2)) throw new ArgumentException("invalid color");
        var result = new HashSet<int>();
        if (Size < 9 || MoveCount >= EffectiveMoveLimit - 1 || ConsecutivePasses >= 2) return result;
        var protectedOwners = ProtectedTerritoryOwners();
        for (int p = 0; p < cells.Length; p++)
        {
            if (cells[p] != color || Group(cells, p).stones.Count != 1) continue;
            var liberties = NeighborsOfGroup(p).Take(2).ToArray();
            if (liberties.Length != 1) continue;
            var threat = Copy();
            if (!threat.Play(3 - color, liberties[0]) || threat.cells[p] == color) continue;
            var candidates = new HashSet<int> { liberties[0] };
            foreach (int enemy in Neighbors(p).Where(n => cells[n] == 3 - color))
            {
                var enemyLiberties = NeighborsOfGroup(enemy).Take(2).ToArray();
                if (enemyLiberties.Length == 1) candidates.Add(enemyLiberties[0]);
            }
            foreach (int candidate in candidates)
            {
                if (protectedOwners[candidate] == color || IsEye(color, candidate)) continue;
                var trial = Copy();
                if (!trial.Play(color, candidate) || history.Contains(trial.PositionKey)
                    || trial.cells[p] != color || trial.NeighborsOfGroup(p).Take(minimumLiberties).Count() < minimumLiberties
                    || trial.HasImmediateFriendlyLoss(color)) continue;
                result.Add(candidate);
            }
        }
        return result;
    }

    private bool HasImmediateFriendlyLoss(int color)
    {
        var seen = new HashSet<int>();
        for (int p = 0; p < cells.Length; p++)
        {
            if (cells[p] != color || !seen.Add(p)) continue;
            seen.UnionWith(Group(cells, p).stones);
            var liberties = NeighborsOfGroup(p).Take(2).ToArray();
            if (liberties.Length != 1) continue;
            var reply = Copy();
            if (reply.Play(3 - color, liberties[0]) && reply.cells[p] != color) return true;
        }
        return false;
    }

    // 三呼吸点の同一連へ空間を増やさず足し、三手で取られる通常候補だけ後回し。
    // 捕獲・眼形成・連絡を除外。大連の初手では、相手一石へのアタリも読みで確かめる。
    internal bool ShouldDeferFutileExtension(int color, int point)
    {
        if (Size != 9 || cells[point] != 0) return false;
        var adjacent = Neighbors(point).Where(p => cells[p] == color).ToArray();
        if (adjacent.Length == 0) return false;
        var group = Group(cells, adjacent[0]).stones;
        var liberties = NeighborsOfGroup(adjacent[0]).ToArray();
        if (!researchUseFixedContinuationPolicy && group.Count >= 7 && liberties.Length == 5)
            return adjacent.All(group.Contains) && ShouldDeferLargeLibertyReduction(color, point, liberties);
        if (group.Count < 2 || adjacent.Any(p => !group.Contains(p))
            || liberties.Length != 3 || FormsSinglePointEye(color, point)
            || Neighbors(point).Any(p => cells[p] == 0
                && (researchUseFixedContinuationPolicy || !liberties.Contains(p)))) return false;
        Board Clone(Board b) { var copy = b.Copy(); copy.history.UnionWith(b.history); return copy; }
        var after = Clone(this);
        if (!after.Play(color, point) || after.cells.Count(c => c == 3 - color) != cells.Count(c => c == 3 - color)
            || after.NeighborsOfGroup(point).Count() != 2 || after.HasRecognizedLife(color, point)
            || after.Neighbors(point).Any(p => after.cells[p] == 3 - color
                && after.NeighborsOfGroup(p).Count() == 1
                && (researchUseFixedContinuationPolicy || group.Count < 7 || after.Group(after.cells, p).stones.Count > 1)))
            return false;
        var original = after.Group(after.cells, point).stones;
        int nodes = 0;
        bool Captured(Board b, int side, int depth)
        {
            if (++nodes > 512) return false;
            if (original.All(p => b.cells[p] != color)) return true;
            if (depth == 0 || b.IsFinished || b.cells[point] != color) return false;
            int?[] moves = side == color ? Enumerable.Range(0, cells.Length).Select(p => (int?)p).Append(null).ToArray()
                : b.NeighborsOfGroup(point).Distinct().Order().Select(p => (int?)p).ToArray();
            bool any = false;
            foreach (int? p in moves)
            {
                var next = Clone(b);
                if (!next.Play(side, p)) continue;
                any = true;
                bool forced = Captured(next, 3 - side, depth - 1);
                if (side != color && forced) return true;
                if (side == color && !forced) return false;
            }
            return side == color && any;
        }
        return Captured(after, 3 - color, 3);
    }
    // 五呼吸点の大連の呼吸点を自分で一つ減らす手を、相手の最大四着手まで読む。
    // 攻めは呼吸点、防御はパスを含む全合法手。読み切れない場合は評価を変更しない。
    private bool ShouldDeferLargeLibertyReduction(int color, int point, int[] liberties)
    {
        if (FormsSinglePointEye(color, point)) return false;
        var after = Copy();
        if (!after.Play(color, point)
            || after.cells.Count(c => c == 3 - color) != cells.Count(c => c == 3 - color)
            || !after.NeighborsOfGroup(point).ToHashSet().SetEquals(liberties.Where(p => p != point))
            || after.HasRecognizedLife(color, point)
            || after.Neighbors(point).Any(p => after.cells[p] == 3 - color && after.NeighborsOfGroup(p).Count() == 1))
            return false;

        int nodes = 0;
        bool incomplete = false;
        bool ForcedCapture(Board board, int side, int remaining)
        {
            CheckGenerationDeadline();
            if (++nodes > 4096)
            {
                incomplete = true;
                return false;
            }
            if (board.cells[point] != color) return true;
            if (remaining == 0 || board.IsFinished) return false;
            if (side != color)
            {
                var attacks = board.NeighborsOfGroup(point).Distinct().ToArray();
                if (attacks.Length > (remaining + 1) / 2) return false;
                foreach (int attack in attacks)
                {
                    var next = board.Copy();
                    if (next.Play(side, attack) && ForcedCapture(next, color, remaining - 1)) return true;
                    if (incomplete) return false;
                }
                return false;
            }

            // 呼吸点が足りる局面では、パスで先に捕獲を否定できる。
            foreach (int? defense in Enumerable.Range(0, cells.Length).Select(p => (int?)p).Prepend(null))
            {
                var next = board.Copy();
                if (next.Play(color, defense) && !ForcedCapture(next, 3 - color, remaining - 1)) return false;
                if (incomplete) return false;
            }
            return true;
        }

        return ForcedCapture(after, 3 - color, 7) && !incomplete;
    }

    // 戦術#4の限定読み: 1石を取らせ、同じ点で2石以上を安全に取り返す。
    internal bool HasSafeSnapback(int color, int point, IReadOnlySet<string> seen)
    {
        var liberties = NeighborsOfGroup(point).Take(2).ToArray();
        if (liberties.Length != 1 || ReachedMoveLimit) return false;
        var response = Copy();
        int before = cells.Count(c => c == color);
        if (!response.Play(3 - color, liberties[0]) || response.cells[point] != 0
            || before - response.cells.Count(c => c == color) != 1
            || seen.Contains(response.PositionKey)) return false;
        var recapture = response.Copy();
        int enemyBefore = response.cells.Count(c => c == 3 - color);
        if (!recapture.Play(color, point) || seen.Contains(recapture.PositionKey)) return false;
        int taken = enemyBefore - recapture.cells.Count(c => c == 3 - color);
        return taken >= 2 && recapture.StonesLostToImmediateReply(color, point) == 0;
    }

    internal int StonesLostToImmediateReply(int color, int p)
    {
        var replies = NeighborsOfGroup(p).Take(2).ToArray();
        if (replies.Length != 1) return 0;
        var response = Copy();
        if (!response.Play(3 - color, replies[0]) || response.cells[p] != 0) return 0;
        return cells.Count(c => c == color) - response.cells.Count(c => c == color);
    }
}
