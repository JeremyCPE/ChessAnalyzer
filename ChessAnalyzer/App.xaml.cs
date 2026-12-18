using ChessAnalyzer.Core.Chess;
using ChessAnalyzer.Views;

namespace ChessAnalyzer;

public partial class App : Application
{
    public App() => InitializeComponent();

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var shell = new AppShell();

        // "ChessAnalyzer.exe game.pgn" opens the game directly.
        if (Environment.GetCommandLineArgs() is [_, var path, ..] && File.Exists(path))
            shell.Loaded += async (_, _) => await OpenFileAsync(shell, path);

        return new Window(shell) { Title = "ChessAnalyzer", Width = 800, Height = 620 };
    }

    private static async Task OpenFileAsync(AppShell shell, string path)
    {
        try
        {
            ChessGame game = PgnParser.Parse(await File.ReadAllTextAsync(path));
            await shell.Navigation.PushAsync(new BoardPage(game));
        }
        catch (Exception e) when (e is FormatException or IOException or UnauthorizedAccessException)
        {
            await shell.DisplayAlertAsync("This file could not be opened", e.Message, "OK");
        }
    }
}
