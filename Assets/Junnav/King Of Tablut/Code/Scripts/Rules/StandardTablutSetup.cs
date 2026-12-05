namespace Junnav.KingOfTablut.Gameplay
{
    public static class StandardTablutSetup
    {
        private const int DefenderArmLength = 2;
        private const int AttackerEdgeHalfWidth = 1;
        private const int AttackerInwardOffset = 1;

        public static void SetupStandardPositions(TablutBoard tablutBoard)
        {
            TablutPieceType[,] opening = new TablutPieceType[TablutBoard.TotalHorizontalSquares, TablutBoard.TotalVerticalSquares];
            BoardPosition castle = TablutBoard.CastleSquare;
            int lastColumn = TablutBoard.TotalHorizontalSquares - 1;
            int lastRow = TablutBoard.TotalVerticalSquares - 1;
            opening[castle.X, castle.Y] = TablutPieceType.WhiteKing;

            // The defenders form a cross around the castle.
            for (int offset = 1; offset <= DefenderArmLength; offset++)
            {
                opening[castle.X - offset, castle.Y] = TablutPieceType.WhitePawn;
                opening[castle.X + offset, castle.Y] = TablutPieceType.WhitePawn;
                opening[castle.X, castle.Y - offset] = TablutPieceType.WhitePawn;
                opening[castle.X, castle.Y + offset] = TablutPieceType.WhitePawn;
            }

            // Each edge has a centered row of attackers and one pawn a square inward.
            for (int offset = -AttackerEdgeHalfWidth; offset <= AttackerEdgeHalfWidth; offset++)
            {
                opening[0, castle.Y + offset] = TablutPieceType.BlackPawn;
                opening[lastColumn, castle.Y + offset] = TablutPieceType.BlackPawn;
                opening[castle.X + offset, 0] = TablutPieceType.BlackPawn;
                opening[castle.X + offset, lastRow] = TablutPieceType.BlackPawn;
            }

            opening[AttackerInwardOffset, castle.Y] = TablutPieceType.BlackPawn;
            opening[lastColumn - AttackerInwardOffset, castle.Y] = TablutPieceType.BlackPawn;
            opening[castle.X, AttackerInwardOffset] = TablutPieceType.BlackPawn;
            opening[castle.X, lastRow - AttackerInwardOffset] = TablutPieceType.BlackPawn;

            tablutBoard.SetBoardPositions(opening);
        }
    }
}
