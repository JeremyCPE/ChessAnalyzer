using ChessAnalyzer.Core.Analysis;
using ChessAnalyzer.Core.Chess;

namespace ChessAnalyzer.Cli;

internal static class Report
{
    public static void Write(TextWriter output, IReadOnlyList<GameAnalysis> analyses, string? player)
    {
        for (int i = 0; i < analyses.Count; i++)
            WriteGame(output, i + 1, analyses[i]);

        if (player is null) return;

        AnalysedMove[] own = analyses
            .SelectMany(analysis => analysis.Moves.Where(move =>
                string.Equals(move.Played.IsWhite ? analysis.Game.White : analysis.Game.Black, player,
                    StringComparison.OrdinalIgnoreCase)))
            .ToArray();
        output.WriteLine($"Total for {player}, {analyses.Count} game(s)");
        output.WriteLine(Summary("  " + player, PlayerSummary.From(own)));
    }

    private static void WriteGame(TextWriter output, int number, GameAnalysis analysis)
    {
        ChessGame game = analysis.Game;
        output.WriteLine($"Game {number}: {game.White} - {game.Black}, {game.Result}");
        output.WriteLine(Summary("  White", analysis.White));
        output.WriteLine(Summary("  Black", analysis.Black));

        foreach (AnalysedMove move in analysis.Moves.Where(move => move.Quality != MoveQuality.Good))
        {
            string moveNumber = $"{move.Played.Number}{(move.Played.IsWhite ? "." : "...")}";
            output.WriteLine(
                $"    {moveNumber,-6} {move.Played.San,-8} {move.Quality,-10} {move.Score / 100.0,6:+0.00;-0.00;0.00}  best: {move.BestMove}");
        }

        output.WriteLine();
    }

    private static string Summary(string label, PlayerSummary summary) =>
        $"{label,-16} accuracy {summary.Accuracy,5:0.0}%  average loss {summary.AverageCentipawnLoss,5:0.0} cp  " +
        $"inaccuracies {summary.Inaccuracies}, mistakes {summary.Mistakes}, blunders {summary.Blunders}  ({summary.Moves} moves)";
}
