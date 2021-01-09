using System;

namespace ChessConsole.Model
{
    public readonly struct Position : IEquatable<Position>
    {
        public sbyte X { get; }
        public sbyte Y { get; }

        public Position(sbyte x, sbyte y)
        {
            X = x;
            Y = y;
        }

        public static bool TryParse(string text, out Position position)
        {
            position = default;
            if (string.IsNullOrWhiteSpace(text)) return false;
            text = text.Trim();
            if (text.Length < 2) return false;
            char fileChar = char.ToLowerInvariant(text[0]);
            char rankChar = text[1];
            if (fileChar < 'a' || fileChar > 'h') return false;
            if (rankChar < '1' || rankChar > '8') return false;
            sbyte x = (sbyte)(fileChar - 'a');
            sbyte y = (sbyte)(rankChar - '1');
            position = new Position(x, y);
            return true;
        }

        public bool IsOnBoard()
        {
            return X >= 0 && X < 8 && Y >= 0 && Y < 8;
        }

        public override string ToString()
        {
            char file = (char)('a' + X);
            char rank = (char)('1' + Y);
            return $"{file}{rank}";
        }

        public bool Equals(Position other)
        {
            return X == other.X && Y == other.Y;
        }

        public override bool Equals(object? obj)
        {
            return obj is Position other && Equals(other);
        }

        public override int GetHashCode()
        {
            int nx = X + 128;
            int ny = Y + 128;
            return (nx << 8) ^ ny;
        }

        public static Position operator +(Position a, Position b)
        {
            return new Position((sbyte)(a.X + b.X), (sbyte)(a.Y + b.Y));
        }

        public static Position operator -(Position a, Position b)
        {
            return new Position((sbyte)(a.X - b.X), (sbyte)(a.Y - b.Y));
        }

        public Position Abs()
        {
            sbyte ax = (sbyte)Math.Abs(X);
            sbyte ay = (sbyte)Math.Abs(Y);
            return new Position(ax, ay);
        }
    }
}
