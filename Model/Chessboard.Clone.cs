namespace ChessConsole.Model
{
    public sealed partial class Chessboard
    {
        private Chessboard Clone()
        {
            var copy = new Chessboard(White.Name, Black.Name);
            copy.pieces.Clear();
            foreach (var kv in pieces)
            {
                copy.pieces[kv.Key] = kv.Value;
            }
            copy.EnPassantCaptureSquare = EnPassantCaptureSquare;
            copy.White.Moves.Clear();
            copy.White.Moves.AddRange(White.Moves);
            copy.Black.Moves.Clear();
            copy.Black.Moves.AddRange(Black.Moves);
            return copy;
        }
    }
}
