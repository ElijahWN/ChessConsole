using System;
using System.Collections.Generic;

namespace ChessConsole.Model
{
    public readonly struct PieceOnBoard : IEquatable<PieceOnBoard>
    {
        public Position Position { get; }
        public PieceType Type { get; }
        public PlayerColor Color { get; }

        public PieceOnBoard(Position position, PieceType type, PlayerColor color)
        {
            Position = position;
            Type = type;
            Color = color;
        }

        public bool Equals(PieceOnBoard other)
        {
            return Position.Equals(other.Position) && Type == other.Type && Color == other.Color;
        }

        public override bool Equals(object? obj)
        {
            return obj is PieceOnBoard other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = 17;
                hash = hash * 23 + Position.GetHashCode();
                hash = hash * 23 + Type.GetHashCode();
                hash = hash * 23 + Color.GetHashCode();
                return hash;
            }
        }
    }

    public sealed class GameSnapshot : IEquatable<GameSnapshot>
    {
        public PlayerColor ToMove { get; }
        public IReadOnlyList<PieceOnBoard> Pieces { get; }
        public IReadOnlyList<Move> LegalMoves { get; }
        public bool IsCheck { get; }
        public bool IsCheckmate { get; }
        public bool IsStalemate { get; }
        public bool IsFiftyMoveRule { get; }
        public bool IsThreefoldRepetition { get; }
        public bool IsDeadPosition { get; }
        public int HalfmoveClock { get; }
        public int FullmoveNumber { get; }

        public GameSnapshot(PlayerColor toMove, IReadOnlyList<PieceOnBoard> pieces, IReadOnlyList<Move> legalMoves,
            bool isCheck, bool isCheckmate, bool isStalemate, bool isFiftyMoveRule, bool isThreefoldRepetition,
            bool isDeadPosition, int halfmoveClock, int fullmoveNumber)
        {
            ToMove = toMove;
            Pieces = pieces;
            LegalMoves = legalMoves;
            IsCheck = isCheck;
            IsCheckmate = isCheckmate;
            IsStalemate = isStalemate;
            IsFiftyMoveRule = isFiftyMoveRule;
            IsThreefoldRepetition = isThreefoldRepetition;
            IsDeadPosition = isDeadPosition;
            HalfmoveClock = halfmoveClock;
            FullmoveNumber = fullmoveNumber;
        }

        public bool Equals(GameSnapshot? other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true;
            return ToMove == other.ToMove && Equals(Pieces, other.Pieces) && Equals(LegalMoves, other.LegalMoves) &&
                   IsCheck == other.IsCheck && IsCheckmate == other.IsCheckmate && IsStalemate == other.IsStalemate &&
                   IsFiftyMoveRule == other.IsFiftyMoveRule && IsThreefoldRepetition == other.IsThreefoldRepetition &&
                   IsDeadPosition == other.IsDeadPosition && HalfmoveClock == other.HalfmoveClock &&
                   FullmoveNumber == other.FullmoveNumber;
        }

        public override bool Equals(object? obj)
        {
            return Equals(obj as GameSnapshot);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = 17;
                hash = hash * 23 + ToMove.GetHashCode();
                hash = hash * 23 + (Pieces?.GetHashCode() ?? 0);
                hash = hash * 23 + (LegalMoves?.GetHashCode() ?? 0);
                hash = hash * 23 + IsCheck.GetHashCode();
                hash = hash * 23 + IsCheckmate.GetHashCode();
                hash = hash * 23 + IsStalemate.GetHashCode();
                hash = hash * 23 + IsFiftyMoveRule.GetHashCode();
                hash = hash * 23 + IsThreefoldRepetition.GetHashCode();
                hash = hash * 23 + IsDeadPosition.GetHashCode();
                hash = hash * 23 + HalfmoveClock.GetHashCode();
                hash = hash * 23 + FullmoveNumber.GetHashCode();
                return hash;
            }
        }
    }
}
