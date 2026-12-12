using System.Diagnostics;
using System.Numerics;

namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed partial class Board
{
    // 同じ生きた壁に囲まれた二領域を、相手がどちらに応じても取れるか調べる。
    // 二パス後の参考値専用。原盤、公式結果、通常の得点計算は変更しない。
    internal EnclosureScoreHypothesis? ResearchReviewJointEnclosedScore(double komi, TimeSpan budget)
    {
        if (Size != 9 || ConsecutivePasses < 2 || budget <= TimeSpan.Zero)
            return null;

        var clock = Stopwatch.StartNew();
        UInt128 black = 0;
        UInt128 white = 0;
        for (int i = 0; i < cells.Length; i++)
        {
            UInt128 point = UInt128.One << i;
            if (cells[i] == 1) black |= point;
            if (cells[i] == 2) white |= point;
        }
        UInt128 empty = BitBoard.Mask & ~(black | white);
        for (int color = 1; color <= 2; color++)
        {
            var (own, opponent) = color == 1 ? (black, white) : (white, black);
            var root = new Position(own, opponent, 0, 0, false, 0);
            UInt128 uncheckedWalls = own;
            while (uncheckedWalls != 0 && clock.Elapsed < budget)
            {
                UInt128 wall = BitBoard.Connected(own, BitBoard.Lowest(uncheckedWalls));
                uncheckedWalls &= ~wall;
                UInt128 rim = BitBoard.Neighbors(wall);
                UInt128 eyes = 0;
                for (UInt128 points = rim & empty; points != 0; points &= points - 1)
                {
                    UInt128 point = BitBoard.Lowest(points);
                    if ((BitBoard.Neighbors(point) & ~wall) == 0) eyes |= point;
                }
                if (BitBoard.Count(eyes) < 2) continue;

                UInt128 regions = 0;
                UInt128 targets = 0;
                UInt128 uncheckedInvaders = opponent;
                int selected = 0;
                while (uncheckedInvaders != 0)
                {
                    UInt128 region = BitBoard.Connected(BitBoard.Mask & ~wall, BitBoard.Lowest(uncheckedInvaders));
                    UInt128 stones = region & opponent;
                    uncheckedInvaders &= ~region;
                    UInt128 liberties = BitBoard.Neighbors(stones) & empty;
                    if (liberties == 0 || BitBoard.Count(liberties) > 2 || (liberties & ~rim) != 0)
                        continue;

                    regions |= region;
                    targets |= stones;
                    selected++;
                }

                if (selected != 2 || BitBoard.Count(regions & empty) > 12
                    || BitBoard.Count(eyes & ~regions) < 2 || clock.Elapsed >= budget) continue;

                const int attackingPlies = 7;
                const int defendingPlies = 8;
                const int maxNodes = 12_000;
                var reader = new JointCapture(root, targets, wall, budget - clock.Elapsed, maxNodes);
                if (reader.Read(root, true, attackingPlies, targets) != true
                    || reader.Read(root, false, defendingPlies, targets) != true
                    || clock.Elapsed >= budget) continue;

                int[] captured = ToPoints(targets);
                var hypothetical = AdjudicationCopy();
                foreach (int point in captured) hypothetical.cells[point] = 0;
                if (color == 1) hypothetical.BlackPrisoners += captured.Length;
                else hypothetical.WhitePrisoners += captured.Length;
                return new(hypothetical.ScoreTerritory(komi).Difference,
                    [new(3 - color, captured, ToPoints(regions), ToPoints(eyes & ~regions)) { MaxCapturingMoves = 4 }]);
            }
        }
        return null;

        static int[] ToPoints(UInt128 points) => Enumerable.Range(0, 81)
            .Where(i => (points & (UInt128.One << i)) != 0).ToArray();
    }

    private readonly record struct Position(
        UInt128 Black, UInt128 White, UInt128 PreviousBlack, UInt128 PreviousWhite,
        bool HasPrevious, int Passes
    )
    {
        public bool TryPlay(bool blackToPlay, UInt128 point, out Position next)
        {
            UInt128 black = Black;
            UInt128 white = White;
            if (point != 0)
            {
                if (((black | white) & point) != 0)
                {
                    next = default;
                    return false;
                }

                UInt128 own = (blackToPlay ? black : white) | point;
                UInt128 opponent = blackToPlay ? white : black;
                UInt128 touched = BitBoard.Neighbors(point) & opponent;
                while (touched != 0)
                {
                    UInt128 group = BitBoard.Connected(opponent, BitBoard.Lowest(touched));
                    if ((BitBoard.Neighbors(group) & ~(own | opponent)) == 0)
                        opponent ^= group;
                    touched &= ~group;
                }

                UInt128 ownGroup = BitBoard.Connected(own, point);
                if ((BitBoard.Neighbors(ownGroup) & ~(own | opponent)) == 0)
                {
                    next = default;
                    return false;
                }

                (black, white) = blackToPlay ? (own, opponent) : (opponent, own);
                if (HasPrevious && black == PreviousBlack && white == PreviousWhite)
                {
                    next = default;
                    return false;
                }
            }

            next = new(black, white, Black, White, true, point == 0 ? Passes + 1 : 0);
            return true;
        }
    }

    private static class BitBoard
    {
        public static readonly UInt128 Mask = ((UInt128)1 << 81) - 1;
        private static readonly UInt128 LeftFile = BuildLeftFile();
        private static readonly UInt128 RightFile = LeftFile << 8;

        public static UInt128 Lowest(UInt128 points) => points & unchecked(~points + 1);

        public static UInt128 Neighbors(UInt128 points)
        {
            UInt128 left = (points & ~LeftFile) >> 1;
            UInt128 right = (points & ~RightFile) << 1;
            return (left | right | (points << 9) | (points >> 9)) & Mask;
        }

        public static UInt128 Connected(UInt128 space, UInt128 seed)
        {
            UInt128 points = seed;
            while (true)
            {
                UInt128 expanded = points | (Neighbors(points) & space);
                if (expanded == points)
                    return points;
                points = expanded;
            }
        }

        public static int Count(UInt128 points) =>
            BitOperations.PopCount(unchecked((ulong)points)) + BitOperations.PopCount((ulong)(points >> 64));

        private static UInt128 BuildLeftFile()
        {
            UInt128 points = 0;
            for (int row = 0; row < 9; row++)
                points |= (UInt128)1 << (9 * row);
            return points;
        }
    }

    private sealed class JointCapture
    {
        private readonly UInt128 wall;
        private readonly UInt128 anchor;
        private readonly UInt128 relevant;
        private readonly long deadline;
        private readonly int nodeLimit;
        private readonly Dictionary<(Position Position, bool Black, int Depth, UInt128 Targets), bool> cache = new();

        public int Nodes { get; private set; }

        public JointCapture(Position root, UInt128 targets, UInt128 certifiedWall, TimeSpan budget, int nodeLimit)
        {
            this.nodeLimit = nodeLimit;
            deadline = Stopwatch.GetTimestamp() + (long)(budget.TotalSeconds * Stopwatch.Frequency);

            wall = certifiedWall;
            anchor = BitBoard.Lowest(wall);

            // 生きた壁を境に分かれた領域のうち、対象を含む領域だけを読む。
            // 他領域の着手は、対象領域の盤面が変わらない応手としてパスで代表させる。
            UInt128 uncheckedTargets = targets;
            while (uncheckedTargets != 0)
            {
                UInt128 region = BitBoard.Connected(BitBoard.Mask & ~wall, BitBoard.Lowest(uncheckedTargets));
                relevant |= region;
                uncheckedTargets &= ~region;
            }


        }

        public bool? Read(Position position, bool blackToPlay, int depth, UInt128 targets)
        {
            targets &= position.White;
            if (targets == 0)
                return true;
            if (depth == 0 || position.Passes == 2 || (wall & position.Black) != wall)
                return false;

            var key = (position, blackToPlay, depth, targets);
            if (cache.TryGetValue(key, out bool known))
                return known;
            if (++Nodes > nodeLimit || Stopwatch.GetTimestamp() >= deadline)
                return null;

            UInt128 targetGroups = 0;
            UInt128 ungrouped = targets;
            while (ungrouped != 0)
            {
                UInt128 group = BitBoard.Connected(position.White, BitBoard.Lowest(ungrouped));
                targetGroups |= group;
                ungrouped &= ~group;
            }
            UInt128 empty = BitBoard.Mask & ~(position.Black | position.White);
            UInt128 liberties = BitBoard.Neighbors(targetGroups) & empty;

            Span<UInt128> moves = stackalloc UInt128[82];
            int count;
            if (blackToPlay)
            {
                UInt128 connectedWall = BitBoard.Connected(position.Black, anchor);
                UInt128 adjacentToWall = liberties & BitBoard.Neighbors(connectedWall);
                count = WritePoints(adjacentToWall, moves);
                PrioritizeCaptures(moves[..count], targetGroups);

                // 囲いにつながらない手も、対象の残りを一手で取れる場合だけ読む。
                // 合法手の再生で確認し、コウや自殺手を捕獲に数えない。
                UInt128 detached = liberties & ~adjacentToWall;
                while (detached != 0)
                {
                    UInt128 point = BitBoard.Lowest(detached);
                    if (position.TryPlay(true, point, out Position captured) && (captured.White & targets) == 0
                        && !CreatesKo(position, captured, true, point))
                        return true;
                    detached ^= point;
                }
            }
            else
            {
                count = WritePoints(liberties, moves);
                count += WritePoints(empty & relevant & ~liberties, moves[count..]);
                moves[count++] = 0;
            }

            bool uncertain = false;
            foreach (UInt128 move in moves[..count])
            {
                if (!position.TryPlay(blackToPlay, move, out Position next))
                    continue;

                // 終局後の確認ではコウの取り返し方が対局中と異なる。
                if (CreatesKo(position, next, blackToPlay, move))
                {
                    if (!blackToPlay)
                        uncertain = true;
                    continue;
                }
                bool? result = Read(next, !blackToPlay, depth - 1, targets);
                if (!result.HasValue)
                {
                    uncertain = true;
                    if (Nodes >= nodeLimit || Stopwatch.GetTimestamp() >= deadline)
                        return null;
                }
                else if (result.Value == blackToPlay)
                {
                    cache[key] = result.Value;
                    return result;
                }
            }

            if (uncertain)
                return null;
            bool answer = !blackToPlay;
            cache[key] = answer;
            return answer;
        }

        private static bool CreatesKo(Position before, Position after, bool blackToPlay, UInt128 move)
        {
            if (move == 0)
                return false;
            UInt128 captured = blackToPlay ? before.White & ~after.White : before.Black & ~after.Black;
            if (captured == 0 || (captured & (captured - 1)) != 0)
                return false;
            UInt128 own = blackToPlay ? after.Black : after.White;
            if ((BitBoard.Neighbors(move) & own) != 0)
                return false;
            UInt128 empty = BitBoard.Mask & ~(after.Black | after.White);
            return (BitBoard.Neighbors(move) & empty) == captured;
        }

        private static int WritePoints(UInt128 points, Span<UInt128> destination)
        {
            int count = 0;
            while (points != 0)
            {
                UInt128 point = BitBoard.Lowest(points);
                destination[count++] = point;
                points ^= point;
            }
            return count;
        }

        private static void PrioritizeCaptures(Span<UInt128> moves, UInt128 targets)
        {
            // Stable ordering keeps the Python and C# searches comparable.
            for (int i = 1; i < moves.Length; i++)
            {
                UInt128 move = moves[i];
                int adjacency = BitBoard.Count(BitBoard.Neighbors(move) & targets);
                int index = i;
                while (index > 0 && BitBoard.Count(BitBoard.Neighbors(moves[index - 1]) & targets) < adjacency)
                {
                    moves[index] = moves[index - 1];
                    index--;
                }
                moves[index] = move;
            }
        }
    }
}
