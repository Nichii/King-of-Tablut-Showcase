using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Junnav.KingOfTablut
{
    public sealed class TablutMatchHud : MonoBehaviour
    {
        [Serializable]
        private sealed class View
        {
            public GameObject root;
            public TMP_Text turn;
            public TMP_Text feedback;
            public Button menu;
            public RectTransform status;
            public RectTransform feedbackPanel;
        }

        [SerializeField] private CanvasGroup visibility;
        [SerializeField] private View desktop;
        [SerializeField] private View compact;

        private readonly Vector3[] corners = new Vector3[4];

        internal void Bind(TablutMatchMenu menu)
        {
            desktop.menu.onClick.AddListener(menu.OpenPause);
            compact.menu.onClick.AddListener(menu.OpenPause);
        }

        internal void SetVisible(bool visible)
        {
            // The camera uses the HUD layout even while the menu covers it.
            visibility.alpha = visible ? 1.0f : 0.0f;
            visibility.interactable = visible;
            visibility.blocksRaycasts = visible;
        }

        internal void SetCompact(bool useCompact)
        {
            desktop.root.SetActive(!useCompact);
            compact.root.SetActive(useCompact);
        }

        internal Rect GetBoardViewport(Rect pixels, Rect board, bool landscape, ReadOnlySpan<Vector2> surface = default)
        {
            Rect fullViewport = new(0.0f, 0.0f, 1.0f, 1.0f);
            bool useCompact = compact.root.activeSelf;
            View view = useCompact ? compact : desktop;
            Rect safe = GetViewportRect((RectTransform)view.root.transform, pixels);
            safe = Rect.MinMaxRect(Mathf.Clamp01(safe.xMin), Mathf.Clamp01(safe.yMin),
                Mathf.Clamp01(safe.xMax), Mathf.Clamp01(safe.yMax));
            if (safe.width <= 0.0f || safe.height <= 0.0f)
            {
                return fullViewport;
            }

            Rect status = GetViewportRect(view.status, pixels);
            Rect menu = GetViewportRect((RectTransform)view.menu.transform, pixels);
            Rect feedback = view.feedbackPanel != null ? GetViewportRect(view.feedbackPanel, pixels) : default;
            if (landscape)
            {
                // In landscape, use the space beside a corner panel before reserving a full band.
                Rect room = KeepBoardClear(safe, board, status, surface);
                room = KeepBoardClear(room, board, menu, surface);
                return KeepBoardClear(room, board, feedback, surface);
            }

            if (!useCompact && !board.Overlaps(status) && !board.Overlaps(menu))
            {
                return safe;
            }

            float top = Mathf.Min(safe.yMax, Mathf.Min(status.yMin, menu.yMin));
            float bottom = view.feedbackPanel != null
                ? Mathf.Max(safe.yMin, feedback.yMax)
                : safe.yMin;
            // A browser can briefly report a smaller canvas before the HUD has reflowed.
            if (top <= bottom)
            {
                return safe;
            }

            // Keep equal space above and below the board when the HUD leaves the safe-area center clear.
            float centerY = safe.center.y;
            float halfHeight = Mathf.Min(centerY - bottom, top - centerY);
            return halfHeight > 0.0f
                ? Rect.MinMaxRect(safe.xMin, centerY - halfHeight, safe.xMax, centerY + halfHeight)
                : Rect.MinMaxRect(safe.xMin, bottom, safe.xMax, top);
        }

        private static Rect KeepBoardClear(Rect room, Rect board, Rect panel, ReadOnlySpan<Vector2> surface)
        {
            if (!room.Overlaps(panel) || !board.Overlaps(panel) || panel.width <= 0.0f || panel.height <= 0.0f
                || (!surface.IsEmpty && !TablutBoardFraming.OverlapsSurface(panel, surface)))
            {
                return room;
            }

            Vector2 center = room.center;
            float horizontalGap = Mathf.Max(panel.xMin - center.x, center.x - panel.xMax);
            float verticalGap = Mathf.Max(panel.yMin - center.y, center.y - panel.yMax);
            if (horizontalGap <= 0.0f && verticalGap <= 0.0f)
            {
                return room;
            }

            // Compare each gap to the current board footprint so we keep the larger playable view.
            float boardHalfWidth = Mathf.Max(center.x - board.xMin, board.xMax - center.x);
            float boardHalfHeight = Mathf.Max(center.y - board.yMin, board.yMax - center.y);
            return horizontalGap / boardHalfWidth > verticalGap / boardHalfHeight
                ? Rect.MinMaxRect(center.x - horizontalGap, room.yMin, center.x + horizontalGap, room.yMax)
                : Rect.MinMaxRect(room.xMin, center.y - verticalGap, room.xMax, center.y + verticalGap);
        }

        private Rect GetViewportRect(RectTransform control, Rect pixels)
        {
            control.GetWorldCorners(corners);
            Vector2 lower = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            Vector2 upper = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            return Rect.MinMaxRect(
                (lower.x - pixels.xMin) / pixels.width, (lower.y - pixels.yMin) / pixels.height,
                (upper.x - pixels.xMin) / pixels.width, (upper.y - pixels.yMin) / pixels.height);
        }

        // Keep both labels current so resizing mid-match preserves turn and move feedback.
        internal void ShowTurn(string message)
        {
            desktop.turn.text = message;
            compact.turn.text = message;
        }

        internal void ShowFeedback(string message)
        {
            desktop.feedback.text = message;
            compact.feedback.text = message;
        }
    }
}
