namespace KifuwarabeGoPolypropylene.ThinkEngine;
/// <summary>
///     <pre>
///         ［研究用］通常の団子石候補とパスの根での比較。
///         実戦1707977の白70手目前を黒白・八対称で再生する。
///         全枝自然終局・厳密利益・期限fallback・一回適用を検査する。
///     </pre>
/// </summary>
internal static class DumplingPassComparisonRegression
{
    public static void Run(Action<bool,string> check)
    {
        int?[] history={40,29,22,33,47,51,37,59,28,20,15,23,14,24,25,38,10,21,31,42,39,56,55,58,57,65,66,19,18,12,4,34,78,60,16,49,48,41,70,61,79,64,63,73,35,67,75,69,76,3,44,13,77,0,1,5,26,6,7,4,11,45,54,36,46,62,71,53,43};
        for(int symmetry=0;symmetry<8;symmetry++)foreach(bool flip in new[]{false,true})
        {
            int Map(int p){int x=p%9,y=p/9;if(symmetry>=4)x=8-x;for(int j=0;j<symmetry%4;j++)(x,y)=(y,8-x);return y*9+x;}
            var root=new Board(9);int own=flip?1:2;
            for(int i=0;i<history.Length;i++)check(root.Play(flip?3-(i%2+1):i%2+1,history[i] is int p?Map(p):null),"dumpling pass history legal");
            string before=root.PositionKey;int count=root.MoveCount;int black=root.BlackPrisoners,white=root.WhitePrisoners;
            var ties=root.ResearchTiedCandidates(own);check(ties.Ordinary && ties.Rank![15]==1,"ordinary dumpling scope under symmetries");
            var choice=root.ResearchChooseContinuation(own,7,TimeSpan.FromMilliseconds(1500),120);
            check(choice.AllCompleted && !choice.TimedOut && choice.Branches.All(b=>b.Finished),"all pass-comparison branches naturally finish");
            check(choice.Branches.Last().First==-1,"pass diagnostic sentinel is explicit");
            var best=choice.Branches.OrderByDescending(b=>b.OwnScore).First();
            check(choice.Chosen==(best.First==-1?(int?)null:best.First),"strict best including pass, equal scores retain earlier original");
            if(symmetry==0)check(choice.Chosen is null,"discovery white and color flip select pass");
            check(root.PositionKey==before && root.MoveCount==count,"comparison isolates root");
            var limited=root.ResearchChooseContinuation(own,7,TimeSpan.FromMilliseconds(1500),0);
            check(!limited.AllCompleted && limited.Chosen==ties.Baseline,"unfinished comparison keeps original");
            var partial=root.ResearchChooseContinuation(own,7,TimeSpan.FromMilliseconds(1500),120,n=>{if(n==1)throw new TimeoutException();});
            check(partial.TimedOut && !partial.AllCompleted && partial.Chosen==ties.Baseline,"incomplete pass comparison keeps original");
            var board=root.ResearchClone();board.EnableResearchContinuation=true;board.ResearchContinuationKomi=7;board.ResearchContinuationMaxPlies=120;
            int? applied=board.Generate(own);check(applied==choice.Chosen && board.MoveCount==count+1,"chosen move applies exactly once");
            var expected=root.ResearchClone();check(expected.Play(own,applied) && expected.PositionKey==board.PositionKey && expected.ConsecutivePasses==board.ConsecutivePasses,"actual pass or stone matches independent single Play");
            check(board.BlackPrisoners==black && board.WhitePrisoners==white,"pass comparison never commits simulation captures");
            if(symmetry==0)
            {
                var timed=root.ResearchClone();timed.EnableResearchContinuation=true;timed.ResearchContinuationMaxPlies=120;timed.ResearchSelectionCheckpoint=()=>throw new TimeoutException();
                int? fallback=timed.Generate(own);check(timed.LastGenerationTimedOut && fallback==ties.Baseline && timed.MoveCount==count+1,"deadline after pass selection falls back to validated original once");
            }
        }
    }
}
