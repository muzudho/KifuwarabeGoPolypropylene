using System.Numerics;

namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed partial class Board
{
    /// <summary>
    ///     <pre>
    ///         複数の連が囲う領域でも、各連に外の一目眼が二つあれば、
    ///         囲いを盤上に残したまま領域内の侵入石の捕獲を読める。
    ///     </pre>
    /// </summary>
    private bool CanClearPocketBetweenLivingWalls(int color, int point, List<int> pocket,
        HashSet<int> boundary, HashSet<int> firstWall)
    {
        const int maxReplies = 15;
        const int maxNodes = 55_000;
        if (EffectiveMoveLimit - MoveCount <= maxReplies) return false;

        var remaining = new HashSet<int>(boundary);
        var wall = firstWall;
        while (true)
        {
            int outsideEyes = wall.SelectMany(Neighbors).Distinct()
                .Count(p => cells[p] == 0 && !pocket.Contains(p) && Neighbors(p).All(wall.Contains));
            if (outsideEyes < 2) return false;
            remaining.ExceptWith(wall);
            if (remaining.Count == 0) break;
            wall = Group(cells, remaining.First()).stones;
        }

        var trial = Copy();
        if (!trial.Play(color, point, recordResearchHistory: false)
            || DetectConfirmationKo(this, trial, color, point) is not null) return false;

        int full = (1 << pocket.Count) - 1;
        int wallContacts = 0;
        var adjacent = new int[pocket.Count];
        for (int i = 0; i < pocket.Count; i++)
        {
            foreach (int neighbor in Neighbors(pocket[i]))
            {
                if (boundary.Contains(neighbor)) wallContacts |= 1 << i;
                else adjacent[i] |= 1 << pocket.IndexOf(neighbor);
            }
        }

        // 外の二眼に支えられた壁へ全点が接すれば、守備側は空点を順に埋められる。
        // まだ接しない点は、侵入点と異なる一手で全点に壁を延ばせる場合だけ扱う。
        int disconnected = full & ~wallContacts;
        int bridges = wallContacts & ~(1 << pocket.IndexOf(point));
        if (EffectiveMoveLimit - MoveCount >= 2 * (pocket.Count - 1))
        {
            if (disconnected == 0) return true;
            while (bridges != 0)
            {
                int bridge = FirstBit(bridges);
                if ((adjacent[BitOperations.TrailingZeroCount((uint)bridge)] & disconnected) == disconnected)
                    return true;
                bridges &= ~bridge;
            }
        }

        var memo = new Dictionary<(int Invader, int Defender, bool Defend, int Replies), bool>();
        int nodes = 0;
        return CanClear(1 << pocket.IndexOf(point), 0, true, maxReplies);

        bool CanClear(int invader, int defender, bool defend, int replies)
        {
            if (invader == 0) return true;
            if (replies == 0 || nodes >= maxNodes) return false;
            if ((nodes & 255) == 0) CheckGenerationDeadline();

            var key = (invader, defender, defend, replies);
            if (memo.TryGetValue(key, out bool known)) return known;
            nodes++;

            // 局所を変えない着手も侵入側に許す。
            if (!defend && !CanClear(invader, defender, true, replies - 1))
                return memo[key] = false;

            int moves = full & ~(invader | defender);
            int nextToInvader = Adjacent(invader);
            // 守備側の候補は侵入石の呼吸点、壁に触れる点の順に試す。
            while (moves != 0 && nodes < maxNodes)
            {
                int preferred = defend ? moves & nextToInvader : moves;
                if (preferred == 0) preferred = moves & wallContacts;
                int move = FirstBit(preferred == 0 ? moves : preferred);
                moves &= ~move;

                int own = (defend ? defender : invader) | move;
                int foe = defend ? invader : defender;
                int contact = Adjacent(move) & foe;
                int captured = 0;
                while (contact != 0)
                {
                    int group = Chain(foe, FirstBit(contact));
                    contact &= ~group;
                    if ((defend || (group & wallContacts) == 0)
                        && (Adjacent(group) & ~(own | foe)) == 0)
                        captured |= group;
                }

                foe &= ~captured;
                int linked = Chain(own, move);
                int liberties = Adjacent(linked) & ~(own | foe);
                bool attachedToWall = defend && (linked & wallContacts) != 0;
                if (liberties == 0 && !attachedToWall) continue;

                // コウの取り合いは領域外に依存するので証明には使わない。
                bool ko = captured != 0 && (captured & (captured - 1)) == 0
                    && linked == move && liberties == captured && !attachedToWall;
                bool cleared = !ko && (defend
                    ? CanClear(foe, own, false, replies - 1)
                    : CanClear(own, foe, true, replies - 1));
                if (cleared == defend) return memo[key] = defend;
            }
            return memo[key] = !defend && moves == 0;
        }

        int Chain(int stones, int seed)
        {
            while (true)
            {
                int linked = seed | (Adjacent(seed) & stones);
                if (linked == seed) return seed;
                seed = linked;
            }
        }

        int Adjacent(int mask)
        {
            int neighbors = 0;
            while (mask != 0)
            {
                neighbors |= adjacent[BitOperations.TrailingZeroCount((uint)mask)];
                mask &= mask - 1;
            }
            return neighbors;
        }

        static int FirstBit(int mask) => mask & -mask;
    }
}
