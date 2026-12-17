namespace ChessAnalyzer.Core.Chess;

/// <summary>A move as it was played, with the position it leads to.</summary>
/// <param name="Clock">Time left for the player after the move, when the PGN gives it.</param>
public sealed record PlayedMove(int Number, bool IsWhite, string San, Move Move, Position After, TimeSpan? Clock);

/// <summary>A game read from a PGN. Every move has been checked against the rules.</summary>
public sealed record ChessGame(IReadOnlyDictionary<string, string> Tags, Position Start, IReadOnlyList<PlayedMove> Moves)
{
    public string White => Tag("White");

    public string Black => Tag("Black");

    public string Result => Tag("Result");

    public Position Final => Moves.Count == 0 ? Start : Moves[^1].After;

    /// <summary>The position after the given number of half-moves; 0 is the start of the game.</summary>
    public Position PositionAt(int ply) => ply == 0 ? Start : Moves[ply - 1].After;

    private string Tag(string name) => Tags.GetValueOrDefault(name, "?");
}
