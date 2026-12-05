using UnityEngine;

namespace Junnav.KingOfTablut
{
    [RequireComponent(typeof(Camera))]
    public sealed class TablutBoardCamera : MonoBehaviour
    {
        private static readonly Rect FullViewport = new(0.0f, 0.0f, 1.0f, 1.0f);

        [SerializeField] private BoxCollider boardSurface;
        [SerializeField] private Renderer boardModel;
        [SerializeField] private TablutMatchHud matchHud;
        [SerializeField, Min(0.0f)] private float pieceClearance = 0.25f;
        [SerializeField, Range(0.0f, 0.1f)] private float viewportPadding = 0.025f;
        [SerializeField, Min(1.0f)] private float maximumZoom = 3.0f;

        private Camera boardCamera;
        private TablutBoardFraming framing;
        private Vector3 focus;
        private Quaternion boardRotation;
        private float verticalSlope;
        private Rect previousPixels;
        private float previousAspect;
        private Vector3 fittedOffset;
        private Vector2 fittedSlope;
        private Vector2 pan;
        private float zoom = 1.0f;

        private void Awake()
        {
            boardCamera = GetComponent<Camera>();
            boardRotation = transform.rotation;
            verticalSlope = Mathf.Tan(boardCamera.fieldOfView * Mathf.Deg2Rad * 0.5f);
        }

        private void Start()
        {
            // The board view has fitted its collider in Awake. Keep these bounds fixed as pieces move.
            Bounds surface = boardSurface.bounds;
            Bounds bounds = boardModel.bounds;
            bounds.Encapsulate(surface);
            bounds.Encapsulate(surface.max + Vector3.up * pieceClearance);
            focus = new Vector3(surface.center.x, surface.max.y, surface.center.z);
            framing = new TablutBoardFraming(bounds, focus, boardRotation);
        }

        private void LateUpdate()
        {
            Rect pixels = boardCamera.pixelRect;
            if (pixels.width <= 0.0f || pixels.height <= 0.0f)
            {
                return;
            }

            float aspect = boardCamera.aspect;
            if (pixels != previousPixels || !Mathf.Approximately(aspect, previousAspect))
            {
                // A new window shape starts with the whole board visible again.
                previousPixels = pixels;
                previousAspect = aspect;
                zoom = 1.0f;
                pan = Vector2.zero;
            }

            fittedSlope = new Vector2(verticalSlope * aspect, verticalSlope);
            Rect available = FullViewport;
            fittedOffset = framing.Fit(FullViewport, fittedSlope, boardCamera.nearClipPlane, viewportPadding);
            if (matchHud != null)
            {
                // A wide board can sit beside the HUD. Only reserve a full band when the HUD needs it.
                Rect boardViewport = framing.Project(fittedOffset, fittedSlope);
                available = matchHud.GetBoardViewport(pixels, boardViewport);
                if (available != FullViewport)
                {
                    fittedOffset = framing.Fit(available, fittedSlope, boardCamera.nearClipPlane, viewportPadding);
                }
            }

            Vector2 slope = fittedSlope / zoom;
            pan = zoom > 1.0f ? framing.ClampPan(fittedOffset, available, slope, pan) : Vector2.zero;
            Vector3 offset = fittedOffset + new Vector3(pan.x, pan.y, 0.0f);
            Vector3 position = focus + boardRotation * offset;
            if (transform.position != position)
            {
                transform.position = position;
            }

            float fieldOfView = 2.0f * Mathf.Atan(slope.y) * Mathf.Rad2Deg;
            if (!Mathf.Approximately(boardCamera.fieldOfView, fieldOfView))
            {
                boardCamera.fieldOfView = fieldOfView;
            }
        }

        internal void ZoomAt(Vector2 screenPoint, float factor)
        {
            float nextZoom = Mathf.Clamp(zoom * factor, 1.0f, maximumZoom);
            if (nextZoom == zoom)
            {
                return;
            }

            // Keep the point under the pointer at the board's focal depth as the lens narrows.
            Vector2 viewportPoint = boardCamera.ScreenToViewportPoint(screenPoint);
            Vector2 ray = Vector2.Scale(2.0f * viewportPoint - Vector2.one, fittedSlope);
            pan += ray * (-fittedOffset.z * (1.0f / zoom - 1.0f / nextZoom));
            zoom = nextZoom;
        }

        internal void Pan(Vector2 screenDelta)
        {
            if (zoom <= 1.0f || previousPixels.width <= 0.0f || previousPixels.height <= 0.0f)
            {
                return;
            }

            // Translate along the camera's view plane so the board follows the drag in screen space.
            Vector2 viewportDelta = new(screenDelta.x / previousPixels.width, screenDelta.y / previousPixels.height);
            pan -= Vector2.Scale(viewportDelta, fittedSlope) * (-2.0f * fittedOffset.z / zoom);
        }
    }
}
