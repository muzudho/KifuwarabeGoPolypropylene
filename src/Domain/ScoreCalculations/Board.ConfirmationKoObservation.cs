namespace KifuwarabeGoPolypropylene.ThinkEngine;
/// <summary>
///     <pre>
///         終局後確認用のコウ形観測。通常対局・採点・公式死活には未接続。
///             - 既知の交点対の形が消えた枝は、寿命を判定できない保留にする。
///             - 同じ交点対の形が戻っても、パスや再捕獲だけで保留を解除しない。
///             - 全ての確認着手後に Observe を呼ぶことが前提。
///             - 未観測の消失・再生成の識別や、規則全体の実装ではない。
///     </pre>
/// </summary>
internal sealed class ConfirmationKoObservation
{
    private readonly ConfirmationKoState ledger;
    private readonly HashSet<ConfirmationKo> known;
    private readonly HashSet<ConfirmationKo> unresolved;
    private readonly int? boardSize;
    private readonly bool scopeMismatch;

    internal bool HasUnresolvedLifetime => scopeMismatch || unresolved.Count != 0;
    internal bool HasUnresolvedLifetimeFor(ConfirmationKo ko) => scopeMismatch || unresolved.Contains(ko);
    internal bool HasTrackedKo => known.Count != 0;
    internal bool Tracks(ConfirmationKo ko) => known.Contains(ko);
    internal ConfirmationKoObservation() : this(new(), new(), new(), null, false) { }

    // 履歴不明の初期形は、禁止色・放棄済み色を幾何から推定しない。
    internal static ConfirmationKoObservation FromPositionWithoutKoHistory(Board position)
    {
        var pairs = position.ResearchCurrentKoShapes().ToHashSet();
        return new(new(), pairs, pairs, position.Size, false);
    }

    private ConfirmationKoObservation(ConfirmationKoState ledger, HashSet<ConfirmationKo> known,
        HashSet<ConfirmationKo> unresolved, int? boardSize, bool scopeMismatch)
    {
        this.ledger = ledger;
        this.known = known;
        this.unresolved = unresolved;
        this.boardSize = boardSize;
        this.scopeMismatch = scopeMismatch;
    }

    internal ConfirmationKoObservation Captured(int blockedColor, ConfirmationKo ko)
    {
        var next = ledger.Captured(blockedColor, ko);
        var pairs = new HashSet<ConfirmationKo>(known) { ko };
        return new(next, pairs, unresolved, boardSize, scopeMismatch);
    }

    internal ConfirmationKoObservation PassFor(int color, ConfirmationKo ko)
        => new(ledger.PassFor(color, ko), known, unresolved, boardSize, scopeMismatch);

    internal ConfirmationKoObservation Observe(Board position)
    {
        if (scopeMismatch || (boardSize is int size && size != position.Size))
            return new(ledger, known, unresolved, position.Size, true);
        var next = new HashSet<ConfirmationKo>(unresolved);
        foreach (var ko in known)
            if (!next.Contains(ko) && !position.HasCurrentConfirmationKoShape(ko))
                next.Add(ko);
        return new(ledger, known, next, position.Size, false);
    }

    // 各対の保留理由は残すが、他のコウの消失を無視して枝全体の着手を許可しない。
    internal bool? CanRecapture(int color, ConfirmationKo ko)
    {
        bool allowed = ledger.MayRecapture(color, ko);
        return HasUnresolvedLifetime ? null : allowed;
    }

    // 指定された一組を検証する場合の台帳上の許可。枝全体の可否には使わない。
    internal bool? CanRecaptureKnownPair(int color, ConfirmationKo ko)
        => !Tracks(ko) || HasUnresolvedLifetimeFor(ko) ? null : ledger.MayRecapture(color, ko);

    internal string Key => $"{boardSize}:{scopeMismatch}:" + FormatPairs(known)
        + "|" + FormatPairs(unresolved) + "|" + ledger.Key;

    private static string FormatPairs(IEnumerable<ConfirmationKo> pairs)
        => string.Join(";", pairs.OrderBy(ko => ko.Low).ThenBy(ko => ko.High)
            .Select(ko => $"{ko.Low}:{ko.High}"));
}
public sealed partial class Board
{
    /// <summary>
    ///     <pre>
    ///         研究用の一手とコウ形観測をまとめ、観測の呼び忘れを防ぐ。
    ///             - 終局後検討用のコピーだけを進め、入力盤と親台帳を変更しない。
    ///             - 通常の単純コウ合法性を維持する。指定パス後の取り返し許可は未実装。
    ///             - 戻り値 null は着手不可。公式日本式死活の結論ではない。
    ///     </pre>
    /// </summary>
    internal (Board Position, ConfirmationKoObservation Observation)? TryObservedConfirmationMove(
        ConfirmationKoObservation observation,int color,int? point)
    {
        var next=new Board(Size)
        {
            EnforceResearchMoveLimit=false, cells=(int[])cells.Clone(),
            previous=previous is null ? null : (int[])previous.Clone(),
            MoveCount=MoveCount, ConsecutivePasses=ConsecutivePasses,
            BlackPrisoners=BlackPrisoners, WhitePrisoners=WhitePrisoners
        };
        if(!next.Play(color,point))return null;
        var observed=observation.Observe(this);
        if(point is int p && DetectConfirmationKo(this,next,color,p) is ConfirmationKo ko)
            observed=observed.Captured(3-color,ko);
        return (next,observed.Observe(next));
    }

    /// <summary>
    ///     <pre>
    ///         終局研究用の現在コウ形一覧。過去に取られた色や指定放棄済みかは推定しない。
    ///             - 全盤走査は終局確認時だけを想定。着手候補の局所パターン検査とは別用途。
    ///             - 形の一覧だけで初期台帳の取り返し許可・死活を確定しない。
    ///     </pre>
    /// </summary>
    internal ConfirmationKo[] ResearchCurrentKoShapes()
    {
        var found=new HashSet<ConfirmationKo>();
        for(int p=0;p<cells.Length;p++)
        {
            if(cells[p]==0 || Group(cells,p).stones.Count!=1)continue;
            var liberties=NeighborsOfGroup(p).ToArray();
            if(liberties.Length!=1)continue;
            var pair=new ConfirmationKo(Math.Min(p,liberties[0]),Math.Max(p,liberties[0]));
            if(HasCurrentConfirmationKoShape(pair))found.Add(pair);
        }
        return found.OrderBy(k=>k.Low).ThenBy(k=>k.High).ToArray();
    }

    // 現在の交点対に単純コウ形がある十分条件。直前盤の禁止解除や通常着手は行わない。
    internal bool HasCurrentConfirmationKoShape(ConfirmationKo ko)
    {
        if(ko.Low<0 || ko.Low>=ko.High || ko.High>=cells.Length)return false;
        int empty,stone;
        if(cells[ko.Low]==0 && cells[ko.High] is 1 or 2){empty=ko.Low;stone=ko.High;}
        else if(cells[ko.High]==0 && cells[ko.Low] is 1 or 2){empty=ko.High;stone=ko.Low;}
        else return false;
        int color=3-cells[stone];var trial=AdjudicationCopy();trial.previous=null;
        return trial.Play(color,empty) && DetectConfirmationKo(this,trial,color,empty)==ko;
    }
}
