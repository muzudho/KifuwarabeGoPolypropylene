namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         ［19路の短い捕獲］両手番で成立する証拠をSGF診断だけに出す。
///             - Engawa戦は白S18・M13・A15が対象。mayoigo戦の白P11には白先の応手がある。
///     </pre>
/// </summary>
internal static class ShortCaptureUnderSimpleKoRegression
{
    private const string Engawa =
        "(;GM[1]FF[4]SZ[19]KM[6.5];B[dd];W[cp];B[pp];W[qd];B[eq];W[dq];B[ep];W[gq];B[dp" +
        "];W[cq];B[dn];W[fq];B[gr];W[hq];B[er];W[iq];B[do];W[jq];B[jr];W[kq];B[co];W[lq" +
        "];B[kr];W[mq];B[oc];W[nq];B[mr];W[oq];B[pe];W[pq];B[fr];W[qq];B[hs];W[qp];B[bn" +
        "];W[qo];B[po];W[qn];B[qg];W[pn];B[op];W[cm];B[an];W[cn];B[ap];W[dm];B[bl];W[pl" +
        "];B[qb];W[ql];B[rl];W[ck];B[em];W[dk];B[bm];W[pj];B[pi];W[qj];B[qi];W[ci];B[oj" +
        "];W[di];B[dj];W[cj];B[ek];W[cg];B[jd];W[dg];B[dh];W[ch];B[lr];W[pg];B[qf];W[ph" +
        "];B[rj];W[qh];B[rh];W[pf];B[sf];W[ce];B[ri];W[de];B[df];W[cf];B[ee];W[qe];B[oe" +
        "];W[cd];B[dc];W[fd];B[ed];W[gd];B[ge];W[hd];B[fe];W[id];B[je];W[ld];B[ic];W[kd" +
        "];B[le];W[md];B[ke];W[nd];B[ne];W[od];B[pd];W[cc];B[pb];W[qc];B[pc];W[br];B[bp" +
        "];W[rr];B[bq];W[eo];B[ao];W[fo];B[en];W[go];B[cr];W[ho];B[fs];W[io];B[eb];W[jo" +
        "];B[if];W[ko];B[mj];W[lo];B[cb];W[mo];B[kk];W[no];B[rm];W[oo];B[mf];W[np];B[lf" +
        "];W[om];B[of];W[ok];B[nj];W[ej];B[og];W[oh];B[nh];W[eh];B[oi];W[pg];B[pf];W[ph" +
        "];B[nf];W[ef];B[gg];W[me];B[kc];W[fb];B[bb];W[gb];B[ib];W[hb];B[ia];W[kb];B[jc" +
        "];W[jb];B[ha];W[lb];B[nb];W[mb];B[ja];W[as];B[ka];W[ds];B[dr];W[cq];B[la];W[cs" +
        "];B[es];W[is];B[ir];W[hr];B[js];W[ns];B[nr];W[ms];B[or];W[ls];B[pr];W[os];B[ps" +
        "];W[rs];B[he];W[ie];B[nc];W[sq];B[mc];W[sp];B[lc];W[nd];B[ma];W[ld];B[od];W[md" +
        "];B[me];W[kb];B[kd];W[md];B[];W[lb];B[];W[so];B[];W[sn];B[];W[nm];B[];W[sm];B[" +
        "rk];W[al];B[bk];W[fl];B[];W[el];B[];W[fm];B[];W[sl];B[];W[ak];B[bj];W[fk];B[];" +
        "W[nk];B[];W[sk];B[];W[aj];B[bi];W[sj];B[];W[ai];B[bh];W[fi];B[];W[si];B[];W[ah" +
        "];B[bg];W[sh];B[];W[ag];B[bf];W[fg];B[];W[sg];B[rg];W[af];B[be];W[jf];B[ig];W[" +
        "kf];B[];W[ae];B[bd];W[bc];B[ac];W[se];B[rf];W[sd];B[];W[sc];B[];W[rb];B[ra];W[" +
        "aa];B[];W[ba];B[];W[ca];B[da];W[oa];B[];W[ob];B[];W[pa];B[qa];W[hm];B[];W[im];" +
        "B[];W[jm];B[];W[km];B[];W[lm];B[];W[mm];B[];W[mk];B[];W[gj];B[];W[gh];B[];W[mh" +
        "];B[];W[mi];B[];W[ni];B[];W[lg];B[];W[hk];B[];W[lk];B[lj];W[hi];B[ji];W[ih];B[" +
        "jh];W[ik];B[jk];W[kj];B[jj];W[ki];B[];W[kh];B[kg];W[gf];B[];W[hf];B[hg];W[ff];" +
        "B[jg];W[fp];B[];W[qr];B[];W[ss];B[];W[rp];B[];W[fn];B[];W[hn];B[];W[rn];B[];W[" +
        "gm];B[];W[pm];B[];W[dl];B[];W[hl];B[];W[jl];B[];W[ll];B[];W[gk];B[];W[pk];B[];" +
        "W[ij];B[ii];W[qs];B[hh];W[qm];B[];W[cl];B[];W[kl];B[];W[qk];B[];W[ar];B[];W[li" +
        "];B[];W[mg];B[];W[re];B[];W[fc];B[];W[ec];B[db];W[hc];B[ab];W[ba];B[];W[rc];B[" +
        "];W[sb];B[];W[fa];B[];W[ea];B[];W[])";
    private const string Mayoigo =
        "(;GM[1]FF[4]SZ[19]KM[6.5];B[pc];W[cp];B[ep];W[qp];B[op];W[cd];B[ec];W[dq];B[de" +
        "];W[eq];B[pn];W[fq];B[ro];W[gq];B[ce];W[hq];B[qh];W[iq];B[kd];W[jq];B[dk];W[kq" +
        "];B[or];W[lq];B[oh];W[mq];B[nq];W[pq];B[no];W[oq];B[nr];W[co];B[gk];W[po];B[qo" +
        "];W[cn];B[jk];W[cm];B[cj];W[pm];B[on];W[qm];B[qn];W[cl];B[dd];W[ck];B[dj];W[pk" +
        "];B[nk];W[qk];B[rj];W[di];B[ci];W[pi];B[ph];W[qi];B[ri];W[ch];B[ei];W[dh];B[eh" +
        "];W[df];B[cf];W[pf];B[pd];W[pg];B[rg];W[pe];B[qe];W[fd];B[hd];W[ed];B[dc];W[gd" +
        "];B[he];W[jd];B[kc];W[id];B[hc];W[md];B[ke];W[ld];B[kn];W[nd];B[nf];W[od];B[le" +
        "];W[cc];B[be];W[qc];B[qd];W[eo];B[hn];W[fo];B[fm];W[go];B[bk];W[ho];B[in];W[io" +
        "];B[bl];W[jo];B[jn];W[ko];B[lo];W[mo];B[mp];W[mn];B[lp];W[rn];B[ao];W[em];B[el" +
        "];W[om];B[aq];W[br];B[ar];W[cr];B[ks];W[rm];B[rp];W[pr];B[rq];W[ok];B[nl];W[rk" +
        "];B[sn];W[bj];B[bi];W[ej];B[dl];W[ek];B[fl];W[oi];B[ni];W[bh];B[is];W[eg];B[gs" +
        "];W[rf];B[qf];W[qg];B[re];W[rc];B[pb];W[rd];B[es];W[bb];B[db];W[fb];B[bm];W[eb" +
        "];B[ee];W[gb];B[hb];W[jb];B[kb];W[ib];B[ha];W[mb];B[dm];W[lb];B[ka];W[nb];B[dn" +
        "];W[ob];B[do];W[ds];B[dp];W[ls];B[lr];W[mr];B[ms];W[ps];B[ns];W[os];B[ls];W[rs" +
        "];B[rr];W[ss];B[sr];W[qs];B[bq];W[an];B[bn];W[ln];B[cq];W[nn];B[np];W[sm];B[sk" +
        "];W[so];B[bs];W[sp];B[sq];W[sn];B[hs];W[aj];B[ai];W[nj];B[mj];W[ah];B[bg];W[nh" +
        "];B[oj];W[sh];B[rh];W[si];B[sj];W[ag];B[af];W[fg];B[dg];W[fh];B[fi];W[ng];B[og" +
        "];W[gf];B[oe];W[hf];B[ie];W[je];B[if];W[jf];B[ig];W[kf];B[lf];W[sf];B[sg];W[ad" +
        "];B[bd];W[ac];B[bc];W[cb];B[en];W[ab];B[da];W[ae];B[cg];W[ch];B[fs];W[dh];B[er" +
        "];W[bh];B[dr];W[ah];B[ll];W[sb];B[ra];W[pa];B[qb];W[sa];B[nm];W[gm];B[ol];W[hm" +
        "];B[il];W[im];B[pl];W[jm];B[km];W[ml];B[kl];W[mk];B[lk];W[gj];B[hl];W[gl];B[hk" +
        "];W[gi];B[fj];W[mi];B[nj];W[lg];B[mg];W[mh];B[mf];W[lj];B[kj];W[hh];B[gn];W[fn" +
        "];B[hp];W[ih];B[ja];W[ia];B[ea];W[jh];B[jg];W[kg];B[jc];W[ic];B[kh];W[ij];B[ga" +
        "];W[fa];B[gr];W[fr];B[ma];W[la];B[ne];W[me];B[lc];W[na];B[ip];W[oa];B[gc];W[fc" +
        "];B[ge];W[qa];B[rb];W[ik];B[jj];W[ki];B[lh];W[ic];B[kr];W[id];B[js];W[jd];B[li" +
        "];W[je];B[kp];W[jp];B[hg];W[gp];B[];W[fp];B[];W[ib];B[];W[jb];B[];W[nh];B[];W[" +
        "jf];B[];W[kf];B[];W[mh];B[];W[kg];B[];W[al];B[];W[qq];B[];W[pp];B[];W[hp];B[];" +
        "W[ql];B[ii];W[hj];B[gg];W[ff];B[ji];W[fe];B[];W[pj];B[];W[qj];B[];W[mc];B[oc];" +
        "W[hr];B[];W[ir];B[];W[bp];B[];W[sd];B[];W[aa];B[];W[gh];B[ia];W[];B[])";

    internal static void Run(Action<bool, string> check)
    {
        var (board, width, height, ply) = SgfAdjudication.Position(Engawa, null);
        check(width == 19 && height == 19 && ply == 402, "Engawa 402-ply ending fixture");
        var key = board.PositionKey;
        var expected = new[] { (Stone: 36, Attack: 18), (Stone: 76, Attack: 57), (Stone: 125, Attack: 127) };
        foreach (var rules in new[] { AdjudicationRules.Japanese, AdjudicationRules.Chinese })
        {
            var review = board.AdjudicateSgf(TimeSpan.FromSeconds(3), rules);
            foreach (var (stone, attack) in expected)
            {
                var group = review.Groups.Single(g => g.Stones[0] == stone);
                check(group.Status == "Unknown" && group.ShortCaptureUnderSimpleKo is
                    { DefenderFirstLegalMoves: 59 } proof && proof.AttackerFirstPoint == attack,
                    "Engawa short capture covers every legal opening defense");
            }
            check(review.OfficialResult is null && board.PositionKey == key, "observational capture preserves board and result");
        }
        check(board.Adjudicate(TimeSpan.FromSeconds(2)).Groups.All(g => g.ShortCaptureUnderSimpleKo is null),
            "normal adjudication omits supplemental SGF capture");
        check(board.AdjudicateSgf(TimeSpan.Zero, AdjudicationRules.Japanese).Groups.All(g => g.ShortCaptureUnderSimpleKo is null),
            "expired diagnostic makes no proof claim");

        var (mayo, _, _, mayoPly) = SgfAdjudication.Position(Mayoigo, null);
        var mayoReview = mayo.AdjudicateSgf(TimeSpan.FromSeconds(3), AdjudicationRules.Japanese);
        var p11 = mayoReview.Groups.Single(g => g.Stones[0] == 166);
        var q5 = mayoReview.Groups.Single(g => g.Stones[0] == 281);
        check(q5.Status == "Unknown" && q5.ShortCaptureUnderSimpleKo is { DefenderFirstLegalMoves: 27, OffLibertyCaptureReplies: 1 },
            "MayoiGo Q5 short capture can begin by taking a separate chain");
        check(mayoPly == 379 && p11.Status == "Unknown" && p11.ShortCaptureUnderSimpleKo is { DefenderFirstLegalMoves: 27, AtariRescueReplies: 2 },
            "working around two ataris covers the remaining two defender-first replies");
    }
}
