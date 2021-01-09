using System.Collections.Generic;

namespace ChessConsole.Model
{
    public sealed class QueenPiece : ChessPiece
    {
        public QueenPiece(PlayerColor color)
        {
            Color = color;
        }

        public PlayerColor Color { get; }
        public PieceType Type => PieceType.Queen;

        public IEnumerable<Position> GetPseudoLegalTargets(
            Position from,
            Chessboard board
        )
        {
            foreach (var step in Steps())
            {
                foreach (var currentPosition in Ray(from, step, board))
                {
                    yield return currentPosition;
                }
            }

            static IEnumerable<Position> Steps()
            {
                yield return new Position((sbyte)1, (sbyte)0);
                yield return new Position((sbyte)-1, (sbyte)0);
                yield return new Position((sbyte)0, (sbyte)1);
                yield return new Position((sbyte)0, (sbyte)-1);
                yield return new Position((sbyte)1, (sbyte)1);
                yield return new Position((sbyte)1, (sbyte)-1);
                yield return new Position((sbyte)-1, (sbyte)1);
                yield return new Position((sbyte)-1, (sbyte)-1);
            }

            IEnumerable<Position> Ray(
                Position start,
                Position step,
                Chessboard board
            )
            {
                var currentPosition = start + step;
                while (currentPosition.IsOnBoard())
                {
                    var targetPiece = board.GetPiece(currentPosition);
                    if (targetPiece == null)
                    {
                        yield return currentPosition;
                    }
                    else
                    {
                        if (targetPiece.Color != Color) yield return currentPosition;
                        yield break;
                    }
                    currentPosition += step;
                }
            }
        }
    }
}
