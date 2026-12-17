using System.Globalization;
namespace KifuwarabeGoPolypropylene.ThinkEngine;

public sealed class GtpEngine
{
    private const string Columns = "ABCDEFGHJKLMNOPQRST";
    private static readonly string[] Commands = ["protocol_version", "name", "version", "known_command", "list_commands", "boardsize", "clear_board", "komi", "play", "genmove", "cgos-genmove_analyze", "showboard", "final_score", "kfw-adjudicate", "kfw-final-review", "kfw-research-final-review", "kfw-lessons", "kfw-options", "kfw-get-option", "kfw-set-option", "quit"];
    private const string MoveTimeOption = ResearchSettings.MoveTimeId;
    private readonly double maxThinkingTimePerMoveSeconds;
    private readonly BattleLessons lessons = new();
    private Board board = new(19) { EnforceResearchMoveLimit = false };
    private double komi;
    private string scoringRule;
    private bool avoidFutileEndgameExtensions;
    private readonly bool enableResearchContinuation;
    private bool randomMove;
    private bool preserveUrgentCaptureOnTimeout;
    public GtpEngine(double maxThinkingTimePerMoveSeconds = ResearchSettings.DefaultMoveTime, string scoringRule = ScoringRules.Japanese,
        bool enableResearchContinuation = false, bool avoidFutileEndgameExtensions = ResearchSettings.DefaultAvoidFutileEndgameExtensions)
    {
        if (!ResearchSettings.IsValidMoveTime(maxThinkingTimePerMoveSeconds))
            throw new ArgumentOutOfRangeException(nameof(maxThinkingTimePerMoveSeconds));
        if (!ScoringRules.IsValid(scoringRule)) throw new ArgumentException("invalid scoring rule");
        this.scoringRule = scoringRule;
        this.avoidFutileEndgameExtensions = avoidFutileEndgameExtensions;
        this.enableResearchContinuation = enableResearchContinuation;
        this.maxThinkingTimePerMoveSeconds = maxThinkingTimePerMoveSeconds;
        board = new Board(19) { Lessons = lessons, EnforceResearchMoveLimit = false };
    }
    // 同順位継続比較の接続。純碁の石数評価と日本式の暫定地評価を混ぜない。
    private int? GenerateMove(int color)
    {
        if (randomMove)
        {
            var moves = Enumerable.Range(0, board.Size * board.Size).Select(point => (int?)point).Append(null).ToArray();
            Random.Shared.Shuffle(moves);
            foreach (var move in moves)
                if (board.Play(color, move)) return move;
            return null;
        }
        board.AvoidFutileEndgameExtensions = avoidFutileEndgameExtensions;
        board.PreserveUrgentCaptureOnTimeout = preserveUrgentCaptureOnTimeout;
        board.EnableResearchContinuation = enableResearchContinuation && board.Size == 9 && scoringRule == ScoringRules.Japanese;
        board.ResearchContinuationKomi = komi;
        board.ResearchContinuationMaxPlies = 120;
        return board.Generate(color, TimeSpan.FromSeconds(maxThinkingTimePerMoveSeconds));
    }

    public void Run(TextReader input, TextWriter output)
    {
        while (input.ReadLine() is { } line)
        {
            var words = line.Split('#')[0].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToList();
            if (words.Count == 0) continue;
            string id = "";
            if (words[0].All(char.IsAsciiDigit)) { id = words[0]; words.RemoveAt(0); }
            string command = words.Count > 0 ? words[0] : "";
            try
            {
                string result = Execute(command, words.Skip(1).ToArray());
                output.Write($"={id}{(result.Length > 0 ? " " + result : "")}\n\n");
            }
            catch (ArgumentException e) { output.Write($"?{id} {e.Message}\n\n"); }
            output.Flush();
            if (command == "quit" && words.Count == 1) break;
        }
    }
    private string Execute(string command, string[] args)
    {
        int expected = command switch { "boardsize" or "komi" or "genmove" or "cgos-genmove_analyze" or "kfw-adjudicate" or "kfw-final-review" or "kfw-research-final-review" or "known_command" or "kfw-get-option" => 1, "play" or "kfw-set-option" => 2, _ => 0 };
        if (!Commands.Contains(command)) throw new ArgumentException("unknown command");
        if (args.Length != expected) throw new ArgumentException("invalid arguments");
        switch (command)
        {
            case "protocol_version": return "2";
            case "name": return "KifuwarabeGoPolypropylene";
            case "version": return "0.3.0";
            case "kfw-lessons": return System.Text.Json.JsonSerializer.Serialize(board.Lessons.Reports);
            case "kfw-research-final-review":
            case "kfw-final-review":
            case "kfw-adjudicate":
                if (board.ConsecutivePasses < 2) throw new ArgumentException("game not finished; pass twice");
                var adjudicationRules = args[0].ToLowerInvariant() switch
                {
                    "japanese" => AdjudicationRules.Japanese,
                    "chinese" => AdjudicationRules.Chinese,
                    _ => throw new ArgumentException("use japanese or chinese")
                };
                if (command == "kfw-research-final-review")
                    return System.Text.Json.JsonSerializer.Serialize(board.ResearchReviewFinalScoreWithCountercaptures(
                        komi, adjudicationRules, TimeSpan.FromMilliseconds(750)));
                return command == "kfw-final-review"
                    ? System.Text.Json.JsonSerializer.Serialize(board.ReviewFinalScore(komi, adjudicationRules, TimeSpan.FromSeconds(1)))
                    : System.Text.Json.JsonSerializer.Serialize(board.Adjudicate(TimeSpan.FromSeconds(1), rules: adjudicationRules));
            case "final_score":
                if (!board.IsFinished) throw new ArgumentException("game not finished; pass twice");
                return scoringRule == ScoringRules.PureGo ? board.CountStones().Result : board.ScoreTerritory(komi).Result;
            case "known_command": return Commands.Contains(args[0]) ? "true" : "false";
            case "list_commands": return string.Join('\n', Commands);
            case "kfw-options":
                return System.Text.Json.JsonSerializer.Serialize(new { version = 1, options = new object[] {
                    new { id = "random-move", label = "Random move", type = "check", @default = "false", value = randomMove ? "true" : "false" },
                    new { id = nameof(Board.PreserveUrgentCaptureOnTimeout), label = "時間切れ時の大石の即捕獲", type = "check", @default = "false", value = preserveUrgentCaptureOnTimeout ? "true" : "false" },
                    new { id = MoveTimeOption, label = "Max thinking time per move (seconds)", type = "string",
                        @default = ResearchSettings.DefaultMoveTime.ToString("R", CultureInfo.InvariantCulture),
                        value = maxThinkingTimePerMoveSeconds.ToString("R", CultureInfo.InvariantCulture), externallyManaged = true },
                    new { id = ScoringRules.OptionId, label = "得点ルール", type = "combo",
                        @default = ScoringRules.Japanese, value = scoringRule,
                        vars = new[] { ScoringRules.PureGo, ScoringRules.Japanese } },
                    new { id = ResearchSettings.AvoidFutileEndgameExtensionsId, label = "作戦#51 餡子詰めするよりパスをしよう",
                        type = "check", @default = "true", value = avoidFutileEndgameExtensions ? "true" : "false" } } });
            case "kfw-get-option":
                if (args[0] == "random-move") return randomMove ? "true" : "false";
                if (args[0] == nameof(Board.PreserveUrgentCaptureOnTimeout)) return preserveUrgentCaptureOnTimeout ? "true" : "false";
                if (args[0] == ScoringRules.OptionId) return scoringRule;
                if (args[0] == ResearchSettings.AvoidFutileEndgameExtensionsId) return avoidFutileEndgameExtensions ? "true" : "false";
                if (args[0] != MoveTimeOption) throw new ArgumentException("unknown option");
                return maxThinkingTimePerMoveSeconds.ToString("R", CultureInfo.InvariantCulture);
            case "kfw-set-option":
                if (args[0] == nameof(Board.PreserveUrgentCaptureOnTimeout))
                {
                    if (board.MoveCount != 0) throw new ArgumentException("strategy applies only before the game starts; clear_board first");
                    preserveUrgentCaptureOnTimeout = ResearchSettings.ParseSwitch(args[1]);
                    return "";
                }
                if (args[0] == "random-move")
                {
                    randomMove = ResearchSettings.ParseSwitch(args[1]);
                    return "";
                }
                if (args[0] == ResearchSettings.AvoidFutileEndgameExtensionsId)
                {
                    if (board.MoveCount != 0) throw new ArgumentException("strategy applies only before the game starts; clear_board first");
                    avoidFutileEndgameExtensions = ResearchSettings.ParseSwitch(args[1]);
                    return "";
                }
                if (args[0] == ScoringRules.OptionId)
                {
                    if (!ScoringRules.IsValid(args[1])) throw new ArgumentException("invalid scoring rule");
                    if (board.MoveCount != 0) throw new ArgumentException("scoring rule applies only before the game starts; clear_board first");
                    scoringRule = args[1];
                    return "";
                }
                if (args[0] != MoveTimeOption) throw new ArgumentException("unknown option");
                throw new ArgumentException("externally managed; use --set-research-option on this engine");
            case "boardsize":
                if (!int.TryParse(args[0], out int size) || size < 2 || size > 19) throw new ArgumentException("unacceptable size");
                board = new Board(size) { Lessons = lessons, EnforceResearchMoveLimit = false }; return "";
            case "clear_board": board = new Board(board.Size) { Lessons = lessons, EnforceResearchMoveLimit = false }; return "";
            case "komi":
                if (!double.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double value) || !double.IsFinite(value)) throw new ArgumentException("invalid komi");
                komi = value;
                return "";
            case "play":
                if (!board.Play(Color(args[0]), ParseVertex(args[1]))) throw new ArgumentException("illegal move");
                return "";
            case "genmove": return FormatVertex(GenerateMove(Color(args[0])));
            case "cgos-genmove_analyze":
                int color = Color(args[0]);
                // 通常genmoveと同じ一手を一度だけ適用し、着手後の盤上石数を返す。
                string move = FormatVertex(GenerateMove(color));
                var stones = board.CountStones();
                int own = color == 1 ? stones.Black : stones.White;
                int total = stones.Black + stones.White;
                double difference = scoringRule == ScoringRules.PureGo ? stones.Difference : board.ScoreTerritory(komi).Difference;
                var analysis = System.Text.Json.JsonSerializer.Serialize(new
                {
                    comment = scoringRule == ScoringRules.PureGo
                        ? "盤上石数の評価。winrateは盤上の自石割合で、勝つ確率ではありません。"
                        : "地－自分のアゲハマ＋白のコミによる暫定評価。死石・セキ未判定。winrateは盤上の自石割合で、勝つ確率ではありません。",
                    evaluation = scoringRule == ScoringRules.PureGo ? "stone-count-ratio" : "territory-minus-captured-stones",
                    scoringRule,
                    perspective = "to-play",
                    blackStones = stones.Black,
                    whiteStones = stones.White,
                    moves = new[] { new { move, score = color == 1 ? difference : -difference,
                        winrate = total == 0 ? 0.5 : (double)own / total } }
                });
                return $"\n{analysis}\nplay {move}";
            case "showboard":
                return "\n" + string.Join('\n', Enumerable.Range(0, board.Size).Reverse().Select(y => $"{y + 1,2} " + string.Join(' ', Enumerable.Range(0, board.Size).Select(x => ".XO"[board.At(x, y)])))) + "\n   " + string.Join(' ', Columns.Take(board.Size));
            default: return "";
        }
    }
    private static int Color(string text) => text.ToLowerInvariant() switch
    {
        "b" or "black" => 1, "w" or "white" => 2, _ => throw new ArgumentException("invalid color")
    };
    private int? ParseVertex(string text)
    {
        if (text.Equals("pass", StringComparison.OrdinalIgnoreCase)) return null;
        int x = text.Length > 0 ? Columns.IndexOf(char.ToUpperInvariant(text[0])) : -1;
        if (x < 0 || x >= board.Size || !int.TryParse(text.AsSpan(1), out int y) || y < 1 || y > board.Size) throw new ArgumentException("invalid vertex");
        return (y - 1) * board.Size + x;
    }
    private string FormatVertex(int? point) => point is int p ? $"{Columns[p % board.Size]}{p / board.Size + 1}" : "pass";
}
