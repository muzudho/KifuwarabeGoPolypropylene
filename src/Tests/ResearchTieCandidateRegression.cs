namespace KifuwarabeGoPolypropylene.ThinkEngine;
internal static class ResearchTieCandidateRegression
{
    public static void Run(Action<bool,string> check)
    {
        ResearchGtpScoringRegression.Run(check);
        PreemptiveRescueRegression.Run(check);
        var deadline = typeof(Board).GetField("generationDeadline", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
        var prior = deadline.GetValue(null);
        try
        {
            long future = System.Diagnostics.Stopwatch.GetTimestamp() + 30 * System.Diagnostics.Stopwatch.Frequency;
            deadline.SetValue(null, (long?)future);
            new Board(9).ResearchTiedCandidates(1);
            check(Equals(deadline.GetValue(null), (long?)future), "research extraction restores existing parent deadline");
            long expired = System.Diagnostics.Stopwatch.GetTimestamp() - 1;
            deadline.SetValue(null, (long?)expired);
            var untouched = new Board(9); string key = untouched.PositionKey;
            bool interrupted = false;
            try { untouched.ResearchTiedCandidates(1); }
            catch (TimeoutException) { interrupted = true; }
            check(interrupted, "research extraction never renews expired parent deadline");
            check(Equals(deadline.GetValue(null), (long?)expired), "research extraction restores deadline after exception");
            check(untouched.PositionKey == key && untouched.MoveCount == 0, "expired extraction leaves root untouched");
        }
        finally { deadline.SetValue(null, prior); }
        int?[] history={ 29,50,33,32,47,42,21,58,39,14,22,23,24,65,56,64,60,43,51,57,59,68,16,3,20,1,31,41,38,10,11,2,15,27,19,36,34,44,40,5,55,54,69,67,52,26,70,62,6,35,8,45,17,53 };
        for(int swap=0;swap<2;swap++)for(int symmetry=0;symmetry<8;symmetry++)
        {
            int Map(int p){int x=p%9,y=p/9;if(symmetry>=4)x=8-x;for(int k=0;k<symmetry%4;k++)(x,y)=(y,8-x);return y*9+x;}
            var board=new Board(9);
            for(int i=0;i<history.Length;i++)check(board.Play(swap==0?i%2+1:3-(i%2+1),history[i] is int p?Map(p):null),"research tie history");
            string before=board.PositionKey;int count=board.MoveCount,black=board.BlackPrisoners,white=board.WhitePrisoners;
            string lessons=System.Text.Json.JsonSerializer.Serialize(board.Lessons);
            var ties=board.ResearchTiedCandidates(swap==0?1:2);
            check(ties.Ordinary && ties.Candidates.Length==7,"research exact ordinary tie group size");
            check(ties.Candidates.ToHashSet().SetEquals(new[]{18,71,72,75,78,79,80}.Select(Map)),"research exact tie group under symmetry and color");
            check(ties.Baseline==ties.Candidates[0],"research baseline first for deadline fallback");
            check(board.PositionKey==before && board.MoveCount==count && board.BlackPrisoners==black && board.WhitePrisoners==white,"research extraction leaves board and prisoners unchanged");
            check(System.Text.Json.JsonSerializer.Serialize(board.Lessons)==lessons,"research extraction leaves lessons unchanged");
            if (swap == 0 && symmetry == 0)
            {
                int applications = board.TacticApplications.Count;
                var zero = board.ResearchChooseContinuation(1, 7, TimeSpan.Zero);
                check(zero.TimedOut && !zero.AllCompleted && zero.Chosen == ties.Baseline && zero.Branches.Length == 0, "zero comparison budget uses original candidate");
                var partial = board.ResearchChooseContinuation(1, 7, TimeSpan.FromMilliseconds(1500), 0,
                    completed => { if (completed == 1) throw new TimeoutException("deterministic interruption"); });
                check(partial.TimedOut && !partial.AllCompleted && partial.Branches.Length == 1 && partial.Chosen == ties.Baseline, "incomplete comparison never selects best completed subset");
                check(board.PositionKey == before && board.MoveCount == count && board.BlackPrisoners == black && board.WhitePrisoners == white, "continuations leave root and prisoners unchanged");
                check(System.Text.Json.JsonSerializer.Serialize(board.Lessons) == lessons && board.TacticApplications.Count == applications, "continuations leave lessons and actual tactic log unchanged");
                var original = board.ResearchClone(); var baselineMove = original.Generate(1);
                var fallback = board.ResearchClone(); fallback.EnableResearchContinuation = true;
                fallback.ResearchContinuationBudget = TimeSpan.Zero;
                var fallbackMove = fallback.Generate(1);
                check(fallbackMove == baselineMove && fallback.PositionKey == original.PositionKey && fallback.MoveCount == count + 1, "integrated zero-budget fallback applies original move once");
                check(System.Text.Json.JsonSerializer.Serialize(fallback.Lessons) == System.Text.Json.JsonSerializer.Serialize(original.Lessons)
                    && fallback.TacticApplications.SequenceEqual(original.TacticApplications), "fallback retains only baseline observations and tactics");
                var interruptedBoard = board.ResearchClone(); interruptedBoard.EnableResearchContinuation = true;
                interruptedBoard.ResearchContinuationCheckpoint = completed => throw new TimeoutException("comparison interruption");
                check(interruptedBoard.Generate(1) == baselineMove && interruptedBoard.PositionKey == original.PositionKey && interruptedBoard.MoveCount == count + 1, "integrated incomplete comparison falls back without double application");
                var selected = board.ResearchClone(); selected.EnableResearchContinuation = true;
                int? chosen = selected.Generate(1);
                var expected = board.ResearchClone(); check(expected.Play(1, chosen), "integrated chosen move legal on pristine root");
                check(selected.PositionKey == expected.PositionKey && selected.MoveCount == count + 1
                    && selected.BlackPrisoners == expected.BlackPrisoners && selected.WhitePrisoners == expected.WhitePrisoners, "integrated selection commits exactly one move and actual captures");
                check(selected.LastResearchContinuationChoice is { } selection && chosen == selection.Chosen, "integrated choice matches completed comparison or fallback");
                check(selected.TacticApplications.Skip(applications).All(a => a.Point == chosen), "integrated tactic records refer only to actual chosen point");
                var late = board.ResearchClone(); late.EnableResearchContinuation = true;
                late.ResearchContinuationBudget = TimeSpan.Zero;
                var beforeDeadline = deadline.GetValue(null);
                late.ResearchSelectionCheckpoint = () => deadline.SetValue(null, (long?)(System.Diagnostics.Stopwatch.GetTimestamp() - 1));
                int? lateMove = late.Generate(1);
                check(late.LastGenerationTimedOut && lateMove == baselineMove && late.PositionKey == original.PositionKey && late.MoveCount == count + 1, "expired parent after comparison applies validated baseline once");
                check(Equals(deadline.GetValue(null), beforeDeadline) && late.LastResearchContinuationChoice is null, "parent deadline restored and unapplied comparison result cleared");
                check(System.Text.Json.JsonSerializer.Serialize(late.Lessons) == lessons && late.TacticApplications.Count == applications, "parent timeout discards simulated observations and tactics");
                var exceptional = board.ResearchClone(); exceptional.EnableResearchContinuation = true;
                exceptional.ResearchContinuationBudget = TimeSpan.Zero;
                exceptional.ResearchSelectionCheckpoint = () => throw new InvalidOperationException("injected research failure");
                bool threw = false;
                try { exceptional.Generate(1); } catch (InvalidOperationException) { threw = true; }
                check(threw && exceptional.PositionKey == before && exceptional.MoveCount == count, "non-timeout comparison failure cannot commit work board");
                check(Equals(deadline.GetValue(null), beforeDeadline), "non-timeout comparison failure restores parent deadline");
                var largeBase = new Board(19); var largeResearch = new Board(19) { EnableResearchContinuation = true };
                check(largeBase.Generate(1) == largeResearch.Generate(1) && largeBase.PositionKey == largeResearch.PositionKey && largeResearch.LastResearchContinuationChoice is null, "research continuation leaves 19-road policy unchanged");

            }
            foreach(int p in ties.Candidates){var trial=board.ResearchClone();check(trial.Play(swap==0?1:2,p) && trial.MoveCount==count+1,"research returned candidate applies exactly once");}
        }
    }
}
