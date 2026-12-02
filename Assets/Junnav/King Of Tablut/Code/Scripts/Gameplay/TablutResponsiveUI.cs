#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using UnityEngine;
using UnityEngine.UI;

namespace Junnav.KingOfTablut
{
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class TablutResponsiveUI : MonoBehaviour
    {
        // Either axis can trigger compact mode. A short landscape window needs it too.
        [SerializeField] private Vector2 compactBelow = new(720.0f, 500.0f);

        private TablutMatchMenu menu;
        private CanvasScaler menuScaler;
        private CanvasScaler hudScaler;
        private Vector2 viewportSize;
        private int renderHeight;

        internal void Bind(TablutMatchMenu matchMenu, TablutMatchHud hud)
        {
            menu = matchMenu;
            menuScaler = GetComponent<CanvasScaler>();
            hudScaler = hud != null ? hud.GetComponent<CanvasScaler>() : null;
            Apply(GetViewportSize(), Screen.height);
        }

        private void LateUpdate()
        {
            if (menu != null)
            {
                Apply(GetViewportSize(), Screen.height);
            }
        }

        internal void Apply(Vector2 size, int height)
        {
            // A browser can change the drawing-buffer height without changing the canvas size in CSS.
            if (size.x <= 0.0f || size.y <= 0.0f || height <= 0 || (size == viewportSize && height == renderHeight))
            {
                return;
            }

            viewportSize = size;
            renderHeight = height;
            bool compact = size.x < compactBelow.x || size.y < compactBelow.y;
            // Compact controls are authored in CSS pixels. Convert those units to Unity's render pixels.
            float scale = height / size.y;
            SetScale(menuScaler, compact, scale);
            SetScale(hudScaler, compact, scale);
            menu.SetCompact(compact);
        }

        private static void SetScale(CanvasScaler scaler, bool compact, float scale)
        {
            if (scaler != null)
            {
                scaler.uiScaleMode = compact
                    ? CanvasScaler.ScaleMode.ConstantPixelSize
                    : CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.scaleFactor = compact ? scale : 1.0f;
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int TablutCanvasWidth();

        [DllImport("__Internal")]
        private static extern int TablutCanvasHeight();
#endif

        private static Vector2 GetViewportSize()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new Vector2(TablutCanvasWidth(), TablutCanvasHeight());
#else
            return new Vector2(Screen.width, Screen.height);
#endif
        }
    }
}
