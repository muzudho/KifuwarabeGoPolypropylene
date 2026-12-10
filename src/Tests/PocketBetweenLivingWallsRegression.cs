using System.Reflection;

namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal static class PocketBetweenLivingWallsRegression
{
    private const int Size = 19;

    // 手前の段から19段目へ並べた実戦の盤面。
    private const string BeforeP6 =
        "1011111120111222201" +
        "1112222222222021111" +
        "0111111111120122121" +
        "1010122222222221120" +
        "1111111112111222222" +
        "1010122222202000022" +
        "1111112221122220020" +
        "1010122222110120000" +
        "0101222222210122002" +
        "1011222222222112222" +
        "1112220202200220102" +
        "1211202222022202222" +
        "1212222222222120102" +
        "2222222002211112222" +
        "2011202222222122220" +
        "2222022222111102022" +
        "0122222222202222220" +
        "2122202211122111222" +
        "2221022110202002020";

    // 手前の段から19段目へ並べた実戦の盤面。
    private const string BeforeM14 =
        "1011111120111222201" +
        "1112222222222021111" +
        "0111111111120122121" +
        "1010122222222221120" +
        "1111111112111222222" +
        "1010122222202111120" +
        "1111112021122221121" +
        "1010122222110121111" +
        "0101202222210122110" +
        "1011222222222112222" +
        "1112220202200220102" +
        "1211202222022202222" +
        "1212222022222020002" +
        "2222022112000002222" +
        "2011202222222022020" +
        "2202021020000002122" +
        "0122220222202222220" +
        "2122202211122111222" +
        "2201022110202002020";

    // 白M6が二つの連をつないだ直後。
    private const string AfterM6 =
        "1011111122000222201" +
        "1112222222222021111" +
        "0111111111120122121" +
        "1010122222222221120" +
        "1111111112000222222" +
        "1010122222222000022" +
        "1111112221122220020" +
        "1010122222110120000" +
        "0101222222210122002" +
        "1011222222222112222" +
        "1112220202200220102" +
        "1211202222022202222" +
        "1212222222222120102" +
        "2222222002211112222" +
        "2011202222222122220" +
        "2222022222111102022" +
        "0122222222202222220" +
        "2122202211122111222" +
        "2221022110202002020";

    internal static void Run(Action<bool, string> check)
    {
        // KojiGo戦。P6には二眼を持つ白連が二つ、M14には外に眼のない白連も接する。
        var cases = new[] { (BeforeP6, 109, true), (AfterM6, 109, true), (BeforeM14, 258, false) };
        var boardCells = typeof(Board).GetField("cells", BindingFlags.Instance | BindingFlags.NonPublic)!;
        foreach (var (position, invasion, expected) in cases)
        {
            for (int symmetry = 0; symmetry < 8; symmetry++)
            {
                foreach (int color in new[] { 1, 2 })
                {
                    var board = new Board(Size);
                    var transformed = new int[Size * Size];
                    for (int point = 0; point < transformed.Length; point++)
                    {
                        int stone = position[point] - '0';
                        transformed[Transform(point, symmetry)] = color == 2 && stone != 0 ? 3 - stone : stone;
                    }
                    boardCells.SetValue(board, transformed);
                    string before = board.PositionKey;
                    check(board.IsFutilePocketInvasion(color, Transform(invasion, symmetry), requireLargePocket: true)
                        == expected, "multi-wall invasion proof across all orientations and colors");
                    check(board.PositionKey == before && board.MoveCount == 0, "multi-wall proof preserves the position");
                }
            }
        }
    }

    private static int Transform(int point, int symmetry)
    {
        int x = point % Size;
        int y = point / Size;
        if ((symmetry & 1) != 0) x = Size - 1 - x;
        if ((symmetry & 2) != 0) y = Size - 1 - y;
        if ((symmetry & 4) != 0) (x, y) = (y, x);
        return y * Size + x;
    }
}
