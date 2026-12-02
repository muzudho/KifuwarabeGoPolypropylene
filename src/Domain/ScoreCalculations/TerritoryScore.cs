using System.Globalization;
namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         ［きふわらべの手抜き日本ルール2026年12月2日版］地－自分の取られた石＋白のコミ。
///         
///             - アゲハマは取られた側から１個につき１目減点する。
///             - 死石除去・セキの完全な判定ではない。
///     </pre>
/// </summary>
public sealed record TerritoryScore(int BlackTerritory, int WhiteTerritory,
    int BlackPrisoners, int WhitePrisoners, double Komi)
{
    // BlackPrisonersは黒が取った白石、WhitePrisonersは白が取った黒石。
    // 自分の取られた石を１個につき１目減点する。双方へ二重に加減算しない。
    public double BlackScore => BlackTerritory - WhitePrisoners;
    public double WhiteScore => WhiteTerritory - BlackPrisoners + Komi;
    public double Difference => BlackScore - WhiteScore;
    public string Result => Difference == 0 ? "0" :
        $"{(Difference > 0 ? "B" : "W")}+{Math.Abs(Difference).ToString("0.################", CultureInfo.InvariantCulture)}";
}
