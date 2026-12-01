using System.Reflection;
namespace KifuwarabeGoPolypropylene.ThinkEngine;
/// <summary>
///     <pre>
///         被捕獲点の再侵入を避ける研究案：黒白・八対称・通常手と上位戦術・期限・GTP終局を確認。
///         実戦1707796の75手目前を再現する。最善手や棋力を証明するテストではない。
///     </pre>
/// </summary>
internal static class RememberedPassRegression
{
    public static void Run(Action<bool,string> check)
    {
        int?[] history={ 29, 40, 33, 22, 47, 51, 57, 43, 21, 13, 32, 31, 49, 1, 59, 60, 38, 69, 20, 75, 56, 67, 64, 50, 58, 73, 39, 74, 19, 68, 65, 10, 12, 3, 37, 9, 5, 4, 18, 66, 27, 63, 62, 54, 53, 44, 80, 11, 36, 72, 45, 55, 70, 61, 71, 52, 30, 46, 78, 77, 14, 23, 15, 24, 16, 25, 7, 17, 34, 26, 41, 35, null, 42 };
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var marks=typeof(Board).GetField("researchCapturedOwners",flags)!;
        var skip=typeof(Board).GetMethod("ShouldSkipRememberedReentry",flags)!;
        var read=typeof(Board).GetMethod("ReadRememberedReentry",flags)!;
        for(int symmetry=0;symmetry<8;symmetry++)foreach(bool flip in new[]{false,true})
        {
            int Map(int p){int x=p%9,y=p/9;if(symmetry>=4)x=8-x;for(int k=0;k<symmetry%4;k++)(x,y)=(y,8-x);return y*9+x;}
            int own=flip?2:1;var source=new Board(9);
            for(int i=0;i<history.Length;i++)check(source.Play(flip?3-(i%2+1):i%2+1,history[i] is int p?Map(p):null),"remembered pass legal history");
            int target=Map(32);string before=source.PositionKey;var memory=marks.GetValue(source);
            check(source.ShouldDeferImmediateReentry(own,target),"remembered target has bounded capture proof");
            var suppress=typeof(Board).GetField("researchSuppressReentryPolicy",flags)!;
            var simulated=source.ResearchClone();suppress.SetValue(simulated,true);
            check(!simulated.ShouldDeferImmediateReentry(own,target),"fixed continuation suppresses only new reentry policy");
            check((bool)suppress.GetValue(simulated.ResearchClone())!,"suppression follows isolated copy");
            check(!(bool)suppress.GetValue(source)! && source.ShouldDeferImmediateReentry(own,target),"simulation suppression never leaks to source");

            check(!(bool)read.Invoke(source,new object[]{own,target,0})!,"zero node budget means unknown");
            check(!(bool)read.Invoke(source,new object[]{own,target,1})!,"incomplete tiny reading never proves capture");
            var rank=new int[19];rank[2]=int.MaxValue;check((bool)skip.Invoke(source,new object[]{own,target,rank})!,"ordinary proven reentry can yield to pass");
            foreach(int index in new[]{0,1,3,4,5,6,7}){var urgent=(int[])rank.Clone();urgent[index]=-1;check(!(bool)skip.Invoke(source,new object[]{own,target,urgent})!,"higher priority tactical move retained");}
            var split=(int[])rank.Clone();split[2]=0;check(!(bool)skip.Invoke(source,new object[]{own,target,split})!,"first invasion defense retained");
            var legal=source.ResearchClone();check(legal.Play(own,target),"policy exclusion never changes move legality");
            foreach(bool enabled in new[]{false,true})
            {
                var board=source.ResearchClone();board.EnableResearchContinuation=enabled;
                var ties=board.ResearchTiedCandidates(own);check(ties.Baseline is null && ties.Candidates.Length==0,"tie collector cannot revive excluded moves");
                check(board.Generate(own) is null && board.MoveCount==source.MoveCount+1 && board.ConsecutivePasses==1,"no productive candidate selects one pass");
                check(ReferenceEquals(memory,marks.GetValue(board)),"pass does not allocate or change capture memory");
            }
            var timed=source.ResearchClone();check(timed.Generate(own,TimeSpan.Zero) is null && timed.LastGenerationTimedOut,"zero deadline fallback passes");
            check(timed.PositionKey==before && ReferenceEquals(memory,marks.GetValue(timed)),"timeout fallback preserves stones and memory");
            var engine=new GtpEngine(7.5,ScoringRules.Japanese,true);typeof(GtpEngine).GetField("board",flags)!.SetValue(engine,source.ResearchClone());
            var output=new StringWriter(){NewLine="\n"};engine.Run(new StringReader($"komi 7\ngenmove {(own==1?"b":"w")}\nplay {(own==1?"w":"b")} pass\nfinal_score\n"),output);
            check(!output.ToString().Contains('?') && output.ToString().EndsWith("= "+source.ScoreTerritory(7).Result+"\n\n"),"GTP generated pass then opponent pass allows final score");
            check(source.PositionKey==before && source.MoveCount==history.Length && ReferenceEquals(memory,marks.GetValue(source)),"simulation and GTP leave source untouched");
        }
        var large=new Board(19);check(large.Play(2,20),"19-road target");foreach(int p in new[]{1,19,21,39})check(large.Play(1,p),"19-road capture");
        check(marks.GetValue(large) is null,"19-road never allocates research capture marks");
    }
}
