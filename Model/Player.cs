using System.Collections.Generic;

namespace ChessConsole.Model
{
    public sealed class Player
    {
        public Player(string name, PlayerColor color)
        {
            Name = name;
            Color = color;
            Moves = new List<Move>();
        }

        public string Name { get; }
        public PlayerColor Color { get; }
        public List<Move> Moves { get; }
    }
}
