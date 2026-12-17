namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         ［19路の連絡］KojiGo戦398手終了の白C18を調べる。
///             - 黒D18には白C19。黒の次の手に応じて白D18またはD19でつなぐ。
///     </pre>
/// </summary>
internal static class WideConnectionDefenseReviewRegression
{
    private const string History =
        "(;GM[1]FF[4]SZ[19]KM[6.5];B[cp];W[dd];B[qp];W[pd];B[dq];W[oq];B[eq];W[po];B[fq" +
        "];W[qo];B[gq];W[qf];B[hq];W[ck];B[iq];W[lq];B[jq];W[cf];B[kq];W[ic];B[mq];W[lp" +
        "];B[nq];W[or];B[op];W[pp];B[qq];W[lr];B[pq];W[np];B[mp];W[no];B[co];W[mo];B[cn" +
        "];W[ro];B[pn];W[pj];B[qn];W[rn];B[cm];W[fj];B[cl];W[dk];B[pl];W[mj];B[ql];W[qi" +
        "];B[dj];W[ig];B[cj];W[ej];B[qj];W[rj];B[pi];W[qk];B[pk];W[oj];B[ch];W[eh];B[dh" +
        "];W[eg];B[ph];W[bk];B[qh];W[rh];B[df];W[dg];B[cg];W[ce];B[pf];W[pe];B[de];W[ee" +
        "];B[qe];W[qd];B[cd];W[ef];B[ed];W[dc];B[fd];W[ld];B[gd];W[im];B[hd];W[je];B[id" +
        "];W[jd];B[md];W[me];B[nd];W[ne];B[od];W[oe];B[cc];W[eb];B[jc];W[kc];B[lc];W[jb" +
        "];B[pc];W[qc];B[rr];W[rl];B[eo];W[gm];B[fo];W[cb];B[go];W[jn];B[ho];W[ko];B[io" +
        "];W[ob];B[jo];W[bl];B[on];W[oo];B[re];W[bm];B[em];W[bn];B[rm];W[bo];B[el];W[ek" +
        "];B[bj];W[bp];B[br];W[sm];B[qm];W[dl];B[cr];W[kr];B[ei];W[fi];B[di];W[bi];B[ci" +
        "];W[jr];B[og];W[rg];B[bf];W[be];B[rf];W[qg];B[ke];W[lh];B[kd];W[le];B[kf];W[jf" +
        "];B[rd];W[rc];B[bb];W[ir];B[fb];W[ba];B[gb];W[bg];B[bh];W[af];B[hb];W[bc];B[ib" +
        "];W[jc];B[lb];W[nb];B[kb];W[hr];B[pb];W[mc];B[mb];W[nc];B[oc];W[qb];B[pa];W[ma" +
        "];B[as];W[la];B[ds];W[gf];B[es];W[ka];B[lb];W[ec];B[lc];W[gr];B[fs];W[gs];B[ls" +
        "];W[fr];B[ks];W[pr];B[js];W[is];B[ms];W[ll];B[ns];W[rp];B[os];W[ps];B[rs];W[dm" +
        "];B[aq];W[dn];B[sq];W[en];B[ap];W[rq];B[qr];W[fn];B[qs];W[nr];B[sp];W[mr];B[ls" +
        "];W[sn];B[ks];W[ia];B[ms];W[do];B[ns];W[dp];B[cq];W[kp];B[ao];W[jp];B[an];W[ip" +
        "];B[kn];W[hp];B[ln];W[km];B[lo];W[am];B[mn];W[nn];B[nm];W[in];B[nl];W[mm];B[ak" +
        "];W[mk];B[fk];W[ah];B[aj];W[al];B[nk];W[nj];B[sk];W[rk];B[sj];W[hn];B[gn];W[ai" +
        "];B[dj];W[ge];B[cj];W[fe];B[ch];W[ok];B[dh];W[gp];B[cg];W[fp];B[ep];W[fm];B[fl" +
        "];W[de];B[bj];W[fa];B[bh];W[ea];B[aj];W[ak];B[si];W[fh];B[ri];W[sl];B[qj];W[pg" +
        "];B[qi];W[of];B[nh];W[ol];B[ni];W[oi];B[sh];W[sg];B[oh];W[om];B[fg];W[kg];B[lf" +
        "];W[mg];B[ng];W[mf];B[hf];W[mi];B[if];W[mh];B[ad];W[ga];B[bd];W[ab];B[sc];W[sb" +
        "];B[da];W[ha];B[oa];W[pm];B[pn];W[di];B[qn];W[on];B[qm];W[nf];B[ql];W[er];B[pl" +
        "];W[dr];B[cs];W[ij];B[pi];W[gl];B[gk];W[hj];B[qi];W[hk];B[qj];W[gj];B[ri];W[jj" +
        "];B[oh];W[ik];B[og];W[hm];B[fl];W[hg];B[el];W[ji];B[fk];W[gk];B[si];W[em];B[fl" +
        "];W[ph];B[qh];W[jg];B[sj];W[lj];B[qa];W[kj];B[ra];W[na];B[gi];W[ii];B[gh];W[ng" +
        "];B[gg];W[nh];B[ff];W[hi];B[il];W[jl];B[jh];W[lk];B[ih];W[jm];B[kh];W[hh];B[fg" +
        "];W[ei];B[gg];W[ff];B[kk];W[gi];B[mq];W[jk];B[fc];W[fk];B[gc];W[ci];B[ch];W[cg" +
        "];B[hc];W[hl];B[bj];W[he];B[cj];W[so];B[bq];W[sr];B[sf];W[pk];B[];W[])";

    internal static void Run(Action<bool, string> check)
    {
        var (board, width, height, ply) = SgfAdjudication.Position(History, null);
        check(width == 19 && height == 19 && ply == 398, "KojiGo 398-ply ending fixture");
        string before = board.PositionKey;
        var report = board.AdjudicateSgf(TimeSpan.FromSeconds(3), AdjudicationRules.Japanese);
        var group = report.Groups.Single(g => g.Stones.Length == 1 && g.Stones[0] == 21);
        var proof = group.ConnectionDefense;
        check(group.Status == "Unknown" && report.OfficialResult is null, "wide evidence preserves adjudication status");
        check(proof is { DefenderFirstPoint: 22 } && proof.AttackerFirstReplies.Length == 29, "wide connection covers all first attacks");
        var contested = proof!.AttackerFirstReplies.Single(r => r.AttackerMove == 22);
        check(contested.DefenderMove == 2 && contested.SecondReplies is { Length: 29 }
            && contested.SecondReplies.Select(reply => reply.DefenderMove).Distinct().Order().SequenceEqual(new[] { 3, 22 }),
            "wide connection finds both continuations");
        check(board.PositionKey == before, "wide connection preserves original board");
    }
}
