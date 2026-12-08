namespace KifuwarabeGoPolypropylene.ThinkEngine;
/// <summary>
///     <pre>
///         静的生存の思考接続：実戦の捕獲改善と過大な二眼完成加点の防止。
///         固定継続の中断後も、次の実着手に通常の生存認識が戻ることを確認する。
///     </pre>
/// </summary>
internal static class StaticLifePolicyRegression
{
    public static void Run(Action<bool,string> check)
    {
        int?[] capture = {29, 23, 47, 41, 51, 21, 39, 42, 57, 20, 59, 19, 24, 43, 33, 32, 58, 61, 60, 52, 16, 14, 10, 25, 15, 69, 34, 35, 26, 28, 30, 37, 11, 12, 68, 70, 0, 46, 56, 55, 64, 65, 66, 63, 1, 73, 4, 3, 13, 5, 6, 22, 17, 2, 44, 53, 77, 35, 76, 74, 44};
        int?[] completion = {38, 29, 30, 33, 22, 47, 37, 51, 57, 41, 59, 20, 39, 60, 13, 21, 12, 56, 65, 48, 49, 55, 64, 54, 40, 68, 67, 14, 69, 23, 77, 43, 31, 11, 28, 70, 79, 61, 78, 10, 3, 0, 19, 1, 5, 16, 50, 32, 6, 15, 4, 25, 7, 34, 8, 52, 17, 53, 75, 26, 18, 63};
        int?[] fixedFuture = { 29, 50, 33, 32, 47, 24, 21, 42, 34, 43, 57, 67, 39, 66, 22, 64, 49, 14, 60, 59, 51, 52, 46, 2, 20, 10, 31, 23, 25, 16, 11, 3, 28, 13, 37, 19, 40, 18, 0, 41, 6, 55, 5, 12, 7, 45, 8, 35, 15, 56, 17, 58, 48, 54, 4, 44, 27, 1, 61, 36, 77, 70, 76, 62, 69, 71 };
        Board Replay(int?[] moves,bool flip)
        {
            var b=new Board(9);
            for(int i=0;i<moves.Length;i++)check(b.Play(flip?3-(i%2+1):i%2+1,moves[i]),"static life policy fixture history is legal");
            return b;
        }
        foreach(bool flip in new[]{false,true})
        {
            var captureBoard=Replay(capture,flip);
            check(captureBoard.Generate(flip?1:2)==9,"existing static life permits A2 capture under both colors");
            var completionBoard=Replay(completion,flip);
            check(completionBoard.Generate(flip?2:1)==36,"new static completion does not outrank A5 under both colors");
            var future=Replay(fixedFuture,flip);string key=future.PositionKey;int count=future.MoveCount;bool interrupted=false;
            try { future.ResearchChooseContinuation(flip?2:1,7,TimeSpan.FromMilliseconds(1500),120,_=>throw new OperationCanceledException("regression checkpoint")); }
            catch(OperationCanceledException){interrupted=true;}
            check(interrupted,"fixed continuation reaches intentional interruption");
            check(future.PositionKey==key && future.MoveCount==count,"interrupted continuation preserves root position");
            var after=Replay(capture,flip);
            check(after.Generate(flip?1:2)==9,"interrupted fixed continuation restores real move recognition");
        }
    }
}
