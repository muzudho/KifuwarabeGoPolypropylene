namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal static class FutilePocketInvasionRegression
{
    public static void Run(Action<bool, string> check)
    {
        // 記事「同じ四目でも、眼を確保するまでの手数が違う」の正方形と、外の眼なしの六目。
        foreach (int size in new[] { 7, 9, 19 })
        {
            int At(int x, int y) => y * size + x;
            var square = new[] { At(1, 1), At(2, 1), At(1, 2), At(2, 2) };
            foreach (int invader in new[] { 1, 2 })
            {
                var board = FillWall(size, 3 - invader, square.Append(At(size - 1, size - 1)), check);
                string before = board.PositionKey;
                int beforeCount = board.MoveCount;
                foreach (int point in square)
                    check(board.IsFutilePocketInvasion(invader, point), "square pocket first invasion can be cleared");
                check(board.PositionKey == before && board.MoveCount == beforeCount,
                    "pocket proof does not change the source");
                check(board.Generate(invader) is null && board.PositionKey == before
                    && board.MoveCount == beforeCount + 1, "move generation passes in a proven pocket");
                check(!board.LastGenerationTimedOut, "pocket regression completes in budget");
            }
        }

        // 使用者の幅一で曲がる九点の図。外の眼と、枝のない通路をそれぞれ確認する。
        foreach (int invader in new[] { 1, 2 })
        {
            const int size = 9;
            var path = Enumerable.Range(1, 7).Select(y => y * size + 3).Concat([67, 68]).ToArray();
            int outsideEye = size * size - 1;
            var walled = FillWall(size, 3 - invader, path.Append(outsideEye), check);
            check(path.All(p => walled.IsFutilePocketInvasion(invader, p)), "nine-point path with outside eye can be cleared");
            check(walled.Generate(invader) is null && !walled.LastGenerationTimedOut, "nine-point path is avoided");
            // 表で白の最少捕獲手数が最大6になる枝分かれ形。色を替えても同じ。
            var branch = new[] { 10, 19, 28, 37, 46, 55, 64, 73, 20 };
            var branchedPocket = FillWall(size, 3 - invader, branch.Append(outsideEye), check);
            check(branch.All(p => branchedPocket.IsFutilePocketInvasion(invader, p)), "branched nine-point pocket with outside eye can be cleared");
            check(branchedPocket.Generate(invader) is null && !branchedPocket.LastGenerationTimedOut, "nine-point branched pocket is avoided");
            var noEye = FillWall(size, 3 - invader, path, check);
            check(path.All(p => !noEye.IsFutilePocketInvasion(invader, p)), "outside eye required for long path");
            var square = new[] { 20, 21, 22, 29, 30, 31, 38, 39, 40 };
            var nonPath = FillWall(size, 3 - invader, square.Append(outsideEye), check);
            check(square.All(p => nonPath.IsFutilePocketInvasion(invader, p)), "a nine-point square with an outside eye can be cleared");
            check(nonPath.Generate(invader) is null && !nonPath.LastGenerationTimedOut, "nine-point square is avoided");
            var corner = new[] { 0, 9, 1, 10, 19, 11, 20, 29, 21 };
            var cornerWall = FillWall(size, 3 - invader, corner.Append(outsideEye), check);
            check(cornerWall.ProtectedTerritoryOwners()[20] == 0, "corner has no recognized territory owner");
            check(cornerWall.Generate(invader) is null && !cornerWall.LastGenerationTimedOut, "corner is avoided by the local proof");
            var uncertainCorner = FillWall(size, 3 - invader, corner, check);
            check(corner.All(p => !uncertainCorner.IsFutilePocketInvasion(invader, p)), "corner still needs an outside eye");
        }

        // 白の7着手を要する2×5の囲いと、向かい合う辺に触れる9路の形。
        foreach (int invader in new[] { 1, 2 })
        {
            foreach (int size in new[] { 9, 13, 19 })
            {
                var rectangle = Enumerable.Range(2, 5).SelectMany(y => new[] { y * size + 2, y * size + 3 }).ToArray();
                var wall = FillWall(size, 3 - invader, rectangle.Append(size * size - 1), check);
                check(rectangle.All(p => wall.IsFutilePocketInvasion(invader, p)), "ten-point rectangle can be cleared");
                check(wall.Generate(invader) is null && !wall.LastGenerationTimedOut, "ten-point rectangle is avoided");
                var noEye = FillWall(size, 3 - invader, rectangle, check);
                check(rectangle.All(p => !noEye.IsFutilePocketInvasion(invader, p)), "ten-point rectangle requires the outside eye");
            }
            var span = Enumerable.Range(0, 9).Append(9).ToArray();
            var edgeWall = FillWall(9, 3 - invader, span.Append(80), check);
            check(span.All(p => edgeWall.IsFutilePocketInvasion(invader, p)), "ten-point pocket across both edges can be cleared");
            var small = Enumerable.Range(1, 5).SelectMany(y => new[] { y * 8 + 1, y * 8 + 2 }).ToArray();
            var smallWall = FillWall(8, 3 - invader, small.Append(63), check);
            check(small.All(p => !smallWall.IsFutilePocketInvasion(invader, p)), "ten-point pocket on eight-line board stays outside the proof");
        }

        // 2×5に突起を足した囲い。付け根の黒D8には白8着手が必要になる。
        foreach (int invader in new[] { 1, 2 })
        {
            foreach (int size in new[] { 9, 13, 19 })
            {
                var branch = Enumerable.Range(1, 5).SelectMany(y => new[] { y * size + 2, y * size + 3 })
                    .Append(6 * size + 2).ToArray();
                var walled = FillWall(size, 3 - invader, branch.Append(size * size - 1), check);
                check(branch.All(p => walled.IsFutilePocketInvasion(invader, p)), "eleven-point branch can be cleared");
                check(walled.Generate(invader) is null && !walled.LastGenerationTimedOut, "eleven-point branch is avoided");
                var noEye = FillWall(size, 3 - invader, branch, check);
                check(branch.All(p => !noEye.IsFutilePocketInvasion(invader, p)), "eleven-point branch needs an outside eye");
            }

            const int limitSize = 9;
            var limitedShape = Enumerable.Range(1, 5).SelectMany(y => new[] { y * limitSize + 2, y * limitSize + 3 })
                .Append(6 * limitSize + 2).ToArray();
            var limited = FillWall(limitSize, 3 - invader, limitedShape.Append(80), check, enforceLimit: true);
            while (limited.MoveCount < Board.MoveLimit - 16)
                limited.Play(3 - invader, null);
            check(limited.IsFutilePocketInvasion(invader, 5 * limitSize + 2), "sixteen plies suffice for the eleven-point branch");
            limited.Play(3 - invader, null);
            check(!limited.IsFutilePocketInvasion(invader, 5 * limitSize + 2), "fifteen plies leave the eleven-point branch unresolved");
        }

        // 13路の検証棋譜でF7への侵入を取るには守備側が9手必要。
        var nineDefenseShape = new (int X, int Y)[]
        {
            (5, 7), (3, 6), (4, 6), (5, 6), (6, 6), (3, 5),
            (4, 5), (5, 5), (3, 4), (4, 4), (3, 3), (4, 3),
        };
        foreach (int invader in new[] { 1, 2 })
        {
            foreach (int size in new[] { 9, 13, 19 })
            {
                var pocket = nineDefenseShape.Select(point => point.Y * size + point.X).ToArray();
                var wall = FillWall(size, 3 - invader, pocket.Append(size * size - 1), check);
                check(pocket.All(point => wall.IsFutilePocketInvasion(invader, point)), "twelve-point pocket can be cleared");
                check(wall.Generate(invader) is null && !wall.LastGenerationTimedOut, "twelve-point pocket is avoided");
                var noEye = FillWall(size, 3 - invader, pocket, check);
                check(pocket.All(point => !noEye.IsFutilePocketInvasion(invader, point)), "twelve-point pocket requires the outside eye");
            }

            const int limitSize = 9;
            int invasion = 6 * limitSize + 5;
            var limited = FillWall(limitSize, 3 - invader,
                nineDefenseShape.Select(point => point.Y * limitSize + point.X).Append(limitSize * limitSize - 1),
                check, enforceLimit: true);
            while (limited.MoveCount < Board.MoveLimit - 18)
                limited.Play(3 - invader, null);
            check(limited.IsFutilePocketInvasion(invader, invasion), "eighteen plies suffice for the twelve-point pocket");
            limited.Play(3 - invader, null);
            check(!limited.IsFutilePocketInvasion(invader, invasion), "seventeen plies leave the twelve-point pocket unresolved");
        }

        // 9路の実戦でJ3へ打ち込んだ13点の囲いを右下に置く。
        var thirteenPointShape = new (int FromRight, int Y)[]
        {
            (2, 0), (1, 0), (0, 0), (0, 1), (1, 2), (0, 2), (3, 3),
            (2, 3), (1, 3), (0, 3), (2, 4), (2, 5), (1, 5),
        };
        foreach (int invader in new[] { 1, 2 })
        {
            foreach (int size in new[] { 9, 13, 19 })
            {
                var pocket = thirteenPointShape.Select(p => p.Y * size + size - 1 - p.FromRight).ToArray();
                var wall = FillWall(size, 3 - invader, pocket.Append(size * size - 1), check);
                check(pocket.All(point => wall.IsFutilePocketInvasion(invader, point)), "thirteen-point edge pocket can be cleared");
                check(wall.Generate(invader) is null && !wall.LastGenerationTimedOut, "thirteen-point edge pocket is avoided");
                var noEye = FillWall(size, 3 - invader, pocket, check);
                check(pocket.All(point => !noEye.IsFutilePocketInvasion(invader, point)), "thirteen-point pocket requires the outside eye");
            }
        }

        // F6への侵入を取るのに守備側が10手を要する14点形。
        var fourteenPointShape = new (int X, int Y)[]
        {
            (3, 3), (4, 3), (3, 4), (4, 4), (5, 4), (3, 5), (4, 5),
            (5, 5), (6, 5), (3, 6), (4, 6), (5, 6), (3, 7), (4, 7),
        };
        foreach (int invader in new[] { 1, 2 })
        {
            foreach (int size in new[] { 9, 13, 19 })
            {
                var pocket = fourteenPointShape.Select(p => p.Y * size + p.X).ToArray();
                var wall = FillWall(size, 3 - invader, pocket.Append(size * size - 1), check);
                check(pocket.All(point => wall.IsFutilePocketInvasion(invader, point)), "fourteen-point pocket can be cleared");
                check(wall.Generate(invader) is null && !wall.LastGenerationTimedOut, "fourteen-point pocket is avoided");
                var noEye = FillWall(size, 3 - invader, pocket, check);
                check(pocket.All(point => !noEye.IsFutilePocketInvasion(invader, point)), "fourteen-point pocket requires an outside eye");
            }

            const int limitSize = 9;
            int invasion = 5 * limitSize + 5;
            var limited = FillWall(limitSize, 3 - invader,
                fourteenPointShape.Select(p => p.Y * limitSize + p.X).Append(limitSize * limitSize - 1),
                check, enforceLimit: true);
            while (limited.MoveCount < Board.MoveLimit - 20)
                limited.Play(3 - invader, null);
            check(limited.IsFutilePocketInvasion(invader, invasion), "twenty plies suffice for the fourteen-point pocket");
            limited.Play(3 - invader, null);
            check(!limited.IsFutilePocketInvasion(invader, invasion), "nineteen plies leave the fourteen-point pocket unresolved");
        }

        const int eight = 8;
        var six = new[] { 9, 10, 17, 18, 19, 26 };
        var nakade = FillWall(eight, 2, six, check);
        check(!nakade.IsFutilePocketInvasion(1, 18), "no outside eye: nakade is not rejected");

        var open = new Board(9);
        check(!open.IsFutilePocketInvasion(1, 40), "unbounded open space stays eligible");
    }

    private static Board FillWall(int size, int color, IEnumerable<int> holes, Action<bool, string> check, bool enforceLimit = false)
    {
        var empty = holes.ToHashSet();
        var board = new Board(size) { EnforceResearchMoveLimit = enforceLimit };
        for (int point = 0; point < size * size; point++)
            if (!empty.Contains(point)) check(board.Play(color, point), "pocket wall setup is legal");
        return board;
    }
}
