using System.Globalization;
using System.Text;
using System.Text.Json;

namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal static class SgfAdjudication
{
    internal const string Usage = "--adjudicate-sgf <file.sgf> <ply|last> [japanese|chinese] [--timeout <seconds>]";
    private const string Coordinates = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";

    internal static int Run(string[] args, TextWriter output, TextWriter error)
    {
        try
        {
            if (args.Length < 3 || args[0] != "--adjudicate-sgf")
                throw new ArgumentException(Usage);
            int? ply = args[2] == "last" ? null : Number(args[2], "ply");
            int next = 3;
            var rules = AdjudicationRules.Japanese;
            if (next < args.Length && args[next] != "--timeout")
                rules = args[next++].ToLowerInvariant() switch
                {
                    "japanese" => AdjudicationRules.Japanese,
                    "chinese" => AdjudicationRules.Chinese,
                    _ => throw new ArgumentException(Usage)
                };
            double timeoutSeconds = 1;
            if (next < args.Length)
            {
                if (args[next..] is not ["--timeout", var value]) throw new ArgumentException(Usage);
                if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out timeoutSeconds) ||
                    !double.IsFinite(timeoutSeconds) || timeoutSeconds < 0 || timeoutSeconds > Board.MaximumAdjudicationSeconds)
                    throw new ArgumentException($"Timeout must be between 0 and {Board.MaximumAdjudicationSeconds} seconds. Use a decimal point.");
            }
            var budget = TimeSpan.FromSeconds(timeoutSeconds);
            var bytes = File.ReadAllBytes(args[1]);
            string text;
            try { text = new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes); }
            catch (DecoderFallbackException) { text = Encoding.Latin1.GetString(bytes); }
            var (board, width, height, move) = Position(text, ply);
            var review = board.AdjudicateSgf(budget, rules);
            var locations = review.Groups.Select(group => new
            {
                group.Color,
                Points = group.Stones.Select(point => new string([Coordinates[point % width], Coordinates[point / width]])),
                group.Status,
                group.StoneStatus,
                group.StoneStatusReason,
                group.Reason
            });
            output.WriteLine(JsonSerializer.Serialize(new
            {
                Width = width, Height = height, Ply = move, Review = review, Locations = locations,
                TimeoutSeconds = timeoutSeconds, TimedOut = review.ElapsedMilliseconds >= budget.TotalMilliseconds
            }));
            return 0;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            error.WriteLine("SGF adjudication: " + exception.Message);
            return 1;
        }
    }

    internal static (Board Board, int Width, int Height, int Ply) Position(string text, int? requestedPly)
    {
        var nodes = SgfMainLine.Read(text);
        var root = nodes[0];
        if ((Single(root, "GM") ?? "1") != "1") throw new InvalidDataException("Expected a Go SGF (GM[1]).");
        if ((Single(root, "CA") ?? "UTF-8").ToUpperInvariant() is not ("UTF-8" or "UTF8" or "ISO-8859-1" or "LATIN1"))
            throw new InvalidDataException("Convert the SGF to UTF-8 or ISO-8859-1 before reviewing.");
        string[] dimensions = (Single(root, "SZ") ?? "19").Split(':');
        if (dimensions.Length > 2) throw new InvalidDataException("Invalid SGF board size.");
        int width = Number(dimensions[0], "width"), height = Number(dimensions[^1], "height");
        if (width is < 1 or > 52 || height is < 1 or > 52) throw new InvalidDataException("SGF dimensions must be 1–52.");
        int moves = nodes.Count(node => node.ContainsKey("B") || node.ContainsKey("W"));
        int target = requestedPly ?? moves;
        if (target < 0 || target > moves) throw new InvalidDataException($"Ply must be between 0 and {moves}.");
        var board = Board.ForSgfReview(width, height);

        foreach (var node in nodes)
        {
            string? black = Single(node, "B"), white = Single(node, "W");
            bool isMove = black is not null || white is not null;
            var setup = new Dictionary<int, int>();
            foreach (var (property, color) in new[] { ("AB", 1), ("AW", 2), ("AE", 0) })
            {
                if (!node.TryGetValue(property, out var values)) continue;
                foreach (string value in values)
                {
                    string[] corners = value.Trim().Split(':');
                    if (corners.Length > 2) throw new InvalidDataException($"Invalid {property} range: {value}.");
                    int first = Point(corners[0], width, height), last = Point(corners[^1], width, height);
                    if (first % width > last % width || first / width > last / width)
                        throw new InvalidDataException($"Invalid {property} range: {value}.");
                    for (int row = first / width; row <= last / width; row++)
                        for (int col = first % width; col <= last % width; col++)
                            if (!setup.TryAdd(row * width + col, color))
                                throw new InvalidDataException("Repeated point in SGF setup.");
                }
            }
            if (!isMove)
            {
                if (setup.Count > 0) board.ApplySgfSetup(setup);
                continue;
            }
            if (board.MoveCount == target) break;
            if (black is not null && white is not null || setup.Count != 0)
                throw new InvalidDataException($"Invalid move node at ply {board.MoveCount + 1}.");
            string vertex = (black ?? white)!;
            int? point = vertex.Length == 0 || vertex == "tt" && width <= 19 && height <= 19 ? null : Point(vertex, width, height);
            if (!board.Play(black is not null ? 1 : 2, point))
                throw new InvalidDataException($"Illegal move at ply {board.MoveCount + 1}: {vertex}.");
            if (board.MoveCount == target) break;
        }
        return (board, width, height, target);
    }

    private static string? Single(Dictionary<string, List<string>> node, string name)
    {
        if (!node.TryGetValue(name, out var values)) return null;
        if (values.Count != 1) throw new InvalidDataException($"SGF {name} requires a single value.");
        return values[0].Trim();
    }

    private static int Number(string value, string name) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int number)
            ? number : throw new ArgumentException($"Invalid {name}: {value}.");

    private static int Point(string value, int width, int height)
    {
        int col = value.Length == 2 ? Coordinates.IndexOf(value[0]) : -1;
        int row = value.Length == 2 ? Coordinates.IndexOf(value[1]) : -1;
        if (col < 0 || col >= width || row < 0 || row >= height)
            throw new InvalidDataException($"SGF point outside the board: {value}.");
        return row * width + col;
    }
}
