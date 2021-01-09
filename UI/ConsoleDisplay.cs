using System;
using ChessConsole.Model;

namespace ChessConsole.UI
{
    public static class ConsoleDisplay
    {
        public static void Display(Chessboard board, System.Collections.Generic.ISet<Position>? highlightedSquares = null)
        {
            Console.Clear();
            PrintHeader(board);
            for (int y = 7; y >= 0; y--)
            {
                Console.Write(y + 1);
                Console.Write(" ");
                for (int x = 0; x < 8; x++)
                {
                    var squarePosition = new Position((sbyte)x, (sbyte)y);
                    var piece = board.GetPiece(squarePosition);
                    bool isDarkSquare = ((x + y) & 1) == 1;
                    // Background colors: light green and beige
                    string backgroundColorCode = isDarkSquare ? "\x1b[48;5;151m" : "\x1b[48;5;230m";
                    // Highlight moves: use a stronger green background
                    if (highlightedSquares != null && highlightedSquares.Contains(squarePosition))
                    {
                        backgroundColorCode = "\x1b[48;5;114m"; // highlight background
                    }
                    // Foreground (piece) colors: white and dark brown; for empty squares a subtle contrasting tone
                    string foregroundColorCode = piece == null
                        ? (isDarkSquare ? "\x1b[38;5;65m" : "\x1b[38;5;101m")
                        : (piece.Color == PlayerColor.White ? "\x1b[97m" : "\x1b[38;5;130m");
                    string pieceSymbol = ToPieceSymbol(piece);
                    Console.Write(backgroundColorCode);
                    Console.Write(foregroundColorCode);
                    Console.Write(" ");
                    Console.Write(pieceSymbol);
                    Console.Write(" ");
                    Console.Write("\x1b[0m");
                }
                Console.WriteLine();
            }
            Console.WriteLine();
            // Print file labels aligned to squares (each square is 3 characters wide: " _X_")
            Console.Write("  ");
            for (int x = 0; x < 8; x++)
            {
                char fileLetter = (char)('a' + x);
                Console.Write($" {fileLetter} ");
            }
            Console.WriteLine();
            Console.WriteLine();
        }

        private static void PrintHeader(Chessboard board)
        {
            var player = board.CurrentTurn;
            Console.WriteLine($"Turn: {player.Name} ({player.Color})");
            var color = player.Color;
            if (board.IsCheckmate(color))
            {
                Console.WriteLine("Checkmate!");
            }
            else if (board.IsStalemate(color))
            {
                Console.WriteLine("Stalemate.");
            }
            else if (board.IsInCheck(color))
            {
                Console.WriteLine("Check!");
            }

            if (board.IsFiftyMoveRuleDraw())
            {
                Console.WriteLine("50-move rule draw.");
            }
            if (board.IsThreefoldRepetition())
            {
                Console.WriteLine("Threefold repetition draw.");
            }
            if (board.IsDeadPosition())
            {
                Console.WriteLine("Dead position draw.");
            }
            Console.WriteLine();
        }

        private static string ToPieceSymbol(ChessPiece? piece)
        {
            if (piece == null) return "·"; // middle dot for empty
            return piece.Color == PlayerColor.White
                ? piece.Type switch
                {
                    PieceType.King => "K",
                    PieceType.Queen => "Q",
                    PieceType.Rook => "R",
                    PieceType.Bishop => "B",
                    PieceType.Knight => "N",
                    PieceType.Pawn => "P",
                    _ => "?"
                }
                : piece.Type switch
                {
                    PieceType.King => "k",
                    PieceType.Queen => "q",
                    PieceType.Rook => "r",
                    PieceType.Bishop => "b",
                    PieceType.Knight => "n",
                    PieceType.Pawn => "p",
                    _ => "?"
                };
        }
    }
}
