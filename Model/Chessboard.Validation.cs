using System;

namespace ChessConsole.Model
{
    public sealed partial class Chessboard
    {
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
    }
}
