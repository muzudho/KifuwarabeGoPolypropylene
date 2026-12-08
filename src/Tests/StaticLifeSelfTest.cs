using System.Reflection;
namespace KifuwarabeGoPolypropylene.ThinkEngine;
internal static class StaticLifeSelfTest
{
    internal static void Run(Action<bool,string> check)
    {
        Board Diagram(int n,int[] cells)
        {
            var b=new Board(n);typeof(Board).GetField("cells",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(b,(int[])cells.Clone());return b;
        }
        foreach(int n in new[]{5,9,19})foreach(int color in new[]{1,2})
        {
            var cells=new int[n*n];foreach(int p in new[]{1,n,n+1,n+2,3,n+3})cells[p]=color;
            var b=Diagram(n,cells);string key=b.PositionKey;
            check(b.CertifyStaticLife().Sum(x=>x.Stones.Length)==6,"static two-eye positive");
            check(b.PositionKey==key && b.MoveCount==0,"static life preserves original");
            cells[0]=color;check(Diagram(n,cells).CertifyStaticLife().Length==0,"filled eye not certified");
            cells=new int[n*n];foreach(int p in new[]{0,1,n,n+1})cells[p]=color;
            check(Diagram(n,cells).CertifyStaticLife().Length==0,"dumpling no life certificate");
            cells=new int[n*n];for(int y=0;y<3;y++)for(int x=0;x<3;x++)if(x!=1||y!=1)cells[x+n*y]=color;
            check(Diagram(n,cells).CertifyStaticLife().Length==0,"single eye not certified");
        }
        int[] original = new[]{1,1,1,1,2,2,0,2,0,2,1,0,1,1,2,2,2,2,2,1,1,1,0,1,1,2,0,2,2,1,1,1,0,1,1,2,0,2,1,2,2,1,1,2,2,2,2,2,0,2,2,1,2,0,2,2,2,2,0,2,2,2,2,2,2,0,2,2,0,2,2,0,2,2,2,2,2,0,2,2,0};
        foreach(int symmetry in Enumerable.Range(0,8))foreach(bool flip in new[]{false,true})
        {
            var cells=new int[81];for(int p=0;p<81;p++)
            {
                int x=p%9,y=p/9;if(symmetry>=4)x=8-x;
                for(int k=0;k<symmetry%4;k++)(x,y)=(8-y,x);
                cells[x+9*y]=flip && original[p]!=0?3-original[p]:original[p];
            }
            var b=Diagram(9,cells);var proof=b.CertifyStaticLife();
            check(proof.Sum(c=>c.Stones.Length)==66,"real 1708496 shared and two-point eyes");
            check(proof.SelectMany(c=>c.Stones).Distinct().Count()==66,"static no duplicate stones");
        }
        var final = Diagram(9, original);
        var review = final.Adjudicate(TimeSpan.FromSeconds(1));
        check(review.Groups.Where(g=>g.Status=="AliveByTwoEyes").Sum(g=>g.Stones.Length)==29,"old two eyes retained");
        check(review.Groups.Where(g=>g.Status=="AliveByStaticRegions").Sum(g=>g.Stones.Length)==37,"shared region life integrated");
        check(review.Groups.All(g=>g.Status!="Unknown"),"real final all static certificates");
        check(review.Groups.Where(g=>g.Status=="AliveByStaticRegions").All(g=>g.VitalRegions?.Length>=2),"reported static evidence");
        check(review.OfficialResult is null && !review.RuleSpecificLifeAndSekiComplete,"static proof is not complete adjudication");
        foreach(int color in new[]{1,2})
        {
            var cells=new int[25];foreach(int p in new[]{1,5,6,7,3,8})cells[p]=color;
            var cached=Diagram(5,cells);var proof=cached.CertifyStaticLife();
            check(ReferenceEquals(proof,cached.CertifyStaticLife()),"same cells reuse static proof");
            check(!cached.Play(color,1),"occupied move rejected before cache check");
            check(ReferenceEquals(proof,cached.CertifyStaticLife()),"illegal move keeps cache");
            check(cached.Play(3-color,null),"pass accepted before cache check");
            check(ReferenceEquals(proof,cached.CertifyStaticLife()),"pass preserves board proof");
            check(cached.Play(color,0),"own eye fill accepted");
            check(!ReferenceEquals(proof,cached.CertifyStaticLife()) && cached.CertifyStaticLife().Length==0,"legal move invalidates proof");
        }
        var exposed = final.Adjudicate(TimeSpan.FromSeconds(1));
        string expectedProof = System.Text.Json.JsonSerializer.Serialize(exposed.Groups);
        foreach(var group in exposed.Groups.Where(g=>g.VitalRegions is not null))
        {
            group.VitalRegions![0][0] = 999;
            group.VitalRegions[0] = Array.Empty<int>();
            group.Stones[0] = 999;
        }
        var isolated = final.Adjudicate(TimeSpan.FromSeconds(1));
        check(System.Text.Json.JsonSerializer.Serialize(isolated.Groups)==expectedProof,"public evidence mutation cannot poison cached proof");
        check(final.CertifyStaticLife().SelectMany(c=>c.VitalRegions).All(a=>a.Length>0 && a.All(p=>p>=0 && p<81)),"internal cached evidence remains intact");
        var broken=(int[])original.Clone();broken[12]=0;
        check(Diagram(9,broken).CertifyStaticLife().All(c=>c.Color!=1),"support removal cascades through black chains");
    }
}
