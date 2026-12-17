namespace ChessAnalyzer.Core.Chess;

/// <summary>
/// An immutable chess position: it reads and writes FEN, lists the legal moves and plays them.
/// </summary>
public sealed class Position
{
    public const string StartFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    private static readonly (int Row, int Col)[] KnightSteps =
        [(-2, -1), (-2, 1), (-1, -2), (-1, 2), (1, -2), (1, 2), (2, -1), (2, 1)];

    private static readonly (int Row, int Col)[] BishopSteps = [(-1, -1), (-1, 1), (1, -1), (1, 1)];
    private static readonly (int Row, int Col)[] RookSteps = [(-1, 0), (1, 0), (0, -1), (0, 1)];
    private static readonly (int Row, int Col)[] AllSteps = [.. BishopSteps, .. RookSteps];

    // Upper case for White, lower case for Black, '\0' for an empty square.
    private readonly char[] _board;
    private readonly string _castling;
    private readonly int _enPassant;
    private readonly int _halfMoves;
    private readonly int _fullMove;

    private Position(char[] board, bool whiteToMove, string castling, int enPassant, int halfMoves, int fullMove)
    {
        _board = board;
        WhiteToMove = whiteToMove;
        _castling = castling;
        _enPassant = enPassant;
        _halfMoves = halfMoves;
        _fullMove = fullMove;
    }

    public static Position Start { get; } = FromFen(StartFen);

    public bool WhiteToMove { get; }

    /// <summary>The piece on a square, as a FEN letter, or <c>'\0'</c> when the square is empty.</summary>
    public char this[int square] => _board[square];

    public bool IsCheck => IsAttacked(KingSquare(WhiteToMove), byWhite: !WhiteToMove);

    public static Position FromFen(string fen)
    {
        string[] fields = fen.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length < 4 || fields[1] is not ("w" or "b"))
            throw new FormatException($"'{fen}' is not a valid FEN.");

        string[] rows = fields[0].Split('/');
        if (rows.Length != 8)
            throw new FormatException($"'{fen}' does not have 8 ranks.");

        char[] board = new char[64];
        for (int row = 0; row < 8; row++)
        {
            int col = 0;
            foreach (char c in rows[row])
            {
                if (c is >= '1' and <= '8')
                    col += c - '0';
                else if ("prnbqkPRNBQK".Contains(c) && col < 8)
                    board[row * 8 + col++] = c;
                else
                    throw new FormatException($"'{fen}' has an invalid rank: {rows[row]}.");
            }

            if (col != 8)
                throw new FormatException($"'{fen}' has an invalid rank: {rows[row]}.");
        }

        if (board.Count(c => c == 'K') != 1 || board.Count(c => c == 'k') != 1)
            throw new FormatException($"'{fen}' must have one king per side.");

        if (board[..8].Concat(board[56..]).Any(c => c is 'P' or 'p'))
            throw new FormatException($"'{fen}' has a pawn on the first or last rank.");

        return new Position(
            board,
            fields[1] == "w",
            fields[2] == "-" ? "" : fields[2],
            fields[3] == "-" ? -1 : Move.ParseSquare(fields[3]),
            fields.Length > 4 ? int.Parse(fields[4]) : 0,
            fields.Length > 5 ? int.Parse(fields[5]) : 1);
    }

    public string ToFen()
    {
        var fen = new System.Text.StringBuilder();
        for (int row = 0; row < 8; row++)
        {
            if (row > 0) fen.Append('/');

            int empty = 0;
            for (int col = 0; col < 8; col++)
            {
                char piece = _board[row * 8 + col];
                if (piece == '\0')
                {
                    empty++;
                    continue;
                }

                if (empty > 0) fen.Append(empty);
                empty = 0;
                fen.Append(piece);
            }

            if (empty > 0) fen.Append(empty);
        }

        return fen
            .Append(WhiteToMove ? " w " : " b ")
            .Append(_castling == "" ? "-" : _castling)
            .Append(' ')
            .Append(_enPassant < 0 ? "-" : Move.SquareName(_enPassant))
            .Append($" {_halfMoves} {_fullMove}")
            .ToString();
    }

    public IReadOnlyList<Move> LegalMoves()
    {
        List<Move> legal = [];
        foreach (Move move in PseudoLegalMoves())
        {
            Position next = Play(move);
            if (!next.IsAttacked(next.KingSquare(WhiteToMove), byWhite: !WhiteToMove))
                legal.Add(move);
        }

        return legal;
    }

    /// <summary>Plays a move taken from <see cref="LegalMoves"/>. Legality is not checked again here.</summary>
    public Position Play(Move move)
    {
        char[] board = (char[])_board.Clone();
        char piece = board[move.From];
        bool isPawn = char.ToLowerInvariant(piece) == 'p';
        bool isCapture = board[move.To] != '\0';

        board[move.To] = move.Promotion == '\0' ? piece : Colour(move.Promotion, WhiteToMove);
        board[move.From] = '\0';

        if (isPawn && move.To == _enPassant)
            board[move.To + (WhiteToMove ? 8 : -8)] = '\0';

        if (char.ToLowerInvariant(piece) == 'k' && Math.Abs(move.To - move.From) == 2)
        {
            bool kingSide = move.To > move.From;
            int rookFrom = kingSide ? move.From + 3 : move.From - 4;
            board[(move.From + move.To) / 2] = board[rookFrom];
            board[rookFrom] = '\0';
        }

        bool isDoublePush = isPawn && Math.Abs(move.To - move.From) == 16;

        return new Position(
            board,
            !WhiteToMove,
            RemainingCastling(move),
            isDoublePush ? (move.From + move.To) / 2 : -1,
            isPawn || isCapture ? 0 : _halfMoves + 1,
            WhiteToMove ? _fullMove : _fullMove + 1);
    }

    private static char Colour(char piece, bool white) =>
        white ? char.ToUpperInvariant(piece) : char.ToLowerInvariant(piece);

    private string RemainingCastling(Move move)
    {
        if (_castling == "") return "";

        string remaining = _castling;
        foreach (int square in (ReadOnlySpan<int>)[move.From, move.To])
        {
            remaining = square switch
            {
                60 => remaining.Replace("K", "").Replace("Q", ""),
                63 => remaining.Replace("K", ""),
                56 => remaining.Replace("Q", ""),
                4 => remaining.Replace("k", "").Replace("q", ""),
                7 => remaining.Replace("k", ""),
                0 => remaining.Replace("q", ""),
                _ => remaining
            };
        }

        return remaining;
    }

    private IEnumerable<Move> PseudoLegalMoves()
    {
        for (int from = 0; from < 64; from++)
        {
            char piece = _board[from];
            if (piece == '\0' || char.IsUpper(piece) != WhiteToMove) continue;

            IEnumerable<Move> moves = char.ToLowerInvariant(piece) switch
            {
                'p' => PawnMoves(from),
                'n' => StepMoves(from, KnightSteps, slides: false),
                'b' => StepMoves(from, BishopSteps, slides: true),
                'r' => StepMoves(from, RookSteps, slides: true),
                'q' => StepMoves(from, AllSteps, slides: true),
                _ => StepMoves(from, AllSteps, slides: false).Concat(CastlingMoves(from))
            };

            foreach (Move move in moves)
                yield return move;
        }
    }

    private IEnumerable<Move> StepMoves(int from, (int Row, int Col)[] steps, bool slides)
    {
        foreach ((int rowStep, int colStep) in steps)
        {
            int row = from / 8 + rowStep;
            int col = from % 8 + colStep;
            while (IsOnBoard(row, col))
            {
                int to = row * 8 + col;
                char target = _board[to];
                if (target == '\0' || char.IsUpper(target) != WhiteToMove)
                    yield return new Move(from, to);

                if (target != '\0' || !slides) break;
                row += rowStep;
                col += colStep;
            }
        }
    }

    private IEnumerable<Move> PawnMoves(int from)
    {
        int forward = WhiteToMove ? -8 : 8;
        int startRow = WhiteToMove ? 6 : 1;

        if (_board[from + forward] == '\0')
        {
            foreach (Move move in PawnMovesTo(from, from + forward))
                yield return move;

            if (from / 8 == startRow && _board[from + 2 * forward] == '\0')
                yield return new Move(from, from + 2 * forward);
        }

        foreach (int side in (int[])[-1, 1])
        {
            int col = from % 8 + side;
            if (col is < 0 or > 7) continue;

            int to = from + forward + side;
            char target = _board[to];
            bool captures = target != '\0' && char.IsUpper(target) != WhiteToMove;
            if (captures || to == _enPassant)
            {
                foreach (Move move in PawnMovesTo(from, to))
                    yield return move;
            }
        }
    }

    private static IEnumerable<Move> PawnMovesTo(int from, int to) =>
        to / 8 is 0 or 7 ? "qrbn".Select(piece => new Move(from, to, piece)) : [new Move(from, to)];

    private IEnumerable<Move> CastlingMoves(int from)
    {
        bool opponent = !WhiteToMove;
        if (_castling == "" || from != (WhiteToMove ? 60 : 4) || IsAttacked(from, opponent)) yield break;

        char rook = Colour('r', WhiteToMove);

        // The king may not cross an attacked square. Its arrival square is checked with the other legal moves.
        if (_castling.Contains(Colour('k', WhiteToMove)) && _board[from + 3] == rook
            && IsEmpty(from + 1, from + 2) && !IsAttacked(from + 1, opponent))
            yield return new Move(from, from + 2);

        if (_castling.Contains(Colour('q', WhiteToMove)) && _board[from - 4] == rook
            && IsEmpty(from - 3, from - 1) && !IsAttacked(from - 1, opponent))
            yield return new Move(from, from - 2);
    }

    private bool IsEmpty(int first, int last)
    {
        for (int square = first; square <= last; square++)
        {
            if (_board[square] != '\0') return false;
        }

        return true;
    }

    private int KingSquare(bool white) => Array.IndexOf(_board, white ? 'K' : 'k');

    private bool IsAttacked(int square, bool byWhite)
    {
        int row = square / 8;
        int col = square % 8;

        // A white pawn attacks upwards, so it stands one row below the square.
        int pawnRow = row + (byWhite ? 1 : -1);
        char pawn = Colour('p', byWhite);
        if (PieceAt(pawnRow, col - 1) == pawn || PieceAt(pawnRow, col + 1) == pawn) return true;

        return IsReachedBy(KnightSteps, "n", slides: false)
            || IsReachedBy(AllSteps, "k", slides: false)
            || IsReachedBy(BishopSteps, "bq", slides: true)
            || IsReachedBy(RookSteps, "rq", slides: true);

        bool IsReachedBy((int Row, int Col)[] steps, string pieces, bool slides)
        {
            foreach ((int rowStep, int colStep) in steps)
            {
                int r = row + rowStep;
                int c = col + colStep;
                while (slides && IsOnBoard(r, c) && _board[r * 8 + c] == '\0')
                {
                    r += rowStep;
                    c += colStep;
                }

                char piece = PieceAt(r, c);
                if (piece != '\0' && char.IsUpper(piece) == byWhite && pieces.Contains(char.ToLowerInvariant(piece)))
                    return true;
            }

            return false;
        }
    }

    private char PieceAt(int row, int col) => IsOnBoard(row, col) ? _board[row * 8 + col] : '\0';

    private static bool IsOnBoard(int row, int col) => row is >= 0 and < 8 && col is >= 0 and < 8;
}
