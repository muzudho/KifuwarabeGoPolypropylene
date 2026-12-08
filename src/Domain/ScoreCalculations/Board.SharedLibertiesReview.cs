namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed partial class Board
{
    /// <summary>
    ///     <pre>
    ///         黒白が各一連で、全盤の空点二つを両方とも共有する形を観測する。
    ///         先に共有点へ打った側の元の連が、相手の即時着手で取られる四通りを確認する。
    ///     </pre>
    /// </summary>
    private ClosedSharedLibertiesCaptureEvidence? ObserveClosedSharedLibertiesCapture(List<(int Color, int[] Stones)> groups)
    {
        if (groups.Count != 2 || groups[0].Color == groups[1].Color) return null;
        int[] empty = Enumerable.Range(0, cells.Length).Where(p => cells[p] == 0).Take(3).ToArray();
        if (empty.Length != 2) return null;
        var black = groups.Single(group => group.Color == 1).Stones.ToHashSet();
        var white = groups.Single(group => group.Color == 2).Stones.ToHashSet();
        if (empty.Any(p => !Neighbors(p).Any(black.Contains) || !Neighbors(p).Any(white.Contains))) return null;

        var pair = (empty[0], empty[1]);
        return ObserveMutualCaptureReplies(black, white, pair, pair) is { } replies
            ? new(empty, replies)
            : null;
    }

    private MutualCaptureReply[]? ObserveMutualCaptureReplies(IReadOnlySet<int> black, IReadOnlySet<int> white,
        (int First, int Second) blackPoints, (int First, int Second) whitePoints)
    {
        var replies = new List<MutualCaptureReply>(4);
        foreach (int color in new[] { 1, 2 })
        {
            var (a, b) = color == 1 ? blackPoints : whitePoints;
            var stones = color == 1 ? black : white;
            var opponents = color == 1 ? white : black;
            foreach (var (first, reply) in new[] { (a, b), (b, a) })
            {
                var position = AdjudicationCopy();
                if (!position.Play(color, first) || opponents.Any(p => position.cells[p] != 3 - color)
                    || !position.Play(3 - color, reply) || stones.Any(p => position.cells[p] == color))
                    return null;
                replies.Add(new(color, first, reply));
            }
        }
        return replies.ToArray();
    }
}
