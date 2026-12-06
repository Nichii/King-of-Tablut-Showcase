#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using UnityEngine;
using UnityEngine.UI;
using Screen = UnityEngine.Device.Screen;

namespace Junnav.KingOfTablut
{
    // Configure the scalers before their Update and rebuild before the camera's LateUpdate.
    [DefaultExecutionOrder(-1)]
    [RequireComponent(typeof(CanvasScaler), typeof(TablutSafeArea))]
    public sealed class TablutResponsiveUI : MonoBehaviour
    {
        private static readonly Rect FullViewport = new(0.0f, 0.0f, 1.0f, 1.0f);

        // Either axis can trigger compact mode. A short landscape window needs it too.
        [SerializeField] private Vector2 compactBelow = new(720.0f, 500.0f);
        [SerializeField] private Vector2 portraitReferenceSize = new(280.0f, 380.0f);
        [SerializeField] private Vector2 shortLandscapeHudReferenceSize = new(1040.0f, 420.0f);

        private TablutMatchMenu menu;
        private TablutMatchHud matchHud;
        private CanvasScaler menuScaler;
        private CanvasScaler hudScaler;
        private TablutSafeArea menuSafeArea;
        private TablutSafeArea hudSafeArea;
        private Vector2 viewportSize;
        private Rect safeViewport;
        private int renderHeight;
        private bool layoutChanged;

        internal void Bind(TablutMatchMenu matchMenu, TablutMatchHud hud)
        {
            menu = matchMenu;
            matchHud = hud;
            menuScaler = GetComponent<CanvasScaler>();
            menuSafeArea = GetComponent<TablutSafeArea>();
            hudScaler = hud != null ? hud.GetComponent<CanvasScaler>() : null;
            hudSafeArea = hud != null ? hud.GetComponent<TablutSafeArea>() : null;
            Refresh();
        }

        private void Update()
        {
            if (menu != null)
            {
                Refresh();
            }
        }

        private void LateUpdate()
        {
            if (layoutChanged)
            {
                layoutChanged = false;
                Canvas.ForceUpdateCanvases();
            }
        }

        private void Refresh()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            Apply(new Vector2(TablutCanvasWidth(), TablutCanvasHeight()), Screen.height);
#else
            Vector2 size = new(Screen.width, Screen.height);
            if (size.x <= 0.0f || size.y <= 0.0f)
            {
                return;
            }

            Rect safe = Screen.safeArea;
            Rect viewport = Rect.MinMaxRect(safe.xMin / size.x, safe.yMin / size.y,
                safe.xMax / size.x, safe.yMax / size.y);
            ApplyViewport(safe.size, Mathf.RoundToInt(safe.height), viewport);
#endif
        }

        internal void Apply(Vector2 size, int height)
        {
            // The Web template fits the canvas inside the browser's safe area.
            ApplyViewport(size, height, FullViewport);
        }

        internal void ApplyViewport(Vector2 size, int height, Rect viewport)
        {
            // The inset can move independently of the canvas size when the device rotates.
            if (size.x <= 0.0f || size.y <= 0.0f || height <= 0
                || (size == viewportSize && height == renderHeight && viewport == safeViewport))
            {
                return;
            }

            viewportSize = size;
            renderHeight = height;
            safeViewport = viewport;
            menuSafeArea.Apply(viewport);
            hudSafeArea?.Apply(viewport);

            bool portrait = size.y > size.x;
            bool compact = portrait || size.x < compactBelow.x || size.y < compactBelow.y;
            float scale = height / size.y;
            if (portrait)
            {
                // Fit the touch layout within the usable width and height, including on high-density displays.
                scale *= Mathf.Min(size.x / portraitReferenceSize.x, size.y / portraitReferenceSize.y);
            }

            SetScale(menuScaler, compact, scale);
            menu.SetCompact(compact);
            matchHud?.SetCompact(portrait);
            if (!portrait && compact)
            {
                // Keep the corner HUD readable and let narrow windows scale it down to leave room for the board.
                scale *= Mathf.Min(size.x / shortLandscapeHudReferenceSize.x, size.y / shortLandscapeHudReferenceSize.y);
            }
            SetScale(hudScaler, compact, scale);
            layoutChanged = true;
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
    }
}
