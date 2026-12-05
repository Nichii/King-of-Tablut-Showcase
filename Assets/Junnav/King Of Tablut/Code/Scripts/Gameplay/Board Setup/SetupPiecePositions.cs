using Junnav.KingOfTablut.Gameplay;
using UnityEngine;

namespace Junnav.KingOfTablut
{
    public class SetupPiecePositions : MonoBehaviour
    {
        [Header("Position Settings")]
        [SerializeField, Tooltip("Distance between neighboring square centers in board-local units.")]
        private float positionSpacing = 0.175f;

        // Include half a square past the outer piece centers on both sides of each axis.
        internal Vector2 BoardSize => Mathf.Abs(positionSpacing)
            * new Vector2(TablutBoard.TotalHorizontalSquares, TablutBoard.TotalVerticalSquares);

        public Vector3 GetLocalPosition(BoardPosition position)
        {
            return new Vector3((position.X - TablutBoard.CenterHorizontalSquare) * positionSpacing, 0.0f,
                (position.Y - TablutBoard.CenterVerticalSquare) * positionSpacing);
        }

        public BoardPosition GetBoardPosition(Vector3 worldPosition)
        {
            Vector3 localPosition = transform.InverseTransformPoint(worldPosition);

            // Board Y follows world Z.
            return new BoardPosition(GetSquareOffset(localPosition.x) + TablutBoard.CenterHorizontalSquare,
                GetSquareOffset(localPosition.z) + TablutBoard.CenterVerticalSquare);
        }

        private int GetSquareOffset(float coordinate)
        {
            int lowerSquare = Mathf.FloorToInt(coordinate / positionSpacing);
            // Compare in board-local units so rounding the quotient cannot move an exact midpoint.
            float midpoint = (lowerSquare + 0.5f) * positionSpacing;
            bool reachedNextSquare = positionSpacing > 0.0f ? coordinate >= midpoint : coordinate <= midpoint;
            return reachedNextSquare ? lowerSquare + 1 : lowerSquare;
        }
    }
}
