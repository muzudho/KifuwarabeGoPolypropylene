namespace KifuwarabeGoPolypropylene.ThinkEngine;
/// <summary>
///     <pre>
///         ［二呼吸点の小連の延命］限定読みの対称形・捕獲例外・パス比較を検査する。
///             - 実戦の黒A6は、二呼吸点のまま伸びても三手の強制捕獲を受ける。
///             - 石を取る手は、この局所例外のパス比較根拠にしない。
///             - 模擬比較が未完なら元の候補へ戻り、原盤を変更しない。
///     </pre>
/// </summary>
internal static class ShortExtensionRegression
{
    internal static void Run(Action<bool,string> check)
    {
        int?[] history={29,23,47,42,51,41,39,21,57,20,59,19,24,43,33,32,58,61,60,52,16,14,10,25,15,69,34,35,26,28,30,37,11,12,68,70,0,46,56,55,64,65,66,63,1,73,4,3,13,5,6,22,17,2,44,53,77,35,76,74,44,40,35,18,80,9,71,62,75,7,8,1,38,79,49,31,78,50,36,4};
        foreach(bool flip in new[]{false,true})foreach(int symmetry in Enumerable.Range(0,8))
        {
            int Transform(int p){int x=p%9,y=p/9;if(symmetry>=4)x=8-x;for(int i=0;i<symmetry%4;i++)(x,y)=(8-y,x);return x+9*y;}
            int color=flip?2:1;var board=new Board(9);
            for(int i=0;i<history.Length;i++)check(board.Play(flip?3-(i%2+1):i%2+1,history[i] is int p?Transform(p):null),"short-extension transformed fixture legal");
            string key=board.PositionKey;int count=board.MoveCount;
            check(board.HasShortExtensionCaptureEvidence(color,Transform(45)),"short two-liberty extension has bounded capture evidence");
            check(board.PositionKey==key && board.MoveCount==count,"short extension check preserves root");
            var capture=new Board(9);
            foreach(int p in new[]{37,46})check(capture.Play(3-color,Transform(p)),"capture exception enemy fixture");
            foreach(int p in new[]{36,28,38,47,55})check(capture.Play(color,Transform(p)),"capture exception own fixture");
            check(!capture.HasShortExtensionCaptureEvidence(color,Transform(45)),"capturing move excluded from short-extension penalty");
            if(symmetry!=0)continue;
            var choice=board.ResearchChooseContinuation(color,7,TimeSpan.FromMilliseconds(1500),120);
            check(choice.AllCompleted && choice.Chosen is null && choice.Branches.All(x=>x.Finished),"short extension compared with completed pass");
            var incomplete=board.ResearchChooseContinuation(color,7,TimeSpan.FromMilliseconds(1500),0);
            check(!incomplete.AllCompleted && incomplete.Chosen==incomplete.Baseline,"unfinished short-extension comparison keeps baseline");
            var expired=board.ResearchChooseContinuation(color,7,TimeSpan.Zero,120);
            check(expired.TimedOut && expired.Chosen==expired.Baseline,"expired short-extension comparison keeps baseline");
            check(board.PositionKey==key && board.MoveCount==count,"short-extension comparisons preserve root");
        }
        // 順位を直接下げた案の悪化反例を保持する。得な通常手を候補から外さない。
        foreach(var example in new (int?[] Moves,int Expected)[]{(new int?[]{29,33,22,47,57,51,56,39,21,41,46,59,24,31,23,38,37,58,25,10,28,11,12,14,34,32,43,30,20,66,65,19,52,60,61,67,69,15,16,13,3,0,2,1,18,4,9,10,1,6,7,54,5,55,64,75,70,45,36,74,73,80,19},79),(new int?[]{29,40,33,48,51,31,21,22,59,13,41,49,38,47,58,12,20,46,57,56,10,50,32,60,11,65,37,69,52,68,61,70,66,75,0,14,34,67,43,45,23,66,15,71,16,74,25,76,1,80,6,44,5,18,4,3,8,77,62,57,63,26,64,17,7,53,35,53,44,17,26,9,36},27)})foreach(bool flip in new[]{false,true})
        {
            var board=new Board(9){EnableResearchContinuation=true};board.ResearchContinuationMaxPlies=120;
            for(int i=0;i<example.Moves.Length;i++)check(board.Play(flip?3-(i%2+1):i%2+1,example.Moves[i]),"short-extension counterexample history legal");
            int side=example.Moves.Length%2+1;if(flip)side=3-side;
            check(board.Generate(side)==example.Expected,"pass-only change retains previously displaced useful move");
        }
        check(!new Board(19).HasShortExtensionCaptureEvidence(1,45),"short extension scope remains nine lines");
        check(!new Board(9).HasShortExtensionCaptureEvidence(0,45),"invalid short-extension color ignored");
        check(!new Board(9).HasShortExtensionCaptureEvidence(1,-1),"invalid short-extension point ignored");
    }
}
