namespace KifuwarabeGoPolypropylene.ThinkEngine;
public sealed partial class Board
{
    /// <summary>
    ///     <pre>
    ///         ［研究用］以前取られた自石の交点へ、すぐ取られる石を打ち直す通常手を延期する。
    ///         非捕獲で敵へのアタリがない場合に有限の捕獲読みを行う。
    ///         捨石の全盤利益は証明しないため禁止手にはせず、打切りは不明として延期しない。
    ///     </pre>
    /// </summary>
    // 上位の救出・侵入防御・眼形成・圧力は維持する。
    // これは合法性判定ではなく通常候補の選択方針。残る候補がなければ既存出口でパスする。
    private bool ShouldSkipRememberedReentry(int color, int point, int[] rank)
        => rank[2] == int.MaxValue && rank.Take(8).All(value => value >= 0)
            && ShouldDeferImmediateReentry(color, point);

    internal bool ShouldDeferImmediateReentry(int color, int point)
        => ReadRememberedReentry(color, point, 512);

    private bool ReadRememberedReentry(int color, int point, int nodeLimit)
    {
        if (researchSuppressReentryPolicy || Size != 9 || (uint)point >= (uint)cells.Length || cells[point] != 0
            || researchCapturedOwners is null || researchCapturedOwners[point] != color) return false;
        int defender = 3 - color;
        var enemyWall = Neighbors(point).Where(p => cells[p] == defender).ToArray();
        if (enemyWall.Length == 0) return false;
        bool recognizedWalls = enemyWall.All(p => HasRecognizedLife(defender, p));
        bool betweenWalls = IsSingleReentryBetweenWalls(color, point);
        if (!recognizedWalls && !betweenWalls) return false;

        Board Clone(Board position)
        {
            var copy = position.Copy();
            copy.history.UnionWith(position.history);
            return copy;
        }

        var after = Clone(this);
        if (!after.Play(color, point) || after.BlackPrisoners != BlackPrisoners
            || after.WhitePrisoners != WhitePrisoners
            || after.Neighbors(point).Any(p => after.cells[p] == defender
                && after.NeighborsOfGroup(p).Count() == 1)) return false;

        int liberties = after.NeighborsOfGroup(point).Count();
        int depth = 3;
        if (liberties == 3 && (betweenWalls || IsSeparateInvasionInSmallPocket(color, point, enemyWall[0])))
        {
            depth = 5;
            nodeLimit = 2048;
        }
        else if (!(betweenWalls && liberties is 1 or 2)
            && (!recognizedWalls || liberties != 2 || after.HasRecognizedLife(color, point))) return false;

        int nodes = 0;
        bool cutoff = false;
        bool Captured(Board position, int side, int remaining)
        {
            CheckGenerationDeadline();
            if (++nodes > nodeLimit) { cutoff = true; return false; }
            if (position.cells[point] != color) return true;
            if (remaining == 0 || position.IsFinished) return false;
            bool defending = side == color;
            IEnumerable<int?> moves = defending
                ? Enumerable.Range(0, cells.Length).Where(p => position.cells[p] == 0)
                    .Select(p => (int?)p).Append(null)
                : position.NeighborsOfGroup(point).Order().Select(p => (int?)p);
            bool any = false;
            foreach (int? p in moves)
            {
                CheckGenerationDeadline();
                var next = position.Copy();
                if (!next.Play(side, p, recordResearchHistory: false)) continue;
                any = true;
                bool forced = Captured(next, 3 - side, remaining - 1);
                if (cutoff) return false;
                if (!defending && forced) return true;
                if (defending && !forced) return false;
            }
            return defending && any;
        }

        return Captured(after, defender, depth) && !cutoff;
    }


    // 実戦第1714570局の黒H5。複数の白連が囲う取り跡では、形だけで死活を決めない。
    // 自石の被捕獲記録が残る十点の袋の単独石に限って、既存の短い捕獲読みへ渡す。
    private bool IsSingleReentryBetweenWalls(int color, int point)
    {
        if (MoveCount < 60 || researchCapturedOwners is null
            || Neighbors(point).Any(p => cells[p] == color)) return false;

        int defender = 3 - color;
        var pocket = new HashSet<int> { point };
        var queue = new Queue<int>();
        var boundary = new HashSet<int>();
        queue.Enqueue(point);
        int remembered = 0;
        while (queue.TryDequeue(out int p))
        {
            if (cells[p] != 0) return false;
            if (researchCapturedOwners[p] == color) remembered++;
            foreach (int q in Neighbors(p))
            {
                if (cells[q] == defender)
                    boundary.Add(q);
                else if (pocket.Add(q))
                {
                    if (pocket.Count > 10) return false;
                    queue.Enqueue(q);
                }
            }
        }
        if (pocket.Count != 10 || remembered < 6 || boundary.Count == 0) return false;

        var first = Group(cells, boundary.First()).stones;
        if (first.Count < 3) return false;
        var other = boundary.FirstOrDefault(p => !first.Contains(p), -1);
        if (other < 0) return false;
        var second = Group(cells, other).stones;
        return second.Count >= 3 && boundary.All(p => first.Contains(p) || second.Contains(p));
    }

    // 餡子詰め候補。先に入った自石とつながらない単独の侵入だけを読む。
    // 同じ相手連が全体を囲い、その連には区画外に独立した一目眼が二つ必要。
    // 輪郭だけでは決めない。第1712912局の白94 H2は三手捕獲を逃れる。
    private bool IsSeparateInvasionInSmallPocket(int color, int point, int enemy)
    {
        if (MoveCount < 59 || Neighbors(point).Any(p => cells[p] == color)) return false;
        var wall = Group(cells, enemy).stones;
        var pocket = new HashSet<int> { point };
        var pending = new Queue<int>();
        pending.Enqueue(point);
        int friendly = 0;
        while (pending.TryDequeue(out int current))
        {
            if (cells[current] == color && ++friendly > 2) return false;
            foreach (int adjacent in Neighbors(current))
            {
                if (wall.Contains(adjacent)) continue;
                if (cells[adjacent] == 3 - color) return false;
                if (!pocket.Add(adjacent)) continue;
                if (pocket.Count > 9) return false;
                pending.Enqueue(adjacent);
            }
        }

        return pocket.Count >= 6 && friendly > 0
            && wall.SelectMany(Neighbors).Distinct().Count(p => cells[p] == 0
                && !pocket.Contains(p) && Neighbors(p).All(wall.Contains)) >= 2;
    }
}
