namespace ChessAnalyzer.Core.Chess;

/// <summary>Converts between moves and the notation used in PGN files, such as <c>Nbd7</c> or <c>exd8=Q+</c>.</summary>
public static class San
{
    public static Move Parse(Position position, string san)
    {
        string wanted = Normalise(san);
        IReadOnlyList<Move> legal = position.LegalMoves();

        foreach (Move move in legal)
        {
            if (Describe(position, move, legal) == wanted) return move;
        }

        // Some programs write more of the origin square than needed (Ngf3 or Ng1f3 for Nf3).
        Move[] matches = legal.Where(move => IsLongForm(position, move, wanted)).ToArray();
        return matches.Length == 1
            ? matches[0]
            : throw new FormatException($"'{san}' is not a legal move in {position.ToFen()}.");
    }

    public static string Format(Position position, Move move)
    {
        Position next = position.Play(move);
        string suffix = !next.IsCheck ? "" : next.LegalMoves().Count == 0 ? "#" : "+";
        return Describe(position, move, position.LegalMoves()) + suffix;
    }

    private static string Normalise(string san) => san.TrimEnd('+', '#', '!', '?').Replace('0', 'O');

    private static string Describe(Position position, Move move, IReadOnlyList<Move> legal)
    {
        char piece = char.ToUpperInvariant(position[move.From]);
        if (piece == 'K' && Math.Abs(move.To - move.From) == 2)
            return move.To > move.From ? "O-O" : "O-O-O";

        string from = Move.SquareName(move.From);
        string to = Move.SquareName(move.To);

        if (piece == 'P')
        {
            string pawnMove = from[0] == to[0] ? to : $"{from[0]}x{to}";
            return move.Promotion == '\0' ? pawnMove : $"{pawnMove}={char.ToUpperInvariant(move.Promotion)}";
        }

        Move[] rivals = legal
            .Where(other => other.To == move.To && other.From != move.From && position[other.From] == position[move.From])
            .ToArray();

        string origin = "";
        if (rivals.Length > 0)
        {
            bool fileIsEnough = rivals.All(other => other.From % 8 != move.From % 8);
            bool rankIsEnough = rivals.All(other => other.From / 8 != move.From / 8);
            origin = fileIsEnough ? from[..1] : rankIsEnough ? from[1..] : from;
        }

        return $"{piece}{origin}{(position[move.To] == '\0' ? "" : "x")}{to}";
    }

    private static bool IsLongForm(Position position, Move move, string wanted)
    {
        char piece = char.ToUpperInvariant(position[move.From]);
        if (piece is 'P' or 'K') return false;

        string from = Move.SquareName(move.From);
        string to = (position[move.To] == '\0' ? "" : "x") + Move.SquareName(move.To);
        return wanted == $"{piece}{from[0]}{to}" || wanted == $"{piece}{from[1]}{to}" || wanted == $"{piece}{from}{to}";
    }
}
