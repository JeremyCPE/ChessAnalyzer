using System.Diagnostics;
using System.Globalization;
using ChessAnalyzer.Core.Chess;

namespace ChessAnalyzer.Core.Analysis;

/// <summary>
/// Drives a UCI engine such as Stockfish, as a separate process, over its standard input and output.
/// One search thread and a fixed depth make the results repeatable.
/// </summary>
public sealed class UciEngine : IChessEngine
{
    private readonly Process _process;
    private readonly int _depth;

    private UciEngine(Process process, int depth)
    {
        _process = process;
        _depth = depth;
    }

    public string Name { get; private set; } = "unknown engine";

    public static async Task<UciEngine> StartAsync(string path, int depth, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(depth, 1);

        Process process = Process.Start(new ProcessStartInfo(path)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        }) ?? throw new InvalidOperationException($"The engine '{path}' did not start.");

        var engine = new UciEngine(process, depth);
        try
        {
            await engine.SendAsync("uci", cancellationToken);
            await engine.ReadUntilAsync("uciok", line =>
            {
                if (line.StartsWith("id name ", StringComparison.Ordinal)) engine.Name = line["id name ".Length..];
            }, cancellationToken);
            await engine.SendAsync("setoption name Threads value 1", cancellationToken);
            await engine.SendAsync("setoption name Hash value 16", cancellationToken);
            await engine.NewGameAsync(cancellationToken);
            return engine;
        }
        catch (Exception e)
        {
            await engine.DisposeAsync();
            if (e is IOException or InvalidOperationException)
                throw new InvalidOperationException($"'{path}' stopped before it answered as a UCI chess engine.", e);
            throw;
        }
    }

    public async Task NewGameAsync(CancellationToken cancellationToken = default)
    {
        await SendAsync("ucinewgame", cancellationToken);
        await SendAsync("isready", cancellationToken);
        await ReadUntilAsync("readyok", onLine: null, cancellationToken);
    }

    public async Task<Evaluation> EvaluateAsync(
        Position start, IEnumerable<Move> moves, CancellationToken cancellationToken = default)
    {
        string moveList = string.Join(' ', moves.Select(move => move.ToUci()));
        await SendAsync($"position fen {start.ToFen()}{(moveList == "" ? "" : " moves " + moveList)}", cancellationToken);
        await SendAsync($"go depth {_depth}", cancellationToken);

        Evaluation evaluation = default;
        string last = await ReadUntilAsync("bestmove", line => evaluation = ReadScore(line) ?? evaluation, cancellationToken);

        if (evaluation is { Centipawns: null, MateIn: null })
            throw new InvalidOperationException("The engine gave no score.");

        string bestMove = last.Split(' ')[1];
        return evaluation with { BestMove = bestMove == "(none)" ? null : bestMove };
    }

    /// <summary>Reads the score of an <c>info</c> line, or null when the line has no exact score.</summary>
    internal static Evaluation? ReadScore(string line)
    {
        string[] words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int score = Array.IndexOf(words, "score");
        if (words is not ["info", ..] || score < 0 || score + 2 >= words.Length) return null;
        if (words.Contains("lowerbound") || words.Contains("upperbound")) return null;

        int value = int.Parse(words[score + 2], CultureInfo.InvariantCulture);
        return words[score + 1] switch
        {
            "cp" => new Evaluation(value, null, null),
            "mate" => new Evaluation(null, value, null),
            _ => null
        };
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await _process.StandardInput.WriteLineAsync("quit");
            await _process.StandardInput.FlushAsync();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await _process.WaitForExitAsync(timeout.Token);
        }
        catch (Exception e) when (e is IOException or OperationCanceledException)
        {
            if (!_process.HasExited) _process.Kill();
        }

        _process.Dispose();
    }

    private async Task SendAsync(string command, CancellationToken cancellationToken)
    {
        await _process.StandardInput.WriteLineAsync(command.AsMemory(), cancellationToken);
        await _process.StandardInput.FlushAsync(cancellationToken);
    }

    private async Task<string> ReadUntilAsync(string expected, Action<string>? onLine, CancellationToken cancellationToken)
    {
        while (await _process.StandardOutput.ReadLineAsync(cancellationToken) is { } line)
        {
            if (line == expected || line.StartsWith(expected + " ", StringComparison.Ordinal)) return line;
            onLine?.Invoke(line);
        }

        throw new InvalidOperationException($"The engine stopped before it answered '{expected}'.");
    }
}
