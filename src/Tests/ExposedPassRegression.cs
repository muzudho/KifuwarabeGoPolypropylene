namespace KifuwarabeGoPolypropylene.ThinkEngine;
/// <summary>
///     <pre>
///         ［孤立侵入とパス］実戦２局面の回帰。
///             - 悪形の通常候補よりパスの固定継続が得な場合を両色で検査する。
///             - 比較未完・期限切れでは元の候補を守り、原盤へ模擬手を反映しない。
///             - 公式の死活判定や勝率を検査するものではない。
///     </pre>
/// </summary>
internal static class ExposedPassRegression
{
    internal static void Run(Action<bool,string> check)
    {
        int?[][] histories={new int?[]{29,23,47,42,51,41,39,21,57,20,59,19,24,43,33,32,58,61,60,52,16,14,10,25,15,69,34,35,26,28,30,37,11,12,68,70,0,46,56,55,64,65,66,63,1,73,4,3,13,5,6,22,17,2,44,53,77,35,76,74,44,40,35,18,80,9,71,62,75,7,8,1,38,79,49,31,78,50},
            new int?[]{29,33,22,47,57,51,56,39,21,41,46,59,24,31,23,38,37,58,25,10,28,11,12,14,34,32,43,30,20,66,65,19,52,60,61,67,69,15,16,13,3,0,2,1,18,4,9,10,1,6,7,54,5,55,64,75,70,45,36,74,73,80,19,79,71,42,78,49,63,48,14,68,8,77,15,54,80}};
        foreach(var history in histories)foreach(bool flip in new[]{false,true})
        {
            var board=new Board(9){EnableResearchContinuation=true};
            for(int i=0;i<history.Length;i++)check(board.Play(flip?3-(i%2+1):i%2+1,history[i]),"exposed-pass fixture legal");
            int side=history.Length%2+1;if(flip)side=3-side;
            string key=board.PositionKey;int count=board.MoveCount;int black=board.BlackPrisoners,white=board.WhitePrisoners;
            var ties=board.ResearchTiedCandidates(side);
            if (ReferenceEquals(history, histories[1]))
            {
                check(board.IsFutilePocketInvasion(side, 26), "exposed pocket invasion can be cleared");
                check(ties.Baseline is null && ties.Candidates.Length == 0, "proven exposed pocket now passes without rollout");
                check(board.Generate(side) is null && board.PositionKey == key && board.MoveCount == count + 1
                    && board.BlackPrisoners == black && board.WhitePrisoners == white,
                    "immediate pocket pass keeps the position and prisoners");
                continue;
            }
            check(ties.Ordinary && ties.Rank is not null && ties.Rank[11]==1 && ties.Rank[15]==0,"isolated exposed shape distinct from dumpling");
            var choice=board.ResearchChooseContinuation(side,7,TimeSpan.FromMilliseconds(1500),120);
            check(choice.AllCompleted && !choice.TimedOut && choice.Chosen is null,"finished exposed-shape comparison chooses pass");
            check(choice.Branches.All(x=>x.Finished) && choice.Branches.Any(x=>x.First==-1),"pass considered only with all branches finished");
            check(choice.Branches.Single(x=>x.First==-1).OwnScore>choice.Branches.Where(x=>x.First>=0).Max(x=>x.OwnScore),"pass has better provisional fixed continuation");
            var incomplete=board.ResearchChooseContinuation(side,7,TimeSpan.FromMilliseconds(1500),0);
            check(!incomplete.AllCompleted && incomplete.Chosen==incomplete.Baseline && incomplete.Chosen is not null,"unfinished branches retain baseline");
            var expired=board.ResearchChooseContinuation(side,7,TimeSpan.Zero,120);
            check(expired.TimedOut && !expired.AllCompleted && expired.Chosen==expired.Baseline,"zero comparison budget retains baseline");
            check(board.PositionKey==key && board.MoveCount==count && board.BlackPrisoners==black && board.WhitePrisoners==white,"comparison preserves root and prisoners");
            board.ResearchContinuationMaxPlies=120;
            check(board.Generate(side) is null && board.PositionKey==key && board.MoveCount==count+1,"real pass applied exactly once");
        }
    }
}
