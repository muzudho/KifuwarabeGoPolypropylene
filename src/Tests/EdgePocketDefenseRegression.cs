using System.Reflection;
namespace KifuwarabeGoPolypropylene.ThinkEngine;
/// <summary>
///     <pre>
///         辺の三点ポケット防御：八対称・黒白・開口・一眼・コウ・期限・非破壊の回帰。
///         固定局面の限定手順を検証し、一般の死活や棋力を証明するテストではない。
///     </pre>
/// </summary>
internal static class EdgePocketDefenseRegression
{
    public static void Run(Action<bool,string> check)
    {
        var t=typeof(Board);
        var hidden=BindingFlags.Instance|BindingFlags.NonPublic;var method=t.GetMethod("FindEdgePocketDefenses",hidden)!;
        
        for(int symmetry=0;symmetry<8;symmetry++)foreach(int color in new[]{1,2}) {
         int Map(int point){int x=point%9,y=point/9;if(symmetry>=4)x=8-x;for(int k=0;k<symmetry%4;k++)(x,y)=(y,8-x);return y*9+x;}
         object Make(){var b=Activator.CreateInstance(t,9)!;foreach(int point in new[]{3,5,7,9,10,11,12,13,14,15,16})if(!(bool)t.GetMethod("Play")!.Invoke(b,new object?[]{color,Map(point)})!)throw new Exception("wall");t.GetMethod("Play")!.Invoke(b,new object?[]{3-color,Map(1)});return b;}
         string Snapshot(object b)=>string.Join("|",new[]{"PositionKey","MoveCount","BlackPrisoners","WhitePrisoners","ConsecutivePasses"}.Select(k=>t.GetProperty(k)!.GetValue(b)));
         int[] Find(object b)=>(int[])method.Invoke(b,new object[]{color})!;
         void Check(string name,object b,Func<int[],bool> predicate){string before=Snapshot(b);var moves=Find(b);if(!predicate(moves)||before!=Snapshot(b))throw new Exception(name+" failure");check(true,"edge pocket "+name);}
         Check("positive",Make(),moves=>moves.Order().SequenceEqual(new[]{Map(0),Map(2)}.Order()));
         foreach(var item in new[]{("open-wall",9),("one-eye-wall",5),("larger-pocket",3)}){var b=Make();var cells=(int[])t.GetField("cells",hidden)!.GetValue(b)!;cells[Map(item.Item2)]=0;Check(item.Item1,b,moves=>moves.Length==0);}
         foreach(int blocked in new[]{0,2}){var b=Make();var trial=t.GetMethod("Copy",hidden)!.Invoke(b,null)!;if(!(bool)t.GetMethod("Play")!.Invoke(trial,new object?[]{color,Map(blocked)})!)throw new Exception("trial illegal");t.GetField("previous",hidden)!.SetValue(b,((int[])t.GetField("cells",hidden)!.GetValue(trial)!).ToArray());Check("ko-rejection",b,moves=>!moves.Contains(Map(blocked)));}
         var expired=Make();string snapshot=Snapshot(expired);var deadline=t.GetField("generationDeadline",BindingFlags.Static|BindingFlags.NonPublic)!;var prior=deadline.GetValue(null);bool timeout=false;try{deadline.SetValue(null,(long?)0);Find(expired);}catch(TargetInvocationException e)when(e.InnerException is TimeoutException){timeout=true;}finally{deadline.SetValue(null,prior);}if(!timeout||snapshot!=Snapshot(expired))throw new Exception("deadline mutation");check(true,"edge pocket deadline nonmutation");
        }
        var large=Activator.CreateInstance(t,19)!;if(((int[])method.Invoke(large,new object[]{1})!).Length!=0)throw new Exception("19-road");check(true,"edge pocket 19-road unchanged");
    }
}
