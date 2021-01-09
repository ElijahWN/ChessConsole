using System;

namespace ChessConsole.Model
{
    public readonly struct Move : IEquatable<Move>
    {
        public Position From { get; }
        public Position To { get; }
        public PieceType? PromotionTo { get; }
        public bool IsCapture { get; }
        public bool IsEnPassant { get; }
        public bool IsDoublePawnAdvance { get; }
        public bool IsCheck { get; }
        public bool IsCheckmate { get; }

        public Move(Position from, Position to, PieceType? promotionTo, bool isCapture, bool isEnPassant, bool isDoublePawnAdvance, bool isCheck, bool isCheckmate)
        {
            From = from;
            To = to;
            PromotionTo = promotionTo;
            IsCapture = isCapture;
            IsEnPassant = isEnPassant;
            IsDoublePawnAdvance = isDoublePawnAdvance;
            IsCheck = isCheck;
            IsCheckmate = isCheckmate;
        }

        public bool Equals(Move other)
        {
            return From.Equals(other.From) && To.Equals(other.To) && PromotionTo == other.PromotionTo && 
                   IsCapture == other.IsCapture && IsEnPassant == other.IsEnPassant && 
                   IsDoublePawnAdvance == other.IsDoublePawnAdvance && IsCheck == other.IsCheck && 
                   IsCheckmate == other.IsCheckmate;
        }

        public override bool Equals(object? obj)
        {
            return obj is Move other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = 17;
                hash = hash * 23 + From.GetHashCode();
                hash = hash * 23 + To.GetHashCode();
                hash = hash * 23 + (PromotionTo?.GetHashCode() ?? 0);
                hash = hash * 23 + IsCapture.GetHashCode();
                hash = hash * 23 + IsEnPassant.GetHashCode();
                hash = hash * 23 + IsDoublePawnAdvance.GetHashCode();
                hash = hash * 23 + IsCheck.GetHashCode();
                hash = hash * 23 + IsCheckmate.GetHashCode();
                return hash;
            }
        }

        public Move With(bool? isCheck = null, bool? isCheckmate = null)
        {
            return new Move(From, To, PromotionTo, IsCapture, IsEnPassant, IsDoublePawnAdvance, 
                           isCheck ?? IsCheck, isCheckmate ?? IsCheckmate);
        }
    }
}
