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

        // 第1713650局。黒G9だけが外壁から離れ、白G8を挟む。色と向きを変えて検査する。
        int?[] history = [
            40, 29, 59, 33, 22, 47, 15, 57, 11, 20, 10, 23,
            14, 24, 31, 58, 16, 39, 50, 42, 36, 51, 60, 70,
            61, 25, 67, 37, 27, 12, 21, null, 46, 56, 55, 49,
            64, null, 65, 13, 28, 38, 66, 19, 9, 52, 53, 69,
            41, 68, 71, 3, 2, 72, 73, 18, 45, 0, 4, 8,
            17, 77, 76, 79, 62, 26, 32, 35, 44, 12, 3, 6,
            7, null, 13, null, 63, null, 80, null, 43, null, 30, null,
            34, null, 1, null, 5, null, 48, 38, 47, 29, 20, null,
            37, null, 39, null, 78];
        foreach (int invader in new[] { 1, 2 })
        {
            for (int symmetry = 0; symmetry < 8; symmetry++)
            {
                int Map(int p)
                {
                    int x = p % 9, y = p / 9;
                    if ((symmetry & 1) != 0) (x, y) = (y, x);
                    if ((symmetry & 2) != 0) x = 8 - x;
                    if ((symmetry & 4) != 0) y = 8 - y;
                    return 9 * y + x;
                }
                var end = new Board(9) { EnableResearchContinuation = true };
                for (int i = 0; i < history.Length; i++)
                    check(end.Play(i % 2 == 0 ? 3 - invader : invader, history[i] is int p ? Map(p) : null),
                        "1713650 legal replay");
                string key = end.PositionKey;
                check(end.IsFutilePocketInvasion(invader, Map(69), requireLargePocket: true), "1713650 G8");
                check(end.PositionKey == key && end.MoveCount == 101, "1713650 read preserves board");
                check(end.Generate(invader) is null && !end.LastGenerationTimedOut, "1713650 prefer pass");
            }

            // A9の相手石をB9で取れる。A8からも呼吸できる局面で、先にA8を味方が占める。
            var capture = FillWall(9, 3 - invader, new[] { 0, 8, 63, 64, 73 }, check);
            check(capture.Play(invader, 63), "A8 atari");
            check(!capture.IsFutilePocketInvasion(invader, 73), "B9 countercapture remains eligible");
            check(capture.Play(invader, 73), "B9 is legal");

            // 外に一眼しかないときは中手の可能性を残す。
            var uncertain = FillWall(9, 3 - invader, new[] { 68, 69, 70, 77, 79, 0 }, check);
            check(!uncertain.IsFutilePocketInvasion(invader, 69), "single outside eye and detached stone");
        }

        // 直前のパスの有無を問わず、二眼のある同じ壁に四呼吸点すべてが接するか調べる。
        foreach (int attacker in new[] { 1, 2 })
        {
            int owner = 3 - attacker;
            int[] cross = [40, 31, 39, 41, 49];
            var closed = FillWall(9, owner, cross.Concat([0, 80]), check);
            check(closed.Play(attacker, 40), "single invader at E5");
            check(closed.FillsTrappedChain(attacker, 41), "no preceding pass");
            check(closed.Play(owner, null), "opponent passes");
            string start = closed.PositionKey;
            foreach (int liberty in cross.Skip(1))
                check(closed.FillsTrappedChain(attacker, liberty), "four sealed liberties");
            check(!closed.FillsTrappedChain(attacker, 40)
                && !closed.FillsTrappedChain(attacker, 0)
                && !closed.FillsTrappedChain(attacker, -1), "exclude occupied, outside and invalid points");
            check(closed.Generate(attacker) is null && !closed.LastGenerationTimedOut
                && closed.ConsecutivePasses == 2 && closed.PositionKey == start, "end instead of filling trapped liberties");

            // 外に一眼しかない壁、C5へ伸びる余地がある壁では、この判定で除外しない。
            foreach (int[] extra in new int[][] { [0], [0, 80, 38] })
            {
                var control = FillWall(9, owner, cross.Concat(extra), check);
                check(control.Play(attacker, 40) && control.Play(owner, null), "control after pass");
                check(!control.FillsTrappedChain(attacker, 39), "unproven wall or open path");
            }
        }

        // CGOS第1713768局。白G4で閉じた袋の黒二石にE3を足さない。
        foreach (bool reverse in new[] { false, true })
        {
            var actual = new Board(9);
            string[] prefix = "C4 E4 G4 E6 C6 D4 G6 D3 F7 E7 F3 C3 E3 C8 C7 D8 G5 F8 D5 E5 G7 B4 C5 D2 B5 B3 H7 G1 G3 H2 E2 E1 B7 H8 B8 B9 G8 G9 B2 H3 H4 J3 C2 D1 G2 F1 A1 C1 J1 H1 A2 A3 J4 F2 A5 A8 A6 C9 E9 E8 J6 H5 A4 H9 J5 J8 H6 J7 A7 F9 A9 F5 A8 D9 F4 D7 PASS F6 PASS D6 PASS B1 PASS J2 PASS B6 C5 C6 B7 B8 B5 A6 A5 A7 PASS C7 PASS A4 PASS C4 PASS D5 PASS H5 G3 G5 F3 G4".Split(' ');
            for (int i = 0; i < prefix.Length; i++)
            {
                string vertex = prefix[i];
                int? move = vertex == "PASS" ? null : "ABCDEFGHJ".IndexOf(vertex[0]) + 9 * (vertex[1] - '1');
                int color = i % 2 + 1;
                check(actual.Play(reverse ? 3 - color : color, move), "1713768 replay");
            }

            int invader = reverse ? 2 : 1;
            string before = actual.PositionKey;
            check(actual.ConsecutivePasses == 0 && actual.FillsTrappedChain(invader, 22)
                && actual.PositionKey == before, "1713768 detect E3 before pass without mutation");
            check(actual.Generate(invader) is null && !actual.LastGenerationTimedOut
                && actual.ConsecutivePasses == 1 && actual.PositionKey == before, "1713768 avoid E3");
        }

        // 第1713838局。侵入点だけでなく、別の一石を含めた区画全体を八方向で照合する。
        foreach (int invader in new[] { 1, 2 })
        for (int symmetry = 0; symmetry < 8; symmetry++)
        {
            int Transform(int p)
            {
                int x = p % 9, y = p / 9;
                if ((symmetry & 1) != 0) x = 8 - x;
                if ((symmetry & 2) != 0) y = 8 - y;
                return (symmetry & 4) == 0 ? x + 9 * y : y + 9 * x;
            }
            int[] pocket = [5, 7, 8, 14, 15, 16, 17, 24, 25, 33];
            var sample = FillWall(9, 3 - invader, pocket.Concat(new[] { 10, 37 }).Select(Transform), check);
            string before = sample.PositionKey;
            check(pocket.All(p => sample.IsFutilePocketInvasion(invader, Transform(p))), "1713838 all ten entries");
            check(sample.PositionKey == before, "1713838 no mutation");
            var decision = sample.ResearchClone();
            check(decision.Generate(invader) is null && !decision.LastGenerationTimedOut,
                "1713838 pass rather than enter a corner with no living shape");
            var changed = FillWall(9, 3 - invader, pocket.Where(p => p != 33)
                .Concat(new[] { 10, 37, 26 }).Select(Transform), check);
            check(!changed.IsFutilePocketInvasion(invader, Transform(17)), "1713838 same area, different outline");
            var control = FillWall(9, 3 - invader, pocket.Append(10).Select(Transform), check);
            check(!control.IsFutilePocketInvasion(invader, Transform(17)), "1713838 needs two outside eyes");
            var wider = FillWall(9, 3 - invader, pocket.Concat(new[] { 10, 37, 26 }).Select(Transform), check);
            check(!wider.IsFutilePocketInvasion(invader, Transform(17)), "1713838 different outline");
        }


        // 第1713969局の黒H4。区画と無関係な白四子は別連のまま残る。
        string[] outsideWallReplay = "C4 E5 G4 E3 C6 G6 D7 H5 D3 E2 F4 E4 E6 B1 F7 G7 C5 G8 C3 D9 C7 E8 B8 F6 E7 B9 D5 C9 B3 F8 C8 B2 D2 D1 B5 A2 F1 E1 A3 D8 A4 A8 J7 A7 J6 J5 J9 C2 A5 A9 A6 B7 H8 H7 J8 H6 D4 B6 PASS F2 G1 G2 H1 H2 H4 F5 H3 J3 J4 G3 J2 F3 PASS H9 J8 H8 J3 J7 PASS J9 PASS G5 PASS J1 J3 J2".Split(' ');
        foreach (bool reverse in new[] { false, true })
        foreach (int symmetry in Enumerable.Range(0, 8))
        {
            int Transform(int point)
            {
                int x = point % 9, y = point / 9;
                if ((symmetry & 1) != 0) x = 8 - x;
                if ((symmetry & 2) != 0) y = 8 - y;
                if ((symmetry & 4) != 0) (x, y) = (y, x);
                return x + 9 * y;
            }

            var board = new Board(9);
            for (int i = 0; i < outsideWallReplay.Length; i++)
            {
                string vertex = outsideWallReplay[i];
                int? move = vertex == "PASS" ? null
                    : Transform("ABCDEFGHJ".IndexOf(vertex[0]) + 9 * (vertex[1] - '1'));
                int side = i % 2 + 1;
                check(board.Play(reverse ? 3 - side : side, move), "1713969 replay");
            }

            int invader = reverse ? 2 : 1;
            int h4 = Transform(34);
            string position = board.PositionKey;
            check(board.FillsTrappedChain(invader, h4) && board.PositionKey == position,
                "1713969 unrelated opponent chain is outside the pocket");
            check(board.Generate(invader) != h4 && !board.LastGenerationTimedOut,
                "1713969 avoid filling the trapped space");
        }

        // 区画の全点が主な壁に接していても、別の連が境界を共有するときは見送る。
        foreach (int invader in new[] { 1, 2 })
        {
            int owner = 3 - invader;
            var sharedBoundary = FillWall(9, owner, [0, 1, 9, 10, 11, 20, 70, 71, 72, 8], check);
            check(sharedBoundary.Play(owner, 0) && sharedBoundary.Play(invader, 9)
                && sharedBoundary.Play(invader, 70), "separate chain shares pocket boundary");
            check(!sharedBoundary.FillsTrappedChain(invader, 1),
                "do not skip a pocket touching two enemy chains");
        }

        // A5とH3では既に二子がつながっている。外の味方が別にいても小さな囲いだけを検査する。
        foreach (bool reverse in new[] { false, true })
        {
            Compare("C4 E4 G4 E6 C6 D4 G6 D3 F7 E7 F3 C3 E3 C8 C7 D8 G5 F8 D5 E5 G7 B4 C5 D2 B5 B3 H7 G1 G3 H2 E2 E1 B7 H8 B8 B9 G8 G9 B2 H3 H4 J3 C2 D1 G2 F1 A1 C1 J1 H1 A2 A3 J4 F2 A5 A8 A6 C9 E9 E8 J6 H5 A4 H9 J5 J8 H6 J7 A7 F9 A9 F5 A8 D9 F4 D7 PASS F6 PASS D6 PASS B1 PASS J2 PASS B6 C5 C6 B7 B8 B5 A6", "ABCDEFGHJ".IndexOf('A') + 9 * 4, 1713892);
            Compare("C4 F6 G4 F4 C6 G3 D3 G5 H4 H5 D7 E8 D5 D8 E3 B8 E6 F2 G7 F7 G6 H6 B6 C1 C3 B2 E4 F3 H3 J4 H2 J3 C2 D1 H7 F5 G2 B3 B4 A3 B5 B7 A1 B1 G1 A6 F1 E2 J1 J5 J2 C7 A4 E7 E5 D6 G9 G8 D7 A7 J8 H9 F9 D6 H8 E9 J9 F8 D7 D2 A9 D6 B9 C9 D7 A5 D6 A8 J7 J6 PASS A2 PASS E1 PASS H9 H7 H8 PASS J7 PASS G7 PASS H1 H2 F1 J2 G1", "ABCDEFGHJ".IndexOf('H') + 9 * 2, 1713909);

            void Compare(string prefix, int point, int game)
            {
                var board = new Board(9);
                string[] moves = prefix.Split(' ');
                for (int i = 0; i < moves.Length; i++)
                {
                    string vertex = moves[i];
                    int? move = vertex == "PASS" ? null : "ABCDEFGHJ".IndexOf(vertex[0]) + 9 * (vertex[1] - '1');
                    int color = i % 2 + 1;
                    check(board.Play(reverse ? 3 - color : color, move), game + " replay");
                }

                int invader = reverse ? 2 : 1;
                string before = board.PositionKey;
                check(board.FillsTrappedChain(invader, point) && board.PositionKey == before,
                    game + " find extension within a live wall");
                check(board.Generate(invader) != point && !board.LastGenerationTimedOut,
                    game + " avoid extending the trapped pair");
            }
        }

        // CGOS第1713846局。黒G5で二つに分かれた区画の白J7・G4を伸ばさない。
        foreach (bool reverse in new[] { false, true })
        {
            var actual = new Board(9);
            string[] prefix = "E5 C4 C6 G4 E3 G6 B5 F7 B4 C3 G2 F3 F2 G3 H3 C5 B2 D3 E4 G5 D5 C7 B7 E7 D7 C8 D8 B3 A3 D2 E1 H4 G9 G7 H2 E6 D6 F5 H8 H7 H9 B8 A8 B9 J4 E8 D9 G8 E9 A6 J5 B6 F9 A7 D1 J7 A4 J6 H5 A9 A2 J1 H1 A5 C2 J8 J9 F4 F8 C9 E2 B1 C1 PASS J2 PASS J3 PASS H6 PASS D4 PASS A1 PASS F6 J7 F7 G4 G5".Split(' ');
            for (int i = 0; i < prefix.Length; i++)
            {
                string vertex = prefix[i];
                int? move = vertex == "PASS" ? null : "ABCDEFGHJ".IndexOf(vertex[0]) + 9 * (vertex[1] - '1');
                int color = i % 2 + 1;
                check(actual.Play(reverse ? 3 - color : color, move), "1713846 replay");
            }

            int invader = reverse ? 1 : 2;
            string before = actual.PositionKey;
            check(actual.ConsecutivePasses == 0 && actual.FillsTrappedChain(invader, 61)
                && actual.PositionKey == before, "1713846 detect H7 before pass without mutation");
            check(actual.FillsTrappedChain(invader, 24) && !actual.FillsTrappedChain(invader, 55),
                "1713846 avoid G3 but leave the live corner B7 alone");
            check(actual.Generate(invader) is null && !actual.LastGenerationTimedOut
                && actual.ConsecutivePasses == 1 && actual.PositionKey == before, "1713846 avoid H7");
        }

        // CGOS第1713831局。黒B2の直後、白C3に白D3を足さない。
        foreach (bool reverse in new[] { false, true })
        {
            var actual = new Board(9);
            string[] prefix = "E5 C4 C5 G4 D4 C6 F3 G6 E7 C3 B5 D3 D6 G5 E2 E3 F4 F7 G3 C7 D8 E4 D5 B8 F8 F6 G8 C8 B6 H4 F5 B2 D2 C2 B4 H6 H3 H8 G7 H7 J5 A1 B1 A2 F1 C1 D1 H1 H2 G1 G2 J4 H9 J3 G9 J2 J1 H1 J8 J7 J9 E9 E8 D9 B7 A8 C9 B9 A7 J1 G1 PASS D7 PASS F9 PASS E6 PASS B3 A3 A4 PASS C9 D9 E9 PASS C9 PASS D9 PASS A9 PASS B9 PASS J6 H5 J6 PASS J5 H5 J7 G5 G6 H6 H4 J1 J2 PASS H7 PASS G4 PASS H1 PASS B1 C3 B2".Split(' ');
            for (int i = 0; i < prefix.Length; i++)
            {
                string vertex = prefix[i];
                int? move = vertex == "PASS" ? null : "ABCDEFGHJ".IndexOf(vertex[0]) + 9 * (vertex[1] - '1');
                int color = i % 2 + 1;
                check(actual.Play(reverse ? 3 - color : color, move), "1713831 replay");
            }

            int invader = reverse ? 1 : 2;
            string before = actual.PositionKey;
            check(actual.ConsecutivePasses == 0 && actual.FillsTrappedChain(invader, 21)
                && actual.PositionKey == before, "1713831 detect D3 before pass without mutation");
            check(actual.Generate(invader) is null && !actual.LastGenerationTimedOut
                && actual.ConsecutivePasses == 1 && actual.PositionKey == before, "1713831 avoid D3");
        }

        // CGOS第1709139局。黒C6の直後、白D4で四石の呼吸点を自分で一つ埋めない。
        foreach (bool reverse in new[] { false, true })
        {
            var actual = new Board(9);
            string[] prefix = "E4 C4 F3 C6 E6 G6 E5 D3 E7 E3 F4 F7 F2 C5 E8 G4 C7 G5 G3 D6 D7 B8 B7 H4 C2 C3 B2 E2 F1 B6 B3 H3 E1 C8 A7 H2 D1 G2 F8 F6 G8 B4 D2 H6 D8 A1 H5 B1 J8 G1 B9 C9 A5 J1 J5 A2 C1 J2 A9 J4 H8 J6 J5 H5 J9 A8 A3 A1 H9 A4 B9 A9 F9 A6 A2 B5 E9 H7 F5 G7 J7 D4 B1 PASS D9 PASS B9 B8 C8 PASS A8 PASS D5 PASS A5 D3 B5 C3 D6 E3 A4 C4 C6".Split(' ');
            for (int i = 0; i < prefix.Length; i++)
            {
                string vertex = prefix[i];
                int? move = vertex == "PASS" ? null : "ABCDEFGHJ".IndexOf(vertex[0]) + 9 * (vertex[1] - '1');
                int color = i % 2 + 1;
                check(actual.Play(reverse ? 3 - color : color, move), "1709139 replay");
            }

            int invader = reverse ? 1 : 2;
            string before = actual.PositionKey;
            check(actual.ConsecutivePasses == 0 && actual.FillsTrappedChain(invader, 30)
                && actual.PositionKey == before, "1709139 detect D4 before pass without mutation");
            check(actual.Generate(invader) is null && !actual.LastGenerationTimedOut
                && actual.ConsecutivePasses == 1 && actual.PositionKey == before, "1709139 avoid D4");
        }

        // 2026-12-12のGNU Go戦。黒J2で白14石が取られ、F4に一石だけ打ち直した後の囲い。
        // G3（別連）とF5（連絡手）の両方を見送り、盤上の着手と捕獲数は変えずにパスする。
        string[] reentryMoves = "F6 C4 C6 G4 E5 D3 E3 F3 H5 C5 B6 D6 D5 E7 F7 D7 B8 G5 E2 G6 D2 D4 E4 C7 B7 G7 F8 B2 C2 H7 H1 G3 G8 H2 G1 C8 E8 H8 H9 H3 F2 A1 C3 B5 B3 A5 G2 B1 J8 A9 J2 A8 B9 C1 J9 C9 A7 D1 E1 J3 J5 J1 J7 PASS J6 F4 J2 PASS D9 J1 J4 F5 J2 A3 B4 J1 H4 A4 A6 A8 A2 B1 B2 PASS B5 F9 G9 PASS E6 PASS C1 PASS E9 PASS A9 PASS D8 PASS H6 PASS A1 PASS J2 F4 J3".Split(' ');
        foreach (bool reverse in new[] { false, true })
        {
            var actual = new Board(9);
            int invader = reverse ? 1 : 2;
            for (int i = 0; i < reentryMoves.Length; i++)
            {
                string vertex = reentryMoves[i];
                int? move = vertex == "PASS" ? null : "ABCDEFGHJ".IndexOf(vertex[0]) + 9 * (vertex[1] - '1');
                int color = i % 2 + 1;
                check(actual.Play(reverse ? 3 - color : color, move), "post-capture pocket replay");
                if (i == 102)
                    check(!actual.FillsTrappedChain(invader, 32), "F4 before the inside stone is played");
            }

            string before = actual.PositionKey;
            int blackPrisoners = actual.BlackPrisoners, whitePrisoners = actual.WhitePrisoners;
            check(actual.FillsTrappedChain(invader, 24) && actual.FillsTrappedChain(invader, 41)
                && !actual.FillsTrappedChain(invader, 32), "avoid G3 and F5, exclude occupied F4");
            check(actual.Generate(invader) is null && !actual.LastGenerationTimedOut
                && actual.ConsecutivePasses == 1 && actual.PositionKey == before
                && actual.BlackPrisoners == blackPrisoners && actual.WhitePrisoners == whitePrisoners,
                "pass without adding another stone in the capture pocket");
        }

        // 第1713697局。盤端の白J5と白H6のコスミを一手で切ることはできない。
        foreach (bool reverse in new[] { false, true })
        {
            var sample = new Board(9);
            string[] moves = "C4 G4 C6 E3 G6 E5 D7 E7 D3 G8 F3 E2 F4 E4 F5 D6 G7 H7 C5 G3 G5 C7 D8 C8 F7 E8 D9 F8 D5 E6 G2 H2 B6 C2 C3 B3 D2 F2 B4 D1 H5 B2 H4 H3 B7 B8 A1 B1 G1 H1 A4 A8 A5 A7 J8 H8 J4 H6 J3 F6 A6 A3 E9 C9 J2 F1 J7 J1 PASS G2 J6 H9 A9 F9 D8 D9 PASS B9 PASS D7 PASS J9 PASS D4 PASS A2 PASS J5".Split(' ');
            for (int i = 0; i < moves.Length; i++)
            {
                string u = moves[i];
                int? point = u == "PASS" ? null : "ABCDEFGHJ".IndexOf(u[0]) + 9 * (u[1] - '1');
                int color = i % 2 + 1;
                check(sample.Play(reverse ? 3 - color : color, point), "1713697 replay");
            }

            int black = reverse ? 2 : 1;
            string key = sample.PositionKey;
            foreach (int point in new[] { 23, 32, 41, 59, 42, 51, 60, 34, 43, 17, 26, 35 })
                check(sample.IsFutilePocketInvasion(black, point, true), "1713697 two bridges");
            check(sample.PositionKey == key, "1713697 original position preserved");
            // 黒が先にJ6を塞いだ図では、白J5の連絡点はH5だけになる。
            var cut = sample.ResearchClone();
            check(cut.Play(black, 53) && !cut.IsFutilePocketInvasion(black, 43, true),
                "1713697 one bridge cannot certify capture");
            check(sample.Generate(black) is null && !sample.LastGenerationTimedOut
                && sample.PositionKey == key, "1713697 pass instead of G5");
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
