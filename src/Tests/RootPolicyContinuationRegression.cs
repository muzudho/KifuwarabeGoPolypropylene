namespace KifuwarabeGoPolypropylene.ThinkEngine;
internal static class RootPolicyContinuationRegression
{
    public static void Run(Action<bool,string> check)
    {
        int?[] moves={ 29, 50, 33, 32, 47, 24, 21, 42, 34, 43, 57, 67, 39, 66, 22, 64, 49, 14, 60, 59, 51, 52, 46, 2, 20, 10, 31, 23, 25, 16, 11, 3, 28, 13, 37, 19, 40, 18, 0, 41, 6, 55, 5, 12, 7, 45, 8, 35, 15, 56, 17, 58, 48, 54, 4, 44, 27, 1, 61, 36, 77, 70, 76, 62, 69, 71 };
        foreach(bool flip in new[]{false,true})
        {
            var board=new Board(9);for(int i=0;i<moves.Length;i++)check(board.Play(flip?3-(i%2+1):i%2+1,moves[i]),"root policy counterexample legal history");
            string before=board.PositionKey;int count=board.MoveCount;int own=flip?2:1;
            var choice=board.ResearchChooseContinuation(own,7,TimeSpan.FromMilliseconds(1500),120);
            check(choice.AllCompleted && !choice.TimedOut && choice.Chosen==78,"unchanged root pool keeps stable fixed-policy choice");
            check(choice.Branches.Select(b=>b.First).SequenceEqual(new[]{68,72,75,78}),"root candidate pool remains unchanged");
            double offset=flip?14:0;check(choice.Branches.Select(b=>b.OwnScore).SequenceEqual(new[]{-44.0+offset,-44+offset,-44+offset,-43+offset}),"fixed future scores reproduce baseline under both colors");
            check(board.PositionKey==before && board.MoveCount==count,"counterexample continuation leaves root untouched");
        }
    }
}
