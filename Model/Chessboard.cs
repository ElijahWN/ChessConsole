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

        private Chessboard Clone()
        {
            var copy = new Chessboard(White.Name, Black.Name);
            copy.pieces.Clear();
            foreach (var kv in pieces)
            {
                copy.pieces[kv.Key] = kv.Value;
            }
            copy.EnPassantCaptureSquare = EnPassantCaptureSquare;
            copy.White.Moves.Clear();
            copy.White.Moves.AddRange(White.Moves);
            copy.Black.Moves.Clear();
            copy.Black.Moves.AddRange(Black.Moves);
            return copy;
        }

        private bool ValidateKnightMove(
            Position from,
            Position to,
            out string error
        )
        {
            error = string.Empty;
            int xOffset = Math.Abs(to.X - from.X);
            int yOffset = Math.Abs(to.Y - from.Y);
            if ((xOffset == 1 && yOffset == 2) || (xOffset == 2 && yOffset == 1)) return true;
            return Fail(out error, "Knight moves in an L-shape");
        }

        private bool ValidateKingMove(Position from, Position to, out string error)
        {
            error = string.Empty;
            int xOffset = Math.Abs(to.X - from.X);
            int yOffset = Math.Abs(to.Y - from.Y);
            if (xOffset <= 1 && yOffset <= 1) return true;
            return Fail(out error, "King moves one square");
        }

        private bool ValidateQueenMove(Position from, Position to, out string error)
        {
            if (ValidateSlidingMove(from, to, 1, 0, out error)) return true;
            return ValidateSlidingMove(from, to, 1, 1, out error);
        }

        private bool ValidateSlidingMove(
            Position from,
            Position to,
            int stepX,
            int stepY,
            out string error
        )
        {
            error = string.Empty;
            int xOffset = to.X - from.X;
            int yOffset = to.Y - from.Y;

            bool isStraight = stepY == 0 && (xOffset == 0 || yOffset == 0);
            bool isDiagonal = stepX == 1 && Math.Abs(xOffset) == Math.Abs(yOffset);
            if (!isStraight && !isDiagonal)
            {
                return Fail(out error, "Invalid direction");
            }

            int stepxOffset = Math.Sign(xOffset);
            int stepyOffset = Math.Sign(yOffset);
            return IsPathClear(from, to, stepxOffset, stepyOffset, out error);
        }

        private bool IsPathClear(
            Position from,
            Position to,
            int stepxOffset,
            int stepyOffset,
            out string error
        )
        {
            error = string.Empty;
            int x = from.X + stepxOffset;
            int y = from.Y + stepyOffset;
            while (x != to.X || y != to.Y)
            {
                var pos = new Position((sbyte)x, (sbyte)y);
                if (GetPiece(pos) != null)
                {
                    return Fail(out error, "Path is blocked");
                }
                x += stepxOffset;
                y += stepyOffset;
            }
            return true;
        }

        private bool ValidatePawnMove(
            PlayerColor color,
            Position from,
            Position to,
            ChessPiece? target,
            ref bool isCapture,
            ref bool isEnPassant,
            ref bool isDoubleAdvance,
            out string error
        )
        {
            error = string.Empty;
            int direction = color == PlayerColor.White ? 1 : -1;
            int startRank = color == PlayerColor.White ? 1 : 6;

            int xOffset = to.X - from.X;
            int yOffset = to.Y - from.Y;

            // forward one
            if (xOffset == 0 && yOffset == direction)
            {
                if (target != null)
                {
                    return Fail(out error, "Forward square blocked");
                }
                return true;
            }

            // forward two from start rank
            if (xOffset == 0 && yOffset == 2 * direction && from.Y == startRank)
            {
                if (target != null)
                {
                    return Fail(out error, "Forward square blocked");
                }
                var mid = new Position(from.X, (sbyte)(from.Y + direction));
                if (GetPiece(mid) != null)
                {
                    return Fail(out error, "Pawn path blocked");
                }
                isDoubleAdvance = true;
                return true;
            }

            // diagonal capture or en-passant
            if (Math.Abs(xOffset) == 1 && yOffset == direction)
            {
                if (target != null)
                {
                    isCapture = true;
                    return true;
                }

                if (EnPassantCaptureSquare.HasValue &&
                    EnPassantCaptureSquare!.Value.Equals(to))
                {
                    isCapture = true;
                    isEnPassant = true;
                    return true;
                }

                return Fail(out error, "No piece to capture");
            }

            return Fail(out error, "Invalid pawn move");
        }

        private bool ValidateMove(
            Position from,
            Position to,
            PieceType? promotionTo,
            out Move move,
            out string error
        )
        {
            error = string.Empty;
            move = default;

            if (!ValidateBasic(from, to, out var piece, out var target, out error))
            {
                return false;
            }

            var nonNullPiece = piece!;
            bool isCapture = target != null;
            bool isEnPassant = false;
            bool isDoubleAdvance = false;

            bool ok = ValidateByType(
                nonNullPiece,
                from,
                to,
                target,
                ref isCapture,
                ref isEnPassant,
                ref isDoubleAdvance,
                out error
            );
            if (!ok) return false;

            // Promotion handling: require explicit piece selection from UI
            bool promotionRequired = nonNullPiece.Type == PieceType.Pawn && IsPromotionRank(nonNullPiece.Color, to.Y);
            if (promotionRequired && promotionTo == null)
            {
                error = "Promotion required. Choose one of: Q, R, B, N.";
                return false;
            }
            var promo = NormalizePromotion(
                nonNullPiece.Type,
                nonNullPiece.Color,
                to,
                promotionTo
            );
            if (promotionRequired && promo == null)
            {
                error = "Invalid promotion piece (choose Q, R, B, or N).";
                return false;
            }

            move = new Move(
                from,
                to,
                promo,
                isCapture,
                isEnPassant,
                isDoubleAdvance,
                false,
                false
            );
            if (WouldLeaveKingInCheck(nonNullPiece.Color, move))
            {
                error = "Move leaves king in check";
                return false;
            }
            // Mark check flag
            var checkFlag = GivesCheck(move);
            var isMate = WouldBeCheckmate(move);
            move = move.With(checkFlag, isMate);
            return true;
        }

        private bool ValidateBasic(
            Position from,
            Position to,
            out ChessPiece? piece,
            out ChessPiece? target,
            out string error
        )
        {
            error = string.Empty;
            piece = null;
            target = null;

            if (from.Equals(to))
            {
                error = "Source equals target";
                return false;
            }

            piece = GetPiece(from);
            if (piece == null)
            {
                error = "No piece at source";
                return false;
            }

            if (piece.Color != CurrentTurn.Color)
            {
                error = "Not your turn";
                return false;
            }

            target = GetPiece(to);
            if (target != null && target.Color == piece.Color)
            {
                error = "Own piece on target";
                return false;
            }

            return true;
        }

        private bool ValidateByType(
            ChessPiece piece,
            Position from,
            Position to,
            ChessPiece? target,
            ref bool isCapture,
            ref bool isEnPassant,
            ref bool isDoubleAdvance,
            out string error
        )
        {
            error = string.Empty;
            foreach (var targetPosition in piece.GetPseudoLegalTargets(from, this))
            {
                if (targetPosition.Equals(to))
                {
                    if (piece.Type == PieceType.Pawn)
                    {
                        int direction = piece.Color == PlayerColor.White ? 1 : -1;
                        int xOffset = to.X - from.X;
                        int yOffset = to.Y - from.Y;
                        isDoubleAdvance = xOffset == 0 && yOffset == 2 * direction;
                        isEnPassant = target == null &&
                                    EnPassantCaptureSquare.HasValue &&
                                    EnPassantCaptureSquare.Value.Equals(to);
                        isCapture = target != null || isEnPassant;
                    }
                    else
                    {
                        isCapture = target != null;
                        isEnPassant = false;
                        isDoubleAdvance = false;
                    }
                    return true;
                }
            }
            return Fail(out error, "Illegal move for piece");
        }

        private PieceType? NormalizePromotion(
            PieceType type,
            PlayerColor color,
            Position to,
            PieceType? requested
        )
        {
            if (type != PieceType.Pawn) return null;
            if (!IsPromotionRank(color, to.Y)) return null;
            if (requested == null) return null;
            if (requested == PieceType.King || requested == PieceType.Pawn) return null;
            return requested;
        }

        private bool IsPromotionRank(PlayerColor color, sbyte y)
        {
            return color == PlayerColor.White ? y == 7 : y == 0;
        }

        private static bool Fail(out string error, string message)
        {
            error = message;
            return false;
        }

        private bool WouldLeaveKingInCheck(PlayerColor color, Move move)
        {
            var clone = Clone();
            clone.ApplyMove(move);
            return clone.IsKingInCheck(color);
        }

        private bool IsKingInCheck(PlayerColor color)
        {
            Position? kingPosition = null;
            foreach (var entry in pieces)
            {
                if (entry.Value.Type == PieceType.King && entry.Value.Color == color)
                {
                    kingPosition = entry.Key;
                    break;
                }
            }
            if (!kingPosition.HasValue) return false;

            foreach (var entry in pieces)
            {
                if (entry.Value.Color == color) continue;
                foreach (var targetPosition in entry.Value.GetPseudoLegalTargets(entry.Key, this))
                {
                    if (targetPosition.Equals(kingPosition.Value)) return true;
                }
            }
            return false;
        }

        internal bool IsSquareAttacked(Position square, PlayerColor byColor)
        {
            foreach (var entry in pieces)
            {
                if (entry.Value.Color != byColor) continue;
                foreach (var target in entry.Value.GetPseudoLegalTargets(entry.Key, this))
                {
                    if (target.Equals(square)) return true;
                }
            }
            return false;
        }

        internal bool CanCastleKingSide(PlayerColor color, Position kingFrom)
        {
            sbyte y = color == PlayerColor.White ? (sbyte)0 : (sbyte)7;
            if (kingFrom.Y != y || kingFrom.X != 4) return false;
            if (color == PlayerColor.White && !WhiteCastleKingSide) return false;
            if (color == PlayerColor.Black && !BlackCastleKingSide) return false;
            // Path squares
            var fSquare = new Position(5, y);
            var gSquare = new Position(6, y);
            // Rook square
            var rookPosition = new Position(7, y);
            var rook = GetPiece(rookPosition);
            if (rook == null || rook.Type != PieceType.Rook || rook.Color != color)
                return false;
            if (GetPiece(fSquare) != null || GetPiece(gSquare) != null) return false;
            var opponent = color == PlayerColor.White ? PlayerColor.Black : PlayerColor.White;
            if (IsSquareAttacked(kingFrom, opponent)) return false;
            if (IsSquareAttacked(fSquare, opponent)) return false;
            if (IsSquareAttacked(gSquare, opponent)) return false;
            return true;
        }

        internal bool CanCastleQueenSide(PlayerColor color, Position kingFrom)
        {
            sbyte y = color == PlayerColor.White ? (sbyte)0 : (sbyte)7;
            if (kingFrom.Y != y || kingFrom.X != 4) return false;
            if (color == PlayerColor.White && !WhiteCastleQueenSide) return false;
            if (color == PlayerColor.Black && !BlackCastleQueenSide) return false;
            var dSquare = new Position(3, y);
            var cSquare = new Position(2, y);
            var bSquare = new Position(1, y);
            var rookPosition = new Position(0, y);
            var queensideRook = GetPiece(rookPosition);
            if (queensideRook == null || queensideRook.Type != PieceType.Rook || queensideRook.Color != color)
                return false;
            if (GetPiece(dSquare) != null || GetPiece(cSquare) != null || GetPiece(bSquare) != null) return false;
            var opponent = color == PlayerColor.White ? PlayerColor.Black : PlayerColor.White;
            if (IsSquareAttacked(kingFrom, opponent)) return false;
            if (IsSquareAttacked(dSquare, opponent)) return false;
            if (IsSquareAttacked(cSquare, opponent)) return false;
            return true;
        }

        private void ApplyMove(Move move)
        {
            var moving = pieces[move.From];

            // Determine captured piece (for castling rights updates)
            ChessPiece? capturedPiece = null;
            Position? capturedPos = null;
            if (move.IsEnPassant)
            {
                int direction = moving.Color == PlayerColor.White ? 1 : -1;
                var epPos = new Position(move.To.X, (sbyte)(move.To.Y - direction));
                if (pieces.TryGetValue(epPos, out var cp)) capturedPiece = cp;
                capturedPos = epPos;
                pieces.Remove(epPos);
            }
            else
            {
                if (pieces.TryGetValue(move.To, out var cp)) { capturedPiece = cp; capturedPos = move.To; }
            }

            pieces.Remove(move.From);

            if (move.PromotionTo.HasValue)
            {
                moving = CreatePiece(move.PromotionTo.Value, moving.Color);
            }

            pieces[move.To] = moving;

            // Handle castling rook move
            if (moving.Type == PieceType.King && Math.Abs(move.To.X - move.From.X) == 2)
            {
                sbyte y = moving.Color == PlayerColor.White ? (sbyte)0 : (sbyte)7;
                if (move.To.X == 6) // king side
                {
                    var rookFrom = new Position((sbyte)7, y);
                    var rookTo = new Position((sbyte)5, y);
                    if (pieces.TryGetValue(rookFrom, out var rook))
                    {
                        pieces.Remove(rookFrom);
                        pieces[rookTo] = rook;
                    }
                }
                else if (move.To.X == 2) // queen side
                {
                    var rookFrom = new Position((sbyte)0, y);
                    var rookTo = new Position((sbyte)3, y);
                    if (pieces.TryGetValue(rookFrom, out var rook))
                    {
                        pieces.Remove(rookFrom);
                        pieces[rookTo] = rook;
                    }
                }
            }

            // Update castling rights for moving side
            if (moving.Type == PieceType.King)
            {
                if (moving.Color == PlayerColor.White) { WhiteCastleKingSide = false; WhiteCastleQueenSide = false; }
                else { BlackCastleKingSide = false; BlackCastleQueenSide = false; }
            }
            else if (moving.Type == PieceType.Rook)
            {
                // If rook moved from initial squares, clear that side
                if (moving.Color == PlayerColor.White)
                {
                    if (move.From.Equals(new Position(0, 0))) WhiteCastleQueenSide = false;
                    if (move.From.Equals(new Position(7, 0))) WhiteCastleKingSide = false;
                }
                else
                {
                    if (move.From.Equals(new Position(0, 7))) BlackCastleQueenSide = false;
                    if (move.From.Equals(new Position(7, 7))) BlackCastleKingSide = false;
                }
            }

            // Update castling rights for captured rook on its initial square
            if (capturedPiece?.Type == PieceType.Rook && capturedPos.HasValue)
            {
                if (capturedPiece.Color == PlayerColor.White)
                {
                    if (capturedPos.Value.Equals(new Position(0, 0))) WhiteCastleQueenSide = false;
                    if (capturedPos.Value.Equals(new Position(7, 0))) WhiteCastleKingSide = false;
                }
                else
                {
                    if (capturedPos.Value.Equals(new Position(0, 7))) BlackCastleQueenSide = false;
                    if (capturedPos.Value.Equals(new Position(7, 7))) BlackCastleKingSide = false;
                }
            }
        }

        private void AddMoveToPlayerHistory(Move move)
        {
            var color = pieces[move.To].Color;
            var player = color == PlayerColor.White ? White : Black;
            player.Moves.Add(move);
        }

        private void UpdateEnPassant(Move move)
        {
            var piece = pieces[move.To];
            if (piece.Type == PieceType.Pawn && move.IsDoublePawnAdvance)
            {
                int direction = piece.Color == PlayerColor.White ? 1 : -1;
                var ep = new Position(
                    move.From.X,
                    (sbyte)(move.From.Y + direction)
                );
                EnPassantCaptureSquare = ep;
                return;
            }
            EnPassantCaptureSquare = null;
        }

        private void SetupInitialPosition()
        {
            pieces.Clear();
            PlaceBackRank(PlayerColor.White, 0);
            PlacePawns(PlayerColor.White, 1);
            PlacePawns(PlayerColor.Black, 6);
            PlaceBackRank(PlayerColor.Black, 7);
        }

        private void PlacePawns(PlayerColor color, sbyte rank)
        {
            for (sbyte x = 0; x < 8; x++)
            {
                pieces[new Position(x, rank)] = new PawnPiece(color);
            }
        }

        private void PlaceBackRank(PlayerColor color, sbyte rank)
        {
            pieces[new Position(0, rank)] = new RookPiece(color);
            pieces[new Position(1, rank)] = new KnightPiece(color);
            pieces[new Position(2, rank)] = new BishopPiece(color);
            pieces[new Position(3, rank)] = new QueenPiece(color);
            pieces[new Position(4, rank)] = new KingPiece(color);
            pieces[new Position(5, rank)] = new BishopPiece(color);
            pieces[new Position(6, rank)] = new KnightPiece(color);
            pieces[new Position(7, rank)] = new RookPiece(color);
        }

        private static ChessPiece CreatePiece(
            PieceType type,
            PlayerColor color
        )
        {
            return type switch
            {
                PieceType.Queen => new QueenPiece(color),
                PieceType.Rook => new RookPiece(color),
                PieceType.Bishop => new BishopPiece(color),
                PieceType.Knight => new KnightPiece(color),
                PieceType.King => new KingPiece(color),
                PieceType.Pawn => new PawnPiece(color),
                _ => throw new ArgumentOutOfRangeException()
            };
        }
    }
}
