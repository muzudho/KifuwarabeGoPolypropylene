using System.Diagnostics;
namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed partial class Board
{
    private readonly record struct TacticalStones(UInt128 Black, UInt128 White)
    {
        internal UInt128 Occupied => Black | White;
        internal UInt128 Of(int side) => side == 1 ? Black : White;
    }
    private static readonly UInt128 TacticalLeftEdge = Enumerable.Range(0, 9).Aggregate((UInt128)0, (value, y)=>value|((UInt128)1<<(9*y)));
    private static readonly UInt128 TacticalRightEdge = TacticalLeftEdge << 8;
    private static readonly UInt128 TacticalBoardMask = ((UInt128)1 << 81) - 1;

    internal int[] ResearchPreemptiveRescuePoints(int side, int baseline, TimeSpan budget, bool largeOnly = false)
    {
        if (Size != 9 || budget <= TimeSpan.Zero) return [];
        // 三呼吸点の小連に短い取りが読めた場合だけ、別案を比較する。
        // 攻めは対象連の呼吸点から。受けは合法手とパスを全て調べる。
        long configured = Stopwatch.GetTimestamp() + (long)(budget.TotalSeconds * Stopwatch.Frequency);
        long deadline = generationDeadline is long parent ? Math.Min(parent, configured) : configured;
        int nodes = 0, attacker = 3-side;
        bool cutoff = false;
        var memo = new Dictionary<(TacticalStones, TacticalStones, UInt128, bool, int), bool>();
        var result = new HashSet<int>();
        static TacticalStones Load(int[] v)
        {
            UInt128 b = 0, w = 0;
            for (int p = 0;p<v.Length;p++)
            {
                if (v[p]==1)b|=(UInt128)1<<p;
                if (v[p]==2)w|=(UInt128)1<<p;
            }
            return new(b, w);
        }

        static UInt128 Adjacent(UInt128 bits) =>
            (((bits & ~TacticalRightEdge) << 1) | ((bits & ~TacticalLeftEdge) >> 1)
                | (bits >> 9) | (bits << 9)) & TacticalBoardMask;

        static UInt128 GroupBits(UInt128 occupied, UInt128 seed)
        {
            while (true)
            {
                UInt128 expanded = seed | (Adjacent(seed)&occupied);
                if (expanded==seed) return seed;
                seed = expanded;
            }
        }

        static UInt128 Lowest(UInt128 bits)=>bits & (~bits+1);

        static bool Move(TacticalStones board, TacticalStones prior, int turn, UInt128 point, out TacticalStones result)
        {
            if (point==0){result = board;return true;}
            UInt128 own = board.Of(turn)|point, enemy = board.Of(3-turn);
            UInt128 adjacent = Adjacent(point)&enemy;
            while (adjacent!=0)
            {
                UInt128 enemyGroup = GroupBits(enemy, Lowest(adjacent));
                adjacent&=~enemyGroup;
                if ((Adjacent(enemyGroup)&~(own|enemy))==0)enemy&=~enemyGroup;
            }
            result = turn==1?new(own, enemy):new(enemy, own);
            return result!=prior && (Adjacent(GroupBits(own, point))&~result.Occupied)!=0;
        }

        bool? Capture(TacticalStones position, TacticalStones previous, UInt128 anchor, bool attacking, int depth)
        {
            if (++nodes>30000 || Stopwatch.GetTimestamp()>=deadline){cutoff = true;return null;}
            if ((position.Of(side)&anchor)==0) return true;
            if (depth==0) return false;
            UInt128 liberty = Adjacent(GroupBits(position.Of(side), anchor))&~position.Occupied;
            if (attacking && UInt128.PopCount(liberty)>(UInt128)((depth+1)/2)) return false;
            var state = (position, previous, anchor, attacking, depth);
            if (memo.TryGetValue(state, out bool known)) return known;
            if (!attacking)
            {
                bool? afterPass = Capture(position, position, anchor, true, depth-1);
                if (afterPass!=true) return afterPass is false ? memo[state] = false : null;
            }
            for (int pass = 0;pass<(attacking?1:2);pass++)
            {
                UInt128 moves = pass==0?liberty:TacticalBoardMask&~(position.Occupied|liberty);
                while (moves!=0)
                {
                    UInt128 p = Lowest(moves);moves^=p;
                    if (!Move(position, previous, attacking?attacker:side, p, out var next))continue;
                    bool? captured = Capture(next, position, anchor, !attacking, depth-1);
                    if (captured is null) return null;
                    if (captured.Value==attacking) return memo[state] = attacking;
                }
            }
            return memo[state] = !attacking;
        }

        var original = Load(cells);
        var prior = previous is null ? original : Load(previous);
        if (Move(original, prior, side, (UInt128)1 << baseline, out var played))
        {
            UInt128 all = original.Of(side);
            while (all!=0)
            {
                UInt128 seed = Lowest(all), stones = GroupBits(original.Of(side), seed);
                all^=stones;
                int stoneCount = (int)UInt128.PopCount(stones);
                if (largeOnly ? stoneCount is < 6 or > 8 : stoneCount != 2) continue;
                int anchor = (int)UInt128.TrailingZeroCount(seed);
                int second = (int)UInt128.TrailingZeroCount(stones^seed);
                int cornerDistance = Math.Min(Distance(anchor), Distance(second));
                for (UInt128 remainder = stones ^ seed ^ ((UInt128)1 << second);
                    cornerDistance > 3 && remainder != 0; remainder ^= Lowest(remainder))
                {
                    cornerDistance = Math.Min(cornerDistance, Distance((int)UInt128.TrailingZeroCount(remainder)));
                }
                if (cornerDistance > 3) continue;
                UInt128 liberty = Adjacent(stones)&~original.Occupied;
                if (UInt128.PopCount(liberty)!=3 || (liberty&((UInt128)1<<baseline))!=0)continue;
                if (Capture(played, original, seed, true, 5)!=true){if (cutoff)break;continue;}
                var repairs = new List<int>();
                while (liberty!=0)
                {
                    UInt128 point = Lowest(liberty);liberty^=point;
                    if (!Move(original, prior, side, point, out var candidate))continue;
                    if (Capture(candidate, original, seed, true, 7)==false)repairs.Add((int)UInt128.TrailingZeroCount(point));
                    if (cutoff)break;
                }
                if (!cutoff) result.UnionWith(repairs);
                if (cutoff)break;
            }
        }
        return cutoff ? [] : result.Order().ToArray();

        static int Distance(int p)
        {
            int x = p%9, y = p/9;
            return Math.Min(x, 8-x)+Math.Min(y, 8-y);
        }
    }
}
