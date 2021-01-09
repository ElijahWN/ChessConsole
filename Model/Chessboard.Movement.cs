using System;

namespace ChessConsole.Model
{
    public sealed partial class Chessboard
    {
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
    }
}
