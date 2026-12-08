namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         勝敗判定用の得点集計。
///             CountStones   : 純碁の盤上石数
///             Score         : 石と囲まれた空点の面積（地の集計にも使用）
///             ScoreTerritory: 空点の地－自分の取られた石＋白のコミ（手抜き日本ルール）
///             
///             - partialで盤面クラスをファイル分割するだけで、計算や呼出し方は変更しない。
///             - 死石除去・セキの完全な判定は行わない。
///     </pre>
/// </summary>
public sealed partial class Board
{
    public StoneScore CountStones() => new(cells.Count(c => c == 1), cells.Count(c => c == 2));

    // 中国式の面積計算。盤上に残る石を生き石として扱い、混在境界の空点は中立。
    // 死石の自動判定・合意による除去は未実装。争いがあれば打ち続けて解消する。
    public AreaScore Score(double komi)
    {
        if (!double.IsFinite(komi)) throw new ArgumentException("invalid komi");
        var territory = CountEmptyTerritory();
        var stones = CountStones();
        return new(stones.Black + territory.Black, stones.White + territory.White, territory.Neutral, komi);
    }

    // 連結した空点の境界にある石の色だけで判定する。盤端は壁として扱う。
    // 黒だけなら黒地、白だけなら白地、両色または石なしなら駄目。
    private (int Black, int White, int Neutral) CountEmptyTerritory()
    {
        int black = 0, white = 0, neutral = 0;
        var visited = new HashSet<int>();
        for (int p = 0; p < cells.Length; p++)
        {
            if (cells[p] != 0 || !visited.Add(p)) continue;
            var pending = new Stack<int>();
            pending.Push(p);
            int count = 0, boundary = 0;
            while (pending.TryPop(out int q))
            {
                count++;
                foreach (int n in Neighbors(q))
                    if (cells[n] == 0) { if (visited.Add(n)) pending.Push(n); }
                    else boundary |= cells[n];
            }
            if (boundary == 1) black += count;
            else if (boundary == 2) white += count;
            else neutral += count;
        }
        return (black, white, neutral);
    }
    /// <summary>
    ///     <pre>
    ///         指定した連がセキであると仮定し、その連に接する同色の目を日本式の地から除く。
    ///         指定は連に含まれる石の交点。死石除去やセキ石の自動判定は行わない。
    ///     </pre>
    /// </summary>
    internal TerritoryScore ResearchScoreTerritoryWithSeki(double komi, IEnumerable<int> sekiAnchors)
    {
        var score = ScoreTerritory(komi);
        var seki = new HashSet<int>();
        foreach (int anchor in sekiAnchors)
        {
            if ((uint)anchor >= (uint)cells.Length || cells[anchor] == 0)
                throw new ArgumentOutOfRangeException(nameof(sekiAnchors), "セキの指定は盤上の石の交点です");
            if (!seki.Contains(anchor))
                seki.UnionWith(Group(cells, anchor).stones);
        }

        var visited = new HashSet<int>();
        int excludedBlack = 0;
        int excludedWhite = 0;
        foreach (int point in seki.SelectMany(Neighbors))
        {
            if (cells[point] != 0 || !visited.Add(point)) continue;
            var pending = new Stack<int>();
            pending.Push(point);
            int count = 0;
            int boundary = 0;
            while (pending.TryPop(out int empty))
            {
                count++;
                foreach (int neighbor in Neighbors(empty))
                {
                    if (cells[neighbor] != 0) boundary |= cells[neighbor];
                    else if (visited.Add(neighbor)) pending.Push(neighbor);
                }
            }
            if (boundary == 1) excludedBlack += count;
            if (boundary == 2) excludedWhite += count;
        }
        return score with
        {
            BlackTerritory = score.BlackTerritory - excludedBlack,
            WhiteTerritory = score.WhiteTerritory - excludedWhite,
        };
    }

    // 地+アゲハマ+コミ。死石除去・セキの合意処理は未実装の暫定集計。
    public TerritoryScore ScoreTerritory(double komi)
    {
        if (!double.IsFinite(komi)) throw new ArgumentException("invalid komi");
        var territory = CountEmptyTerritory();
        return new(territory.Black, territory.White,
            BlackPrisoners, WhitePrisoners, komi);
    }

}
