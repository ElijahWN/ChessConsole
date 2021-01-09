using System;
using System.Collections.Generic;
using System.Linq;
using ChessConsole.Model;

namespace ChessConsole.UI
{
    public static class ConsoleGame
    {
        public static void Run()
        {
            var board = new Chessboard("White", "Black");
            HashSet<Position>? highlightedSquares = null;
            PlayerColor? pendingDrawOfferFrom = null;
            bool running = true;
            while (running)
            {
                ConsoleDisplay.Display(board, highlightedSquares);
                if (pendingDrawOfferFrom.HasValue)
                {
                    var offerer = pendingDrawOfferFrom.Value;
                    Console.WriteLine($"Draw offer from {offerer}. Type 'accept' to accept or 'decline' to refuse.");
                }
                var legal = board.GetAllLegalMovesForCurrent().ToList();
                var toMove = board.CurrentTurn.Color;

                if (legal.Count == 0)
                {
                    if (board.IsInCheck(toMove))
                    {
                        Console.WriteLine("Game over: Checkmate.");
                    }
                    else
                    {
                        Console.WriteLine("Game over: Stalemate.");
                    }
                    break;
                }

                if (board.IsFiftyMoveRuleDraw()) { Console.WriteLine("Draw by 50-move rule."); break; }
                if (board.IsThreefoldRepetition()) { Console.WriteLine("Draw by threefold repetition."); break; }
                if (board.IsDeadPosition()) { Console.WriteLine("Draw by dead position."); break; }

                Console.WriteLine("Type 'help' to list all legal moves. Other commands: 'resign', 'quit'.");
                if (pendingDrawOfferFrom.HasValue && pendingDrawOfferFrom.Value != toMove)
                {
                    Console.WriteLine("You may also type 'accept' to accept the draw or 'decline' to refuse.");
                }
                Console.Write("Select a piece (e.g., e2): ");
                var input = Console.ReadLine();
                if (input == null) continue;
                input = input.Trim();
                if (input.Equals("quit", StringComparison.OrdinalIgnoreCase)) break;
                if (input.Equals("resign", StringComparison.OrdinalIgnoreCase))
                {
                    var winner = toMove == PlayerColor.White ? PlayerColor.Black : PlayerColor.White;
                    Console.WriteLine($"{toMove} resigns. {winner} wins.");
                    break;
                }
                if (input.Equals("accept", StringComparison.OrdinalIgnoreCase))
                {
                    if (pendingDrawOfferFrom.HasValue && pendingDrawOfferFrom.Value != toMove)
                    {
                        Console.WriteLine("Draw agreed.");
                        break;
                    }
                    Console.WriteLine("No pending draw offer to accept.");
                    ContinuePrompt();
                    continue;
                }
                if (input.Equals("decline", StringComparison.OrdinalIgnoreCase))
                {
                    if (pendingDrawOfferFrom.HasValue && pendingDrawOfferFrom.Value != toMove)
                    {
                        Console.WriteLine("Draw offer declined.");
                        pendingDrawOfferFrom = null;
                    }
                    else
                    {
                        Console.WriteLine("No pending draw offer to decline.");
                    }
                    ContinuePrompt();
                    continue;
                }
                if (input.Equals("help", StringComparison.OrdinalIgnoreCase))
                {
                    PrintAllLegalMoves(board, legal);
                    ContinuePrompt();
                    continue;
                }

                if (!Position.TryParse(input, out var from))
                {
                    Console.WriteLine("Invalid square.");
                    ContinuePrompt();
                    continue;
                }
                var piece = board.GetPiece(from);
                if (piece == null || piece.Color != toMove)
                {
                    Console.WriteLine("No selectable piece at that square.");
                    ContinuePrompt();
                    continue;
                }
                var legalFrom = legal.Where(m => m.From.Equals(from)).ToList();
                if (legalFrom.Count == 0)
                {
                    Console.WriteLine("That piece has no legal moves.");
                    ContinuePrompt();
                    continue;
                }

                highlightedSquares = new HashSet<Position>(legalFrom.Select(m => m.To));
                ConsoleDisplay.Display(board, highlightedSquares);
                Console.WriteLine($"Selected {PieceName(piece)} at {from}.");
                PrintMovesForPiece(board, piece, legalFrom);
                Console.Write("Enter destination (e.g., e4), 'cancel' or 'help': ");
                var destinationInput = Console.ReadLine();
                if (destinationInput == null) continue;
                destinationInput = destinationInput.Trim();
                if (destinationInput.Equals("cancel", StringComparison.OrdinalIgnoreCase)) continue;
                if (destinationInput.Equals("help", StringComparison.OrdinalIgnoreCase))
                {
                    PrintAllLegalMoves(board, legal);
                    ContinuePrompt();
                    continue;
                }
                if (!Position.TryParse(destinationInput, out var to))
                {
                    Console.WriteLine("Invalid destination square.");
                    ContinuePrompt();
                    continue;
                }

                var candidateMoves = legalFrom.Where(m => m.To.Equals(to)).ToList();
                if (candidateMoves.Count == 0)
                {
                    Console.WriteLine("That move is not legal.");
                    ContinuePrompt();
                    continue;
                }

                PieceType? promo = null;
                var anyPromo = candidateMoves.Any(m => m.PromotionTo.HasValue);
                if (anyPromo && candidateMoves.Count > 1)
                {
                    // promotion choice required
                    promo = PromptPromotion();
                    if (promo == null)
                    {
                        Console.WriteLine("Promotion cancelled.");
                        ContinuePrompt();
                        continue;
                    }
                }
                else if (anyPromo)
                {
                    promo = candidateMoves.First().PromotionTo; // already specific
                }

                if (!board.TryMove(from, to, promo, out var error))
                {
                    Console.WriteLine(error);
                    ContinuePrompt();
                    continue;
                }
                // After a successful move, optionally offer draw
                highlightedSquares = null;
                ConsoleDisplay.Display(board);
                Console.Write("Type 'offer' to offer a draw, or press ENTER to continue: ");
                var postMoveInput = Console.ReadLine();
                if (postMoveInput != null && postMoveInput.Trim().Equals("offer", StringComparison.OrdinalIgnoreCase))
                {
                    var offerFrom = toMove; // the mover
                    var opponent = offerFrom == PlayerColor.White ? PlayerColor.Black : PlayerColor.White;
                    Console.WriteLine($"Draw offered to {opponent}.");
                    pendingDrawOfferFrom = offerFrom;
                    ContinuePrompt();
                }
            }
        }

        private static void PrintAllLegalMoves(Chessboard board, List<Move> legalMoves)
        {
            Console.WriteLine("Legal moves:");
            foreach (var move in legalMoves.OrderBy(m => m.From.Y).ThenBy(m => m.From.X))
            {
                var algebraicNotation = ToAlgebraicNotation(board, move);
                Console.WriteLine($" - {algebraicNotation}");
            }
        }

        private static void PrintMovesForPiece(Chessboard board, ChessPiece piece, List<Move> moves)
        {
            Console.WriteLine("Moves:");
            foreach (var move in moves.OrderBy(m => m.To.Y).ThenBy(m => m.To.X))
            {
                Console.WriteLine($" - {ToAlgebraicNotation(board, move)}");
            }
        }

        private static void ContinuePrompt()
        {
            Console.WriteLine("Press ENTER to continue...");
            Console.ReadLine();
        }

        private static PieceType? PromptPromotion()
        {
            while (true)
            {
                Console.Write("Promote to (q/r/b/n) or 'cancel': ");
                var inp = Console.ReadLine();
                if (inp == null) return null;
                inp = inp.Trim().ToLowerInvariant();
                if (inp == "cancel") return null;
                var pt = inp switch
                {
                    "q" => PieceType.Queen,
                    "r" => PieceType.Rook,
                    "b" => PieceType.Bishop,
                    "n" => PieceType.Knight,
                    _ => (PieceType?)null
                };
                if (pt != null) return pt;
                Console.WriteLine("Invalid promotion piece.");
            }
        }

        private static string ToAlgebraicNotation(Chessboard board, Move move)
        {
            var piece = board.GetPiece(move.From);
            if (piece == null)
            {
                // Fallback: coordinate notation
                return $"{move.From} {(move.IsCapture ? "x" : "-")} {move.To}";
            }
            // Castling
            if (piece.Type == PieceType.King && Math.Abs(move.To.X - move.From.X) == 2)
            {
                var notation = move.To.X == 6 ? "O-O" : "O-O-O";
                if (move.IsCheckmate) notation += "#";
                else if (move.IsCheck) notation += "+";
                return notation;
            }

            string pieceLetter = piece.Type switch
            {
                PieceType.King => "K",
                PieceType.Queen => "Q",
                PieceType.Rook => "R",
                PieceType.Bishop => "B",
                PieceType.Knight => "N",
                _ => string.Empty // pawns have no letter
            };
            string capture = move.IsCapture ? "x" : string.Empty;
            string destination = move.To.ToString();
            string promotionSuffix = move.PromotionTo.HasValue ? "=" + (move.PromotionTo.Value switch
            {
                PieceType.Queen => "Q",
                PieceType.Rook => "R",
                PieceType.Bishop => "B",
                PieceType.Knight => "N",
                _ => ""
            }) : string.Empty;
            string checkOrMate = move.IsCheckmate ? "#" : (move.IsCheck ? "+" : string.Empty);

            // Disambiguation for non-pawn moves
            string disambiguation = string.Empty;
            if (pieceLetter != string.Empty)
            {
                var allLegal = board.GetAllLegalMoves(board.CurrentTurn.Color);
                // Consider other moves of same piece type moving to the same destination square
                var conflicts = allLegal.Where(other =>
                {
                    if (!other.To.Equals(move.To)) return false;
                    if (other.From.Equals(move.From)) return false;
                    var otherPiece = board.GetPiece(other.From);
                    return otherPiece != null && otherPiece.Color == piece.Color && otherPiece.Type == piece.Type;
                }).ToList();

                if (conflicts.Count > 0)
                {
                    bool sameFile = conflicts.Any(m => m.From.X == move.From.X);
                    bool sameRank = conflicts.Any(m => m.From.Y == move.From.Y);
                    if (!sameFile)
                    {
                        disambiguation = ((char)('a' + move.From.X)).ToString();
                    }
                    else if (!sameRank)
                    {
                        disambiguation = (move.From.Y + 1).ToString();
                    }
                    else
                    {
                        disambiguation = ((char)('a' + move.From.X)).ToString() + (move.From.Y + 1).ToString();
                    }
                }
            }

            if (piece.Type == PieceType.Pawn)
            {
                // For pawn captures, include file of origin
                string pawnPrefix = move.IsCapture ? ((char)('a' + move.From.X)).ToString() : string.Empty;
                return $"{pawnPrefix}{capture}{destination}{promotionSuffix}{checkOrMate}";
            }
            return $"{pieceLetter}{disambiguation}{capture}{destination}{promotionSuffix}{checkOrMate}";
        }

        private static string PieceName(ChessPiece piece)
        {
            return piece.Type switch
            {
                PieceType.King => "King",
                PieceType.Queen => "Queen",
                PieceType.Rook => "Rook",
                PieceType.Bishop => "Bishop",
                PieceType.Knight => "Knight",
                PieceType.Pawn => "Pawn",
                _ => "Piece"
            };
        }
    }
}
