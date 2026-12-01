using System.Reflection;
namespace KifuwarabeGoPolypropylene.ThinkEngine;
/// <summary>
///     <pre>
///         中手候補と、生きた敵壁への餡子詰めを区別する回帰。
///         被捕獲記憶は合成状態。完全な合法履歴や最善手を証明するものではない。
///     </pre>
/// </summary>
internal static class NakadeReentryRegression
{
    public static void Run(Action<bool,string> check)
    {
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var marks=typeof(Board).GetField("researchCapturedOwners",flags)!;
        var skip=typeof(Board).GetMethod("ShouldSkipRememberedReentry",flags)!;
        for(int symmetry=0;symmetry<8;symmetry++)foreach(bool flip in new[]{false,true})foreach(bool alive in new[]{false,true})
        {
            int Map(int p){int x=p%9,y=p/9;if(symmetry>=4)x=8-x;for(int k=0;k<symmetry%4;k++)(x,y)=(y,8-x);return y*9+x;}
            int own=flip?2:1,enemy=3-own;var board=new Board(9);
            var wall=new[]{28,29,30,18,22,9,10,11,12,13}.Concat(alive?new[]{27,36,45,46,38}:Array.Empty<int>());
            foreach(int p in wall)check(board.Play(enemy,Map(p)),"nakade fixture legal wall");
            int target=Map(20);var memory=new sbyte[81];memory[target]=(sbyte)own;marks.SetValue(board,memory);
            check(board.HasTwoEyes(enemy,Map(9))==alive,"paired fixture has intended life distinction");
            string before=board.PositionKey;int count=board.MoveCount;var rank=new int[19];rank[2]=int.MaxValue;
            check(board.ShouldDeferImmediateReentry(own,target)==alive,"unconfirmed enemy nakade stays eligible");
            check((bool)skip.Invoke(board,new object[]{own,target,rank})! == alive,"ordinary skip requires confirmed living enemy wall");
            check(board.PositionKey==before && board.MoveCount==count && ReferenceEquals(memory,marks.GetValue(board)),"nakade guard leaves source untouched");
            // 同じ被捕獲記憶でも、敵壁の再利用後の生存状況を毎回読み直す。
            if(!alive){foreach(int p in new[]{27,36,45,46,38})check(board.Play(enemy,Map(p)),"reuse wall grows legally");check(board.ShouldDeferImmediateReentry(own,target),"same remembered point reevaluates changed living wall");}
        }
    }
}
