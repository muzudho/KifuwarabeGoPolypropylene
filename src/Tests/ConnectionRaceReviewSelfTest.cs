namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal static class ConnectionRaceReviewSelfTest
{
    internal static void Run(Action<bool, string> check)
    {
        // MayoiGo 戦の終局図。黒P5が連絡、白K2が外からの呼吸点詰め、白R2が取り返し。
        string[] rows =
        [
            "o..xxoxxxxxo.ooooxo",
            "oooxoooxooxooooxxxo",
            "oxoxxoxxoxxxo.xxoo.",
            "oxoxoooxooxooooxxoo",
            "oxxxxoxxxoxxoxxoxx.",
            "x.xo.oooxooxxx.oxoo",
            ".xxxooxxxxo.x.xooxx",
            "ooooxoooooxxooxxxx.",
            "xxx.xxo.xx.x.xooox.",
            "ooxxoxoooxx.xxxooxx",
            ".xoxo.xxox.xoxoooox",
            "oxoxxxoxx.xxoxxxo..",
            ".xox.xoooox..xooooo",
            "oxoxxoxxxxxoooxxxoo",
            "x.oxoooooooxox.oxxo",
            ".ooxxooo.oxxxxxooxo",
            "xxxooooooooooxoooxx",
            "xooxxoxoo.xxoxxo.xx",
            ".x.oxxxxxxxxxxooooo"
        ];
        var board = new Board(19) { EnforceResearchMoveLimit = false };
        for (int row = 0; row < rows.Length; row++)
        for (int column = 0; column < 19; column++)
        {
            char stone = rows[row][column];
            if (stone != '.')
                check(board.Play(stone == 'x' ? 1 : 2, (18 - row) * 19 + column), "connection race setup");
        }
        check(board.Play(1, null) && board.Play(2, null), "connection race virtual end");
        string before = board.PositionKey;
        var budget = TimeSpan.FromSeconds(1);
        var normal = board.ReviewFinalScore(6.5, AdjudicationRules.Japanese, budget);
        var research = board.ResearchReviewConnectionRaces(normal, AdjudicationRules.Japanese, budget);
        check(research.BoundedConnectionRaces is [{ AttackingColor: 1, AttackerStones.Length: 10,
            DefenderStones.Length: 12, Connection: 90, DefenseFirstPoint: 28, CountercapturePoint: 35,
            CountercapturedStones.Length: 36 }], "connection race reproduces P5, K2 and R2");
        check(research.BoundedConnectionRaces?.Single().ImmediateCaptureOfDefense is { Point: 65, Stones.Length: 27 },
            "connection race reports J4 capturing the K2 group");
        check(research with { BoundedConnectionRaces = null } == normal && board.PositionKey == before,
            "connection race leaves the score and board untouched");
        check(board.ResearchReviewConnectionRaces(normal, AdjudicationRules.Japanese, TimeSpan.Zero) == normal,
            "connection race honors an exhausted budget");
        var chinese = board.ReviewFinalScore(6.5, AdjudicationRules.Chinese, budget);
        check(board.ResearchReviewConnectionRaces(chinese, AdjudicationRules.Chinese, budget) == chinese,
            "connection race stays within Japanese research");
    }
}
