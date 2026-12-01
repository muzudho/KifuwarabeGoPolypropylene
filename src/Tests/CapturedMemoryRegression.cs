using System.Reflection;
namespace KifuwarabeGoPolypropylene.ThinkEngine;
internal static class CapturedMemoryRegression
{
    public static void Run(Action<bool,string> check)
    {
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var field=typeof(Board).GetField("researchCapturedOwners",flags)!;
        var copy=typeof(Board).GetMethod("Copy",flags)!;
        sbyte[]? Marks(Board b)=>(sbyte[]?)field.GetValue(b);
        var root=new Board(9);check(Marks(root) is null,"capture memory lazy initial");
        check(root.Play(2,10),"memory white target");foreach(int p in new[]{1,9,11})check(root.Play(1,p),"memory wall");
        check(Marks(root) is null,"no capture allocates no memory");check(root.Play(1,19),"capture updates memory");
        var original=Marks(root)!;check(original[10]==2,"remember lost white stone");
        check(!root.Play(2,10),"suicide illegal");check(ReferenceEquals(original,Marks(root)),"illegal suicide does not mutate memory");
        check(!root.Play(1,19),"occupied illegal");check(ReferenceEquals(original,Marks(root)),"occupied move does not mutate memory");
        var clone=(Board)copy.Invoke(root,null)!;check(ReferenceEquals(original,Marks(clone)),"copy shares immutable marks");
        check(clone.Play(2,12),"clone new target");foreach(int p in new[]{3,13,21})check(clone.Play(1,p),"clone capture");
        check(!ReferenceEquals(original,Marks(clone)) && Marks(clone)![12]==2,"capture clones marks");
        check(original[12]==0 && original[10]==2 && Marks(clone)![10]==2,"simulation leaves parent marks untouched");
        var research=root.ResearchClone();check(ReferenceEquals(original,Marks(research)),"research clone shares marks");
        check(root.Play(2,null),"pass preserves marks");check(ReferenceEquals(original,Marks(root)),"pass has no memory allocation");
        root.Generate(1,TimeSpan.Zero);check(root.LastGenerationTimedOut && ReferenceEquals(original,Marks(root)),"timeout fallback keeps capture memory");
        var dense=new Board(9);foreach(int p in new[]{3,5,7,9,10,11,12,13,14,15,16})check(dense.Play(1,p),"living wall");check(dense.Play(2,0),"corner invasion target");
        check(dense.Generate(1)==1,"generation captures corner invader beside living wall");check(Marks(dense)![0]==2,"generation commits work capture memory once");
    }
}
