namespace ChessConsole.Model
{
    public sealed partial class Chessboard
    {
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
    }
}
