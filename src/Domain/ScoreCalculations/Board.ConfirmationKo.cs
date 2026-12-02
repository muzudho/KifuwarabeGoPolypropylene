namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         終局後確認専用のコウ識別子。通常対局の合法性は変更しない。
///         交点対の同定のみで、コウ形の消失・再生成の寿命管理は未実装。
///     </pre>
/// </summary>
internal readonly record struct ConfirmationKo(int Low, int High);

internal sealed class ConfirmationKoState
{
    private readonly HashSet<(int Color, ConfirmationKo Ko)> blocked;
    internal ConfirmationKoState() => blocked = new();
    private ConfirmationKoState(HashSet<(int, ConfirmationKo)> entries) => blocked = entries;
    internal bool MayRecapture(int color, ConfirmationKo ko)
    {
        Validate(color, ko);
        return !blocked.Contains((color, ko));
    }
    internal ConfirmationKoState Captured(int color, ConfirmationKo ko) => Change(color, ko, false);
    internal ConfirmationKoState PassFor(int color, ConfirmationKo ko) => Change(color, ko, true);
    private ConfirmationKoState Change(int color, ConfirmationKo ko, bool release)
    {
        Validate(color, ko);
        var copy = new HashSet<(int, ConfirmationKo)>(blocked);
        if (release) copy.Remove((color, ko)); else copy.Add((color, ko));
        return new(copy);
    }
    private static void Validate(int color, ConfirmationKo ko)
    {
        if (color is not (1 or 2) || ko.Low < 0 || ko.Low >= ko.High)
            throw new ArgumentException("invalid color or ko");
    }
    internal string Key => string.Join(";", blocked.OrderBy(x => x.Color)
        .ThenBy(x => x.Ko.Low).ThenBy(x => x.Ko.High)
        .Select(x => $"{x.Color}:{x.Ko.Low}:{x.Ko.High}"));
}

public sealed partial class Board
{
    // 呼出側が合法に打った前後盤を渡す。ウッテガエシをコウにしない。
    internal static ConfirmationKo? DetectConfirmationKo(Board before, Board after, int color, int point)
    {
        if (before.Size != after.Size || color is not (1 or 2)
            || point < 0 || point >= before.cells.Length
            || before.cells[point] != 0 || after.cells[point] != color) return null;
        int[] removed = Enumerable.Range(0, before.cells.Length)
            .Where(p => before.cells[p] == 3 - color && after.cells[p] == 0).ToArray();
        if (removed.Length != 1) return null;
        var stones = after.Group(after.cells, point).stones;
        var liberties = stones.SelectMany(after.Neighbors).Where(q => after.cells[q] == 0).ToHashSet();
        if (stones.Count != 1 || liberties.Count != 1 || !liberties.Contains(removed[0])) return null;
        Board reverse = after.AdjudicationCopy();
        reverse.previous = null;
        if (!reverse.Play(3 - color, removed[0]) || !reverse.cells.SequenceEqual(before.cells)) return null;
        return new(Math.Min(point, removed[0]), Math.Max(point, removed[0]));
    }
}
