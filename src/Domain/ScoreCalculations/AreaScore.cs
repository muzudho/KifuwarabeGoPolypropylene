using System.Globalization;

namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         盤上の石と同色境界の空点を合わせた面積集計。
///         
///             - 日本ルールの地は、この面積から盤上石数を引いて求める。
///     </pre>
/// </summary>
public sealed record AreaScore(int Black, int White, int Neutral, double Komi)
{
    public double Difference => Black - White - Komi;
    public string Result => Difference == 0 ? "0" :
        $"{(Difference > 0 ? "B" : "W")}+{Math.Abs(Difference).ToString("0.################", CultureInfo.InvariantCulture)}";
}
