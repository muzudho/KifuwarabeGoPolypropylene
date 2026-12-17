namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed partial class Board(int size)
{
    public const int MoveLimit = 400;
    // 研究対局の既定上限。実対局GTPでは無効にし、400手以降も受信・思考を続ける。
    public bool EnforceResearchMoveLimit { get; init; } = true;
    private int EffectiveMoveLimit => EnforceResearchMoveLimit ? MoveLimit : int.MaxValue;
    public int Size { get; } = size;
    private int height = size;
    private int[] cells = new int[size * size];
    private int[]? previous;
    // 研究用の被捕獲所有色。公開後は不変としてCopyで共有し、合法捕獲時だけ複製する。
    private sbyte[]? researchCapturedOwners;
    private bool researchSuppressReentryPolicy;
    private readonly HashSet<string> history = new() { new string('0', size * size) };
    public BattleLessons Lessons { get; init; } = new();
    private readonly List<TacticApplication> tacticApplications = new();
    public IReadOnlyList<TacticApplication> TacticApplications => tacticApplications.AsReadOnly();
    private readonly Dictionary<string, string> failedCandidates = new();
    private static string Key(int[] position) => string.Create(position.Length, position, static (key, cells) =>
    {
        for (int point = 0; point < key.Length; point++)
            key[point] = (char)('0' + cells[point]);
    });
    [ThreadStatic] private static long? generationDeadline;
    private int? bestTimedMove;
    private int[]? bestTimedRank;
    private Action<int?>? candidateCheckpoint;
    public bool LastGenerationTimedOut { get; private set; }
    private static void CheckGenerationDeadline()
    {
        if (generationDeadline is long deadline && System.Diagnostics.Stopwatch.GetTimestamp() >= deadline)
            throw new TimeoutException("move generation deadline");
    }
    private Board Copy()
    {
        CheckGenerationDeadline();
        return new(Size) { EnforceResearchMoveLimit = EnforceResearchMoveLimit, AvoidFutileEndgameExtensions = AvoidFutileEndgameExtensions,
            height = height, cells = (int[])cells.Clone(), previous = previous, endgameWalls = endgameWalls,
            researchCapturedOwners = researchCapturedOwners, researchSuppressReentryPolicy = researchSuppressReentryPolicy,
            MoveCount = MoveCount, ConsecutivePasses = ConsecutivePasses, BlackPrisoners = BlackPrisoners, WhitePrisoners = WhitePrisoners };
    }
    public int At(int x, int y) => cells[y * Size + x];
    public string PositionKey => Key(cells);
    public int ConsecutivePasses { get; private set; }
    public int MoveCount { get; private set; }
    public int BlackPrisoners { get; private set; }
    public int WhitePrisoners { get; private set; }
    public bool ReachedMoveLimit => EnforceResearchMoveLimit && MoveCount >= MoveLimit;
    public bool IsFinished => ConsecutivePasses >= 2 || ReachedMoveLimit;
    // SGF review may use a rectangular board. Engine games still construct square boards.
    internal static Board ForSgfReview(int width, int height)
    {
        var board = new Board(width) { height = height, cells = new int[width * height], EnforceResearchMoveLimit = false };
        board.history.Clear();
        board.history.Add(Key(board.cells));
        return board;
    }

    internal void ApplySgfSetup(IReadOnlyDictionary<int, int> points)
    {
        var setup = (int[])cells.Clone();
        foreach (var (point, color) in points) setup[point] = color;
        cells = setup;
        previous = null;
        researchCapturedOwners = null;
        endgameWalls = default;
        ConsecutivePasses = 0;
        history.Clear();
        history.Add(Key(cells));
    }

    private IEnumerable<int> Neighbors(int p)
    {
        if (p % Size > 0) yield return p - 1;
        if (p % Size < Size - 1) yield return p + 1;
        if (p >= Size) yield return p - Size;
        if (p < cells.Length - Size) yield return p + Size;
    }
    private (HashSet<int> stones, bool liberty) Group(int[] position, int start)
    {
        CheckGenerationDeadline();
        var stones = new HashSet<int> { start };
        var pending = new Stack<int>();
        pending.Push(start);
        bool liberty = false;
        while (pending.TryPop(out int p))
            foreach (int n in Neighbors(p))
            {
                if (position[n] == 0) liberty = true;
                else if (position[n] == position[start] && stones.Add(n)) pending.Push(n);
            }
        return (stones, liberty);
    }
    public bool Play(int color, int? point) => Play(color, point, recordResearchHistory: true);

    private bool Play(int color, int? point, bool recordResearchHistory)
    {
        if (color is not (1 or 2) || ReachedMoveLimit) return false;
        if (point is null) { previous = (int[])cells.Clone(); ConsecutivePasses++; MoveCount++; return true; }
        int p = point.Value;
        if (p < 0 || p >= cells.Length || cells[p] != 0) return false;
        var next = (int[])cells.Clone();
        next[p] = color;
        int capturedCount = 0;
        Span<int> opponents = stackalloc int[4];
        int count = 0;
        foreach (int n in Neighbors(p))
            if (next[n] == 3 - color) opponents[count++] = n;

        for (int i = 0; i < count; i++)
        {
            int n = opponents[i];
            if (n < 0 || next[n] == 0) continue;
            var group = Group(next, n);
            if (group.liberty)
            {
                // 別方向から触れている同じ連は、呼吸点をもう一度調べなくてよい。
                for (int j = i + 1; j < count; j++)
                    if (group.stones.Contains(opponents[j])) opponents[j] = -1;
                continue;
            }
            capturedCount += group.stones.Count;
            foreach (int captured in group.stones) next[captured] = 0;
        }
        if (!Group(next, p).liberty || (previous is not null && next.SequenceEqual(previous))) return false;
        if (color == 1) BlackPrisoners += capturedCount; else WhitePrisoners += capturedCount;
        if (recordResearchHistory && Size == 9 && height == 9 && capturedCount > 0)
        {
            var marks = researchCapturedOwners is null ? new sbyte[cells.Length] : (sbyte[])researchCapturedOwners.Clone();
            for (int q = 0; q < cells.Length; q++)
                if (cells[q] == 3 - color && next[q] == 0) marks[q] = (sbyte)(3 - color);
            researchCapturedOwners = marks;
        }

        previous = cells;
        cells = next;
        if (endgameWalls.Black?.UsesEye(p) == true) endgameWalls.Black = null;
        if (endgameWalls.White?.UsesEye(p) == true) endgameWalls.White = null;
        ConsecutivePasses = 0;
        MoveCount++;
        if (recordResearchHistory) history.Add(Key(cells));
        return true;
    }

    private IEnumerable<int> NeighborsOfGroup(int p) => Group(cells, p).stones
        .SelectMany(Neighbors).Where(n => cells[n] == 0).Distinct();
}
