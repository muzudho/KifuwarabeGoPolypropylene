namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal sealed record ResearchMoveRank(int Point, int[] Rank, bool Ordinary);
internal sealed record ResearchCandidateSet(int? Baseline, int[] Candidates, int[]? Rank, bool Ordinary)
{
    internal int[] PreemptiveRescues { get; init; } = [];
}

/// <summary>
///     <pre>
///         ［研究用］既存順位の最後の座標順だけが異なる通常候補を取り出す。
///
///             - 自分の地・予定地・履歴反復・眼埋め・即時損失の既存検査を維持する。
///             - 実局面の石・手数・捕獲数・学習統計を変更しない。
///             - この段階では着手方針を変更せず、継続評価も呼び出さない。
///     </pre>
/// </summary>
public sealed partial class Board
{
    internal List<ResearchMoveRank>? ResearchRanks;

    internal Board ResearchClone()
    {
        var clone=Copy();
        clone.history.Clear();clone.history.UnionWith(history);
        foreach(var pair in failedCandidates)clone.failedCandidates.Add(pair.Key,pair.Value);
        clone.tacticApplications.AddRange(tacticApplications);
        clone.Lessons.CopyFrom(Lessons);
        return clone;
    }

    // 親の期限があれば維持する。単独の抽出だけに上限を設け、例外でも必ず復元する。
    internal ResearchCandidateSet ResearchTiedCandidates(int color, bool includePreemptiveRescues = false)
    {
        var prior = generationDeadline;
        long limit = System.Diagnostics.Stopwatch.GetTimestamp()
            + (long)(7.5 * System.Diagnostics.Stopwatch.Frequency);
        generationDeadline = prior is long parent ? Math.Min(parent, limit) : limit;
        try { return ResearchTiedCandidatesCore(color, includePreemptiveRescues); }
        finally { generationDeadline = prior; }
    }

    private ResearchCandidateSet ResearchTiedCandidatesCore(int color, bool includePreemptiveRescues)
    {
        if(Size!=9 || IsFinished)return new(null,Array.Empty<int>(),null,false);
        var probe=ResearchClone();probe.ResearchRanks=new();
        CheckGenerationDeadline();
        int? selected=probe.GenerateCore(color);
        CheckGenerationDeadline();
        if(selected is null)return new(null,Array.Empty<int>(),null,false);
        var best=probe.ResearchRanks.Single(r=>r.Point==selected.Value);
        if(!best.Ordinary)return new(selected,new[]{selected.Value},best.Rank,false);
        var owners=ProtectedTerritoryOwners();var planned=PlannedCornerExclusions(color);
        // 線の順位だけを緩め、地・眼・反復・直後の取り返しの検査は同じものを通す。
        int[] preemptiveRescues = includePreemptiveRescues
            ? ResearchPreemptiveRescuePoints(color, selected.Value, TimeSpan.FromMilliseconds(35)) : [];
        // パスを比較する局面では、二呼吸点に戻る単石の救出も一候補として読む。
        // 通常順位と単石救出の三呼吸点条件は維持し、既存の合法性と取り返し検査を通す。
        int? singleRescue = null;
        if (includePreemptiveRescues && ShouldComparePass(color, selected.Value, best.Rank))
        {
            var rescuePoints = FindSafeSingleStoneRescueMoves(color, minimumLiberties: 2);
            if (rescuePoints.Count == 1 && !rescuePoints.Contains(selected.Value))
                singleRescue = rescuePoints.Single();
        }
        var candidates=new List<int>();
        foreach(var entry in probe.ResearchRanks.OrderBy(r=>r.Point))
        {
            CheckGenerationDeadline();
            int p=entry.Point;
            bool sameRank = entry.Rank.Take(entry.Rank.Length - 1).SequenceEqual(best.Rank.Take(best.Rank.Length - 1));
            bool differsOnlyInLine = preemptiveRescues.Contains(p) && entry.Rank[17] == best.Rank[17]
                && entry.Rank.Take(16).SequenceEqual(best.Rank.Take(16));
            if (!entry.Ordinary || !sameRank && !differsOnlyInLine && p != singleRescue) continue;
            if(ShouldSkipQuietInvasion(color,p,entry.Rank,owners[p]))continue;
            if(owners[p]==color || planned.Contains(p))continue;
            var trial=ResearchClone();
            if(!trial.Play(color,p))continue;
            string experience=$"{Key(cells)}:{(previous is null?"":Key(previous))}:{color}:{p}";
            if(failedCandidates.ContainsKey(experience) || history.Contains(trial.PositionKey) || IsEye(color,p))continue;
            int captured=cells.Count(c=>c==3-color)-trial.cells.Count(c=>c==3-color);
            int lost=trial.StonesLostToImmediateReply(color,p);
            if(captured==0 && lost>0 && !trial.HasSafeSnapback(color,p,history) || captured>0 && lost>captured)continue;
            candidates.Add(p);
        }
        if(!candidates.Contains(selected.Value))throw new InvalidOperationException("baseline missing from research tie group");
        return new(selected, new[] { selected.Value }.Concat(candidates.Where(p => p != selected.Value)).ToArray(), best.Rank, true)
        {
            PreemptiveRescues = candidates.Intersect(preemptiveRescues).ToArray()
        };
    }
}
