namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         ［戦術］二眼を完成させる手と、大きな連を取る手の順序を検査する。
///         実戦３局を、盤の８方向と両色で再現する。
///     </pre>
/// </summary>
internal static class EyeCaptureOrderSelfTest
{
    internal static void Run(Action<bool, string> check)
    {
        // 第1715217局 白A2とJ6の両方で短い取りを逃す。白A7を優先する。
        Verify(check, "1715217",
            [
                29, 50, 33, 32, 47, 42, 39, 22, 57, 67, 21, 13,
                24, 58, 23, 31, 60, 43, 51, 65, 59, 49, 16, 11,
                10, 19, 37, 20, 30, 55, 12, 3, 40, 41, 28, 4,
                70, 52, 61, 68, 46, 27, 48, 34, 25, 26, 66, 75,
                14, 17, 0, 2, 5, 56, 6, 35, 7, 8, 9, 1,
                36, 18, 73, 74, -1
            ],
            54, 4, [66, 57, 48, 47, 39, 46, 40, 30, 37, 29, 21, 36, 28, 12],
            [9, 53], 54);
        // 第1715374局 黒J2の二眼からなら、白18石を取る準備のJ3が残る。
        Verify(check, "1715374",
            [
                40, 29, 47, 33, 22, 51, 37, 59, 28, 20, 15, 23,
                14, 24, 25, 38, 10, 21, 31, 42, 39, 56, 55, 58,
                57, 65, 66, 19, 18, 12, 4, 34, 78, 60, 16, 49,
                48, 41, 70, 61, 79, 64, 63, 73, 35, 67, 75, 69,
                76, 45, 44, 46, 77, 54, 3, 62, 27, 53, 43, 72,
                9, 8, 7, 36, 11, 71, 32, 80, 68, 74, 13, 1,
                2, -1
            ],
            26, 4, [80, 71, 62, 61, 53, 60, 59, 69, 51, 58, 42, 67, 49, 41, 33, 34, 24, 23],
            [0, 30], null);
        // 第1715178局 白D1で先に二眼を作っても、白C9から黒13石を取れる。
        Verify(check, "1715178",
            [
                29, 22, 33, 39, 51, 38, 57, 56, 41, 58, 59, 20,
                30, 31, 21, 12, 28, 11, 48, 47, 49, 65, 19, 14,
                24, 40, 50, 66, 67, 10, 15, 5, 32, 75, 64, 23,
                55, 46, 16, 6, 37, 76, 34, 7, 43, 17, 0, 9,
                35, 77, 26, 68, 8, 69, 17, 1, 58, 61, 36, 53,
                79, 52, 45, 44, 18, 73, 54, 60, 70, 71, 63
            ],
            74, 4, [63, 64, 54, 55, 45, 36, 37, 28, 29, 19, 30, 18, 21],
            [], null);
    }

    private static void Verify(Action<bool, string> check, string game, int[] moves, int attackPoint,
        int plies, int[] target, int[] deferredEyes, int? earlyCapture)
    {
        foreach (int symmetry in Enumerable.Range(0, 8))
        foreach (int initialColor in new[] { 1, 2 })
        {
            int Transform(int point)
            {
                int x = point % 9, y = point / 9;
                if (symmetry >= 4) x = 8 - x;
                for (int i = 0; i < symmetry % 4; i++) (x, y) = (8 - y, x);
                return x + 9 * y;
            }

            var board = new Board(9);
            int color = initialColor;
            foreach (int move in moves)
            {
                check(board.Play(color, move < 0 ? null : Transform(move)), $"{game} legal recorded move");
                color = 3 - color;
            }

            var eyeMoves = board.FindTwoEyeCompletingMoves(color);
            check(eyeMoves.Count > 0 && deferredEyes.Select(Transform).All(eyeMoves.Contains), $"{game} eye candidates");
            var targets = new Dictionary<int, (int[] Stones, int Plies)>
            {
                [Transform(attackPoint)] = (target.Select(Transform).ToArray(), plies),
            };
            string position = board.PositionKey;
            var result = board.CompareEyeAndCaptureOrder(color, eyeMoves, targets, TimeSpan.FromSeconds(1));
            check(result.DeferredEyes.SetEquals(deferredEyes.Select(Transform)), $"{game} eye moves that delay capture");
            check(result.EarlyCapture == (earlyCapture is int point ? Transform(point) : null), $"{game} urgent attack");
            var expired = board.CompareEyeAndCaptureOrder(color, eyeMoves, targets, TimeSpan.Zero);
            check(expired.DeferredEyes.Count == 0 && expired.EarlyCapture is null, $"{game} exhausted budget preserves default order");
            check(board.PositionKey == position && board.MoveCount == moves.Length, $"{game} reader preserves original board");
        }
    }
}
