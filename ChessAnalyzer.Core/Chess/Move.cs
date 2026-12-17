namespace ChessAnalyzer.Core.Chess;

/// <summary>
/// A move between two squares. Squares are numbered 0 (a8) to 63 (h1), row by row, as in a FEN.
/// </summary>
/// <param name="Promotion">Lower-case piece letter (q, r, b, n), or <c>'\0'</c> when the move is not a promotion.</param>
public readonly record struct Move(int From, int To, char Promotion = '\0')
{
    /// <summary>Move in the notation used by UCI engines, such as <c>e2e4</c> or <c>a7a8q</c>.</summary>
    public string ToUci() =>
        SquareName(From) + SquareName(To) + (Promotion == '\0' ? "" : Promotion.ToString());

    public override string ToString() => ToUci();

    public static string SquareName(int square) => $"{(char)('a' + square % 8)}{8 - square / 8}";

    public static int ParseSquare(string name)
    {
        if (name is not [>= 'a' and <= 'h', >= '1' and <= '8'])
            throw new FormatException($"'{name}' is not a square.");

        return (8 - (name[1] - '0')) * 8 + (name[0] - 'a');
    }
}
