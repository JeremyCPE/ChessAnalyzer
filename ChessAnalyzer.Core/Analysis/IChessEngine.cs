using ChessAnalyzer.Core.Chess;

namespace ChessAnalyzer.Core.Analysis;

/// <summary>An engine score, seen by the side to move.</summary>
/// <param name="Centipawns">Score in hundredths of a pawn, when there is no forced mate.</param>
/// <param name="MateIn">Moves to mate: positive when the side to move mates, zero or negative when it is mated.</param>
/// <param name="BestMove">Best move in UCI notation, or null when the game is over.</param>
public readonly record struct Evaluation(int? Centipawns, int? MateIn, string? BestMove);

public interface IChessEngine : IAsyncDisposable
{
    /// <summary>Tells the engine that the next positions belong to another game.</summary>
    Task NewGameAsync(CancellationToken cancellationToken = default);

    /// <summary>Evaluates the position reached after the given moves.</summary>
    Task<Evaluation> EvaluateAsync(Position start, IEnumerable<Move> moves, CancellationToken cancellationToken = default);
}
