using ChessAnalyzer.Core.Chess;
using ChessAnalyzer.ViewModels;

namespace ChessAnalyzer.Views;

public partial class BoardPage : ContentPage
{
    private const int SquareSize = 63;

    public BoardPage(ChessGame game)
    {
        InitializeComponent();
        AddSquares();
        BindingContext = new BoardViewModel(game);
    }

    private void AddSquares()
    {
        for (int i = 0; i < 8; i++)
        {
            Board.RowDefinitions.Add(new RowDefinition(SquareSize));
            Board.ColumnDefinitions.Add(new ColumnDefinition(SquareSize));
        }

        for (int square = 0; square < 64; square++)
        {
            int row = square / 8;
            int column = square % 8;
            var label = new Label
            {
                BackgroundColor = (row + column) % 2 == 0 ? Color.FromArgb("#F0E2C8") : Color.FromArgb("#B88B62"),
                TextColor = Colors.Black,
                FontFamily = "Segoe UI Symbol",
                FontSize = 42,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            };
            label.SetBinding(Label.TextProperty, $"{nameof(BoardViewModel.Squares)}[{square}]");
            Board.Add(label, column, row);
        }
    }
}
