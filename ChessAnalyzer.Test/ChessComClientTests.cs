using System.Net;
using ChessAnalyzer.Core.ChessCom;

namespace ChessAnalyzer.Test;

public class ChessComClientTests
{
    private const string Archive = """
        {"games":[
          {"pgn":"1. e4 *","rules":"chess","white":{"username":"Alice","result":"win"},"black":{"username":"Bob","result":"timeout"}},
          {"pgn":"1. d4 *","rules":"chess","white":{"username":"Carl","result":"win"},"black":{"username":"Alice","result":"resigned"}},
          {"pgn":"1. c4 *","rules":"chess960","white":{"username":"Alice","result":"win"},"black":{"username":"Bob","result":"resigned"}},
          {"rules":"chess","white":{"username":"Alice","result":"win"},"black":{"username":"Bob","result":"resigned"}}
        ]}
        """;

    [Fact]
    public async Task Sends_a_two_digit_month_and_a_user_agent()
    {
        var server = new StubServer(HttpStatusCode.OK, Archive);

        await new ChessComClient(new HttpClient(server)).GetGamesAsync(" Alice ", 2025, 1);

        Assert.Equal("https://api.chess.com/pub/player/alice/games/2025/01", server.Request!.RequestUri!.AbsoluteUri);
        Assert.NotEmpty(server.Request.Headers.UserAgent);
    }

    [Fact]
    public async Task Finds_the_opponent_whatever_the_case_and_leaves_variants_out()
    {
        var client = new ChessComClient(new HttpClient(new StubServer(HttpStatusCode.OK, Archive)));

        IReadOnlyList<ArchivedGame> games = await client.GetGamesAsync("aLiCe", 2025, 1);

        Assert.Equal(
            [new("Alice", "Bob", "win", "1. e4 *"), new("Alice", "Carl", "resigned", "1. d4 *")],
            games);
    }

    [Fact]
    public async Task Reports_an_unknown_player()
    {
        var client = new ChessComClient(new HttpClient(new StubServer(HttpStatusCode.NotFound, "{}")));

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetGamesAsync("nobody", 2025, 1));

        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
    }

    private sealed class StubServer(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }
}
