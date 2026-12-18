using ChessAnalyzer.Core.Analysis;
using ChessAnalyzer.Core.Chess;

namespace ChessAnalyzer.Test;

public class UciEngineTests
{
    [Fact]
    public void Reads_the_score_of_an_info_line()
    {
        Assert.Equal(new Evaluation(-35, null, null), UciEngine.ReadScore("info depth 12 seldepth 18 score cp -35 nodes 1 pv e7e5"));
        Assert.Equal(new Evaluation(null, 3, null), UciEngine.ReadScore("info depth 12 score mate 3 nodes 1"));
    }

    [Theory]
    [InlineData("info depth 12 currmove e2e4 currmovenumber 1")]
    [InlineData("info depth 12 score cp 35 lowerbound nodes 1")]
    [InlineData("info depth 12 score cp 35 upperbound nodes 1")]
    [InlineData("info string score cp")]
    [InlineData("")]
    public void Ignores_a_line_without_an_exact_score(string line) => Assert.Null(UciEngine.ReadScore(line));

    [Fact]
    public async Task Names_the_program_that_is_not_a_chess_engine()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => UciEngine.StartAsync("dotnet", depth: 1));

        Assert.Contains("'dotnet'", error.Message);
    }

    [StockfishFact]
    public async Task Stockfish_finds_a_mate_in_one()
    {
        await using UciEngine engine = await UciEngine.StartAsync(StockfishFactAttribute.Path!, depth: 8);

        Evaluation evaluation = await engine.EvaluateAsync(Position.FromFen("6k1/5ppp/8/8/8/8/8/R3K3 w - - 0 1"), []);

        Assert.StartsWith("Stockfish", engine.Name);
        Assert.Equal(new Evaluation(null, 1, "a1a8"), evaluation);
    }

    [StockfishFact]
    public async Task Stockfish_flags_the_losing_move_of_the_scholars_mate()
    {
        ChessGame game = PgnParser.Parse("1. e4 e5 2. Bc4 Nc6 3. Qh5 Nf6 4. Qxf7#");
        await using UciEngine engine = await UciEngine.StartAsync(StockfishFactAttribute.Path!, depth: 10);

        GameAnalysis analysis = await GameAnalyzer.AnalyseAsync(game, engine);

        Assert.Equal("Nf6", Assert.Single(analysis.Moves, move => move.Quality == MoveQuality.Blunder).Played.San);
    }

    [StockfishFact]
    public async Task Stockfish_gives_the_same_result_with_one_or_several_workers()
    {
        ChessGame[] games =
        [
            PgnParser.Parse("1. e4 e5 2. Nf3 Nc6 3. Bb5 a6 4. Ba4 Nf6"),
            PgnParser.Parse("1. d4 d5 2. c4 e6 3. Nc3 Nf6 4. Bg5 Be7"),
            PgnParser.Parse("1. f3 e5 2. g4 Qh4#")
        ];

        Assert.Equal(await Analyse(workers: 1), await Analyse(workers: 3));

        async Task<AnalysedMove[]> Analyse(int workers) =>
            (await GameAnalyzer.AnalyseAllAsync(
                games,
                async token => await UciEngine.StartAsync(StockfishFactAttribute.Path!, depth: 10, token),
                workers))
            .SelectMany(analysis => analysis.Moves)
            .ToArray();
    }
}

/// <summary>A test that needs a real Stockfish. It is skipped when STOCKFISH_PATH is not set.</summary>
public sealed class StockfishFactAttribute : FactAttribute
{
    public StockfishFactAttribute()
    {
        if (string.IsNullOrEmpty(Path)) Skip = "Set STOCKFISH_PATH to run this test.";
    }

    public static string? Path => Environment.GetEnvironmentVariable("STOCKFISH_PATH");
}
