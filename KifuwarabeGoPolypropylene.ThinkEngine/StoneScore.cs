namespace KifuwarabeGoPolypropylene.ThinkEngine;

// きふわらべ流純碁ルール：空点・アゲハマ・コミを加減せず、盤上の石数だけで判定。
public sealed record StoneScore(int Black, int White)
{
    public int Difference => Black - White;
    public string Result => Difference == 0 ? "0" : $"{(Difference > 0 ? "B" : "W")}+{Math.Abs(Difference)}";
}
