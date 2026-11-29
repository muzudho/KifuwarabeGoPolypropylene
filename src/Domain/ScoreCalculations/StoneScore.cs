namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         ［きふわらべ流純碁ルール］盤上の石数だけによる得点。
///         
///             - 地・アゲハマ・コミは加減しない。
///     </pre>
/// </summary>
public sealed record StoneScore(int Black, int White)
{
    public int Difference => Black - White;
    public string Result => Difference == 0 ? "0" : $"{(Difference > 0 ? "B" : "W")}+{Math.Abs(Difference)}";
}
