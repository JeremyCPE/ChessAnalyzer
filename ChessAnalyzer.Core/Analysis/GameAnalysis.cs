using ChessAnalyzer.Core.Chess;

namespace ChessAnalyzer.Core.Analysis;

public enum MoveQuality
{
    Good,
    Inaccuracy,
    Mistake,
    Blunder
}

/// <param name="Score">Score after the move in centipawns, seen by White, limited to ±1000.</param>
/// <param name="CentipawnLoss">What the move cost compared with the best move.</param>
/// <param name="Accuracy">0 to 100.</param>
/// <param name="BestMove">The move that the engine preferred, or null when it agrees with the player.</param>
public sealed record AnalysedMove(
    PlayedMove Played, int Score, int CentipawnLoss, double Accuracy, MoveQuality Quality, string? BestMove);

public sealed record PlayerSummary(
    int Moves, double Accuracy, double AverageCentipawnLoss, int Inaccuracies, int Mistakes, int Blunders)
{
    public static PlayerSummary From(IReadOnlyCollection<AnalysedMove> moves) => new(
        moves.Count,
        moves.Count == 0 ? 0 : moves.Average(move => move.Accuracy),
        moves.Count == 0 ? 0 : moves.Average(move => move.CentipawnLoss),
        moves.Count(move => move.Quality == MoveQuality.Inaccuracy),
        moves.Count(move => move.Quality == MoveQuality.Mistake),
        moves.Count(move => move.Quality == MoveQuality.Blunder));
}

public sealed record GameAnalysis(ChessGame Game, IReadOnlyList<AnalysedMove> Moves)
{
    public PlayerSummary White { get; } = PlayerSummary.From(Moves.Where(move => move.Played.IsWhite).ToArray());

    public PlayerSummary Black { get; } = PlayerSummary.From(Moves.Where(move => !move.Played.IsWhite).ToArray());
}
