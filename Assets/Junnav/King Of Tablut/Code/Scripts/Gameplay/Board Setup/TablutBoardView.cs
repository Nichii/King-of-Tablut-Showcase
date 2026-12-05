using System;
using System.Collections;
using System.Collections.Generic;
using Junnav.KingOfTablut.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Junnav.KingOfTablut
{
    [RequireComponent(typeof(BoxCollider))]
    public class TablutBoardView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private SetupPiecePositions piecePositions;
        [SerializeField] private GameObject blackPawnPrefab;
        [SerializeField] private GameObject whitePawnPrefab;
        [SerializeField] private GameObject whiteKingPrefab;

        [Header("Move Animation")]
        [SerializeField, Min(0.0f)] private float baseMoveDuration = 0.16f;
        [SerializeField, Min(0.0f)] private float moveDurationPerSquare = 0.04f;
        [SerializeField, Min(0.0f), Tooltip("Set to zero to skip the slide.")]
        private float maximumMoveDuration = 0.36f;

        [Header("Capture Animation")]
        [SerializeField, Min(0.0f), Tooltip("Set to zero to skip the capture animation.")]
        private float captureDuration = 0.22f;
        [SerializeField, Min(0.0f)] private float capturedPawnRise = 0.08f;
        [SerializeField, Range(0.0f, 1.0f), Tooltip("Fraction of the king's scale removed at the peak of the capture animation.")]
        private float capturedKingShrink = 0.3f;

        [Header("Board Markers")]
        [SerializeField] private Material markerMaterial;
        [SerializeField, Min(3)] private int markerSegments = 20;
        [SerializeField, Min(0.0f)] private float markerWidth = 0.012f;
        [SerializeField, Min(0.0f), Tooltip("Height above the square in board-local units.")]
        private float markerHeight = 0.02f;
        [SerializeField, Min(0.0f)] private float selectionMarkerRadius = 0.082f;
        [SerializeField] private Color selectionMarkerColor = new(1.0f, 0.78f, 0.32f);
        [SerializeField, Min(0.0f)] private float destinationMarkerRadius = 0.035f;
        [SerializeField] private Color destinationMarkerColor = new(0.38f, 0.87f, 0.77f);

        private readonly GameObject[,] pieces = new GameObject[TablutBoard.TotalHorizontalSquares, TablutBoard.TotalVerticalSquares];
        private readonly TablutPieceType[,] displayedPieces = new TablutPieceType[TablutBoard.TotalHorizontalSquares, TablutBoard.TotalVerticalSquares];
        private readonly List<LineRenderer> markers = new();
        private TablutBoardNavigation navigation;

        public event Action<BoardPosition> SquareClicked;

        private void Awake()
        {
            navigation = GetComponent<TablutBoardNavigation>();
            // Match the hit area to the grid while keeping the collider's authored thickness and center.
            BoxCollider surface = GetComponent<BoxCollider>();
            Vector2 boardSize = piecePositions.BoardSize;
            surface.size = new Vector3(boardSize.x, surface.size.y, boardSize.y);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left
                || (navigation != null && navigation.SuppressesClick(eventData.pointerId)))
            {
                return;
            }

            // Use the board's hit point so mouse clicks and touches go through the same square mapping.
            BoardPosition position = piecePositions.GetBoardPosition(eventData.pointerCurrentRaycast.worldPosition);
            if (position.X >= 0 && position.X < TablutBoard.TotalHorizontalSquares
                && position.Y >= 0 && position.Y < TablutBoard.TotalVerticalSquares)
            {
                SquareClicked?.Invoke(position);
            }
        }

        public void ShowPieces(TablutGameMode gameMode)
        {
            // The rules own the board state. Keep a piece object when its square still has the same piece type.
            for (int x = 0; x < TablutBoard.TotalHorizontalSquares; x++)
            {
                for (int y = 0; y < TablutBoard.TotalVerticalSquares; y++)
                {
                    BoardPosition position = new(x, y);
                    TablutPieceType pieceType = gameMode.GetPiece(position);
                    GameObject prefab = GetPrefab(pieceType);
                    if (displayedPieces[x, y] != pieceType)
                    {
                        if (pieces[x, y] != null)
                        {
                            pieces[x, y].SetActive(false);
                            Destroy(pieces[x, y]);
                        }

                        displayedPieces[x, y] = pieceType;
                        pieces[x, y] = prefab != null ? Instantiate(prefab, piecePositions.transform) : null;
                    }

                    if (pieces[x, y] != null)
                    {
                        // A restart can reuse pieces whose animation was interrupted.
                        Transform piece = pieces[x, y].transform;
                        piece.localPosition = piecePositions.GetLocalPosition(position);
                        piece.localScale = prefab.transform.localScale;
                    }
                }
            }
        }

        internal IEnumerator AnimateMove(TablutGameMode gameMode, BoardPosition from, BoardPosition to,
            IReadOnlyList<CapturedPiece> captures)
        {
            GameObject movingPiece = pieces[from.X, from.Y];
            if (movingPiece != null)
            {
                yield return SlidePiece(movingPiece.transform, from, to);

                // Keep the same piece object when the square changes.
                pieces[to.X, to.Y] = movingPiece;
                pieces[from.X, from.Y] = null;
                displayedPieces[to.X, to.Y] = displayedPieces[from.X, from.Y];
                displayedPieces[from.X, from.Y] = TablutPieceType.Empty;
            }

            if (captures.Count > 0)
            {
                yield return AnimateCaptures(captures);
            }

            ShowPieces(gameMode);
        }

        private IEnumerator SlidePiece(Transform piece, BoardPosition from, BoardPosition to)
        {
            Vector3 origin = piece.localPosition;
            Vector3 destination = piecePositions.GetLocalPosition(to);
            int squaresMoved = Mathf.Abs(to.X - from.X) + Mathf.Abs(to.Y - from.Y);
            float duration = Mathf.Min(baseMoveDuration + squaresMoved * moveDurationPerSquare, maximumMoveDuration);

            // Match feedback follows real time, including when the game time scale changes.
            for (float elapsed = 0.0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                float progress = Mathf.SmoothStep(0.0f, 1.0f, elapsed / duration);
                piece.localPosition = Vector3.Lerp(origin, destination, progress);
                yield return null;
            }

            piece.localPosition = destination;
        }

        private IEnumerator AnimateCaptures(IReadOnlyList<CapturedPiece> captures)
        {
            float duration = captureDuration;
            for (float elapsed = 0.0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                float progress = elapsed / duration;
                foreach (CapturedPiece capture in captures)
                {
                    BoardPosition position = capture.Position;
                    GameObject piece = pieces[position.X, position.Y];
                    if (piece == null)
                    {
                        continue;
                    }

                    Vector3 scale = GetPrefab(capture.PieceType).transform.localScale;
                    if (capture.PieceType == TablutPieceType.WhiteKing)
                    {
                        // The captured king stays on the board, so it returns to its original scale.
                        piece.transform.localScale = scale * (1.0f - capturedKingShrink * Mathf.Sin(progress * Mathf.PI));
                    }
                    else
                    {
                        piece.transform.localScale = scale * (1.0f - progress);
                        piece.transform.localPosition = piecePositions.GetLocalPosition(position)
                            + Vector3.up * (capturedPawnRise * progress);
                    }
                }

                yield return null;
            }
        }

        public void ShowSelection(BoardPosition selectedSquare, IReadOnlyList<BoardPosition> destinations)
        {
            ClearSelection();
            DrawMarker(0, selectedSquare, selectionMarkerRadius, selectionMarkerColor);
            for (int i = 0; i < destinations.Count; i++)
            {
                DrawMarker(i + 1, destinations[i], destinationMarkerRadius, destinationMarkerColor);
            }
        }

        public void ClearSelection()
        {
            foreach (LineRenderer marker in markers)
            {
                marker.gameObject.SetActive(false);
            }
        }

        private void DrawMarker(int index, BoardPosition square, float radius, Color color)
        {
            if (index == markers.Count)
            {
                GameObject markerObject = new("Move Marker");
                markerObject.transform.SetParent(piecePositions.transform, false);
                LineRenderer newMarker = markerObject.AddComponent<LineRenderer>();
                newMarker.useWorldSpace = false;
                newMarker.loop = true;
                newMarker.sharedMaterial = markerMaterial;
                markers.Add(newMarker);
            }

            LineRenderer marker = markers[index];
            // Apply the style each time so cached markers pick up changes to size and color.
            marker.positionCount = markerSegments;
            marker.widthMultiplier = markerWidth;
            marker.startColor = color;
            marker.endColor = color;
            // Draw in the board's local XZ plane and lift the ring clear of the surface.
            Vector3 center = piecePositions.GetLocalPosition(square) + Vector3.up * markerHeight;
            float anglePerSegment = 2.0f * Mathf.PI / markerSegments;
            for (int i = 0; i < markerSegments; i++)
            {
                float angle = anglePerSegment * i;
                marker.SetPosition(i, center + new Vector3(Mathf.Cos(angle), 0.0f, Mathf.Sin(angle)) * radius);
            }

            marker.gameObject.SetActive(true);
        }

        private GameObject GetPrefab(TablutPieceType pieceType)
        {
            switch (pieceType)
            {
                case TablutPieceType.BlackPawn:
                    return blackPawnPrefab;
                case TablutPieceType.WhitePawn:
                    return whitePawnPrefab;
                case TablutPieceType.WhiteKing:
                    return whiteKingPrefab;
                default:
                    return null;
            }
        }
    }
}
