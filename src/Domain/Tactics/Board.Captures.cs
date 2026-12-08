namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         ［戦術］捕獲・侵入石への応手・小さな取りの比較
///         
///             - 個々の戦術番号・条件・例外は、各メソッドの日本語コメントを参照。
///             - 説明と研究根拠は docs-internal/開発/カード台帳.md に記録する。
///             - 同じBoardクラスのファイル分割であり、判定の順番や計算は変更しない。
///     </pre>
/// </summary>
public sealed partial class Board
{

    // 戦術#10の観測読み。別手→相手の任意の合法一手→同じ点での捕獲を検査。
    // trueはこの3手の保持だけ。falseは未確認を含み、死活・最善順位を表さない。
    public bool CanDeferSmallCapture(int color, int capturePoint, int alternativePoint)
    {
        if (color is not (1 or 2) || capturePoint < 0 || capturePoint >= cells.Length
            || alternativePoint < 0 || alternativePoint >= cells.Length
            || IsFinished || MoveCount > EffectiveMoveLimit - 3 || capturePoint == alternativePoint) return false;
        var immediate = Copy();
        if (!immediate.Play(color, capturePoint) || history.Contains(immediate.PositionKey)) return false;
        var target = Enumerable.Range(0, cells.Length)
            .Where(p => cells[p] == 3 - color && immediate.cells[p] != 3 - color).ToArray();
        if (target.Length is < 1 or > 3 || ProtectedTerritoryOwners()[alternativePoint] == color
            || IsEye(color, alternativePoint)) return false;
        var after = Copy();
        if (!after.Play(color, alternativePoint) || history.Contains(after.PositionKey)
            || after.StonesLostToImmediateReply(color, alternativePoint) > 0) return false;
        string afterPosition = after.PositionKey;
        foreach (int? reply in Enumerable.Range(0, cells.Length).Select(p => (int?)p).Append(null))
        {
            var trial = after.Copy();
            // 相手の合法性はPlayの自殺手・単純コウで検査。自分の既出回避を相手へ課さない。
            if (!trial.Play(3 - color, reply)) continue;
            string replyPosition = trial.PositionKey;
            if (!trial.Play(color, capturePoint) || target.Any(p => trial.cells[p] == 3 - color)) return false;
            string capturedPosition = trial.PositionKey;
            if (history.Contains(capturedPosition) || capturedPosition == afterPosition || capturedPosition == replyPosition) return false;
        }
        return true;
    }

    // 戦術#7候補抽出のみ。小侵入をアタリにし、同じ領域の空点を残す。
    public IReadOnlyList<int> FindSmallInvasionAtariMoves(int color)
    {
        if (color is not (1 or 2)) throw new ArgumentException("invalid color");
        var result = new Dictionary<int, int>();
        if (IsFinished) return Array.Empty<int>();
        var protectedOwners = ProtectedTerritoryOwners();
        var seen = new HashSet<int>();
        for (int p = 0; p < cells.Length; p++)
        {
            if (cells[p] != 3 - color || seen.Contains(p)) continue;
            var group = Group(cells, p).stones; seen.UnionWith(group);
            if (group.Count > 3 || HasRecognizedLife(3 - color, p)) continue;
            var liberties = NeighborsOfGroup(p).Take(3).ToArray();
            if (liberties.Length != 2) continue;
            var region = new HashSet<int> { p };
            var wall = new HashSet<int>();
            var pending = new Stack<int>(); pending.Push(p);
            while (region.Count <= 9 && pending.TryPop(out int q))
                foreach (int n in Neighbors(q))
                    if (cells[n] == color) wall.Add(n);
                    else if (region.Add(n)) pending.Push(n);
            if (region.Count > 9 || wall.Count == 0
                || wall.Any(n => !HasRecognizedLife(color, n))
                || region.Any(n => n % Size == 0 || n % Size == Size - 1 || n < Size || n >= cells.Length - Size))
                continue;
            int before = region.Count(n => protectedOwners[n] == color);
            foreach (int candidate in liberties)
            {
                if (protectedOwners[candidate] == color || IsEye(color, candidate)) continue;
                var trial = Copy();
                if (!trial.Play(color, candidate) || history.Contains(trial.PositionKey)
                    || trial.cells[p] != 3 - color || trial.NeighborsOfGroup(p).Take(2).Count() != 1
                    || !trial.HasRecognizedLife(color, candidate)
                    || trial.StonesLostToImmediateReply(color, candidate) > 0) continue;
                var after = trial.ProtectedTerritoryOwners();
                int gain = region.Count(n => after[n] == color) - before;
                if (gain > 0) result[candidate] = Math.Max(result.GetValueOrDefault(candidate), gain);
            }
        }
        return result.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key).Select(pair => pair.Key).ToArray();
    }
    // 戦術#3の限定形: 生きた味方の壁の内側にある小さなアタリの侵入石。
    private HashSet<int> SmallInvasionCapturePoints(int color)
    {
        var result = new HashSet<int>();
        var seen = new HashSet<int>();
        for (int p = 0; p < cells.Length; p++)
        {
            if (cells[p] != 3 - color || seen.Contains(p)) continue;
            var group = Group(cells, p).stones; seen.UnionWith(group);
            if (group.Count > 3) continue;
            var boundary = group.SelectMany(Neighbors).Where(n => !group.Contains(n)).Distinct().ToArray();
            var liberties = boundary.Where(n => cells[n] == 0).ToArray();
            if (liberties.Length != 1) continue;
            var wall = boundary.Where(n => cells[n] == color).ToArray();
            if (wall.Length > 0 && wall.All(n => HasRecognizedLife(color, n))) result.Add(liberties[0]);
        }
        return result;
    }
    // 戦術#25：捕獲しながら別の敵連をアタリにする候補。強制捕獲や全盤の利益は保証しない。
    internal int CaptureAndAtariPressure(int color, int point)
    {
        if (Size != 9 || (uint)point >= (uint)cells.Length || cells[point] != 0) return 0;
        int enemy = 3 - color;
        var adjacent = Neighbors(point).Where(p => cells[p] == enemy).ToArray();
        if (!adjacent.Any(p => NeighborsOfGroup(p).Take(2).Count() == 1)) return 0;
        var trial = Copy();
        if (!trial.Play(color, point) || trial.cells.Count(c => c == enemy) >= cells.Count(c => c == enemy)) return 0;
        var seen = new HashSet<int>();
        int pressure = 0;
        foreach (int p in adjacent)
        {
            if (seen.Contains(p)) continue;
            var before = Group(cells, p);
            seen.UnionWith(before.stones);
            if (NeighborsOfGroup(p).Take(2).Count() < 2 || trial.cells[p] != enemy) continue;
            if (trial.NeighborsOfGroup(p).Take(2).Count() == 1) pressure += before.stones.Count;
        }
        return pressure;
    }
}
