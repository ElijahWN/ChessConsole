using System.Collections.Generic;

namespace ChessConsole.Model
{
    public sealed class KnightPiece : ChessPiece
    {
        public KnightPiece(PlayerColor color)
        {
            Color = color;
        }

        public PlayerColor Color { get; }
        public PieceType Type => PieceType.Knight;

        public IEnumerable<Position> GetPseudoLegalTargets(
            Position from,
            Chessboard board
        )
        {
            foreach (var d in Deltas())
            {
                var to = from + d;
                if (!to.IsOnBoard()) continue;
                var target = board.GetPiece(to);
                if (target == null || target.Color != Color)
                {
                    yield return to;
                }
            }

            static IEnumerable<Position> Deltas()
            {
                yield return new Position(1, 2);
                yield return new Position(2, 1);
                yield return new Position(2, -1);
                yield return new Position(1, -2);
                yield return new Position(-1, -2);
                yield return new Position(-2, -1);
                yield return new Position(-2, 1);
                yield return new Position(-1, 2);
            }
        }
    }
}
