using ChessAnalyzer.Core.Analysis;
using ChessAnalyzer.Core.Chess;

namespace ChessAnalyzer.Test;

public class GameAnalyzerTests
{
    [Fact]
    public async Task Flags_a_blunder_and_gives_the_better_move()
    {
        ChessGame game = PgnParser.Parse("1. e4 e5 2. Qh5 Ke7 3. Qxe5#");
        await using var engine = new ScriptedEngine(
            new(30, null, "e2e4"), new(-30, null, "e7e5"), new(30, null, "g1f3"),
            new(20, null, "b8c6"), new(null, 1, "h5e5"));

        GameAnalysis analysis = await GameAnalyzer.AnalyseAsync(game, engine);

        Assert.Equal(
            [MoveQuality.Good, MoveQuality.Good, MoveQuality.Good, MoveQuality.Blunder, MoveQuality.Good],
            analysis.Moves.Select(move => move.Quality));
        Assert.Equal([30, 30, -20, 1000, 1000], analysis.Moves.Select(move => move.Score));
        Assert.Equal([0, 0, 50, 1020, 0], analysis.Moves.Select(move => move.CentipawnLoss));
        Assert.Equal([null, null, "Nf3", "Nc6", null], analysis.Moves.Select(move => move.BestMove));
        Assert.Equal((3, 0), (analysis.White.Moves, analysis.White.Blunders));
        Assert.Equal((2, 1), (analysis.Black.Moves, analysis.Black.Blunders));
    }

    [Fact]
    public async Task Scores_a_stalemate_as_a_draw()
    {
        ChessGame game = PgnParser.Parse("""[FEN "7k/8/6K1/8/8/8/8/5Q2 w - - 0 1"] 1. Qf7""");
        await using var engine = new ScriptedEngine(new Evaluation(null, 1, "f1f8"));

        AnalysedMove move = Assert.Single((await GameAnalyzer.AnalyseAsync(game, engine)).Moves);

        Assert.Equal((0, 1000, MoveQuality.Blunder, "Qf8#"), (move.Score, move.CentipawnLoss, move.Quality, move.BestMove));
    }

    [Fact]
    public async Task A_game_without_moves_has_an_empty_summary()
    {
        await using var engine = new ScriptedEngine(new Evaluation(0, null, "e2e4"));

        GameAnalysis analysis = await GameAnalyzer.AnalyseAsync(PgnParser.Parse(""), engine);

        Assert.Equal(new PlayerSummary(0, 0, 0, 0, 0, 0), analysis.White);
    }

    [Theory]
    [InlineData(0, 50)]
    [InlineData(100, 59.1)]
    [InlineData(-100, 40.9)]
    [InlineData(1000, 97.5)]
    public void Converts_a_score_to_a_win_percentage(int centipawns, double expected) =>
        Assert.Equal(expected, GameAnalyzer.WinPercentage(centipawns), precision: 1);

    [Theory]
    [InlineData(0, 100, MoveQuality.Good)]
    [InlineData(4.9, 80.2, MoveQuality.Good)]
    [InlineData(5, 79.8, MoveQuality.Inaccuracy)]
    [InlineData(10, 63.6, MoveQuality.Mistake)]
    [InlineData(15, 50.5, MoveQuality.Blunder)]
    [InlineData(100, 0, MoveQuality.Blunder)]
    public void Grades_a_move(double drop, double accuracy, MoveQuality quality)
    {
        Assert.Equal(accuracy, GameAnalyzer.Accuracy(drop), precision: 1);
        Assert.Equal(quality, GameAnalyzer.Classify(drop));
    }

    [Fact]
    public async Task Several_workers_keep_the_order_and_stop_their_engines()
    {
        ChessGame[] games = Enumerable.Range(0, 20)
            .Select(i => PgnParser.Parse($"""[White "{i}"] 1. e4 e5"""))
            .ToArray();
        List<ScriptedEngine> engines = [];

        IReadOnlyList<GameAnalysis> analyses = await GameAnalyzer.AnalyseAllAsync(games, _ =>
        {
            var engine = new ScriptedEngine(new(30, null, "e2e4"), new(-30, null, "e7e5"), new(30, null, "g1f3"));
            lock (engines) engines.Add(engine);
            return Task.FromResult<IChessEngine>(engine);
        }, workers: 3);

        Assert.Equal(games, analyses.Select(analysis => analysis.Game));
        Assert.InRange(engines.Count, 1, 3);
        Assert.All(engines, engine => Assert.True(engine.IsDisposed));
    }

    /// <summary>Answers with prepared evaluations, from the first one again at each new game.</summary>
    private sealed class ScriptedEngine(params Evaluation[] script) : IChessEngine
    {
        private int _next;

        public bool IsDisposed { get; private set; }

        public async Task NewGameAsync(CancellationToken cancellationToken)
        {
            await Task.Yield();
            _next = 0;
        }

        public async Task<Evaluation> EvaluateAsync(Position start, IEnumerable<Move> moves, CancellationToken cancellationToken)
        {
            await Task.Yield();
            return script[_next++];
        }

        public ValueTask DisposeAsync()
        {
            IsDisposed = true;
            return ValueTask.CompletedTask;
        }
    }
}
