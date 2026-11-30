namespace KifuwarabeGoPolypropylene.Domain.LocalPatterns.EmptyTriangle;

/// <summary>
///     <pre>
///         ［空き三角］局所パターン（定義 2026-11-30版）
///
///             - 黒の相対配置（空白は不問、) は空点または白石）
///                   +-----------+
///                 3 |           |
///                 2 |   )       |
///                 1 |   x .     |
///                 0 |   x x )   |
///                -1 |           |
///                   +-----------+
///                     -B A B C D
///
///             - 直角の石を(0,0)とすると、自石は(0,0)/(0,1)/(1,0)、空点は(1,1)。
///               外側(0,2)/(2,0)は空点または相手石。自石があればこの型には一致しない。
///               白側では色を反転する。盤外は空点として扱わない。
///             - 三つの自石のうち最後に置く石を着手候補とし、八対称で局所照合する。
///               残りの周囲は不問。判定は着手前に行い、全盤走査や盤面変更はしない。
///             - 一致は評価対象の抽出。取り・救出など作ってよい事情は着手評価側で判断する。
///     </pre>
/// </summary>
public static class EmptyTrianglePattern
{
    /// <summary>空点の着手候補が、外側二点の条件も含めた空き三角を作るか調べる。</summary>
    public static bool Matches(ReadOnlySpan<int> cells, int size, int color, int target)
    {
        if (!LocalPatternMatcher.IsTargetValid(cells, size, color, target)) return false;
        for (int symmetry = 0; symmetry < 8; symmetry++)
        {
            // 直角点と端点の二種類。もう一方の端点は対称変換で含まれる。
            for (int endpoint = 0; endpoint < 2; endpoint++)
            {
                int shiftY = endpoint;
                if (OwnOrTarget(cells, size, color, target, 0, -shiftY, symmetry)
                    && OwnOrTarget(cells, size, color, target, 0, 1 - shiftY, symmetry)
                    && OwnOrTarget(cells, size, color, target, 1, -shiftY, symmetry)
                    && LocalPatternMatcher.HasStone(cells, size, target, 1, 1 - shiftY, 0, symmetry)
                    && EmptyOrOpponent(cells, size, color, target, 0, 2 - shiftY, symmetry)
                    && EmptyOrOpponent(cells, size, color, target, 2, -shiftY, symmetry)) return true;
            }
        }
        return false;
    }

    private static bool OwnOrTarget(ReadOnlySpan<int> cells, int size, int color, int target,
        int dx, int dy, int symmetry) => (dx == 0 && dy == 0)
        || LocalPatternMatcher.HasStone(cells, size, target, dx, dy, color, symmetry);

    private static bool EmptyOrOpponent(ReadOnlySpan<int> cells, int size, int color, int target,
        int dx, int dy, int symmetry) => LocalPatternMatcher.HasStone(cells, size, target, dx, dy, 0, symmetry)
        || LocalPatternMatcher.HasStone(cells, size, target, dx, dy, 3 - color, symmetry);
}
