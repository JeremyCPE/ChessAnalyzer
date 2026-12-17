using System.Collections.ObjectModel;
using System.Net;
using System.Windows.Input;
using ChessAnalyzer.Core.Chess;
using ChessAnalyzer.Core.ChessCom;
using ChessAnalyzer.Views;

namespace ChessAnalyzer.ViewModels;

/// <summary>Lists the chess.com games of a player for one month.</summary>
public class MainViewModel : BindableObject
{
    private readonly ChessComClient _chessCom;
    private string _username = "";
    private bool _isLoading;

    public MainViewModel(ChessComClient chessCom)
    {
        _chessCom = chessCom;
        GetGamesCommand = new Command(async () => await GetGamesAsync(), () => !IsLoading && Username.Trim() != "");
        OpenGameCommand = new Command<ArchivedGame>(async game => await OpenGameAsync(game));
    }

    public ObservableCollection<ArchivedGame> Games { get; } = [];

    public Command GetGamesCommand { get; }

    public ICommand OpenGameCommand { get; }

    public DateTime Month { get; set; } = DateTime.Today;

    public string Username
    {
        get => _username;
        set
        {
            _username = value ?? "";
            OnPropertyChanged();
            GetGamesCommand.ChangeCanExecute();
        }
    }

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            _isLoading = value;
            OnPropertyChanged();
            GetGamesCommand.ChangeCanExecute();
        }
    }

    private async Task GetGamesAsync()
    {
        IsLoading = true;
        Games.Clear();
        try
        {
            foreach (ArchivedGame game in await _chessCom.GetGamesAsync(Username, Month.Year, Month.Month))
                Games.Add(game);
        }
        catch (HttpRequestException e)
        {
            string message = e.StatusCode == HttpStatusCode.NotFound
                ? "chess.com does not know this player, or has no games for this month."
                : "chess.com could not be reached. Please try again later.";
            await Shell.Current.DisplayAlertAsync("No games", message, "OK");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private static async Task OpenGameAsync(ArchivedGame game)
    {
        try
        {
            await Shell.Current.Navigation.PushAsync(new BoardPage(PgnParser.Parse(game.Pgn)));
        }
        catch (FormatException e)
        {
            await Shell.Current.DisplayAlertAsync("This game could not be read", e.Message, "OK");
        }
    }
}
