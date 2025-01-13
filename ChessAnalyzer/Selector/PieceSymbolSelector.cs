//-----------------------------------------------------------------------
// <copyright file="PieceSymbolSelector.cs">
//     Copyright (c) Michael Szvetits. All rights reserved.
// </copyright>
// <author>Michael Szvetits</author>
//-----------------------------------------------------------------------
using Chess.Model.Piece;

namespace ChessAnalyser.Views.Selector
{
    /// <summary>
    /// Represents a template selector which selects the right look for chess piece based on its type.
    /// </summary>
    public class PieceSymbolSelector : IChessPieceVisitor<string>
    {

        /// <summary>
        /// Gets the resource string for the bishop chess piece.
        /// </summary>
        /// <param name="bishop">The bishop chess piece.</param>
        /// <returns>The string identifying the resource in the application resources.</returns>
        public string Visit(Bishop bishop)
        {
            return ToResourceString(bishop, "b");
        }

        /// <summary>
        /// Gets the resource string for the king chess piece.
        /// </summary>
        /// <param name="king">The king chess piece.</param>
        /// <returns>The string identifying the resource in the application resources.</returns>
        public string Visit(King king)
        {
            return ToResourceString(king, "k");
        }

        /// <summary>
        /// Gets the resource string for the knight chess piece.
        /// </summary>
        /// <param name="knight">The knight chess piece.</param>
        /// <returns>The string identifying the resource in the application resources.</returns>
        public string Visit(Knight knight)
        {
            return ToResourceString(knight, "n");
        }

        /// <summary>
        /// Gets the resource string for the pawn chess piece.
        /// </summary>
        /// <param name="pawn">The pawn chess piece.</param>
        /// <returns>The string identifying the resource in the application resources.</returns>
        public string Visit(Pawn pawn)
        {
            return ToResourceString(pawn, "p");
        }

        /// <summary>
        /// Gets the resource string for the queen chess piece.
        /// </summary>
        /// <param name="queen">The queen chess piece.</param>
        /// <returns>The string identifying the resource in the application resources.</returns>
        public string Visit(Queen queen)
        {
            return ToResourceString(queen, "q");
        }

        /// <summary>
        /// Gets the resource string for the rook chess piece.
        /// </summary>
        /// <param name="rook">The rook chess piece.</param>
        /// <returns>The string identifying the resource in the application resources.</returns>
        public string Visit(Rook rook)
        {
            return ToResourceString(rook, "r");
        }

        /// <summary>
        /// Adds a "white" or "black" prefix in front of a chess piece resource string.
        /// </summary>
        /// <param name="piece">The chess piece whose color is analyzed.</param>
        /// <param name="form">The string that is appended to the prefix.</param>
        /// <returns>
        /// Returns "w" + <paramref name="form"/> if the chess piece is white.
        /// Returns "b" + <paramref name="form"/> if the chess piece is back.
        /// </returns>
        private static string ToResourceString(ChessPiece piece, string form)
        {
            return
                piece.Color == Chess.Model.Piece.Color.White
                    ? "w" + form
                    : "b" + form;
        }
    }
}