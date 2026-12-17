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

    // 全盤一連ずつの既存観測とは別に、外に連が残る場合の局所応手を列挙する。
    private LocalMutualCaptureObservation[]? ObserveLocalMutualCaptures(
        List<(int Color, int[] Stones)> groups, System.Diagnostics.Stopwatch watch, TimeSpan budget)
    {
        if (groups.Count <= 2 || watch.Elapsed >= budget) return null;

        var black = new Dictionary<int, List<int>>();
        var white = new Dictionary<int, List<int>>();
        foreach (var (color, stones) in groups)
        {
            if (watch.Elapsed >= budget) return null;
            int anchor = stones[0];
            int[] liberties = NeighborsOfGroup(anchor).Take(3).ToArray();
            if (liberties.Length != 2) continue;
            var anchors = color == 1 ? black : white;
            foreach (int liberty in liberties)
            {
                if (!anchors.TryGetValue(liberty, out var touching))
                    anchors.Add(liberty, touching = []);
                touching.Add(anchor);
            }
        }

        var observations = new List<LocalMutualCaptureObservation>();
        foreach (var (shared, blackAnchors) in black)
        {
            if (!white.TryGetValue(shared, out var whiteAnchors)) continue;
            foreach (int blackAnchor in blackAnchors)
            foreach (int whiteAnchor in whiteAnchors)
            {
                if (watch.Elapsed >= budget) return observations.Count == 0 ? null : observations.ToArray();
                if (ResearchLocalMutualCapture(blackAnchor, whiteAnchor) is { } local)
                    observations.Add(new(blackAnchor, whiteAnchor, local.BlackEye, local.WhiteEye,
                        local.SharedLiberty, local.Replies));
            }
        }
        return observations.Count == 0 ? null : observations.ToArray();
    }
}
