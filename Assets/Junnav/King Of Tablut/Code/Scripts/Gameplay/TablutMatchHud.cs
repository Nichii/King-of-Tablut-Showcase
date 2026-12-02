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
        }

        [SerializeField] private Canvas canvas;
        [SerializeField] private View desktop;
        [SerializeField] private View compact;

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
