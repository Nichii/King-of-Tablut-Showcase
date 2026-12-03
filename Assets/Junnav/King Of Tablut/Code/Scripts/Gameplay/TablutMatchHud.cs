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

        [SerializeField] private Canvas canvas;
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
            canvas.enabled = visible;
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
            Rect status = GetViewportRect(view.status, pixels);
            Rect menu = GetViewportRect((RectTransform)view.menu.transform, pixels);
            if (!useCompact && !board.Overlaps(status) && !board.Overlaps(menu))
            {
                return fullViewport;
            }

            float top = Mathf.Clamp01(Mathf.Min(status.yMin, menu.yMin));
            float bottom = view.feedbackPanel != null ? Mathf.Clamp01(GetViewportRect(view.feedbackPanel, pixels).yMax) : 0.0f;
            // A browser can briefly report a smaller canvas before the HUD has reflowed.
            return top > bottom ? Rect.MinMaxRect(0.0f, bottom, 1.0f, top) : fullViewport;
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
