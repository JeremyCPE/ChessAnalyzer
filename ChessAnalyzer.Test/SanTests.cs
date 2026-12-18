using ChessAnalyzer.Core.Chess;

namespace ChessAnalyzer.Test;

public class SanTests
{
    [Theory]
    [InlineData("4k3/8/8/8/8/8/8/R3K2R w KQ - 0 1", "O-O", "e1g1")]
    [InlineData("4k3/8/8/8/8/8/8/R3K2R w KQ - 0 1", "O-O-O", "e1c1")]
    [InlineData("3r2k1/4P3/8/8/8/8/8/4K3 w - - 0 1", "exd8=N", "e7d8n")]
    [InlineData("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1", "exd6", "e5d6")]
    [InlineData("4k3/8/8/8/8/8/3K4/R6R w - - 0 1", "Rhe1+", "h1e1")]
    [InlineData("R7/6k1/8/8/8/8/3K4/R7 w - - 0 1", "R1a4", "a1a4")]
    [InlineData("6k1/5ppp/8/8/8/8/8/R3K3 w - - 0 1", "Ra8#", "a1a8")]
    // Both knights could reach c3, but the one on e2 is pinned, so the move needs no origin.
    [InlineData("4k3/8/8/8/4r3/8/4N3/1N2K3 w - - 0 1", "Nc3", "b1c3")]
    public void Reads_and_writes_a_move(string fen, string san, string uci)
    {
        Position position = Position.FromFen(fen);
        Move move = San.Parse(position, san);

        Assert.Equal(uci, move.ToUci());
        Assert.Equal(san, San.Format(position, move));
    }

    [Theory]
    [InlineData("Ngf3")]
    [InlineData("N1f3")]
    [InlineData("Ng1f3")]
    [InlineData("Nf3!?")]
    public void Accepts_other_spellings(string san) =>
        Assert.Equal("g1f3", San.Parse(Position.Start, san).ToUci());

    [Theory]
    [InlineData("Nd2")]
    [InlineData("e5")]
    [InlineData("O-O")]
    [InlineData("")]
    public void Refuses_a_move_that_is_not_legal(string san) =>
        Assert.Throws<FormatException>(() => San.Parse(Position.Start, san));
}
