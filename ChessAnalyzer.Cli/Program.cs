using System.ComponentModel;
using System.Diagnostics;
using ChessAnalyzer.Cli;
using ChessAnalyzer.Core.Analysis;
using ChessAnalyzer.Core.Chess;
using ChessAnalyzer.Core.ChessCom;

if (args.Length == 0 || args.Contains("--help"))
{
    Console.WriteLine(Options.Usage);
    return args.Length == 0 ? 2 : 0;
}

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

try
{
    Options options = Options.Parse(
        args, DateOnly.FromDateTime(DateTime.Today), Environment.GetEnvironmentVariable("STOCKFISH_PATH"));

    ChessGame[] games = (await LoadPgnAsync(options)).SelectMany(PgnParser.ParseAll).Take(options.Limit).ToArray();
    if (games.Length == 0)
    {
        Console.Error.WriteLine("No game to analyse.");
        return 1;
    }

    Console.Error.WriteLine($"Analysing {games.Length} game(s) at depth {options.Depth} with {options.Workers} worker(s)...");
    var watch = Stopwatch.StartNew();
    IReadOnlyList<GameAnalysis> analyses = await GameAnalyzer.AnalyseAllAsync(
        games,
        async token => await UciEngine.StartAsync(options.Engine, options.Depth, token),
        options.Workers,
        stop.Token);
    Console.Error.WriteLine($"Done in {watch.Elapsed.TotalSeconds:0.00} s.");

    Report.Write(Console.Out, analyses, options.Player);
    return 0;

    async Task<IEnumerable<string>> LoadPgnAsync(Options o)
    {
        if (o.File is not null) return [await File.ReadAllTextAsync(o.File, stop.Token)];

        using var http = new HttpClient();
        return (await new ChessComClient(http).GetGamesAsync(o.User!, o.Month.Year, o.Month.Month, stop.Token))
            .Select(game => game.Pgn);
    }
}
catch (OperationCanceledException) when (stop.IsCancellationRequested)
{
    Console.Error.WriteLine("Stopped.");
    return 130;
}
catch (Win32Exception e)
{
    Console.Error.WriteLine($"The engine could not be started: {e.Message}");
    Console.Error.WriteLine("Install Stockfish (https://stockfishchess.org/download/), then set STOCKFISH_PATH or use --engine.");
    return 1;
}
catch (HttpRequestException e)
{
    Console.Error.WriteLine(e.StatusCode == System.Net.HttpStatusCode.NotFound
        ? "chess.com does not know this player, or has no games for this month."
        : $"chess.com could not be reached: {e.Message}");
    return 1;
}
catch (Exception e) when (e is FormatException or IOException or UnauthorizedAccessException or InvalidOperationException)
{
    Console.Error.WriteLine(e.Message);
    return 1;
}
