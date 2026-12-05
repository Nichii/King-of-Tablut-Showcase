using System.Text;

namespace Junnav.KingOfTablut.Gameplay
{
    public class TablutBoard
    {
        public const int TotalHorizontalSquares = 9;
        public const int TotalVerticalSquares = 9;
        public const int CenterHorizontalSquare = TotalHorizontalSquares / 2;
        public const int CenterVerticalSquare = TotalVerticalSquares / 2;

        public static readonly BoardPosition CastleSquare = new(CenterHorizontalSquare, CenterVerticalSquare);

        private TablutPieceType[,] boardPositions = new TablutPieceType[TotalHorizontalSquares, TotalVerticalSquares];

        public bool SetPiece(TablutPieceType pieceType, BoardPosition position)
        {
            if (!IsValidPosition(position))
            {
                return false;
            }

            boardPositions[position.X, position.Y] = pieceType;

            return true;
        }

        public bool SetBoardPositions(TablutPieceType[,] customBoardPositions)
        {
            if (customBoardPositions == null || customBoardPositions.GetLength(0) != TotalHorizontalSquares
                || customBoardPositions.GetLength(1) != TotalVerticalSquares)
            {
                return false;
            }

            // The board owns its squares, so later edits to the supplied layout cannot change a match.
            boardPositions = (TablutPieceType[,])customBoardPositions.Clone();

            return true;
        }

        public TablutPieceType[,] GetBoardPositions()
        {
            // Callers receive a snapshot they can inspect or modify independently.
            return (TablutPieceType[,])boardPositions.Clone();
        }

        public TablutPieceType GetPiece(BoardPosition position)
        {
            return boardPositions[position.X, position.Y];
        }

        public override string ToString()
        {
            StringBuilder builder = new();
            int boardWidth = boardPositions.GetLength(0);
            int boardHeight = boardPositions.GetLength(1);

            for (int x = 0; x < boardWidth; x++)
            {
                builder.Append("    ").Append((char)('A' + x));
            }
            builder.AppendLine();

            for (int y = 0; y < boardHeight; y++)
            {
                builder.Append(boardHeight - y);
                builder.Append("  ");

                for (int x = 0; x < boardWidth; x++)
                {
                    switch (boardPositions[x, y])
                    {
                        case TablutPieceType.Empty:
                            // An occupied castle displays its piece like any other square.
                            if (x == CastleSquare.X && y == CastleSquare.Y)
                            {
                                builder.Append("\u2612");
                            }
                            else
                            {
                                builder.Append(" \u25A1 ");
                            }
                            break;

                        case TablutPieceType.WhiteKing:
                            builder.Append("\u2654");
                            break;

                        case TablutPieceType.WhitePawn:
                            builder.Append("\u2659");
                            break;

                        case TablutPieceType.BlackPawn:
                            builder.Append("\u265F");
                            break;
                    }

                    if (x < boardWidth - 1)
                        builder.Append(" ");
                }

                if (y < boardHeight - 1)
                    builder.AppendLine();
            }
            return builder.ToString();
        }

        public bool IsValidPosition(BoardPosition position)
        {
            return position.X >= 0 && position.X < boardPositions.GetLength(0)
                && position.Y >= 0 && position.Y < boardPositions.GetLength(1);
        }
    }
}
