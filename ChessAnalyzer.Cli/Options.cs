using System.Globalization;

namespace ChessAnalyzer.Cli;

internal sealed record Options
{
    public const string Usage = """
        Finds the inaccuracies, mistakes and blunders in chess games, with a UCI engine such as Stockfish.

        Usage:
          chessanalyzer --user <chess.com name> [--month yyyy-MM] [options]
          chessanalyzer --file <games.pgn> [--player <name>] [options]

        Options:
          --user <name>      Download the games of this chess.com player.
          --month <yyyy-MM>  Month to download (default: the current month).
          --file <path>      Read the games from a PGN file.
          --player <name>    Show the totals of this player (default: the --user name).
          --limit <n>        Analyse only the first n games.
          --engine <path>    Engine to run (default: STOCKFISH_PATH, then "stockfish").
          --depth <n>        Search depth per position (default: 12).
          --workers <n>      Games analysed at the same time (default: 1).
          --help             Show this text.
        """;

    public string? User { get; private set; }

    public string? File { get; private set; }

    public string? Player { get; private set; }

    public DateOnly Month { get; private set; }

    public int Limit { get; private set; } = int.MaxValue;

    public string Engine { get; private set; } = "";

    public int Depth { get; private set; } = 12;

    public int Workers { get; private set; } = 1;

    /// <exception cref="FormatException">An option is unknown, incomplete or invalid.</exception>
    public static Options Parse(string[] args, DateOnly today, string? defaultEngine)
    {
        var options = new Options
        {
            Month = today,
            Engine = string.IsNullOrWhiteSpace(defaultEngine) ? "stockfish" : defaultEngine
        };

        for (int i = 0; i < args.Length; i += 2)
        {
            string name = args[i];
            string value = i + 1 < args.Length ? args[i + 1] : throw new FormatException($"{name} needs a value.");
            switch (name)
            {
                case "--user": options.User = value; break;
                case "--file": options.File = value; break;
                case "--player": options.Player = value; break;
                case "--engine": options.Engine = value; break;
                case "--month": options.Month = ParseMonth(value); break;
                case "--limit": options.Limit = ParseCount(name, value); break;
                case "--depth": options.Depth = ParseCount(name, value); break;
                case "--workers": options.Workers = ParseCount(name, value); break;
                default: throw new FormatException($"Unknown option {name}.");
            }
        }

        if (options.User is null == options.File is null)
            throw new FormatException("Give either --user or --file.");

        options.Player ??= options.User;
        return options;
    }

    private static DateOnly ParseMonth(string value) =>
        DateOnly.TryParseExact(value, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly month)
            ? month
            : throw new FormatException($"'{value}' is not a month; write it as 2024-11.");

    private static int ParseCount(string name, string value) =>
        int.TryParse(value, CultureInfo.InvariantCulture, out int count) && count > 0
            ? count
            : throw new FormatException($"{name} needs a number above 0.");
}
