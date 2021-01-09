using System.Collections.Generic;

namespace ChessConsole.Model
{
    public sealed class KingPiece : ChessPiece
    {
        public KingPiece(PlayerColor color)
        {
            Color = color;
        }

        public PlayerColor Color { get; }
        public PieceType Type => PieceType.King;

        public IEnumerable<Position> GetPseudoLegalTargets(
            Position from,
            Chessboard board
        )
        {
            for (sbyte dx = -1; dx <= 1; dx++)
            {
                for (sbyte dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var to = new Position((sbyte)(from.X + dx), (sbyte)(from.Y + dy));
                    if (!to.IsOnBoard()) continue;
                    var target = board.GetPiece(to);
                    if (target == null || target.Color != Color)
                    {
                        yield return to;
                    }
                }
            }

            // Castling
            if (board.CanCastleKingSide(Color, from))
            {
                var g = new Position((sbyte)6, from.Y);
                yield return g;
            }
            if (board.CanCastleQueenSide(Color, from))
            {
                var c = new Position((sbyte)2, from.Y);
                yield return c;
            }
        }
    }
}
