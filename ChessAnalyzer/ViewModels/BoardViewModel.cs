using System.ComponentModel;
using ChessAnalyzer.Core.Analysis;
using ChessAnalyzer.Core.Chess;

namespace ChessAnalyzer.ViewModels;

/// <summary>Replays a game move by move, and shows what the engine thinks of each move.</summary>
public class BoardViewModel : BindableObject
{
    private const int Depth = 12;
    private const string PieceLetters = "KQRBNPkqrbnp";
    private const string PieceSymbols = "♔♕♖♗♘♙♚♛♜♝♞♟";

    private readonly ChessGame _game;
    private GameAnalysis? _analysis;
    private string _status = "";
    private bool _isAnalysing;
    private int _ply;

    public BoardViewModel(ChessGame game)
    {
        _game = game;
        NextCommand = new Command(() => GoTo(_ply + 1), () => _ply < _game.Moves.Count);
        PreviousCommand = new Command(() => GoTo(_ply - 1), () => _ply > 0);
        AnalyseCommand = new Command(async () => await AnalyseAsync(), () => !_isAnalysing && _analysis is null);
    }

    public Command NextCommand { get; }

    public Command PreviousCommand { get; }

    public Command AnalyseCommand { get; }

    public string Title => $"{_game.White} - {_game.Black}  {_game.Result}";

    /// <summary>One symbol per square, from a8 to h1.</summary>
    public string[] Squares
    {
        get
        {
            Position position = _game.PositionAt(_ply);
            return Enumerable.Range(0, 64).Select(square => Symbol(position[square])).ToArray();
        }
    }

    public string MoveLabel
    {
        get
        {
            if (_ply == 0) return $"Start of the game ({_game.Moves.Count} half-moves)";

            PlayedMove move = _game.Moves[_ply - 1];
            return $"{move.Number}{(move.IsWhite ? "." : "...")} {move.San}  ({_ply}/{_game.Moves.Count})";
        }
    }

    public string AnalysisLabel
    {
        get
        {
            if (_analysis is null) return _status;

            if (_ply == 0)
                return $"Accuracy: White {_analysis.White.Accuracy:0.0}%, Black {_analysis.Black.Accuracy:0.0}%";

            AnalysedMove move = _analysis.Moves[_ply - 1];
            string best = move.BestMove is null ? "best move" : $"best: {move.BestMove}";
            return $"{move.Quality}, {move.Score / 100.0:+0.00;-0.00;0.00}, {best}";
        }
    }

    private static string Symbol(char piece) =>
        piece == '\0' ? "" : PieceSymbols[PieceLetters.IndexOf(piece)].ToString();

    private void GoTo(int ply)
    {
        _ply = ply;
        Refresh();
    }

    private async Task AnalyseAsync()
    {
        _isAnalysing = true;
        _status = "Analysing...";
        Refresh();
        try
        {
            string path = Environment.GetEnvironmentVariable("STOCKFISH_PATH") is { Length: > 0 } value ? value : "stockfish";
            _analysis = await Task.Run(async () =>
            {
                await using UciEngine engine = await UciEngine.StartAsync(path, Depth);
                return await GameAnalyzer.AnalyseAsync(_game, engine);
            });
        }
        catch (Win32Exception)
        {
            _status = "Stockfish was not found. Install it and set STOCKFISH_PATH.";
        }
        catch (Exception e) when (e is InvalidOperationException or IOException)
        {
            _status = $"The analysis failed: {e.Message}";
        }
        finally
        {
            _isAnalysing = false;
            Refresh();
        }
    }

    private void Refresh()
    {
        OnPropertyChanged(nameof(Squares));
        OnPropertyChanged(nameof(MoveLabel));
        OnPropertyChanged(nameof(AnalysisLabel));
        NextCommand.ChangeCanExecute();
        PreviousCommand.ChangeCanExecute();
        AnalyseCommand.ChangeCanExecute();
    }
}
