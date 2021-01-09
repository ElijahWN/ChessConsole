using System;

namespace ChessConsole.Model
{
    public sealed partial class Chessboard
    {
        private void ApplyMove(Move move)
        {
            var moving = pieces[move.From];

            // Determine captured piece (for castling rights updates)
            ChessPiece? capturedPiece = null;
            Position? capturedPos = null;
            if (move.IsEnPassant)
            {
                int direction = moving.Color == PlayerColor.White ? 1 : -1;
                var epPos = new Position(move.To.X, (sbyte)(move.To.Y - direction));
                if (pieces.TryGetValue(epPos, out var cp)) capturedPiece = cp;
                capturedPos = epPos;
                pieces.Remove(epPos);
            }
            else
            {
                if (pieces.TryGetValue(move.To, out var cp)) { capturedPiece = cp; capturedPos = move.To; }
            }

            pieces.Remove(move.From);

            if (move.PromotionTo.HasValue)
            {
                moving = CreatePiece(move.PromotionTo.Value, moving.Color);
            }

            pieces[move.To] = moving;

            // Handle castling rook move
            if (moving.Type == PieceType.King && Math.Abs(move.To.X - move.From.X) == 2)
            {
                sbyte y = moving.Color == PlayerColor.White ? (sbyte)0 : (sbyte)7;
                if (move.To.X == 6) // king side
                {
                    var rookFrom = new Position((sbyte)7, y);
                    var rookTo = new Position((sbyte)5, y);
                    if (pieces.TryGetValue(rookFrom, out var rook))
                    {
                        pieces.Remove(rookFrom);
                        pieces[rookTo] = rook;
                    }
                }
                else if (move.To.X == 2) // queen side
                {
                    var rookFrom = new Position((sbyte)0, y);
                    var rookTo = new Position((sbyte)3, y);
                    if (pieces.TryGetValue(rookFrom, out var rook))
                    {
                        pieces.Remove(rookFrom);
                        pieces[rookTo] = rook;
                    }
                }
            }

            // Update castling rights for moving side
            if (moving.Type == PieceType.King)
            {
                if (moving.Color == PlayerColor.White) { WhiteCastleKingSide = false; WhiteCastleQueenSide = false; }
                else { BlackCastleKingSide = false; BlackCastleQueenSide = false; }
            }
            else if (moving.Type == PieceType.Rook)
            {
                // If rook moved from initial squares, clear that side
                if (moving.Color == PlayerColor.White)
                {
                    if (move.From.Equals(new Position(0, 0))) WhiteCastleQueenSide = false;
                    if (move.From.Equals(new Position(7, 0))) WhiteCastleKingSide = false;
                }
                else
                {
                    if (move.From.Equals(new Position(0, 7))) BlackCastleQueenSide = false;
                    if (move.From.Equals(new Position(7, 7))) BlackCastleKingSide = false;
                }
            }

            // Update castling rights for captured rook on its initial square
            if (capturedPiece?.Type == PieceType.Rook && capturedPos.HasValue)
            {
                if (capturedPiece.Color == PlayerColor.White)
                {
                    if (capturedPos.Value.Equals(new Position(0, 0))) WhiteCastleQueenSide = false;
                    if (capturedPos.Value.Equals(new Position(7, 0))) WhiteCastleKingSide = false;
                }
                else
                {
                    if (capturedPos.Value.Equals(new Position(0, 7))) BlackCastleQueenSide = false;
                    if (capturedPos.Value.Equals(new Position(7, 7))) BlackCastleKingSide = false;
                }
            }
        }

        private void AddMoveToPlayerHistory(Move move)
        {
            var color = pieces[move.To].Color;
            var player = color == PlayerColor.White ? White : Black;
            player.Moves.Add(move);
        }

        private void UpdateEnPassant(Move move)
        {
            var piece = pieces[move.To];
            if (piece.Type == PieceType.Pawn && move.IsDoublePawnAdvance)
            {
                int direction = piece.Color == PlayerColor.White ? 1 : -1;
                var ep = new Position(
                    move.From.X,
                    (sbyte)(move.From.Y + direction)
                );
                EnPassantCaptureSquare = ep;
                return;
            }
            EnPassantCaptureSquare = null;
        }

        private void SetupInitialPosition()
        {
            pieces.Clear();
            PlaceBackRank(PlayerColor.White, 0);
            PlacePawns(PlayerColor.White, 1);
            PlacePawns(PlayerColor.Black, 6);
            PlaceBackRank(PlayerColor.Black, 7);
        }

        private void PlacePawns(PlayerColor color, sbyte rank)
        {
            for (sbyte x = 0; x < 8; x++)
            {
                pieces[new Position(x, rank)] = new PawnPiece(color);
            }
        }

        private void PlaceBackRank(PlayerColor color, sbyte rank)
        {
            pieces[new Position(0, rank)] = new RookPiece(color);
            pieces[new Position(1, rank)] = new KnightPiece(color);
            pieces[new Position(2, rank)] = new BishopPiece(color);
            pieces[new Position(3, rank)] = new QueenPiece(color);
            pieces[new Position(4, rank)] = new KingPiece(color);
            pieces[new Position(5, rank)] = new BishopPiece(color);
            pieces[new Position(6, rank)] = new KnightPiece(color);
            pieces[new Position(7, rank)] = new RookPiece(color);
        }

        private static ChessPiece CreatePiece(
            PieceType type,
            PlayerColor color
        )
        {
            return type switch
            {
                PieceType.Queen => new QueenPiece(color),
                PieceType.Rook => new RookPiece(color),
                PieceType.Bishop => new BishopPiece(color),
                PieceType.Knight => new KnightPiece(color),
                PieceType.King => new KingPiece(color),
                PieceType.Pawn => new PawnPiece(color),
                _ => throw new ArgumentOutOfRangeException()
            };
        }
    }
}
