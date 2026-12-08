namespace KifuwarabeGoPolypropylene.ThinkEngine;
public sealed partial class Board
{
    /// <summary>
    ///     <pre>
    ///         ［研究用］以前取られた自石の交点へ、すぐ取られる石を打ち直す通常手を延期する。
    ///         非捕獲・二呼吸点・敵へのアタリなしの場合だけ三手を読む。
    ///         捨石の全盤利益は証明しないため禁止手にはせず、打切りは不明として延期しない。
    ///     </pre>
    /// </summary>
    // 上位の救出・侵入防御・眼形成・圧力は維持する。
    // これは合法性判定ではなく通常候補の選択方針。残る候補がなければ既存出口でパスする。
    private bool ShouldSkipRememberedReentry(int color, int point, int[] rank)
        => rank[2] == int.MaxValue && rank.Take(8).All(value => value >= 0)
            && ShouldDeferImmediateReentry(color, point);

    internal bool ShouldDeferImmediateReentry(int color, int point)
        => ReadRememberedReentry(color, point, 512);

    private bool ReadRememberedReentry(int color, int point, int nodeLimit)
    {
        if (researchSuppressReentryPolicy || Size != 9 || (uint)point >= (uint)cells.Length || cells[point] != 0
            || researchCapturedOwners is null || researchCapturedOwners[point] != color) return false;
        // 生存未確認の敵への捨石・中手を、単に取られることだけで避けない。
        var enemyWall = Neighbors(point).Where(p => cells[p] == 3 - color).ToArray();
        if (enemyWall.Length == 0 || enemyWall.Any(p => !HasRecognizedLife(3 - color, p))) return false;
        Board Clone(Board b) { var copy=b.Copy();copy.history.UnionWith(b.history);return copy; }
        var after=Clone(this);
        if (!after.Play(color,point) || after.cells.Count(c=>c==3-color)!=cells.Count(c=>c==3-color)
            || after.NeighborsOfGroup(point).Count()!=2 || after.HasRecognizedLife(color,point)
            || after.Neighbors(point).Any(p=>after.cells[p]==3-color && after.NeighborsOfGroup(p).Count()==1)) return false;
        int nodes=0;bool cutoff=false;
        bool Captured(Board b,int side,int depth)
        {
            CheckGenerationDeadline();
            if (++nodes>nodeLimit) {cutoff=true;return false;}
            if (b.cells[point]!=color) return true;
            if (depth==0 || b.IsFinished) return false;
            int?[] moves=side==color ? Enumerable.Range(0,cells.Length).Select(p=>(int?)p).Append(null).ToArray()
                : b.NeighborsOfGroup(point).Distinct().Order().Select(p=>(int?)p).ToArray();
            bool any=false;
            foreach(int? p in moves)
            {
                CheckGenerationDeadline();var next=Clone(b);if(!next.Play(side,p))continue;any=true;
                bool forced=Captured(next,3-side,depth-1);
                if(cutoff)return false;
                if(side!=color && forced)return true;
                if(side==color && !forced)return false;
            }
            return side==color && any;
        }
        bool result=Captured(after,3-color,3);return result && !cutoff;
    }
}
