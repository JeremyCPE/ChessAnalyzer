using System.Collections.Concurrent;
using ChessAnalyzer.Core.Chess;

namespace ChessAnalyzer.Core.Analysis;

/// <summary>
/// Compares each move of a game with the engine's best move.
/// The win percentage, accuracy and thresholds follow the formulas published by Lichess
/// (https://lichess.org/page/accuracy); the game accuracy is a plain average of the moves.
/// </summary>
public static class GameAnalyzer
{
    private const int MaxScore = 1000;

    public static async Task<GameAnalysis> AnalyseAsync(
        ChessGame game, IChessEngine engine, CancellationToken cancellationToken = default)
    {
        await engine.NewGameAsync(cancellationToken);

        List<AnalysedMove> analysed = [];
        List<Move> line = [];
        Evaluation before = await EvaluateAsync(game.Start);

        foreach (PlayedMove played in game.Moves)
        {
            Position position = game.PositionAt(line.Count);
            line.Add(played.Move);
            Evaluation after = await EvaluateAsync(played.After);

            bool isBest = before.BestMove == played.Move.ToUci();
            int best = Score(before);
            int actual = -Score(after);

            // Two searches of the same line can differ a little, so the engine's own move never costs anything.
            int loss = isBest ? 0 : Math.Max(0, best - actual);
            double drop = isBest ? 0 : Math.Max(0, WinPercentage(best) - WinPercentage(actual));

            analysed.Add(new AnalysedMove(
                played,
                played.IsWhite ? actual : -actual,
                loss,
                Accuracy(drop),
                Classify(drop),
                isBest || before.BestMove is null ? null : San.Format(position, FindMove(position, before.BestMove))));

            before = after;
        }

        return new GameAnalysis(game, analysed);

        async Task<Evaluation> EvaluateAsync(Position position)
        {
            if (position.LegalMoves().Count == 0)
                return position.IsCheck ? new Evaluation(null, 0, null) : new Evaluation(0, null, null);

            return await engine.EvaluateAsync(game.Start, line, cancellationToken);
        }
    }

    /// <summary>
    /// Analyses several games at once, with one engine per worker. The results keep the order of the games
    /// and do not depend on the number of workers.
    /// </summary>
    public static async Task<IReadOnlyList<GameAnalysis>> AnalyseAllAsync(
        IReadOnlyList<ChessGame> games,
        Func<CancellationToken, Task<IChessEngine>> startEngine,
        int workers,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(workers, 1);

        GameAnalysis[] results = new GameAnalysis[games.Count];
        ConcurrentBag<IChessEngine> idle = [];
        try
        {
            var options = new ParallelOptions { MaxDegreeOfParallelism = workers, CancellationToken = cancellationToken };
            await Parallel.ForEachAsync(Enumerable.Range(0, games.Count), options, async (index, token) =>
            {
                IChessEngine engine = idle.TryTake(out IChessEngine? ready) ? ready : await startEngine(token);
                try
                {
                    results[index] = await AnalyseAsync(games[index], engine, token);
                }
                finally
                {
                    idle.Add(engine);
                }
            });
        }
        finally
        {
            foreach (IChessEngine engine in idle)
                await engine.DisposeAsync();
        }

        return results;
    }

    /// <summary>Chance to win, from 0 to 100, for a score in centipawns.</summary>
    public static double WinPercentage(int centipawns) =>
        50 + 50 * (2 / (1 + Math.Exp(-0.00368208 * centipawns)) - 1);

    /// <summary>Accuracy of a move, from 0 to 100, for a drop in win percentage.</summary>
    public static double Accuracy(double winPercentageDrop) =>
        Math.Clamp(103.1668 * Math.Exp(-0.04354 * winPercentageDrop) - 3.1669, 0, 100);

    public static MoveQuality Classify(double winPercentageDrop) => winPercentageDrop switch
    {
        >= 15 => MoveQuality.Blunder,
        >= 10 => MoveQuality.Mistake,
        >= 5 => MoveQuality.Inaccuracy,
        _ => MoveQuality.Good
    };

    private static int Score(Evaluation evaluation) => evaluation.MateIn is { } mate
        ? mate > 0 ? MaxScore : -MaxScore
        : Math.Clamp(evaluation.Centipawns ?? 0, -MaxScore, MaxScore);

    private static Move FindMove(Position position, string uci) =>
        position.LegalMoves().First(move => move.ToUci() == uci);
}
