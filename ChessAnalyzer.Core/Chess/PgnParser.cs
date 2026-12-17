using System.Globalization;
using System.Text.RegularExpressions;

namespace ChessAnalyzer.Core.Chess;

/// <summary>Reads PGN text: tags, moves and chess.com clock comments. Variations are skipped.</summary>
public static partial class PgnParser
{
    [GeneratedRegex("""
        \[\s*(?<tag>\w+)\s+"(?<value>(?:\\.|[^"\\])*)"\s*\] | \{(?<comment>[^}]*)\} | ;[^\n]* | (?<open>\() | (?<close>\))
        | \$\d+ | (?<result>1-0|0-1|1/2-1/2|\*) | \d+\.+ | (?<san>[A-Za-z][\w\-=+\#!?]*|0-0[\w\-+\#!?]*)
        """, RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Token();

    [GeneratedRegex(@"\[%clk\s+(?<time>[\d:.]+)\s*\]")]
    private static partial Regex Clock();

    /// <summary>Reads the first game of the text. An empty text gives a game without moves.</summary>
    public static ChessGame Parse(string pgn) =>
        ParseAll(pgn).FirstOrDefault() ?? new ChessGame(new Dictionary<string, string>(), Position.Start, []);

    /// <summary>Reads every game of the text.</summary>
    /// <exception cref="FormatException">A move is illegal or cannot be read.</exception>
    public static IEnumerable<ChessGame> ParseAll(string pgn)
    {
        Dictionary<string, string> tags = [];
        List<PlayedMove> moves = [];
        Position start = Position.Start;
        Position current = start;
        int number = 1;
        int depth = 0;

        foreach (Match token in Token().Matches(pgn))
        {
            if (token.Groups["tag"].Success)
            {
                if (moves.Count > 0)
                {
                    yield return new ChessGame(tags, start, moves);
                    Reset();
                }

                string name = token.Groups["tag"].Value;
                tags[name] = token.Groups["value"].Value.Replace("\\\"", "\"").Replace("\\\\", "\\");
                if (name == "FEN")
                {
                    start = current = Position.FromFen(tags[name]);
                    number = int.Parse(start.ToFen().Split(' ')[^1], CultureInfo.InvariantCulture);
                }
            }
            else if (token.Groups["open"].Success)
            {
                depth++;
            }
            else if (token.Groups["close"].Success)
            {
                depth--;
            }
            else if (depth > 0)
            {
                continue;
            }
            else if (token.Groups["comment"].Success)
            {
                Match clock = Clock().Match(token.Groups["comment"].Value);
                if (clock.Success && moves.Count > 0)
                    moves[^1] = moves[^1] with { Clock = ParseClock(clock.Groups["time"].Value) };
            }
            else if (token.Groups["san"].Success)
            {
                string san = token.Groups["san"].Value;
                Move move = San.Parse(current, san);
                Position next = current.Play(move);
                moves.Add(new PlayedMove(number, current.WhiteToMove, san, move, next, Clock: null));
                if (next.WhiteToMove) number++;
                current = next;
            }
            else if (token.Groups["result"].Success)
            {
                yield return new ChessGame(tags, start, moves);
                Reset();
            }
        }

        if (tags.Count > 0 || moves.Count > 0)
            yield return new ChessGame(tags, start, moves);

        void Reset()
        {
            tags = [];
            moves = [];
            start = current = Position.Start;
            number = 1;
        }
    }

    private static TimeSpan ParseClock(string time)
    {
        double seconds = 0;
        foreach (string part in time.Split(':'))
            seconds = seconds * 60 + double.Parse(part, CultureInfo.InvariantCulture);

        return TimeSpan.FromMilliseconds(Math.Round(seconds * 1000));
    }
}
