using System.Collections.Generic;

namespace ChessConsole.Model
{
    public sealed class BishopPiece : ChessPiece
    {
        public BishopPiece(PlayerColor color)
        {
            Color = color;
        }

        public PlayerColor Color { get; }
        public PieceType Type => PieceType.Bishop;

        public IEnumerable<Position> GetPseudoLegalTargets(
            Position from,
            Chessboard board
        )
        {
            foreach (var step in Steps())
            {
                foreach (var pos in Ray(from, step, board))
                {
                    yield return pos;
                }
            }

            static IEnumerable<Position> Steps()
            {
                yield return new Position(1, 1);
                yield return new Position(1, -1);
                yield return new Position(-1, 1);
                yield return new Position(-1, -1);
            }

            IEnumerable<Position> Ray(
                Position start,
                Position step,
                Chessboard b
            )
            {
                var pos = start + step;
                while (pos.IsOnBoard())
                {
                    var target = b.GetPiece(pos);
                    if (target == null)
                    {
                        yield return pos;
                    }
                    else
                    {
                        if (target.Color != Color) yield return pos;
                        yield break;
                    }
                    pos += step;
                }
            }
        }
    }
}
