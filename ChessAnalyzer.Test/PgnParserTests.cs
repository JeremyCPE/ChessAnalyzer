using System.Text.Json;
using ChessAnalyzer.Core.Chess;

namespace ChessAnalyzer.Test;

public class PgnParserTests
{
    private const string Tags = """
        [Event "Live Chess"]
        [Site "Chess.com"]
        [White "Alice"]
        [Black "Bob"]
        [Result "0-1"]
        [CurrentPosition "r1b5/ppR4R/4pkp1/4n3/4p1r1/8/PPP3P1/2K5 w - -"]

        """;

    private const string PgnWithClocks = Tags + """
        1. e4 {[%clk 0:10:00]} 1... g6 {[%clk 0:09:57.4]}
        2. d4 {[%clk 0:09:55.6]} 2... Bg7 {[%clk 0:09:56.3]}
        3. Nf3 {[%clk 0:09:54.9]} 3... e6 {[%clk 0:09:55.7]} 4. h4 {[%clk 1:09:48.8]}
        """;

    [Fact]
    public void Reads_the_tags()
    {
        ChessGame game = PgnParser.Parse(PgnWithClocks);

        Assert.Equal(("Alice", "Bob", "0-1"), (game.White, game.Black, game.Result));
        Assert.Equal("r1b5/ppR4R/4pkp1/4n3/4p1r1/8/PPP3P1/2K5 w - -", game.Tags["CurrentPosition"]);
    }

    [Fact]
    public void Reads_the_moves_and_their_clocks()
    {
        ChessGame game = PgnParser.Parse(PgnWithClocks);

        Assert.Equal(["e4", "g6", "d4", "Bg7", "Nf3", "e6", "h4"], game.Moves.Select(move => move.San));
        Assert.Equal([1, 1, 2, 2, 3, 3, 4], game.Moves.Select(move => move.Number));
        Assert.Equal([true, false, true, false, true, false, true], game.Moves.Select(move => move.IsWhite));
        Assert.Equal(TimeSpan.FromMinutes(10), game.Moves[0].Clock);
        Assert.Equal(new TimeSpan(0, 0, 9, 57, 400), game.Moves[1].Clock);
        Assert.Equal(new TimeSpan(0, 1, 9, 48, 800), game.Moves[6].Clock);
    }

    [Fact]
    public void Reads_moves_without_clocks()
    {
        ChessGame game = PgnParser.Parse(Tags + "1. e4 1... g6 2. d4 2... Bg7 3. Nf3 3... e6 4. h4");

        Assert.Equal(7, game.Moves.Count);
        Assert.All(game.Moves, move => Assert.Null(move.Clock));
    }

    [Fact]
    public void An_empty_text_gives_an_empty_game()
    {
        ChessGame game = PgnParser.Parse("");

        Assert.Empty(game.Tags);
        Assert.Empty(game.Moves);
        Assert.Equal(Position.StartFen, game.Final.ToFen());
    }

    [Fact]
    public void Skips_variations_comments_and_glyphs()
    {
        ChessGame game = PgnParser.Parse("1. e4! $1 (1. d4 d5 (1... Nf6 2. c4)) 1... e5 {Nc3 is fine} 2. Nf3 ; Bc4\n2... Nc6 *");

        Assert.Equal(["e4!", "e5", "Nf3", "Nc6"], game.Moves.Select(move => move.San));
    }

    [Fact]
    public void Reads_several_games()
    {
        ChessGame[] games = PgnParser.ParseAll("""
            [White "A"]
            1. e4 e5 1-0
            [White "B"]
            1. d4 1/2-1/2
            """).ToArray();

        Assert.Equal([("A", 2), ("B", 1)], games.Select(game => (game.White, game.Moves.Count)));
    }

    [Fact]
    public void Starts_from_the_FEN_tag()
    {
        ChessGame game = PgnParser.Parse("""[FEN "4k3/8/8/8/8/8/4p3/K7 b - - 0 40"] 40... e1=Q+ 41. Ka2""");

        Assert.Equal([(40, false), (41, true)], game.Moves.Select(move => (move.Number, move.IsWhite)));
    }

    [Fact]
    public void Refuses_an_illegal_move() =>
        Assert.Throws<FormatException>(() => PgnParser.Parse("1. e4 e5 2. Ke3"));

    [Fact]
    public void Real_games_end_on_the_position_given_by_chess_com()
    {
        using JsonDocument data = JsonDocument.Parse(File.ReadAllText("Data/games.json"));
        JsonElement[] games = data.RootElement.GetProperty("games").EnumerateArray().ToArray();

        Assert.Equal(70, games.Length);
        Assert.All(games, game =>
        {
            ChessGame parsed = PgnParser.Parse(game.GetProperty("pgn").GetString()!);
            Assert.Equal(Board(game.GetProperty("fen").GetString()!), Board(parsed.Final.ToFen()));
        });

        // Pieces, side to move and castling rights. Programs do not agree on when to write the en passant square.
        static string Board(string fen) => string.Join(' ', fen.Split(' ')[..3]);
    }
}
