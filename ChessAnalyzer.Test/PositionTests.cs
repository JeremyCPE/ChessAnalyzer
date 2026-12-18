using ChessAnalyzer.Core.Chess;

namespace ChessAnalyzer.Test;

public class PositionTests
{
    // Reference counts: https://www.chessprogramming.org/Perft_Results
    [Theory]
    [InlineData(Position.StartFen, 4, 197_281)]
    [InlineData("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 3, 97_862)]
    [InlineData("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 4, 43_238)]
    [InlineData("r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1", 3, 9_467)]
    [InlineData("rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8", 3, 62_379)]
    [InlineData("r4rk1/1pp1qppp/p1np1n2/2b1p1B1/2B1P1b1/P1NP1N2/1PP1QPPP/R4RK1 w - - 0 10", 3, 89_890)]
    public void Counts_the_same_legal_moves_as_the_reference(string fen, int depth, long expected) =>
        Assert.Equal(expected, CountLines(Position.FromFen(fen), depth));

    [Theory]
    [InlineData(Position.StartFen)]
    [InlineData("rnbqkbnr/pp1ppppp/8/2p5/4P3/8/PPPP1PPP/RNBQKBNR w KQkq c6 0 2")]
    [InlineData("8/8/8/4k3/8/8/4K3/8 b - - 49 120")]
    public void Writes_the_FEN_it_has_read(string fen) => Assert.Equal(fen, Position.FromFen(fen).ToFen());

    [Theory]
    [InlineData("")]
    [InlineData("8/8/8/8/8/8/8 w - -")]
    [InlineData("8/8/8/8/8/8/8/8 w - - 0 1")]
    [InlineData("4k3/8/8/8/8/8/8/4K4 w - - 0 1")]
    [InlineData("4k2P/8/8/8/8/8/8/4K3 w - - 0 1")]
    [InlineData("4k3/8/8/8/8/8/8/4K3 x - - 0 1")]
    [InlineData("4k3/8/8/8/8/8/8/4K3 w - e9 0 1")]
    public void Refuses_an_invalid_FEN(string fen) => Assert.Throws<FormatException>(() => Position.FromFen(fen));

    private static long CountLines(Position position, int depth)
    {
        IReadOnlyList<Move> moves = position.LegalMoves();
        return depth == 1 ? moves.Count : moves.Sum(move => CountLines(position.Play(move), depth - 1));
    }
}
