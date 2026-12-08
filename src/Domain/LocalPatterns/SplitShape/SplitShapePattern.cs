namespace KifuwarabeGoPolypropylene.Domain.LocalPatterns.SplitShape;

/// <summary>
///     <pre>
///         ［割かれ形］局所パターン
///
///             - ［相対座標盤］型1の例。原点Z0の A が着手候補。
///               x は自石、o は相手石、空白は不問。
///                   +-------+
///                 1 |   o x |
///                 0 | A     |
///                   +-------+
///                     Z A B
///
///             - ［相対座標盤］型2（左）と型3（右）。どちらもZ0の A が着手候補。
///                   +-------+        +-------+
///                 1 |     x |      1 |   o   |
///                 0 | A o   |      0 | A . x |
///                   +-------+        +-------+
///                     Z A B            Z A B
///
///             - 着手候補Z0から、次の相対位置を八対称で確認する。
///                 型1: 相手石(+1, +1)、自石(+2, +1)
///                 型2: 相手石(+1,  0)、自石(+2, +1)
///                 型3: 相手石(+1, +1)、自石(+2, 0)、空点(+1, 0)
///                       一間の間へ次に割り込まれる形（C4/白D5→E4など）。
///                 指定していない点は読まず、他の石の連結状態も条件にしない。
///
///             - 一致だけで悪手としない。捕獲・救出の働き、手番、
///               ケイマへの割込みに対する応手などを着手評価側で確認する。
///               このクラスは分断の強制成立や再連絡不能を証明しない。
///     </pre>
/// </summary>
public static class SplitShapePattern
{
    /// <summary>
    ///     <pre>
    ///         ［戦術#44・隔離試作］斜めの味方への片方の橋を敵が占める形。
    ///             +-----+
    ///           1 | . x |
    ///           0 | A o |
    ///             +-----+
    ///               Z A
    ///         Z0の A は着手候補。xは自石、oは敵石。空点条件も八対称で確認する。
    ///         一致だけで悪手や捕獲とせず、別の連絡・取り・救出を評価側で比較する。
    ///     </pre>
    /// </summary>
    public static bool MatchesBlockedDiagonal(ReadOnlySpan<int> cells, int size, int color, int target)
    {
        if (!LocalPatternMatcher.IsTargetValid(cells,size,color,target)) return false;
        for (int symmetry=0;symmetry<8;symmetry++)
            if (LocalPatternMatcher.HasStone(cells,size,target,1,1,color,symmetry)
                && LocalPatternMatcher.HasStone(cells,size,target,1,0,3-color,symmetry)
                && LocalPatternMatcher.HasStone(cells,size,target,0,1,0,symmetry)) return true;
        return false;
    }

    /// <summary>
    ///     <pre>
    ///         ［割かれ形］敵の連を自分からまたぐ候補A。
    ///              +-----+
    ///            0 |   A |
    ///           -1 | o o |
    ///           -2 |   x |
    ///              +-----+
    ///               -A Z
    ///         Z0の A は着手候補。自石Z-2、敵石Z-1と-A-1を八対称で読む。
    ///         指定しない点は不問。一致だけで悪手とせず、救出・捕獲は評価側で確認する。
    ///     </pre>
    /// </summary>
    public static bool MatchesBlockedOneSpace(ReadOnlySpan<int> cells, int size, int color, int target)
    {
        if (!LocalPatternMatcher.IsTargetValid(cells, size, color, target)) return false;
        for (int symmetry = 0; symmetry < 8; symmetry++)
            if (LocalPatternMatcher.HasStone(cells,size,target,0,-2,color,symmetry)
                && LocalPatternMatcher.HasStone(cells,size,target,0,-1,3-color,symmetry)
                && LocalPatternMatcher.HasStone(cells,size,target,-1,-1,3-color,symmetry)) return true;
        return false;
    }
    /// <summary>一間の空点へ、斜めの相手石に支えられた割込みを許す型だけを調べる。</summary>
    public static bool MatchesOneSpace(ReadOnlySpan<int> cells, int size, int color, int target)
    {
        if (!LocalPatternMatcher.IsTargetValid(cells, size, color, target)) return false;
        for (int symmetry = 0; symmetry < 8; symmetry++)
            if (LocalPatternMatcher.HasStone(cells, size, target, 2, 0, color, symmetry)
                && LocalPatternMatcher.HasStone(cells, size, target, 1, 1, 3 - color, symmetry)
                && LocalPatternMatcher.HasStone(cells, size, target, 1, 0, 0, symmetry)) return true;
        return false;
    }
    /// <summary>着手候補と二つの既存石が指定の相対配置になるか調べる。</summary>
    public static bool Matches(ReadOnlySpan<int> cells, int size, int color, int target)
    {
        if (!LocalPatternMatcher.IsTargetValid(cells, size, color, target)) return false;
        for (int symmetry = 0; symmetry < 8; symmetry++)
        {
            if (LocalPatternMatcher.HasStone(cells, size, target, 2, 0, color, symmetry)
                && LocalPatternMatcher.HasStone(cells, size, target, 1, 1, 3 - color, symmetry)
                && LocalPatternMatcher.HasStone(cells, size, target, 1, 0, 0, symmetry)) return true;
            if (!LocalPatternMatcher.HasStone(cells, size, target, 2, 1, color, symmetry)) continue;
            if (LocalPatternMatcher.HasStone(cells, size, target, 1, 1, 3 - color, symmetry)
                || LocalPatternMatcher.HasStone(cells, size, target, 1, 0, 3 - color, symmetry)) return true;
        }
        return false;
    }
}