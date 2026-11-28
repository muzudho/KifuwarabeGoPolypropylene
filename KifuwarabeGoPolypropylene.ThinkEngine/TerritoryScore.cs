using System.Globalization;
namespace KifuwarabeGoPolypropylene.ThinkEngine;

// 日本式の計算要素を使う暫定判定。死石・セキの完全な日本ルール判定ではない。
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
