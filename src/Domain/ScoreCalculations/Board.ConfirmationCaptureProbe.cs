namespace KifuwarabeGoPolypropylene.ThinkEngine;
internal sealed record ConfirmationCaptureProbeResult(bool? CaptureWithinBound,int Nodes,string Reason)
{
    public int? FirstAttackPoint { get; init; }
    public int? FirstDefensePoint { get; init; }
}
public sealed partial class Board
{
    /// <summary>
    ///     <pre>
    ///         指定コウ台帳を使う有限捕獲研究。死石・生存・公式勝敗を返さない。
    ///             - true は限定した攻撃手でも全防御に成立する有限捕獲の証拠。
    ///             - false は深さ内に証明できず。null は予算・反復・履歴等で保留。
    ///             - 捕獲後の新生石、セキ、合意採点は未実装。
    ///     </pre>
    /// </summary>
    internal ConfirmationCaptureProbeResult ResearchProbeTrackedCapture(
        ConfirmationKoObservation observation,int[] target,int color,int side,int depth,int maxNodes,TimeSpan budget,bool includeApproachAttacks=false, bool includeAttackingConnections=false, bool stopAtKo=false, bool includeAllFirstAttacks=false, bool useOrdinaryPlay=false)
    {
        if(color is not (1 or 2) || side is not (1 or 2) || target.Length==0
            || target.Any(p=>p<0 || p>=cells.Length || cells[p]!=color))
            return new(null,0,"invalid target");
        var watch=System.Diagnostics.Stopwatch.StartNew();int nodes=0;
        var path=new HashSet<string>();
        int? firstAttackPoint = null, firstDefensePoint = null;
        static Board CopyOrdinaryPosition(Board board)
        {
            var copy = board.AdjudicationCopy(sharePosition: true);
            copy.ConsecutivePasses = board.ConsecutivePasses;
            return copy;
        }

        bool? Read(Board board,ConfirmationKoObservation state,int turn,int remaining)
        {
            if(watch.Elapsed>=budget || nodes>=maxNodes)return null;
            nodes++;
            // 通常対局の試験では、終局後の指定コウパスに依存する枝を採用しない。
            if(stopAtKo && state.HasTrackedKo)return null;
            if(target.All(p=>board.cells[p]!=color))return true;
            if(state.HasUnresolvedLifetime || board.ConsecutivePasses>=2)return null;
            if(remaining<=0)return false;
            string key=board.PositionKey+":"+turn+":"+state.Key+":"+board.ConsecutivePasses
                +":"+(board.previous is null?"-":string.Join(",",board.previous));
            if(!path.Add(key))return null;
            try
            {
                bool attack=turn!=color;bool unknown=false;bool any=false;
                // 研究用の任意拡張。D9のように呼吸点の外を塞ぐ準備手を含める。
                // 既定値はfalseのまま。未証明を生存認定に変更しない。
                IEnumerable<int?> moves;
                if (attack)
                {
                    var inspectedStones = new HashSet<int>();
                    var openLiberties = new HashSet<int>();
                    int chainCount = 0;
                    foreach (int point in target)
                    {
                        if (board.cells[point] != color || inspectedStones.Contains(point)) continue;
                        var stones = board.Group(board.cells, point).stones;
                        chainCount++;
                        inspectedStones.UnionWith(stones);
                        foreach (int liberty in stones.SelectMany(board.Neighbors))
                            if (board.cells[liberty] == 0) openLiberties.Add(liberty);
                    }
                    var liberties = openLiberties.ToArray();
                    // 守りがパスを続ける場合、攻めは一手で呼吸点を一つまでしか塞げない。
                    int remainingAttacks = (remaining + 1) / 2;
                    bool singleOrdinaryChain = useOrdinaryPlay && chainCount == 1;
                    if (singleOrdinaryChain && liberties.Length > remainingAttacks) return false;
                    IEnumerable<int> attacks = includeApproachAttacks
                        ? liberties.Concat(liberties.SelectMany(board.Neighbors)).Where(p => board.cells[p] == 0).Distinct().Order()
                        : liberties.Order();
                    bool firstAttack = remaining == depth - (side == color ? 1 : 0);
                    if (firstAttack && includeAttackingConnections)
                        attacks = board.ResearchAttackingConnections(target, color, liberties).Concat(attacks).Distinct();
                    if (firstAttack && includeAllFirstAttacks)
                        attacks = attacks.Concat(Enumerable.Range(0, board.cells.Length)
                            .Where(p => board.cells[p] == 0)).Distinct();
                    // 呼吸点の数と残り攻め手数が同じなら、外へ打つ余裕はない。
                    if (singleOrdinaryChain && liberties.Length == remainingAttacks)
                        attacks = attacks.Where(openLiberties.Contains);
                    moves = attacks.Select(p => (int?)p);
                }
                else
                {
                    moves = Enumerable.Range(0, board.cells.Length)
                        .Where(p => board.cells[p] == 0).Select(p => (int?)p).Append(null);
                }
                // 各応手は読む直前に試す。節点上限では未展開の合法手だけを保留にする。
                bool generationInterrupted = false;
                IEnumerable<(ConfirmationTransitionResult Transition, int? Point)> ReadBranches()
                {
                    foreach (int? move in moves)
                    {
                        if (watch.Elapsed >= budget)
                        {
                            generationInterrupted = true;
                            yield break;
                        }
                        if (useOrdinaryPlay)
                        {
                            var next = CopyOrdinaryPosition(board);
                            if (next.Play(turn, move, recordResearchHistory: false))
                                yield return (new(ConfirmationTransitionStatus.Advanced, next, state), move);
                        }
                        else
                        {
                            yield return (board.ResearchTrackedConfirmationMove(state, turn, move), move);
                        }
                    }
                    // 記録済みのコウがなければ、指定パスの候補はない。
                    if (useOrdinaryPlay || !state.HasTrackedKo) yield break;
                    foreach (var ko in board.ResearchCurrentKoShapes())
                    {
                        if (!state.Tracks(ko)) continue;
                        if (watch.Elapsed >= budget)
                        {
                            generationInterrupted = true;
                            yield break;
                        }
                        yield return (board.ResearchDesignatedKoPass(state, turn, ko), null);
                    }
                }

                foreach (var (next, point) in ReadBranches())
                {
                    if(next.Status==ConfirmationTransitionStatus.Unresolved){unknown=true;continue;}
                    if(next.Status!=ConfirmationTransitionStatus.Advanced)continue;
                    any=true;bool? captured=Read(next.Position!,next.Observation!,3-turn,remaining-1);
                    if (attack && captured == true)
                    {
                        if (includeAllFirstAttacks && remaining == depth) firstAttackPoint = point;
                        return true;
                    }
                    if (!attack && captured == false)
                    {
                        if (includeAllFirstAttacks && remaining == depth) firstDefensePoint = point;
                        return false;
                    }
                    if(captured is null)
                    {
                        unknown=true;
                        if (watch.Elapsed>=budget || nodes>=maxNodes) return null;
                    }
                }
                return unknown || generationInterrupted ? null : attack ? false : any;
            }
            finally{path.Remove(key);}
        }
        bool? result = useOrdinaryPlay
            ? Read(CopyOrdinaryPosition(this), new ConfirmationKoObservation(), side, depth)
            : Read(AdjudicationCopy(), observation.Observe(this), side, depth);
        return new(result,nodes,result==true?"finite tracked capture only":result==false?"not proven within limited attack/depth":"unresolved")
        { FirstAttackPoint = firstAttackPoint, FirstDefensePoint = firstDefensePoint };
    }
    // 候補を選ぶ試し打ちには通常着手を使う。本読みはコウ台帳付きの着手で改めて検証する。
    internal IEnumerable<int> ResearchAttackingConnections(int[] target,int color,int[] liberties)
    {
        if(liberties.Length is < 2 or > 3 || target.Length == 0)yield break;
        int attacker=3-color;
        int anchor=target[0];
        if(!target.All(Group(cells,anchor).stones.Contains))yield break;
        static int[] OpenLiberties(Board board, HashSet<int> stones) =>
            stones.SelectMany(board.Neighbors).Where(p=>board.cells[p]==0).Distinct().ToArray();
        foreach(int direct in liberties)
        {
            var first=AdjudicationCopy();
            if(!first.Play(attacker,direct) || first.cells[anchor]!=color
                || OpenLiberties(first,first.Group(first.cells,anchor).stones).Length!=1)continue;
            var attacking=first.Group(first.cells,direct);
            var attackingLiberties=OpenLiberties(first,attacking.stones);
            if(attackingLiberties.Length!=1)continue;
            int connection=attackingLiberties[0];
            var reply=first.AdjudicationCopy();
            if(!reply.Play(color,connection) || attacking.stones.Any(p=>reply.cells[p]==attacker))continue;
            var prepared=AdjudicationCopy();
            if(!prepared.Play(attacker,connection) || prepared.cells[anchor]!=color
                || !prepared.Play(attacker,direct) || OpenLiberties(prepared,prepared.Group(prepared.cells,direct).stones).Length<2)continue;
            if(prepared.cells[anchor]==color && OpenLiberties(prepared,prepared.Group(prepared.cells,anchor).stones).Length!=1)continue;
            yield return connection;
        }
    }

}
