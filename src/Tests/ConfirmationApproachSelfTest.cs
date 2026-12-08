namespace KifuwarabeGoPolypropylene.ThinkEngine;
/// <summary>
///     <pre>
///         ［封鎖の準備手］呼吸点の隣を塞ぐ有限捕獲の研究回帰。
///             - 実戦1709045の53手後から作った仮想継続。実戦の68手目ではない。
///             - 白B7後、黒D9は呼吸点ではないが、続く捕獲の準備になる。
///             - 単純コウ下の限定捕獲であり、日本ルールの死石認定ではない。
///     </pre>
/// </summary>
internal static class ConfirmationApproachSelfTest
{
    internal static void Run(Action<bool,string> check)
    {
        (int Color,int? Point)[] history={
            (1,40),(2,29),(1,32),(2,47),(1,48),(2,51),(1,38),(2,21),
            (1,39),(2,59),(1,37),(2,33),(1,24),(2,42),(1,23),(2,22),
            (1,25),(2,58),(1,57),(2,56),(1,66),(2,64),(1,41),(2,14),
            (1,28),(2,30),(1,19),(2,15),(1,16),(2,34),(1,67),(2,65),
            (1,68),(2,60),(1,69),(2,46),(1,70),(2,61),(1,11),(2,0),
            (1,7),(2,1),(1,36),(2,10),(1,13),(2,12),(1,4),(2,2),
            (1,20),(2,3),(1,53),(2,5),(1,26),(2,4),(1,18),(2,35),
            (1,6),(2,44),(1,9),(2,52),(1,45),(2,62),(1,50),(2,63),
            (1,54),(2,73),(1,71),(2,55)
        };
        foreach(int symmetry in Enumerable.Range(0,8))foreach(bool flip in new[]{false,true})
        {
            int Map(int p){int x=p%9,y=p/9;if(symmetry>=4)x=8-x;for(int i=0;i<symmetry%4;i++)(x,y)=(y,8-x);return x+9*y;}
            var board=new Board(9);
            foreach(var move in history)
                check(board.Play(flip?3-move.Color:move.Color,move.Point is int p?Map(p):null),"approach fixture history legal");
            int color=flip?1:2;
            int[] target={46,47,55,56,63,64,65,73};target=target.Select(Map).ToArray();
            var state=ConfirmationKoObservation.FromPositionWithoutKoHistory(board);
            string key=board.PositionKey;int count=board.MoveCount;
            int black=board.BlackPrisoners,white=board.WhitePrisoners;
            check(board.ResearchProbeTrackedCapture(state,target,color,3-color,5,10000,TimeSpan.FromSeconds(1)).CaptureWithinBound==false,"liberty-only default remains bounded non-proof");
            check(board.ResearchProbeTrackedCapture(state,target,color,3-color,5,10000,TimeSpan.FromSeconds(1),true).CaptureWithinBound==true,"approach attack proves finite capture in five plies");
            check(board.ResearchProbeTrackedCapture(state,target,color,3-color,5,10000,TimeSpan.Zero,true).CaptureWithinBound is null,"approach zero time unresolved");
            check(board.ResearchProbeTrackedCapture(state,target,color,3-color,5,1,TimeSpan.FromSeconds(1),true).CaptureWithinBound is null,"approach node bound unresolved");
            check(board.PositionKey==key && board.MoveCount==count && board.BlackPrisoners==black && board.WhitePrisoners==white,"approach comparisons preserve original board and prisoners");
        }
    }
}
