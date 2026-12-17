namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed partial class Board
{
    /// <summary>
    ///     <pre>
    ///         二眼を作る前後で大石を取る手順の余裕を比べる研究用処理。
    ///         相手の全合法応手を読み、予算やコウ履歴で保留した場合は従来の順位を使う。
    ///     </pre>
    /// </summary>
    internal (HashSet<int> DeferredEyes, int? EarlyCapture) CompareEyeAndCaptureOrder(int color,
        IReadOnlyList<int> eyeMoves, Dictionary<int, (int[] Stones, int Plies)> targets, TimeSpan budget)
    {
        if (MoveCount < 55 || eyeMoves.Count == 0 || targets.Count == 0) return ([], null);
        var selected = targets.OrderByDescending(entry => entry.Value.Stones.Length).ThenBy(entry => entry.Key).First();
        if (eyeMoves.Contains(selected.Key)) return ([], null);

        var deferred = new HashSet<int>();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        int opponent = 3 - color;
        var (stones, plies) = selected.Value;
        foreach (int point in eyeMoves)
        {
            var eye = AdjudicationCopy(sharePosition: true);
            if (!eye.Play(color, point, recordResearchHistory: false)) return ([], null);
            var replies = Enumerable.Range(0, cells.Length).Where(p => eye.cells[p] == 0)
                .OrderBy(p => Math.Abs(p % Size - selected.Key % Size) + Math.Abs(p / Size - selected.Key / Size))
                .Select(p => (int?)p).Append(null);
            foreach (int? reply in replies)
            {
                CheckGenerationDeadline();
                if (watch.Elapsed >= budget) return ([], null);
                var defended = eye.AdjudicationCopy(sharePosition: true);
                if (!defended.Play(opponent, reply, recordResearchHistory: false)) continue;
                if (stones.Any(p => defended.cells[p] != opponent)) continue;

                var remaining = budget - watch.Elapsed;
                if (remaining <= TimeSpan.Zero) return ([], null);
                var proof = defended.ResearchProbeTrackedCapture(new(), stones, opponent, color, plies + 1,
                    4096, remaining, includeApproachAttacks: true, includeAllFirstAttacks: true, useOrdinaryPlay: true);
                if (proof.CaptureWithinBound is null) return ([], null);
                if (proof.CaptureWithinBound == false)
                {
                    deferred.Add(point);
                    break;
                }
            }
        }
        return (deferred, deferred.Count == eyeMoves.Count ? selected.Key : null);
    }
}
