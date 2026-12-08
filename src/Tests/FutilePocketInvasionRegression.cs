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

        const int eight = 8;
        var six = new[] { 9, 10, 17, 18, 19, 26 };
        var nakade = FillWall(eight, 2, six, check);
        check(!nakade.IsFutilePocketInvasion(1, 18), "no outside eye: nakade is not rejected");

        var open = new Board(9);
        check(!open.IsFutilePocketInvasion(1, 40), "unbounded open space stays eligible");
    }

    private static Board FillWall(int size, int color, IEnumerable<int> holes, Action<bool, string> check)
    {
        var empty = holes.ToHashSet();
        var board = new Board(size) { EnforceResearchMoveLimit = false };
        for (int point = 0; point < size * size; point++)
            if (!empty.Contains(point)) check(board.Play(color, point), "pocket wall setup is legal");
        return board;
    }
}
