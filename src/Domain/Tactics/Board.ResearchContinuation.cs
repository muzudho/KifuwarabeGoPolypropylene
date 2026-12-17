namespace KifuwarabeGoPolypropylene.ThinkEngine;

// 研究診断の First=-1 はパス。通常の交点は0以上。
internal sealed record ResearchContinuationBranch(int First, double OwnScore, int FollowupPlies, bool Finished);
internal sealed record ResearchContinuationChoice(int? Baseline, int? Chosen, bool AllCompleted,
    bool TimedOut, ResearchContinuationBranch[] Branches);

/// <summary>
///     <pre>
///         ［研究用］既存の順位が同じ通常候補だけを短い継続で比較する。
///
///             - 全候補を同じ上限まで比較できない場合は元の候補を返す。
///             - 親の期限を延長せず、模擬局面の学習や捕獲を実局面へ反映しない。
///             - 死石未除去の暫定地を使う研究であり、勝率や生存の証明ではない。
///             - このメソッドは候補を返すだけで、実盤への着手を適用しない。
///     </pre>
/// </summary>
public sealed partial class Board
{
    [ThreadStatic] private static bool researchSuppressStaticLifePolicy;

    // 試験導入の任意機能。模擬盤へ設定を継承しない。
    public bool EnableResearchContinuation { get; set; }
    internal TimeSpan ResearchContinuationBudget = TimeSpan.FromMilliseconds(1500);
    internal double ResearchContinuationKomi = 7;
    internal int ResearchContinuationMaxPlies = 60;
    internal Action<int>? ResearchContinuationCheckpoint;
    internal Action? ResearchSelectionCheckpoint;
    internal ResearchContinuationChoice? LastResearchContinuationChoice;
    private int? researchPreferredMove;
    private bool researchUseFixedContinuationPolicy;
    private bool ShouldComparePass(int color, int baseline, int[] rank)
        => (rank[15] == 1 || rank[11] == 1 || HasShortExtensionCaptureEvidence(color, baseline))
            && rank[2] == int.MaxValue && rank.Take(8).All(value => value >= 0);

    internal ResearchContinuationChoice ResearchChooseContinuation(int color, double komi,
        TimeSpan comparisonBudget, int maxFollowupPlies = 60, Action<int>? completedCheckpoint = null,
        bool includePreemptiveRescues = false)
    {
        if (comparisonBudget < TimeSpan.Zero || comparisonBudget > TimeSpan.FromMilliseconds(1500))
            throw new ArgumentOutOfRangeException(nameof(comparisonBudget));
        if (maxFollowupPlies < 0 || maxFollowupPlies > 120)
            throw new ArgumentOutOfRangeException(nameof(maxFollowupPlies));
        var ties = ResearchTiedCandidates(color, includePreemptiveRescues && comparisonBudget > TimeSpan.Zero);
        bool narrowedLargeRescue = false;
        if (includePreemptiveRescues && comparisonBudget > TimeSpan.Zero && ties.Ordinary
            && ties.Candidates.Length > 8 && ties.Baseline is int ordinaryMove && ties.PreemptiveRescues.Length == 0)
        {
            // 大きな連を調べるのは、通常の同順位比較が候補数の上限で見送られる場合だけ。
            var rescueBudget = TimeSpan.FromMilliseconds(Math.Min(35, comparisonBudget.TotalMilliseconds));
            var largeRescues = ResearchPreemptiveRescuePoints(color, ordinaryMove, rescueBudget, largeOnly: true)
                .Intersect(ties.Candidates).ToArray();
            if (largeRescues is [int rescueMove])
            {
                ties = ties with { Candidates = [ordinaryMove, rescueMove], PreemptiveRescues = largeRescues };
                narrowedLargeRescue = true;
            }
        }
        bool comparePass = ties.Ordinary && ties.Rank is int[] rank && ties.Baseline is int passBaseline
            && ShouldComparePass(color, passBaseline, rank);
        if (!ties.Ordinary || ties.Candidates.Length > 8 || ties.Candidates.Length < (comparePass ? 1 : 2))
            return new(ties.Baseline, ties.Baseline, false, false, []);
        int?[] firsts = ties.Candidates.Select(p => (int?)p).Concat(comparePass ? new int?[]{null} : Array.Empty<int?>()).ToArray();
        var prior = generationDeadline;
        long limit = System.Diagnostics.Stopwatch.GetTimestamp()
            + (long)(comparisonBudget.TotalSeconds * System.Diagnostics.Stopwatch.Frequency);
        generationDeadline = prior is long parent ? Math.Min(parent, limit) : limit;
        var completed = new List<ResearchContinuationBranch>();
        int? chosen = ties.Baseline;
        double best = double.NegativeInfinity;
        bool bestFinished = false;
        bool timedOut = false;
        try
        {
            foreach (int? first in firsts)
            {
                CheckGenerationDeadline();
                var trial = ResearchClone();
                // 実着手の局所例外だけで、既存の固定継続方針まで変更しない。
                trial.researchSuppressReentryPolicy = true;
                trial.researchUseFixedContinuationPolicy = true;
                if (!trial.Play(color, first)) throw new InvalidOperationException("research first move became illegal");
                int side = 3 - color, count = 0;
                for (; count < maxFollowupPlies && !trial.IsFinished; count++)
                {
                    CheckGenerationDeadline();
                    trial.bestTimedMove = null;
                    trial.bestTimedRank = null;
                    // 根の候補と模擬相手の強さを同時に変えない。固定継続は従来認識を使う。
                    bool priorLifePolicy=researchSuppressStaticLifePolicy;
                    researchSuppressStaticLifePolicy=true;
                    try { trial.GenerateCore(side); }
                    finally { researchSuppressStaticLifePolicy=priorLifePolicy; }
                    side = 3 - side;
                }
                double score = trial.ScoreTerritory(komi).Difference * (color == 1 ? 1 : -1);
                CheckGenerationDeadline();
                completed.Add(new(first ?? -1, score, count, trial.IsFinished));
                bool preferRescue = score == best && trial.IsFinished && bestFinished && first is int rescue
                    && ties.PreemptiveRescues.Contains(rescue)
                    && (chosen is not int priorBest || !ties.PreemptiveRescues.Contains(priorBest));
                if (score > best || preferRescue)
                {
                    best = score;
                    bestFinished = trial.IsFinished;
                    chosen = first;
                }
                completedCheckpoint?.Invoke(completed.Count);
                CheckGenerationDeadline();
            }
        }
        catch (TimeoutException) { timedOut = true; }
        finally { generationDeadline = prior; }
        bool all = !timedOut && completed.Count == firsts.Length
            && (!(comparePass || narrowedLargeRescue) || completed.All(branch => branch.Finished));
        return new(ties.Baseline, all ? chosen : ties.Baseline, all, timedOut, completed.ToArray());
    }
}
