using ChessAnalyzer.Cli;
using ChessAnalyzer.Core.Analysis;
using ChessAnalyzer.Core.Chess;

namespace ChessAnalyzer.Test;

public class CliTests
{
    private static readonly DateOnly Today = new(2025, 1, 13);

    [Fact]
    public void Uses_the_defaults()
    {
        Options options = Options.Parse(["--user", "alice"], Today, defaultEngine: null);

        Assert.Equal(("alice", Today, "stockfish", 12, 1), (options.Player, options.Month, options.Engine, options.Depth, options.Workers));
    }

    [Fact]
    public void Reads_every_option()
    {
        Options options = Options.Parse(
            ["--file", "a.pgn", "--player", "bob", "--month", "2024-11", "--limit", "5", "--engine", "sf", "--depth", "9", "--workers", "4"],
            Today, defaultEngine: "/usr/bin/stockfish");

        Assert.Equal(("a.pgn", "bob", new DateOnly(2024, 11, 1)), (options.File, options.Player, options.Month));
        Assert.Equal((5, "sf", 9, 4), (options.Limit, options.Engine, options.Depth, options.Workers));
    }

    [Theory]
    [InlineData("--depth", "9")]
    [InlineData("--user", "a", "--file", "b")]
    [InlineData("--user")]
    [InlineData("--user", "a", "--month", "11/2024")]
    [InlineData("--user", "a", "--workers", "0")]
    [InlineData("--user", "a", "--colour", "red")]
    public void Refuses_invalid_options(params string[] args) =>
        Assert.Throws<FormatException>(() => Options.Parse(args, Today, defaultEngine: null));

    [Fact]
    public void Writes_the_flagged_moves_and_the_totals()
    {
        ChessGame game = PgnParser.Parse("""[White "Alice"] [Black "Bob"] [Result "1-0"] 1. e4 e5 2. Qh5 Ke7""");
        AnalysedMove[] moves =
        [
            new(game.Moves[0], 30, 0, 100, MoveQuality.Good, null),
            new(game.Moves[3], 1000, 1020, 10, MoveQuality.Blunder, "Nc6")
        ];
        var output = new StringWriter();

        Report.Write(output, [new GameAnalysis(game, moves)], "bob");

        string report = output.ToString();
        Assert.Contains("Game 1: Alice - Bob, 1-0", report);
        Assert.Matches(@"2\.\.\.\s+Ke7\s+Blunder\s+\+10\.00\s+best: Nc6", report);
        Assert.DoesNotContain("e4", report);
        Assert.Matches(@"Total for bob, 1 game\(s\)\s+bob\s+accuracy\s+10\.0%", report);
    }
}
