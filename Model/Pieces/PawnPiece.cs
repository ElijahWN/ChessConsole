using System.Collections.Generic;

namespace ChessConsole.Model
{
    public sealed class PawnPiece : ChessPiece
    {
        public PawnPiece(PlayerColor color)
        {
            Color = color;
        }

        public PlayerColor Color { get; }
        public PieceType Type => PieceType.Pawn;

        public IEnumerable<Position> GetPseudoLegalTargets(
            Position from,
            Chessboard board
        )
        {
            int dir = Color == PlayerColor.White ? 1 : -1;
            int startRank = Color == PlayerColor.White ? 1 : 6;

            // forward one
            var one = new Position(from.X, (sbyte)(from.Y + dir));
            if (one.IsOnBoard() && board.GetPiece(one) == null)
            {
                yield return one;

                // forward two if clear and on start
                if (from.Y == startRank)
                {
                    var two = new Position(from.X, (sbyte)(from.Y + 2 * dir));
                    var mid = new Position(from.X, (sbyte)(from.Y + dir));
                    if (two.IsOnBoard() &&
                        board.GetPiece(two) == null &&
                        board.GetPiece(mid) == null)
                    {
                        yield return two;
                    }
                }
            }

            // captures
            foreach (var dx in new[] { (sbyte)-1, (sbyte)1 })
            {
                var to = new Position((sbyte)(from.X + dx), (sbyte)(from.Y + dir));
                if (!to.IsOnBoard()) continue;
                var target = board.GetPiece(to);
                if (target != null && target.Color != Color)
                {
                    yield return to;
                }
            }

            // en passant target square is already on board.EnPassantCaptureSquare
            if (board.EnPassantCaptureSquare.HasValue)
            {
                var ep = board.EnPassantCaptureSquare.Value;
                var off = ep - from;
                if (off.Abs().X == 1 && off.Y == dir)
                {
                    yield return ep;
                }
            }
        }
    }
}
