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

        internal Rect GetBoardViewport(Rect pixels, Rect board)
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
            if (!useCompact && !board.Overlaps(status) && !board.Overlaps(menu))
            {
                return safe;
            }

            float top = Mathf.Min(safe.yMax, Mathf.Min(status.yMin, menu.yMin));
            float bottom = view.feedbackPanel != null
                ? Mathf.Max(safe.yMin, GetViewportRect(view.feedbackPanel, pixels).yMax)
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
