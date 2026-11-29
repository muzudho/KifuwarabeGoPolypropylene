namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         ［戦術］小目・空き角・序盤のコスミ展開
///         
///             - 個々の戦術番号・条件・例外は、各メソッドの日本語コメントを参照。
///             - 説明と研究根拠は docs-internal/開発/カード台帳.md に記録する。
///             - 同じBoardクラスのファイル分割であり、判定の順番や計算は変更しない。
///     </pre>
/// </summary>
public sealed partial class Board
{
    // 戦術#13: 小目の内側は予定地。確定地や死活判定には使わない。
    private IEnumerable<(int anchor, int[] inside, int[] corner)> CornerPlans()
    {
        if (Size < 9) yield break;
        foreach (bool swap in new[] { false, true })
        foreach (bool top in new[] { false, true })
        foreach (bool right in new[] { false, true })
        {
            int Map(int x, int y)
            {
                if (swap) (x, y) = (y, x);
                if (right) x = Size - 1 - x;
                if (top) y = Size - 1 - y;
                return y * Size + x;
            }
            yield return (Map(2, 3),
                Enumerable.Range(0, 12).Select(i => Map(i % 3, i / 3)).ToArray(),
                Enumerable.Range(0, 16).Select(i => Map(i % 4, i / 4)).ToArray());
        }
    }

    internal IReadOnlyList<int> FindOpenCornerKomokuMoves() => CornerPlans()
        .Where(plan => plan.corner.All(p => cells[p] == 0)).Select(plan => plan.anchor).ToArray();

    internal IReadOnlySet<int> FindPlannedCornerPoints(int color)
    {
        if (color is not (1 or 2)) throw new ArgumentException("invalid color");
        return CornerPlans().Where(plan => cells[plan.anchor] == color
                && plan.corner.All(p => cells[p] != 3 - color))
            .SelectMany(plan => plan.inside).Where(p => cells[p] == 0).ToHashSet();
    }

    // 戦術#18：序盤の最終同順位でコスミによる展開を検討する。
    // 両切断への短い合法連絡だけを確認し、シチョウ・長期生きは保証しない。
    internal bool IsOpeningKosumiExpansion(int color, int point)
    {
        if (Size != 9 || MoveCount < 4 || MoveCount >= 24 || IsFinished
            || point < 0 || point >= cells.Length || cells[point] != 0) return false;
        Board Clone(Board source)
        {
            var copy = source.Copy();
            copy.history.UnionWith(source.history);
            return copy;
        }
        var after = Clone(this);
        if (!after.Play(color, point)
            || after.cells.Count(c => c == 3 - color) != cells.Count(c => c == 3 - color)
            || after.NeighborsOfGroup(point).Take(4).Count() < 4
            || after.StonesLostToImmediateReply(color, point) != 0) return false;
        int x = point % Size, y = point / Size;
        foreach (int dx in new[] { -1, 1 })
        foreach (int dy in new[] { -1, 1 })
        {
            int nx = x + dx, ny = y + dy;
            if (nx < 0 || nx >= Size || ny < 0 || ny >= Size) continue;
            int diagonal = ny * Size + nx, a = y * Size + nx, b = ny * Size + x;
            if (cells[diagonal] != color || cells[a] != 0 || cells[b] != 0
                || after.Group(after.cells, point).stones.Contains(diagonal)) continue;
            var original = after.Group(after.cells, point).stones;
            original.UnionWith(after.Group(after.cells, diagonal).stones);
            bool both = true;
            foreach (var (cut, reply) in new[] { (a, b), (b, a) })
            {
                var branch = Clone(after);
                if (!branch.Play(3 - color, cut) || branch.IsFinished
                    || original.Any(p => branch.cells[p] != color)
                    || !branch.Play(color, reply)
                    || original.Any(p => branch.cells[p] != color)
                    || !original.All(branch.Group(branch.cells, point).stones.Contains)
                    || branch.NeighborsOfGroup(point).Take(4).Count() < 4
                    || branch.StonesLostToImmediateReply(color, point) != 0)
                { both = false; break; }
            }
            if (both) return true;
        }
        return false;
    }
}
