namespace KifuwarabeGoPolypropylene.ThinkEngine;
public sealed partial class Board
{
    /// <summary>
    ///     <pre>
    ///         二呼吸点の小連を、空間を増やさず伸ばす通常手の限定検査。
    ///             - 元の連は１～２石。捕獲・アタリ・眼形成・別連との連絡を除く。
    ///             - 攻撃は対象連の呼吸点、防御は全合法手とパスを読む。
    ///             - 三手・512節点で強制捕獲を確認できた場合だけ、パスとの比較根拠にする。
    ///             - 探索未完から死石や公式死活を認定しない。
    ///     </pre>
    /// </summary>
    internal bool HasShortExtensionCaptureEvidence(int color,int point)
    {
        if(researchSuppressReentryPolicy || Size!=9 || color is not (1 or 2) || (uint)point>=(uint)cells.Length || cells[point]!=0)return false;
        var neighbors=Neighbors(point).ToArray();
        if(neighbors.Count(p=>cells[p]==0)>1 || !neighbors.Any(p=>cells[p]==3-color))return false;
        var adjacent=neighbors.Where(p=>cells[p]==color).ToArray();if(adjacent.Length==0)return false;
        var chain=Group(cells,adjacent[0]).stones;
        if(chain.Count is <1 or >2 || adjacent.Any(p=>!chain.Contains(p)) || NeighborsOfGroup(adjacent[0]).Count()!=2 || FormsSinglePointEye(color,point))return false;
        var after=ResearchClone();int enemies=cells.Count(c=>c==3-color);
        if(!after.Play(color,point) || after.cells.Count(c=>c==3-color)!=enemies || after.NeighborsOfGroup(point).Count()!=2 || after.HasRecognizedLife(color,point))return false;
        if(after.Neighbors(point).Any(p=>after.cells[p]==3-color && after.NeighborsOfGroup(p).Count()==1))return false;
        var target=after.Group(after.cells,point).stones;int nodes=0;
        bool Captured(Board board,int side,int depth)
        {
            CheckGenerationDeadline();if(++nodes>512)return false;
            if(target.All(p=>board.cells[p]!=color))return true;
            if(depth==0 || board.IsFinished || board.cells[point]!=color)return false;
            var moves=side==color?Enumerable.Range(0,cells.Length).Select(p=>(int?)p).Append(null):board.NeighborsOfGroup(point).Distinct().Order().Select(p=>(int?)p);
            bool any=false;
            foreach(var move in moves)
            {
                CheckGenerationDeadline();var next=board.ResearchClone();if(!next.Play(side,move))continue;any=true;
                bool forced=Captured(next,3-side,depth-1);
                if(side!=color && forced)return true;
                if(side==color && !forced)return false;
            }
            return side==color && any;
        }
        return Captured(after,3-color,3);
    }
}
