using System;
using System.Collections.Generic;
using System.Linq;

namespace ChessConsole.Model
{
    public sealed partial class Chessboard
    {
        private readonly Dictionary<Position, ChessPiece> pieces;
        private readonly Dictionary<string, int> repetitionCounts = new();

        public Chessboard(string whiteName, string blackName)
        {
            pieces = new Dictionary<Position, ChessPiece>();
            White = new Player(whiteName, PlayerColor.White);
            Black = new Player(blackName, PlayerColor.Black);
            EnPassantCaptureSquare = null;
            SetupInitialPosition();
            HalfmoveClock = 0;
            FullmoveNumber = 1;
            WhiteCastleKingSide = true;
            WhiteCastleQueenSide = true;
            BlackCastleKingSide = true;
            BlackCastleQueenSide = true;
            RecordPosition();
        }

        public Player White { get; }
        public Player Black { get; }

        public Player CurrentTurn =>
            White.Moves.Count > Black.Moves.Count ? Black : White;

        public Position? EnPassantCaptureSquare { get; private set; }
        public int HalfmoveClock { get; private set; }
        public int FullmoveNumber { get; private set; }
        public bool WhiteCastleKingSide { get; internal set; }
        public bool WhiteCastleQueenSide { get; internal set; }
        public bool BlackCastleKingSide { get; internal set; }
        public bool BlackCastleQueenSide { get; internal set; }

        public IEnumerable<KeyValuePair<Position, ChessPiece>> EnumeratePieces()
        {
            return pieces.OrderBy(keyValue => keyValue.Key.Y).ThenBy(keyValue => keyValue.Key.X);
        }

        public ChessPiece? GetPiece(Position position)
        {
            pieces.TryGetValue(position, out var piece);
            return piece;
        }

        public bool TryMove(
            Position from,
            Position to,
            PieceType? promotionTo,
            out string error
        )
        {
            error = string.Empty;
            if (!ValidateMove(from, to, promotionTo, out var move, out error))
            {
                return false;
            }

            ApplyMove(move);
            AddMoveToPlayerHistory(move);
            UpdateEnPassant(move);
            UpdatePostMoveState(move);
            RecordPosition();
            return true;
        }

        public bool IsInCheck(PlayerColor color) => IsKingInCheck(color);

        public bool IsStalemate(PlayerColor toMove)
        {
            if (IsInCheck(toMove)) return false;
            return !HasAnyLegalMove(toMove);
        }

        public bool IsCheckmate(PlayerColor toMove)
        {
            if (!IsInCheck(toMove)) return false;
            return !HasAnyLegalMove(toMove);
        }

        public bool IsFiftyMoveRuleDraw() => HalfmoveClock >= 100;

        public bool IsThreefoldRepetition()
        {
            return repetitionCounts.Values.Any(count => count >= 3);
        }

        public bool IsDeadPosition()
        {
            // Minimal implementation: only kings; K vs K
            // KB vs K; KN vs K; KB vs KB same color squares
            int pawns = 0, rooks = 0, queens = 0;
            int knights = 0, bishops = 0;
            int bishopsLight = 0, bishopsDark = 0;
            foreach (var kv in pieces)
            {
                var t = kv.Value.Type;
                if (t == PieceType.Pawn) { pawns++; continue; }
                if (t == PieceType.Rook) { rooks++; continue; }
                if (t == PieceType.Queen) { queens++; continue; }
                if (t == PieceType.Knight) { knights++; continue; }
                if (t == PieceType.Bishop)
                {
                    bishops++;
                    if (((kv.Key.X + kv.Key.Y) & 1) == 0) bishopsDark++;
                    else bishopsLight++;
                }
            }
            if (pawns > 0 || rooks > 0 || queens > 0) return false;
            if (knights == 0 && bishops == 0) return true; // K vs K
            if (knights == 1 && bishops == 0) return true; // KN vs K
            if (knights == 0 && bishops == 1) return true; // KB vs K
            if (knights == 0 && bishops == 2 && (bishopsLight == 0 || bishopsDark == 0))
            {
                // Bishops on same color only
                return true;
            }
            return false;
        }

        private void UpdatePostMoveState(Move move)
        {
            var moved = pieces[move.To];
            HalfmoveClock = (move.IsCapture || moved.Type == PieceType.Pawn)
                ? 0
                : HalfmoveClock + 1;
            if (moved.Color == PlayerColor.Black) FullmoveNumber++;
        }

        private void RecordPosition()
        {
            var key = BuildPositionKey();
            repetitionCounts.TryGetValue(key, out var count);
            repetitionCounts[key] = count + 1;
        }

        private string BuildPositionKey()
        {
            // Simplified FEN-like key: board, turn, ep
            Span<char> buffer = stackalloc char[64];
            int i = 0;
            for (sbyte y = 0; y < 8; y++)
            {
                for (sbyte x = 0; x < 8; x++)
                {
                    var pos = new Position(x, y);
                    var pieceAtSquare = GetPiece(pos);
                    buffer[i++] = ToBoardChar(pieceAtSquare);
                }
            }
            var boardStr = new string(buffer);
            var turn = CurrentTurn.Color == PlayerColor.White ? 'w' : 'b';
            var ep = EnPassantCaptureSquare?.ToString() ?? "-";
            var castling = ComputeCastlingRightsString();
            return $"{boardStr}|{turn}|{castling}|{ep}";
        }

        private static char ToBoardChar(ChessPiece? piece)
        {
            if (piece == null) return '.';
            char c = piece.Type switch
            {
                PieceType.King => 'K',
                PieceType.Queen => 'Q',
                PieceType.Rook => 'R',
                PieceType.Bishop => 'B',
                PieceType.Knight => 'N',
                PieceType.Pawn => 'P',
                _ => '?'
            };
            return piece.Color == PlayerColor.White ? c : char.ToLower(c);
        }

        private bool HasAnyLegalMove(PlayerColor color)
        {
            foreach (var kv in pieces)
            {
                if (kv.Value.Color != color) continue;
                var from = kv.Key;
                var piece = kv.Value;
                foreach (var to in piece.GetPseudoLegalTargets(from, this))
                {
                    var target = GetPiece(to);
                    bool isCapture = target != null;
                    bool isEnPassant = false;
                    bool isDoubleAdvance = false;
                    if (piece.Type == PieceType.Pawn)
                    {
                        int dir = color == PlayerColor.White ? 1 : -1;
                        int xOff = to.X - from.X;
                        int yOff = to.Y - from.Y;
                        isDoubleAdvance = xOff == 0 && yOff == 2 * dir;
                        isEnPassant = target == null &&
                                    EnPassantCaptureSquare.HasValue &&
                                    EnPassantCaptureSquare.Value.Equals(to);
                        isCapture = isCapture || isEnPassant;
                    }
                    bool promotionRequired = piece.Type == PieceType.Pawn && IsPromotionRank(color, to.Y);
                    // Generate promotion branches if applicable; otherwise single move
                    if (promotionRequired)
                    {
                        foreach (var pt in new[] { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight })
                        {
                            var move = new Move(
                                from,
                                to,
                                pt,
                                isCapture,
                                isEnPassant,
                                isDoubleAdvance,
                                false,
                                false
                            );
                            if (!WouldLeaveKingInCheck(color, move)) return true;
                        }
                    }
                    else
                    {
                        var move = new Move(
                            from,
                            to,
                            null,
                            isCapture,
                            isEnPassant,
                            isDoubleAdvance,
                            false,
                            false
                        );
                        if (!WouldLeaveKingInCheck(color, move)) return true;
                    }
                }
            }
            return false;
        }

        public IEnumerable<Move> GetAllLegalMoves(PlayerColor color)
        {
            foreach (var kv in pieces)
            {
                if (kv.Value.Color != color) continue;
                var from = kv.Key;
                var piece = kv.Value;
                foreach (var to in piece.GetPseudoLegalTargets(from, this))
                {
                    var target = GetPiece(to);
                    bool isCapture = target != null;
                    bool isEnPassant = false;
                    bool isDoubleAdvance = false;
                    if (piece.Type == PieceType.Pawn)
                    {
                        int dir = color == PlayerColor.White ? 1 : -1;
                        int xOff = to.X - from.X;
                        int yOff = to.Y - from.Y;
                        isDoubleAdvance = xOff == 0 && yOff == 2 * dir;
                        isEnPassant = target == null && EnPassantCaptureSquare.HasValue && EnPassantCaptureSquare.Value.Equals(to);
                        isCapture = isCapture || isEnPassant;
                    }

                    bool promotionRequired = piece.Type == PieceType.Pawn && IsPromotionRank(color, to.Y);
                    if (promotionRequired)
                    {
                        foreach (var pt in new[] { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight })
                        {
                            var move = new Move(from, to, pt, isCapture, isEnPassant, isDoubleAdvance, false, false);
                            if (WouldLeaveKingInCheck(color, move)) continue;
                            var isCheck = GivesCheck(move);
                            var isMate = WouldBeCheckmate(move);
                            yield return move.With(isCheck, isMate);
                        }
                    }
                    else
                    {
                        var move = new Move(from, to, null, isCapture, isEnPassant, isDoubleAdvance, false, false);
                        if (WouldLeaveKingInCheck(color, move)) continue;
                        var isCheck = GivesCheck(move);
                        var isMate = WouldBeCheckmate(move);
                        yield return move.With(isCheck, isMate);
                    }
                }
            }
        }

        public IEnumerable<Move> GetAllLegalMovesForCurrent()
        {
            return GetAllLegalMoves(CurrentTurn.Color);
        }

        private bool GivesCheck(Move move)
        {
            var clone = Clone();
            clone.ApplyMove(move);
            var opp = CurrentTurn.Color == PlayerColor.White ? PlayerColor.Black : PlayerColor.White;
            return clone.IsInCheck(opp);
        }

        private string ComputeCastlingRightsString()
        {
            var s = new System.Text.StringBuilder(4);
            if (WhiteCastleKingSide) s.Append('K');
            if (WhiteCastleQueenSide) s.Append('Q');
            if (BlackCastleKingSide) s.Append('k');
            if (BlackCastleQueenSide) s.Append('q');
            if (s.Length == 0) s.Append('-');
            return s.ToString();
        }

        public GameSnapshot BuildSnapshot()
        {
            var toMove = CurrentTurn.Color;
            var piecesList = pieces
                .OrderBy(entry => entry.Key.Y)
                .ThenBy(entry => entry.Key.X)
                .Select(entry => new PieceOnBoard(entry.Key, entry.Value.Type, entry.Value.Color))
                .ToList();
            var legalMoves = GetAllLegalMovesForCurrent().ToList();
            return new GameSnapshot(
                toMove,
                piecesList,
                legalMoves,
                IsInCheck(toMove),
                IsCheckmate(toMove),
                IsStalemate(toMove),
                IsFiftyMoveRuleDraw(),
                IsThreefoldRepetition(),
                IsDeadPosition(),
                HalfmoveClock,
                FullmoveNumber
            );
        }

        private bool WouldBeCheckmate(Move move)
        {
            var clone = Clone();
            // Determine opponent color based on current turn
            var mover = CurrentTurn.Color;
            var opponent = mover == PlayerColor.White ? PlayerColor.Black : PlayerColor.White;
            clone.ApplyMove(move);
            if (!clone.IsInCheck(opponent)) return false;
            return !clone.HasAnyLegalMove(opponent);
        }
    }
}
