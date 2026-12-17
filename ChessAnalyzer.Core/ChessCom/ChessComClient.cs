using System.Net.Http.Json;

namespace ChessAnalyzer.Core.ChessCom;

/// <summary>A finished game of a chess.com player, as listed in the monthly archive.</summary>
/// <param name="Result">The player's result in chess.com words, such as <c>win</c> or <c>timeout</c>.</param>
public sealed record ArchivedGame(string Player, string Opponent, string Result, string Pgn);

/// <summary>Reads the public chess.com API (https://www.chess.com/news/view/published-data-api). No key is needed.</summary>
public sealed class ChessComClient(HttpClient http)
{
    /// <summary>Lists the standard chess games of a month. Variants such as Chess960 are left out.</summary>
    public async Task<IReadOnlyList<ArchivedGame>> GetGamesAsync(
        string username, int year, int month, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(username);
        username = username.Trim();

        // The API needs a two-digit month, and it refuses requests without a User-Agent.
        string url = $"https://api.chess.com/pub/player/{Uri.EscapeDataString(username.ToLowerInvariant())}/games/{year:D4}/{month:D2}";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd("dotnet-chess-client/1.0");

        using HttpResponseMessage response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        Archive? archive = await response.Content.ReadFromJsonAsync<Archive>(cancellationToken);
        return (archive?.Games ?? [])
            .Where(game => game.Rules == "chess" && !string.IsNullOrEmpty(game.Pgn))
            .Select(game => ToArchivedGame(username, game))
            .ToArray();
    }

    private static ArchivedGame ToArchivedGame(string username, Game game)
    {
        bool isWhite = string.Equals(game.White.Username, username, StringComparison.OrdinalIgnoreCase);
        (Player player, Player opponent) = isWhite ? (game.White, game.Black) : (game.Black, game.White);
        return new ArchivedGame(player.Username, opponent.Username, player.Result, game.Pgn!);
    }

    private sealed record Archive(Game[] Games);

    private sealed record Game(string? Pgn, string Rules, Player White, Player Black);

    private sealed record Player(string Username, string Result);
}
