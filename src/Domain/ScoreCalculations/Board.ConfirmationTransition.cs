namespace KifuwarabeGoPolypropylene.ThinkEngine;
internal enum ConfirmationTransitionStatus { Advanced, Illegal, Unresolved }
internal sealed record ConfirmationTransitionResult(ConfirmationTransitionStatus Status,
    Board? Position=null, ConfirmationKoObservation? Observation=null);
internal sealed record ConfirmationKoPassCapture(int? OpponentMove, int CapturePoint, bool FilledPair);
internal sealed record ConfirmationKoPassProbe(bool Complete, int LegalReplies, IReadOnlyList<ConfirmationKoPassCapture> Captures);
public sealed partial class Board
{
    /// <summary>
    ///     <pre>
    ///         既知コウの台帳を使う研究用遷移。日本規約全体の実装ではない。
    ///             - 通常のコウ立てで合法になっても、指定放棄前の取り返しを拒否する。
    ///             - 形の寿命未解決は非合法と混同せず保留する。
    ///             - 通常の単純コウ禁止を直接解除しない。指定放棄は盤のパスと一体化する。
    ///             - 思考・採点・公式死活探索には未接続。
    ///     </pre>
    /// </summary>
    internal ConfirmationTransitionResult ResearchTrackedConfirmationMove(
        ConfirmationKoObservation observation,int color,int? point)
    {
        if(color is not (1 or 2) || (point is int p && (p<0 || p>=cells.Length)))
            return new(ConfirmationTransitionStatus.Illegal);
        var state=observation.Observe(this);
        if(state.HasUnresolvedLifetime)return new(ConfirmationTransitionStatus.Unresolved);
        var step=TryObservedConfirmationMove(state,color,point);
        if(step is null)return new(ConfirmationTransitionStatus.Illegal);
        if(point is int q && DetectConfirmationKo(this,step.Value.Position,color,q) is ConfirmationKo ko
            && state.Tracks(ko) && state.CanRecapture(color,ko)!=true)
            return new(ConfirmationTransitionStatus.Illegal);
        return new(ConfirmationTransitionStatus.Advanced,step.Value.Position,step.Value.Observation);
    }
    /// <summary>
    ///     <pre>
    ///         既知のコウ一組について、指定パスまたはその組の一石の取り返しを検証する。
    ///         ほかの組の消失を保留したまま、指定した組の形と色ごとの台帳を照合する。
    ///         枝全体の捕獲証明や、通常対局・採点・公式死活には使わない。
    ///     </pre>
    /// </summary>
    internal ConfirmationTransitionResult ResearchKnownKoStep(
        ConfirmationKoObservation observation, int color, ConfirmationKo ko, bool pass)
    {
        if (color is not (1 or 2) || !observation.Tracks(ko))
            return new(ConfirmationTransitionStatus.Illegal);
        var state = observation.Observe(this);
        if (state.CanRecaptureKnownPair(color, ko) is not bool allowed)
            return new(ConfirmationTransitionStatus.Unresolved);
        if (pass)
        {
            var passed = TryObservedConfirmationMove(state, color, null);
            if (passed is not { } step) return new(ConfirmationTransitionStatus.Illegal);
            return new(ConfirmationTransitionStatus.Advanced, step.Position, step.Observation.PassFor(color, ko));
        }

        if (!allowed) return new(ConfirmationTransitionStatus.Illegal);
        int empty = cells[ko.Low] == 0 ? ko.Low : ko.High;
        int occupied = empty == ko.Low ? ko.High : ko.Low;
        if (cells[occupied] != 3 - color) return new(ConfirmationTransitionStatus.Illegal);
        var captured = TryObservedConfirmationMove(state, color, empty);
        if (captured is not { } result || DetectConfirmationKo(this, result.Position, color, empty) != ko)
            return new(ConfirmationTransitionStatus.Illegal);
        return new(ConfirmationTransitionStatus.Advanced, result.Position, result.Observation);
    }

    /// <summary>
    ///     <pre>
    ///         相手が直前に埋めた既知のコウを、別の交点からまとめて取る一手を検証する。
    ///         埋める直前の台帳を受け取り、双方の交点の状態の変化を照合する。
    ///         取った後もコウの履歴は保留し、正式な死活や枝全体の着手を許可しない。
    ///     </pre>
    /// </summary>
    internal ConfirmationTransitionResult ResearchCaptureAfterKoFill(
        ConfirmationKoObservation beforeFill, int color, ConfirmationKo ko, int capturePoint)
    {
        if (color is not (1 or 2) || !beforeFill.Tracks(ko)
            || ko.Low < 0 || ko.Low >= ko.High || ko.High >= cells.Length
            || capturePoint < 0 || capturePoint >= cells.Length || capturePoint == ko.Low || capturePoint == ko.High)
            return new(ConfirmationTransitionStatus.Illegal);
        if (previous is null || beforeFill.HasUnresolvedLifetimeFor(ko))
            return new(ConfirmationTransitionStatus.Unresolved);

        int opponent = 3 - color;
        if (cells[ko.Low] != opponent || cells[ko.High] != opponent)
            return new(ConfirmationTransitionStatus.Illegal);
        var before = AdjudicationCopy();
        before.cells = (int[])previous.Clone();
        var beforeObservation = beforeFill.Observe(before);
        if (beforeObservation.HasUnresolvedLifetimeFor(ko))
            return new(ConfirmationTransitionStatus.Unresolved);
        int priorStone = previous[ko.Low] == 0 ? previous[ko.High] : previous[ko.Low];
        if (priorStone != opponent) return new(ConfirmationTransitionStatus.Illegal);

        var captured = TryObservedConfirmationMove(beforeObservation, color, capturePoint);
        if (captured is not { } result || result.Position.cells[ko.Low] != 0 || result.Position.cells[ko.High] != 0)
            return new(ConfirmationTransitionStatus.Illegal);
        return new(ConfirmationTransitionStatus.Advanced, result.Position, result.Observation);
    }

    /// <summary>
    ///     <pre>
    ///         既知のコウを指定してパスし、相手の通常着手と通常パスを調べる。
    ///         同じ組の取り返し、または埋められた組を直後に取れる手を記録する。
    ///         相手側の指定パスを含む分岐や、捕獲後の死活は調べない。
    ///     </pre>
    /// </summary>
    internal ConfirmationKoPassProbe ResearchProbeKoPassReplies(
        ConfirmationKoObservation observation, int color, ConfirmationKo ko, TimeSpan budget)
    {
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        if (elapsed.Elapsed >= budget || !HasCurrentConfirmationKoShape(ko))
            return new(false, 0, []);
        var passed = ResearchDesignatedKoPass(observation, color, ko);
        if (passed is not { Position: { } board, Observation: { } state })
            return new(false, 0, []);

        int opponent = 3 - color;
        int recapturePoint = board.cells[ko.Low] == 0 ? ko.Low : ko.High;
        int legalReplies = 0;
        var captures = new List<ConfirmationKoPassCapture>();
        var candidates = Enumerable.Range(0, cells.Length).Where(p => board.cells[p] == 0)
            .Select(p => (int?)p).Append(null);
        foreach (int? candidate in candidates)
        {
            if (elapsed.Elapsed >= budget) return new(false, legalReplies, captures);
            var reply = board.ResearchTrackedConfirmationMove(state, opponent, candidate);
            if (reply.Status == ConfirmationTransitionStatus.Illegal) continue;
            if (reply is not { Position: { } next, Observation: { } nextState })
                return new(false, legalReplies, captures);

            legalReplies++;
            var retake = next.ResearchKnownKoStep(nextState, color, ko, pass: false);
            if (retake.Status == ConfirmationTransitionStatus.Advanced)
            {
                captures.Add(new(candidate, recapturePoint, FilledPair: false));
                continue;
            }
            if (candidate != recapturePoint || next.cells[ko.Low] != opponent || next.cells[ko.High] != opponent)
                continue;

            var liberties = next.NeighborsOfGroup(ko.Low).Take(2).ToArray();
            if (liberties.Length == 1 && next.ResearchCaptureAfterKoFill(state, color, ko, liberties[0])
                .Status == ConfirmationTransitionStatus.Advanced)
                captures.Add(new(candidate, liberties[0], FilledPair: true));
        }
        return new(elapsed.Elapsed < budget, legalReplies, captures);
    }

    internal ConfirmationTransitionResult ResearchDesignatedKoPass(
        ConfirmationKoObservation observation,int color,ConfirmationKo ko)
    {
        if(color is not (1 or 2) || !observation.Tracks(ko))return new(ConfirmationTransitionStatus.Illegal);
        var state=observation.Observe(this);
        if(state.HasUnresolvedLifetime)return new(ConfirmationTransitionStatus.Unresolved);
        var step=TryObservedConfirmationMove(state,color,null);
        if(step is null)return new(ConfirmationTransitionStatus.Illegal);
        return new(ConfirmationTransitionStatus.Advanced,step.Value.Position,step.Value.Observation.PassFor(color,ko));
    }
}
