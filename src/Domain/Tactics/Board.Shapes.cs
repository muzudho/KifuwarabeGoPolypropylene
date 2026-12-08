namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         ［戦術］空き三角・団子・割かれ形と連絡候補の比較
///         
///             - 個々の戦術番号・条件・例外は、各メソッドの日本語コメントを参照。
///             - 説明と研究根拠は docs-internal/開発/カード台帳.md に記録する。
///             - 同じBoardクラスのファイル分割であり、判定の順番や計算は変更しない。
///     </pre>
/// </summary>
public sealed partial class Board
{
    // 合法性と戦訓は分離する。相手の合法手を戦訓で拒否しない。
    // 戦術#20：9路の通常同順位候補で、2×2の詰め込みを後回しにする。
    // 形だけで禁止せず、実捕獲と安全なウッテガエシは従来どおり許す。
    // 必要な連絡や長期の損得すべてを判定するものではない。
    internal bool ShouldDeferDumpling(int color, int point)
    {
        if (Size is not (9 or 19) || !KifuwarabeGoPolypropylene.Domain.LocalPatterns.DumplingStones.DumplingStonesPattern.Matches(cells, Size, color, point)) return false;
        var trial = Copy();
        if (!trial.Play(color, point)
            || trial.cells.Count(c => c == 3 - color) < cells.Count(c => c == 3 - color)) return false;
        return !(trial.StonesLostToImmediateReply(color, point) > 0
            && trial.HasSafeSnapback(color, point, history));
    }
    // 戦術#16：候補点の相対八方向だけを調べ、空き三角を通常候補の後ろへ回す。
    // 全盤の形の走査はしない。禁止ではなく、代替候補がなければ着手できる。
    // 捕獲と安全なウッテガエシは除外し、緊急救出等の順位もこの判定より先に保つ。
    // 戦術#27：二呼吸点の連を、別連へつないで空間を増やす空き三角を区別する。
    internal bool IsLibertyImprovingConnection(int color, int point)
    {
        if (Size != 9 || cells[point] != 0) return false;
        var seen = new HashSet<int>();
        int count = 0, minimum = int.MaxValue, maximum = 0;
        foreach (int p in Neighbors(point))
        {
            if (cells[p] != color || seen.Contains(p)) continue;
            var group = Group(cells, p);
            seen.UnionWith(group.stones);
            int liberties = NeighborsOfGroup(p).Count();
            minimum = Math.Min(minimum, liberties);
            maximum = Math.Max(maximum, liberties);
            count++;
        }
        if (count < 2 || minimum != 2 || maximum < 3) return false;
        var trial = Copy();
        return trial.Play(color, point)
            && trial.NeighborsOfGroup(point).Count() >= 4
            && trial.StonesLostToImmediateReply(color, point) == 0;
    }
    // 戦術#18：二呼吸点の斜めの連へ二つの橋を残し、両方の切断へ連絡できる候補。
    // 二つの指定応手後の四呼吸点・直後損失0だけを確認。長期生きや全盤利益ではない。
    internal bool IsLibertyImprovingKosumiConnection(int color, int point)
    {
        if (Size != 9 || (uint)point >= (uint)cells.Length || cells[point] != 0) return false;
        Board Clone(Board b) { var c=b.Copy(); c.history.UnionWith(b.history); return c; }
        var after=Clone(this);
        if(!after.Play(color,point) || after.cells.Count(c=>c==3-color)!=cells.Count(c=>c==3-color)
            || after.NeighborsOfGroup(point).Count()<4 || after.StonesLostToImmediateReply(color,point)!=0) return false;
        var main=after.Group(after.cells,point).stones;
        for(int dx=-1;dx<=1;dx+=2)for(int dy=-1;dy<=1;dy+=2)
        {
            int x=point%Size+dx,y=point/Size+dy;
            if(x<0||x>=Size||y<0||y>=Size)continue;
            int diagonal=x+y*Size;
            if(cells[diagonal]!=color||main.Contains(diagonal))continue;
            int bridge1=x+point/Size*Size,bridge2=point%Size+y*Size;
            if(cells[bridge1]!=0||cells[bridge2]!=0)continue;
            var weak=Group(cells,diagonal).stones;
            if(!NeighborsOfGroup(diagonal).ToHashSet().SetEquals(new[]{bridge1,bridge2}))continue;
            var original=main.Concat(weak).ToHashSet();bool joined=true;
            foreach(var pair in new[]{(bridge1,bridge2),(bridge2,bridge1)})
            {
                var reply=Clone(after);
                if(!reply.Play(3-color,pair.Item1)||reply.IsFinished||!reply.Play(color,pair.Item2)
                    ||original.Any(p=>reply.cells[p]!=color)
                    ||!original.All(reply.Group(reply.cells,pair.Item2).stones.Contains)
                    ||reply.NeighborsOfGroup(pair.Item2).Count()<4
                    ||reply.StonesLostToImmediateReply(color,pair.Item2)!=0){joined=false;break;}
            }
            if(joined)return true;
        }
        return false;
    }
    internal bool ShouldDeferEmptyTriangle(int color, int point)
    {
        if (!KifuwarabeGoPolypropylene.Domain.LocalPatterns.EmptyTriangle.EmptyTrianglePattern.Matches(cells, Size, color, point)) return false;
        if (IsLibertyImprovingConnection(color, point) || IsLibertyImprovingKosumiConnection(color, point)) return false;
        // 二眼の生き壁に接する局所防御は、従来の侵入対処を維持する。
        if (Neighbors(point).Any(p => cells[p] == color && HasRecognizedLife(color, p))) return false;
        var trial = Copy();
        if (!trial.Play(color, point)
            || trial.cells.Count(c => c == 3 - color) < cells.Count(c => c == 3 - color)) return false;
        return !(trial.StonesLostToImmediateReply(color, point) > 0
            && trial.HasSafeSnapback(color, point, history));
    }
    // 戦術#17：一間の割込みを許す形を9路の通常候補だけ後回しにする。
    // 救出等の既存優先順位は維持し、捕獲・生き壁の局所防御は除外する。
    // 戦術#18：コスミで二呼吸点連を守り、割込み後も別点で物理連絡できる候補に限定。
    internal bool HasRecoverableSplitWithKosumi(int color,int point)
    {
        if(!KifuwarabeGoPolypropylene.Domain.LocalPatterns.EmptyTriangle.EmptyTrianglePattern.Matches(cells,Size,color,point)
            ||!IsLibertyImprovingKosumiConnection(color,point))return false;
        Board Clone(Board b){var c=b.Copy();c.history.UnionWith(b.history);return c;}
        var after=Clone(this);if(!after.Play(color,point))return false;
        bool matched=false;
        foreach(var axis in new[]{(1,0),(-1,0),(0,1),(0,-1)})
        for(int side=-1;side<=1;side+=2)
        {
            int x=point%Size,y=point/Size;
            int fx=x+2*axis.Item1,fy=y+2*axis.Item2;
            int mx=x+axis.Item1,my=y+axis.Item2;
            int ex=mx-side*axis.Item2,ey=my+side*axis.Item1;
            if(fx<0||fx>=Size||fy<0||fy>=Size||ex<0||ex>=Size||ey<0||ey>=Size)continue;
            int far=fx+fy*Size,middle=mx+my*Size;
            if(cells[far]!=color||cells[middle]!=0||cells[ex+ey*Size]!=3-color)continue;
            matched=true;
            var original=after.Group(after.cells,point).stones.Concat(after.Group(after.cells,far).stones).ToHashSet();
            var cut=Clone(after);if(!cut.Play(3-color,middle))continue;
            if(cut.IsFinished||original.Any(p=>cut.cells[p]!=color))return false;
            bool recovered=false;
            foreach(int response in cut.NeighborsOfGroup(point).Intersect(cut.NeighborsOfGroup(far)).ToArray())
            {
                var reply=Clone(cut);
                if(reply.Play(color,response)&&original.All(p=>reply.cells[p]==color)
                    &&original.All(reply.Group(reply.cells,response).stones.Contains)
                    &&reply.NeighborsOfGroup(response).Count()>=4
                    &&reply.StonesLostToImmediateReply(color,response)==0){recovered=true;break;}
            }
            if(!recovered)return false;
        }
        return matched;
    }
    internal bool ShouldDeferOneSpaceSplit(int color, int point)
    {
        bool openSplit = Size == 9 && KifuwarabeGoPolypropylene.Domain.LocalPatterns.SplitShape.SplitShapePattern.MatchesOneSpace(cells,Size,color,point);
        bool blockedSplit = Size is 9 or 19 && !Neighbors(point).Any(p => cells[p] == color) && KifuwarabeGoPolypropylene.Domain.LocalPatterns.SplitShape.SplitShapePattern.MatchesBlockedOneSpace(cells,Size,color,point);
        bool blockedDiagonal = Size == 19 && !Neighbors(point).Any(q => cells[q] == color)
            && KifuwarabeGoPolypropylene.Domain.LocalPatterns.SplitShape.SplitShapePattern.MatchesBlockedDiagonal(cells,Size,color,point);
        if (blockedDiagonal)
        {
            int x=point%Size,y=point/Size;
            // 別方向に二つの空いた橋があるコスミまで後回しにしない。
            foreach(int dx in new[]{-1,1}) foreach(int dy in new[]{-1,1})
                if ((uint)(x+dx)<(uint)Size && (uint)(y+dy)<(uint)Size
                    && At(x+dx,y+dy)==color && At(x+dx,y)==0 && At(x,y+dy)==0) blockedDiagonal=false;
        }
        if (!openSplit && !blockedSplit && !blockedDiagonal) return false;
        if (HasRecoverableSplitWithKosumi(color, point)) return false;
        if (Neighbors(point).Any(p => cells[p] == color && HasRecognizedLife(color, p))) return false;
        var trial = Copy();
        if (!trial.Play(color, point)
            || trial.cells.Count(c => c == 3 - color) < cells.Count(c => c == 3 - color)) return false;
        return !(trial.StonesLostToImmediateReply(color, point) > 0
            && trial.HasSafeSnapback(color, point, history));
    }
    // 戦術#21：敵に接する二呼吸点の孤立単石を、9路の通常候補だけ後回しにする。
    // すぐアタリを掛けられて救出に追われる形を減らす試み。捨て石を禁止しない。
    // 戦術#35：援軍なしで敵の直線三石へ触れる三呼吸点単石も通常候補で後回し。
    // 斜めに味方がある接触、捕獲、敵へのアタリはこの追加条件から除く。
    internal bool ShouldDeferExposedSingle(int color, int point)
    {
        if (Size is not (9 or 19) || (uint)point >= (uint)cells.Length || cells[point] != 0) return false;
        var adjacent = Neighbors(point).ToArray();
        if (adjacent.Any(p => cells[p] == color)
            || !adjacent.Any(p => cells[p] == 3 - color)) return false;
        int empty = adjacent.Count(p => cells[p] == 0);
        bool oldExposed = Size == 9 && empty == 2;
        bool strongLine = false;
        if (!oldExposed && adjacent.Length == 4 && empty == 3)
        {
            int x=point%Size,y=point/Size;
            bool diagonalFriend=false;
            foreach(int dx in new[]{-1,1})
            foreach(int dy in new[]{-1,1})
                if((uint)(x+dx)<(uint)Size && (uint)(y+dy)<(uint)Size
                    && At(x+dx,y+dy)==color) diagonalFriend=true;
            if(!diagonalFriend)
            foreach(var direction in new[]{(1,0),(-1,0),(0,1),(0,-1)})
            {
                bool line=true;
                for(int step=1;step<=3;step++)
                {
                    int nx=x+direction.Item1*step,ny=y+direction.Item2*step;
                    if((uint)nx>=(uint)Size || (uint)ny>=(uint)Size || At(nx,ny)!=3-color) {line=false;break;}
                }
                if(line){strongLine=true;break;}
            }
        }
        if(!oldExposed && !strongLine) return false;
        var trial = Copy();
        return trial.Play(color, point)
            && trial.cells.Count(c => c == 3 - color) == cells.Count(c => c == 3 - color)
            && (!strongLine || adjacent.Where(p=>cells[p]==3-color)
                .All(p=>trial.NeighborsOfGroup(p).Take(2).Count()>=2));
    }
    /// <summary>
    ///     <pre>
    ///         ［戦術#34］呼吸点を増やさない、囲まれた伸びを後回しにする。
    ///
    ///             o
    ///           o A o
    ///             x
    ///
    ///         A が候補、x が味方、o が敵。捕獲やアタリには適用しない。
    ///         着手禁止や死活の断定ではなく、他の通常候補との順位だけを変える。
    ///     </pre>
    /// </summary>
    internal bool ShouldDeferEnclosedExtension(int color, int point)
    {
        if (Size != 9 || IsFinished || color is not (1 or 2)
            || (uint)point >= (uint)cells.Length || cells[point] != 0) return false;
        var adjacent = Neighbors(point).ToArray();
        if (adjacent.Length != 4 || adjacent.Count(q => cells[q] == color) != 1
            || adjacent.Count(q => cells[q] == 3-color) != 3) return false;
        var trial = Copy();
        int enemies = cells.Count(c => c == 3-color);
        if (!trial.Play(color, point) || trial.cells.Count(c => c == 3-color) != enemies) return false;
        return adjacent.Where(q => cells[q] == 3-color)
            .All(q => trial.NeighborsOfGroup(q).Take(2).Count() >= 2);
    }
}
