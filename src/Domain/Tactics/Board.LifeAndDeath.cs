namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         ［戦術］眼・生存確認・保護された地
///         
///             - 個々の戦術番号・条件・例外は、各メソッドの日本語コメントを参照。
///             - 説明と研究根拠は docs-internal/開発/カード台帳.md に記録する。
///             - 同じBoardクラスの部分クラスに、死活認識と着手評価の役割を分けて置く。
///     </pre>
/// </summary>
public sealed partial class Board
{
    // 戦術#1: 同じ連で囲む独立領域が二つあり、各空点がその連の呼吸点である保守的な生き判定。
    // false は死石を意味しない。この条件を満たさない広い眼やセキはこの判定の対象外。
    // 既存の生存形は空点領域と連の静的証明でも保護する。
    private bool HasRecognizedLife(int color, int stone)
    {
        if (color is not (1 or 2)) throw new ArgumentException("invalid color");
        if (stone < 0 || stone >= cells.Length || cells[stone] != color) return false;
        return !researchSuppressStaticLifePolicy && CertifyStaticLife().Any(c => c.Color == color && Array.IndexOf(c.Stones, stone) >= 0)
            || HasTwoEyes(color, stone);
    }

    // 仮想的な二眼完成への高い加点は、別実戦で悪化したため従来条件を維持する。
    public bool HasTwoEyes(int color, int stone)
    {
        if (color is not (1 or 2)) throw new ArgumentException("invalid color");
        if (stone < 0 || stone >= cells.Length || cells[stone] != color) return false;
        var stones = Group(cells, stone).stones;
        // 死活研究と共通の十分条件。重い対抗読みは着手ごとに繰り返さない。
        if (HasTwoSinglePointEyes(stones)) return true;
        var visited = new HashSet<int>();
        int eyes = 0;
        foreach (int liberty in stones.SelectMany(Neighbors).Where(p => cells[p] == 0).Distinct())
        {
            if (!visited.Add(liberty)) continue;
            var pending = new Stack<int>(); pending.Push(liberty);
            bool enclosed = true, vital = true;
            while (pending.TryPop(out int q))
            {
                var neighbors = Neighbors(q).ToArray();
                if (!neighbors.Any(stones.Contains)) vital = false;
                foreach (int n in neighbors)
                    if (cells[n] == 0) { if (visited.Add(n)) pending.Push(n); }
                    else if (!stones.Contains(n)) enclosed = false;
            }
            // 独立した領域を数える。同じ一領域内の空点を複数の眼と数えない。
            if (enclosed && vital && ++eyes >= 2) return true;
        }
        return false;
    }
    // 観測専用。同じ連の二眼、または既に二眼の味方だけが支える独立一目眼二つ。
    // この認識を未確認数・地保護・着手選択へはまだ組み込まない。
    public bool HasTwoEyesWithSupport(int color, int stone)
    {
        if (color is not (1 or 2)) throw new ArgumentException("invalid color");
        if (stone < 0 || stone >= cells.Length || cells[stone] != color) return false;
        if (HasTwoEyes(color, stone)) return true;
        var group = Group(cells, stone).stones;
        var anchors = new Dictionary<int, bool>();
        bool SupportedBy(int p)
        {
            if (group.Contains(p)) return true;
            if (!anchors.TryGetValue(p, out bool alive))
            {
                // 拡張した認識を再帰に使わず、元の二眼だけを支えの証拠にする。
                alive = HasTwoEyes(color, p);
                foreach (int n in Group(cells, p).stones) anchors[n] = alive;
            }
            return alive;
        }
        return group.SelectMany(Neighbors).Where(p => cells[p] == 0).Distinct()
            .Count(p => Neighbors(p).All(n => cells[n] == color && SupportedBy(n))) >= 2;
    }

    // 旧基準では未確認だが支援二眼で認識できる石だけを別指標として数える。
    public int SupportedOnlyStoneCount(int color)
    {
        if (color is not (1 or 2)) throw new ArgumentException("invalid color");
        var seen = new HashSet<int>();
        int count = 0;
        for (int p = 0; p < cells.Length; p++)
        {
            if (cells[p] != color || seen.Contains(p)) continue;
            var group = Group(cells, p).stones; seen.UnionWith(group);
            if (!HasTwoEyes(color, p) && HasTwoEyesWithSupport(color, p)) count += group.Count;
        }
        return count;
    }

    // 支援二眼でも未確認の石のうち共有一点眼で追加確認できる数。既存指標と重複しない。
    public int SharedAdditionalStoneCount(int color)
    {
        var recognized = FindSharedPointEyeStones(color);
        var seen = new HashSet<int>();
        int count = 0;
        foreach (int p in recognized)
        {
            if (seen.Contains(p)) continue;
            var group = Group(cells, p).stones; seen.UnionWith(group);
            if (!HasTwoEyesWithSupport(color, p)) count += group.Count;
        }
        return count;
    }

    // 未確認は死石を意味しない。終局研究で早いパスを見つけるための観測値。
    public int UnconfirmedStoneCount(int color)
    {
        if (color is not (1 or 2)) throw new ArgumentException("invalid color");
        var seen = new HashSet<int>();
        int count = 0;
        for (int p = 0; p < cells.Length; p++)
        {
            if (cells[p] != color || seen.Contains(p)) continue;
            var stones = Group(cells, p).stones;
            seen.UnionWith(stones);
            if (!HasTwoEyes(color, p)) count += stones.Count;
        }
        return count;
    }

    // 戦術#1の二眼候補。戦術#23では9路の着手選択にも使用する。
    public IReadOnlyList<int> FindTwoEyeCompletingMoves(int color)
    {
        if (color is not (1 or 2)) throw new ArgumentException("invalid color");
        var result = new List<int>();
        if (ReachedMoveLimit) return result;
        for (int p = 0; p < cells.Length; p++)
        {
            if (cells[p] != 0) continue;
            // 既に生きている連を延ばしただけの手は「完成」に数えない。
            if (Neighbors(p).Any(n => cells[n] == color && HasRecognizedLife(color, n))) continue;
            var trial = Copy();
            if (trial.Play(color, p) && !history.Contains(trial.PositionKey) && trial.HasTwoEyes(color, p))
                result.Add(p);
        }
        return result;
    }
    // 戦術#11の観測のみ。共有する独立一点眼を二つ以上保つ連の集合。
    // 非認識は死石を意味しない。大きな眼・セキ・正式終局の判定は対象外。
    public IReadOnlyList<int> FindSharedPointEyeStones(int color)
    {
        if (color is not (1 or 2)) throw new ArgumentException("invalid color");
        var ids = Enumerable.Repeat(-1, cells.Length).ToArray();
        var groups = new List<HashSet<int>>();
        for (int p = 0; p < cells.Length; p++)
        {
            if (cells[p] != color || ids[p] >= 0) continue;
            var group = Group(cells, p).stones;
            foreach (int stone in group) ids[stone] = groups.Count;
            groups.Add(group);
        }
        var eyes = Enumerable.Range(0, cells.Length)
            .Where(p => cells[p] == 0 && Neighbors(p).All(n => cells[n] == color))
            .Select(p => Neighbors(p).Select(n => ids[n]).Distinct().ToArray()).ToArray();
        var remaining = Enumerable.Range(0, groups.Count).ToHashSet();
        while (true)
        {
            // 除外された境界連に依存する眼も外す。単なる循環支援では認定しない。
            var validEyes = eyes.Where(boundary => boundary.All(remaining.Contains)).ToArray();
            var remove = remaining.Where(g => validEyes.Count(boundary => boundary.Contains(g)) < 2).ToArray();
            if (remove.Length == 0) break;
            remaining.ExceptWith(remove);
        }
        return remaining.SelectMany(g => groups[g]).Order().ToArray();
    }
    // 戦術#6候補抽出のみ。囲まれた未確認侵入の唯一の一手二眼完成を妨げる。
    public IReadOnlyList<int> FindTwoEyeDenialMoves(int color)
    {
        if (color is not (1 or 2)) throw new ArgumentException("invalid color");
        if (IsFinished) return Array.Empty<int>();
        var threats = FindTwoEyeCompletingMoves(3 - color);
        if (threats.Count != 1) return Array.Empty<int>();
        int point = threats[0];
        if (ProtectedTerritoryOwners()[point] == color || IsEye(color, point)) return Array.Empty<int>();
        var region = new HashSet<int> { point };
        var wall = new HashSet<int>();
        var pending = new Stack<int>(); pending.Push(point);
        while (pending.TryPop(out int p))
            foreach (int n in Neighbors(p))
                if (cells[n] == color) wall.Add(n);
                else if (region.Add(n)) pending.Push(n);
        // 外側や既に生きた敵を攻める候補は、この限定形の対象外。
        if (region.Any(p => p % Size == 0 || p % Size == Size - 1 || p < Size || p >= cells.Length - Size)
            || wall.Count == 0 || wall.Any(p => !HasRecognizedLife(color, p))
            || !region.Any(p => cells[p] == 3 - color)
            || region.Any(p => cells[p] == 3 - color && HasRecognizedLife(3 - color, p)))
            return Array.Empty<int>();
        var trial = Copy();
        if (!trial.Play(color, point) || history.Contains(trial.PositionKey)
            || trial.StonesLostToImmediateReply(color, point) > 0
            || trial.FindTwoEyeCompletingMoves(3 - color).Count != 0)
            return Array.Empty<int>();
        return new[] { point };
    }

    // 純碁ホットケーキ: 境界が同色の二眼確認済み連だけから成る空点のピース。
    // 大領域への侵入・死石・セキの完全な証明ではなく、着手方針用の認識。
    public int[] ProtectedTerritoryOwners()
    {
        var owners = new int[cells.Length];
        var visited = new HashSet<int>();
        var alive = new Dictionary<int, bool>();
        bool Alive(int p)
        {
            if (!alive.TryGetValue(p, out bool value))
            {
                value = HasRecognizedLife(cells[p], p);
                foreach (int stone in Group(cells, p).stones) alive[stone] = value;
            }
            return value;
        }
        for (int p = 0; p < cells.Length; p++)
        {
            if (cells[p] != 0 || !visited.Add(p)) continue;
            var region = new List<int>();
            var boundary = new HashSet<int>();
            var pending = new Stack<int>(); pending.Push(p);
            while (pending.TryPop(out int q))
            {
                region.Add(q);
                foreach (int n in Neighbors(q))
                    if (cells[n] == 0) { if (visited.Add(n)) pending.Push(n); }
                    else boundary.Add(n);
            }
            // 四辺すべてへ通じる外側は、石の壁で切り出した地としない。
            int edges = 0;
            foreach (int q in region)
            {
                if (q % Size == 0) edges |= 1;
                if (q % Size == Size - 1) edges |= 2;
                if (q < Size) edges |= 4;
                if (q >= cells.Length - Size) edges |= 8;
            }
            if (boundary.Count == 0 || edges == 15) continue;
            int color = cells[boundary.First()];
            if (boundary.All(n => cells[n] == color && Alive(n)))
                foreach (int q in region) owners[q] = color;
        }
        return owners;
    }
    private bool IsEye(int color, int p)
    {
        if (cells[p] != 0 || Neighbors(p).Any(n => cells[n] != color)) return false;
        int x = p % Size, y = p / Size, enemy = 0, outside = 0;
        foreach (int dx in new[] { -1, 1 })
            foreach (int dy in new[] { -1, 1 })
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || nx >= Size || ny < 0 || ny >= Size) outside++;
                else if (At(nx, ny) == 3 - color) enemy++;
            }
        return enemy <= (outside > 0 ? 0 : 1);
    }
    // 戦術#22：候補の最大四隣に新しい一目眼を同一連で囲う手を9路で試す。
    // 一眼は生きの証明ではない。既存の地・眼・合法性・取り返し検査は維持する。
    internal bool FormsSinglePointEye(int color, int point)
    {
        if (Size != 9 || (uint)point >= (uint)cells.Length || cells[point] != 0) return false;
        if (Neighbors(point).Any(q => cells[q] == color && HasRecognizedLife(color, q))) return false;
        bool LocalEye(Board board, int eye)
        {
            if (board.cells[eye] != 0) return false;
            var boundary = board.Neighbors(eye).ToArray();
            if (boundary.Any(q => board.cells[q] != color)) return false;
            var group = board.Group(board.cells, boundary[0]).stones;
            if (boundary.Any(q => !group.Contains(q))) return false;
            int enemies = 0;
            for (int dx = -1; dx <= 1; dx += 2)
                for (int dy = -1; dy <= 1; dy += 2)
                {
                    int x = eye % Size + dx, y = eye / Size + dy;
                    if (x >= 0 && x < Size && y >= 0 && y < Size && board.At(x, y) == 3 - color) enemies++;
                }
            bool edge = eye % Size == 0 || eye % Size == Size - 1 || eye / Size == 0 || eye / Size == Size - 1;
            return enemies <= (edge ? 0 : 1);
        }
        var after = Copy();
        if (!after.Play(color, point)) return false;
        return Neighbors(point).Any(q => !LocalEye(this, q) && LocalEye(after, q));
    }
    // 戦術#31/#39：二呼吸点は三手、三呼吸点は五手以内の捕獲証明で一眼の優先を外し、捕獲が確定したことを返す。
    // 4096ノード打切り/未検出は不明として元の優先を維持。通常候補自体は除外しない。
    internal bool ShouldPrioritizeSinglePointEye(int color, int point)
        => ShouldPrioritizeSinglePointEye(color, point, out _);

    private bool ShouldPrioritizeSinglePointEye(int color, int point, out bool trapped)
    {
        trapped = false;
        if (!FormsSinglePointEye(color, point)) return false;
        Board Clone(Board b) { var c = b.Copy(); c.history.UnionWith(b.history); return c; }
        var after = Clone(this);
        if (!after.Play(color, point)) return true;
        if (after.cells.Count(c => c == 3-color) != cells.Count(c => c == 3-color)
            || after.HasRecognizedLife(color, point)) return true;
        var original = after.Group(after.cells, point).stones;
        int liberties = after.NeighborsOfGroup(point).Take(4).Count();
        if (liberties is not (2 or 3)) return true;
        int nodes=0;
        bool Captured(Board b, int side, int depth)
        {
            if (++nodes > 4096) return false;
            if (original.All(p => b.cells[p] != color)) return true;
            if (depth == 0 || b.IsFinished || b.cells[point] != color) return false;
            int?[] moves = side == color
                ? Enumerable.Range(0,cells.Length).Select(p => (int?)p).Append(null).ToArray()
                : b.NeighborsOfGroup(point).Distinct().Order().Select(p => (int?)p).ToArray();
            bool any=false;
            foreach (int? p in moves)
            {
                var next=Clone(b);
                if (!next.Play(side,p)) continue;
                any=true;
                bool forced=Captured(next,3-side,depth-1);
                if (side != color && forced) return true;
                if (side == color && !forced) return false;
            }
            return side == color && any;
        }
        trapped = Captured(after, 3 - color, liberties == 3 ? 5 : 3);
        return !trapped;
    }
}
