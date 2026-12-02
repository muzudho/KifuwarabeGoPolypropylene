namespace KifuwarabeGoPolypropylene.ThinkEngine;
internal static class ConfirmationKoSelfTest
{
    internal static void Run(Action<bool,string> check)
    {
        foreach (var invalid in new[]{(0,new ConfirmationKo(1,2)),(3,new ConfirmationKo(1,2)),
            (1,new ConfirmationKo(-1,2)),(1,new ConfirmationKo(2,2)),(1,new ConfirmationKo(3,2))})
        {
            var state=new ConfirmationKoState();string key=state.Key;
            foreach (int operation in new[]{0,1,2})
            {
                bool rejected=false;
                try { if(operation==0)state.MayRecapture(invalid.Item1,invalid.Item2);
                    else if(operation==1)state.Captured(invalid.Item1,invalid.Item2);
                    else state.PassFor(invalid.Item1,invalid.Item2); }
                catch(ArgumentException) { rejected=true; }
                check(rejected && state.Key==key,"invalid ko input rejected without mutation");
            }
        }
        foreach (int color in new[]{1,2}) foreach (int symmetry in Enumerable.Range(0,8))
        {
            int Transform(int p) { int x=p%9,y=p/9; if(symmetry>=4)x=8-x;
                for(int k=0;k<symmetry%4;k++)(x,y)=(8-y,x); return x+9*y; }
            Board Setup(bool snapback)
            {
                var b=new Board(9);
                int[] white=snapback?new[]{2,9,11,19}:new[]{20,10,12,2};
                int[] black=snapback?new[]{1,10,18}:new[]{19,21,29};
                foreach(int p in white)check(b.Play(3-color,Transform(p)),"ko fixture white");
                foreach(int p in black)check(b.Play(color,Transform(p)),"ko fixture black");
                return b;
            }
            var before=Setup(false);var after=Setup(false);check(after.Play(color,Transform(11)),"ko capture");
            string key=after.PositionKey;
            var ko=Board.DetectConfirmationKo(before,after,color,Transform(11));
            check(ko is not null,"ko detected");check(after.PositionKey==key,"ko detection preserves board");
            var state=new ConfirmationKoState();var blocked=state.Captured(3-color,ko!.Value);
            var other=new ConfirmationKo(70,71);
            check(!blocked.MayRecapture(3-color,ko.Value),"recapture blocked");
            check(!blocked.PassFor(3-color,other).MayRecapture(3-color,ko.Value),"other ko not released");
            check(!blocked.PassFor(color,ko.Value).MayRecapture(3-color,ko.Value),"other color not released");
            check(blocked.PassFor(3-color,ko.Value).MayRecapture(3-color,ko.Value),"specific pass releases");
            check(state.Key!=blocked.Key && state.MayRecapture(3-color,ko.Value),"ledger copy unchanged");
            before=Setup(true);after=Setup(true);check(after.Play(color,Transform(0)),"snapback capture");
            check(Board.DetectConfirmationKo(before,after,color,Transform(0)) is null,"snapback not ko");
        }
    }
}
