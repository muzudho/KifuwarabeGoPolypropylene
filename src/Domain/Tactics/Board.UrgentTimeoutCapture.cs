namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed partial class Board
{
    public bool PreserveUrgentCaptureOnTimeout { get; set; }

    private sealed record UrgentCaptureRoot(int[] ProtectedOwners, IReadOnlySet<int> PlannedCorners,
        HashSet<int> SkippedInvasions);

    private UrgentCaptureRoot? urgentCaptureRoot;

    // 通常の継続比較を中断した場合だけ使う。相手の合法な応手で逃げる大石が対象。
    private int? FindUrgentTimeoutCapture(int color, int fallback, UrgentCaptureRoot root)
    {
        var outside = Copy();
        if (!outside.Play(color, fallback)) return null;
        int enemy = 3 - color, largest = 0;
        int[] fallbackCaptures = Enumerable.Range(0, cells.Length)
            .Where(p => cells[p] == enemy && outside.cells[p] != enemy).ToArray();
        int? urgent = null;
        var seen = new HashSet<int>();

        for (int p = 0; p < cells.Length; p++)
        {
            CheckGenerationDeadline();
            if (cells[p] != enemy || seen.Contains(p)) continue;
            var group = Group(cells, p).stones;
            seen.UnionWith(group);
            if (group.Count < 6 || group.Count <= largest || group.Any(q => outside.cells[q] != enemy)) continue;
            var liberties = NeighborsOfGroup(p).Take(2).ToArray();
            if (liberties.Length != 1 || liberties[0] == fallback) continue;
            int capture = liberties[0];
            if (root.ProtectedOwners[capture] == color || root.PlannedCorners.Contains(capture)
                || root.SkippedInvasions.Contains(capture) || IsEye(color, capture)) continue;
            string experience = $"{Key(cells)}:{(previous is null ? "" : Key(previous))}:{color}:{capture}";
            if (failedCandidates.ContainsKey(experience)) continue;

            // 一呼吸点の連が助かるには、そこへ伸びるか、隣り合う壁を取って呼吸点を増やす必要がある。
            var escapePoints = new HashSet<int> { capture };
            var walls = new HashSet<int>();
            foreach (int boundary in group.SelectMany(outside.Neighbors))
            {
                if (outside.cells[boundary] != color || walls.Contains(boundary)) continue;
                walls.UnionWith(outside.Group(outside.cells, boundary).stones);
                var wallLiberties = outside.NeighborsOfGroup(boundary).Take(2).ToArray();
                if (wallLiberties.Length == 1) escapePoints.Add(wallLiberties[0]);
            }

            foreach (int response in escapePoints)
            {
                CheckGenerationDeadline();
                var trial = outside.Copy();
                if (!trial.Play(enemy, response) || trial.cells[p] != enemy
                    || trial.NeighborsOfGroup(p).Take(2).Count() < 2) continue;

                var immediate = Copy();
                if (!immediate.Play(color, capture) || history.Contains(immediate.PositionKey)
                    || immediate.StonesLostToImmediateReply(color, capture) >= group.Count) break;
                // 代替着手が取るはずだった石を、相手のどの合法応手の後でも取れる場合に限る。
                if (fallbackCaptures.Length != 0
                    && !CanRetainTimedCapture(immediate, color, fallback, fallbackCaptures)) break;
                urgent = capture;
                largest = group.Count;
                break;
            }
        }
        return urgent;
    }

    private bool CanRetainTimedCapture(Board after, int color, int fallback, int[] targets)
    {
        int enemy = 3 - color;
        if (targets.Any(p => after.cells[p] != enemy)) return false;
        // 先に大石を取った局面から、相手の盤上手とパスを試す。
        for (int point = -1; point < cells.Length; point++)
        {
            CheckGenerationDeadline();
            if (point >= 0 && after.cells[point] != 0) continue;
            var reply = after.Copy();
            if (!reply.Play(enemy, point < 0 ? null : point)) continue;
            if (reply.IsFinished) return false;
            var capture = reply.Copy();
            if (!capture.Play(color, fallback) || history.Contains(capture.PositionKey)
                || targets.Any(p => capture.cells[p] == enemy)) return false;
        }
        return true;
    }
}
