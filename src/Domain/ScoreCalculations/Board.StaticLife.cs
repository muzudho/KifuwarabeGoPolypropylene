namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal sealed record StaticLifeCertificate(int Color, int[] Stones, int[][] VitalRegions);

public sealed partial class Board
{
    /// <summary>
    ///     <pre>
    ///         空点領域に限定した無条件生存の十分条件。
    ///             - 全点が対象連の呼吸点となる領域を２つ以上要求する。
    ///             - 支持を失った連と、その連が囲む領域を反復して除外する。
    ///             - 敵石を含む領域・セキ・死石・日本式の地は認定しない。
    ///             - 認定されない石は保留であり、死石ではない。原盤は変更しない。
    ///     </pre>
    /// </summary>
    private int[]? staticLifeCells;
    private StaticLifeCertificate[]? staticLifeCertificates;

    // 盤面配列は合法着手で交換される。パスでは石が変わらないため証拠を再利用できる。
    internal StaticLifeCertificate[] CertifyStaticLife()
    {
        if (ReferenceEquals(staticLifeCells, cells) && staticLifeCertificates is not null)
            return staticLifeCertificates;
        var certificates = ComputeStaticLife();
        staticLifeCells = cells;
        staticLifeCertificates = certificates;
        return certificates;
    }

    private StaticLifeCertificate[] ComputeStaticLife()
    {
        var result = new List<StaticLifeCertificate>();
        foreach (int color in new[]{1,2})
        {
            var chains = new List<HashSet<int>>();
            var owner = Enumerable.Repeat(-1,cells.Length).ToArray();
            for(int p=0;p<cells.Length;p++)
            {
                if(cells[p]!=color || owner[p]>=0)continue;
                var chain=Group(cells,p).stones;int id=chains.Count;
                chains.Add(chain);foreach(int q in chain)owner[q]=id;
            }
            var regions=new List<(int[] Points, HashSet<int> Bounds, HashSet<int> Vital)>();
            var seen=new bool[cells.Length];
            for(int p=0;p<cells.Length;p++)
            {
                if(cells[p]!=0 || seen[p])continue;
                var points=new HashSet<int>{p};var boundary=new HashSet<int>();
                var todo=new Stack<int>();todo.Push(p);seen[p]=true;
                while(todo.Count>0)
                    foreach(int q in Neighbors(todo.Pop()))
                        if(cells[q]!=0)boundary.Add(q);
                        else if(!seen[q]){seen[q]=true;points.Add(q);todo.Push(q);}
                if(boundary.Count==0 || boundary.Any(q=>cells[q]!=color))continue;
                var bounds=boundary.Select(q=>owner[q]).ToHashSet();
                var vital=bounds.Where(id=>points.All(q=>Neighbors(q).Any(chains[id].Contains))).ToHashSet();
                regions.Add((points.Order().ToArray(),bounds,vital));
            }
            var active=Enumerable.Range(0,chains.Count).ToHashSet();
            var eligible=Enumerable.Range(0,regions.Count).ToHashSet();
            while(true)
            {
                var remove=active.Where(id=>eligible.Count(r=>regions[r].Vital.Contains(id))<2).ToArray();
                if(remove.Length==0)break;
                active.ExceptWith(remove);
                eligible.RemoveWhere(r=>!regions[r].Bounds.IsSubsetOf(active));
            }
            foreach(int id in active.Order())
                result.Add(new(color,chains[id].Order().ToArray(),eligible.Where(r=>regions[r].Vital.Contains(id))
                    .Order().Select(r=>regions[r].Points).ToArray()));
        }
        return result.ToArray();
    }
}
