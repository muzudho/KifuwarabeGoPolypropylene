namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed partial class Board
{
    // 7～14点の局所捕獲を証明できれば、別の地認識を前提にしない。
    private bool ShouldSkipQuietInvasion(int color, int point, int[] rank, int protectedOwner)
        => ShouldSkipRememberedReentry(color, point, rank)
            || !researchUseFixedContinuationPolicy && protectedOwner != color && rank[2] == int.MaxValue && rank.Take(8).All(value => value >= 0)
            && IsFutilePocketInvasion(color, point, requireLargePocket: protectedOwner == 0);

    /// <summary>
    ///     <pre>
    ///         ［餡子詰め］相手の生きた一連に囲まれた小さな空間への打ち込み。
    ///
    ///             - 囲いの外の一目眼を残し、壁の局所の呼吸点も保持できるかを読む。
    ///             - 侵入側の局所着手とパスをすべて読み、侵入石を取り切れるときだけ通常候補から外す。
    ///             - コウ・打切り・外に眼を確認できない囲いは保留。地や公式死活の判定には使わない。
    ///     </pre>
    /// </summary>
    internal bool IsFutilePocketInvasion(int color, int point, bool requireLargePocket = false)
    {
        const int ordinaryMaxPocketPoints = 6;
        const int maxPocketPoints = 14;
        const int maxNodes = 512;
        const int maxReplies = 7;
        if ((uint)point >= (uint)cells.Length || cells[point] != 0) return false;

        var pocket = new List<int> { point };
        var boundary = new HashSet<int>();
        int defender = 3 - color;
        for (int i = 0; i < pocket.Count; i++)
        {
            foreach (int neighbor in Neighbors(pocket[i]))
            {
                if (cells[neighbor] == defender) boundary.Add(neighbor);
                else if (cells[neighbor] != 0) return false;
                else if (!pocket.Contains(neighbor))
                {
                    if (pocket.Count == maxPocketPoints) return false;
                    pocket.Add(neighbor);
                }
            }
        }

        if (boundary.Count == 0 || requireLargePocket && pocket.Count <= ordinaryMaxPocketPoints) return false;
        var wall = Group(cells, boundary.First()).stones;
        if (!boundary.IsSubsetOf(wall))
            return Size == 19 && CanClearPocketBetweenLivingWalls(color, point, pocket, boundary, wall);
        // 外の一目眼と局所の呼吸点を残す間、外の着手で壁を取ることはできない。
        bool hasOutsideEye = wall.SelectMany(Neighbors)
            .Any(p => cells[p] == 0 && !pocket.Contains(p) && Neighbors(p).All(wall.Contains));
        if (!hasOutsideEye) return false;
        if (pocket.Count > ordinaryMaxPocketPoints)
        {
            // 壁の外の一目眼を残し、伸びた石まで含む壁に局所の呼吸点を
            // 保つと、9路以上での7～9点の全連結形は守備側6手以内で取れる。
            // 10・11・12～13・14点の囲いには、守備側がそれぞれ最長7・8・9・10手を要する。
            // 8路以下では従来どおり、9点以下で全点が最初の壁に直接接する形だけ扱う。
            bool touchesWall = pocket.All(p => Neighbors(p).Any(wall.Contains));
            if (!touchesWall && Size < 9) return false;
            int movesLeft = EffectiveMoveLimit - MoveCount;
            int requiredPlies = pocket.Count switch { 10 => 14, 11 => 16, 12 or 13 => 18, 14 => 20, _ => 0 };
            if (pocket.Count >= 10 && (Size < 9 || movesLeft < requiredPlies)) return false;
            if (movesLeft < 10) return false;
            if (movesLeft < 12 && ((!touchesWall && pocket.Count >= 8)
                || (pocket.Count == 9 && pocket.Any(p => Neighbors(p).Count(pocket.Contains) > 2))))
                return false;
            return Copy().Play(color, point, recordResearchHistory: false);
        }
        var wallLiberties = pocket.Where(p => Neighbors(p).Any(wall.Contains)).ToArray();

        var after = Copy();
        if (!after.Play(color, point, recordResearchHistory: false)) return false;
        int nodes = 0;

        bool CanClear(Board position, int turn, int replies)
        {
            CheckGenerationDeadline();
            if (++nodes > maxNodes) return false;
            // 局所の呼吸点までなくなると、外の一目眼へ打って壁を取れる可能性がある。
            if (!wallLiberties.Any(p => position.cells[p] == 0)) return false;
            if (pocket.All(p => position.cells[p] != color)) return true;
            if (replies == 0 || position.ReachedMoveLimit) return false;

            bool defend = turn == defender;
            IEnumerable<int?> moves = pocket.Select(p => (int?)p);
            // 守備側は眼の外へ出ず、侵入側には局所を変えない手も許す。
            if (!defend) moves = moves.Append(null);
            foreach (int? move in moves)
            {
                if (move is int p && position.cells[p] != 0) continue;
                var next = position.Copy();
                if (!next.Play(turn, move, recordResearchHistory: false)) continue;
                bool cleared = (move is not int q || DetectConfirmationKo(position, next, turn, q) is null)
                    && CanClear(next, 3 - turn, replies - 1);
                if (cleared == defend) return defend;
            }
            return !defend;
        }

        return CanClear(after, defender, maxReplies);
    }
}
