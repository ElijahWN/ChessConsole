using System.Collections.Generic;

namespace ChessConsole.Model
{
    public interface ChessPiece
    {
        PlayerColor Color { get; }
        PieceType Type { get; }
        IEnumerable<Position> GetPseudoLegalTargets(
            Position from,
            Chessboard board
        );
    }
}
