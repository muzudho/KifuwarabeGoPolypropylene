namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed partial class Board
{
    /// <summary>
    ///     <pre>
    ///         ［研究用］辺上の閉じた三点ポケットへの中央侵入を限定して読む。
    ///         壁の二眼確認に加え、相手の全合法応手の後も次手で取れる場合だけ候補にする。
    ///         一般の死活や最善手の証明ではない。期限切れは既存の思考期限へ伝播する。
    ///     </pre>
    /// </summary>
    internal IReadOnlyList<int> FindEdgePocketDefenses(int color)
    {
        var result = new HashSet<int>();
        if (Size != 9 || IsFinished) return result.ToArray();
        int enemy = 3 - color;
        for (int p = 0; p < cells.Length; p++)
        {
            CheckGenerationDeadline();
            if (cells[p] != enemy || Group(cells, p).stones.Count != 1) continue;
            var liberties = NeighborsOfGroup(p).ToArray();
            if (liberties.Length != 2) continue;
            var region = new HashSet<int> { p }; var wall = new HashSet<int>();
            var pending = new Stack<int>(); pending.Push(p);
            while (region.Count <= 3 && pending.TryPop(out int q))
                foreach (int neighbor in Neighbors(q))
                    if (cells[neighbor] == color) wall.Add(neighbor);
                    else if (region.Add(neighbor)) pending.Push(neighbor);
            if (region.Count != 3 || wall.Count == 0 || wall.Any(q => !HasRecognizedLife(color, q))) continue;
            bool horizontal = region.All(q => q / Size == p / Size) && (p < Size || p >= cells.Length - Size);
            bool vertical = region.All(q => q % Size == p % Size) && (p % Size == 0 || p % Size == Size - 1);
            if (!(horizontal || vertical) || liberties.Any(q => !region.Contains(q))) continue;
            foreach (int candidate in liberties)
            {
                CheckGenerationDeadline();
                int capturePoint = liberties.Single(q => q != candidate);
                var defended = Copy();
                if (!defended.Play(color, candidate) || history.Contains(defended.PositionKey)
                    || !defended.HasRecognizedLife(color, candidate)
                    || defended.StonesLostToImmediateReply(color, candidate) > 0) continue;
                bool proven = true;
                foreach (int? reply in Enumerable.Range(0, cells.Length).Select(q => (int?)q).Append(null))
                {
                    CheckGenerationDeadline();
                    var trial = defended.Copy();
                    if (!trial.Play(enemy, reply)) continue;
                    if (!trial.Play(color, capturePoint) || trial.cells[p] == enemy || history.Contains(trial.PositionKey))
                    { proven = false; break; }
                }
                if (proven) result.Add(candidate);
            }
        }
        return result.Order().ToArray();
    }
}
