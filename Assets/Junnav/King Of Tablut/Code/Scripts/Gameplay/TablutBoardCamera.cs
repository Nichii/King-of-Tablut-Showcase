using System;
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
        [SerializeField] private TablutMatchMenu matchMenu;
        [SerializeField, Min(0.0f)] private float pieceClearance = 0.25f;
        [SerializeField, Range(0.0f, 0.1f)] private float viewportPadding = 0.025f;
        [SerializeField, Range(0.0f, 0.1f)] private float portraitViewportPadding = 0.01f;
        [SerializeField, Min(1.0f)] private float maximumZoom = 3.0f;

        private Camera boardCamera;
        private TablutBoardFraming framing;
        private TablutBoardFraming surfaceFraming;
        private Vector3 focus;
        private Quaternion boardRotation;
        private float verticalSlope;
        private float landscapeSlope;
        private float authoredDepth;
        private Rect previousPixels;
        private float previousAspect;
        private bool previousOpeningBoard;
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
            Bounds playingSurface = new(focus, new Vector3(surface.size.x, 0.0f, surface.size.z));
            surfaceFraming = new TablutBoardFraming(playingSurface, focus, boardRotation);

            Vector3 authoredOffset = Quaternion.Inverse(boardRotation) * (transform.position - focus);
            authoredDepth = Mathf.Max(0.0f, -authoredOffset.z);
            landscapeSlope = verticalSlope;
            if (authoredDepth > surface.extents.magnitude + boardCamera.nearClipPlane)
            {
                // Centering a tilted camera changes the apparent height even at the same depth.
                // Use the authored projection of the playing surface to preserve its scale.
                Vector3 centeredOffset = new(0.0f, 0.0f, authoredOffset.z);
                float authoredHeight = surfaceFraming.Project(authoredOffset, Vector2.one).height;
                float centeredHeight = surfaceFraming.Project(centeredOffset, Vector2.one).height;
                if (authoredHeight > 0.0f && centeredHeight > 0.0f)
                {
                    landscapeSlope *= centeredHeight / authoredHeight;
                }
            }
        }

        private void LateUpdate()
        {
            Rect pixels = boardCamera.pixelRect;
            if (pixels.width <= 0.0f || pixels.height <= 0.0f)
            {
                return;
            }

            float aspect = boardCamera.aspect;
            bool openingBoard = matchMenu != null && matchMenu.ShowsOpeningBoard;
            if (pixels != previousPixels || !Mathf.Approximately(aspect, previousAspect)
                || openingBoard != previousOpeningBoard)
            {
                // Keep match zoom through pause and tutorial, and reset it when entering or leaving the opening board.
                previousPixels = pixels;
                previousAspect = aspect;
                previousOpeningBoard = openingBoard;
                zoom = 1.0f;
                pan = Vector2.zero;
            }

            bool landscape = aspect >= 1.0f;
            float slopeY = landscape ? landscapeSlope : verticalSlope;
            float preferredDepth = landscape ? authoredDepth : 0.0f;
            float padding = landscape ? viewportPadding : portraitViewportPadding;
            fittedSlope = new Vector2(slopeY * aspect, slopeY);
            Rect available = FullViewport;
            fittedOffset = framing.Fit(FullViewport, fittedSlope, boardCamera.nearClipPlane, padding, preferredDepth);
            if (openingBoard)
            {
                Rect room = matchMenu.GetOpeningBoardViewport(pixels, landscape);
                if (room.width > 0.0f && room.height > 0.0f)
                {
                    available = room;
                    fittedOffset = framing.Fit(available, fittedSlope, boardCamera.nearClipPlane, padding, preferredDepth);
                }
            }
            else if (matchHud != null)
            {
                // A wide board can sit beside the HUD. Only reserve a full band when the HUD needs it.
                TablutBoardFraming hudFootprint = landscape ? surfaceFraming : framing;
                Rect boardViewport = hudFootprint.Project(fittedOffset, fittedSlope);
                Span<Vector2> surface = landscape ? stackalloc Vector2[4] : default;
                if (landscape)
                {
                    surfaceFraming.ProjectSurface(fittedOffset, fittedSlope, surface);
                }
                available = matchHud.GetBoardViewport(pixels, boardViewport, landscape, surface);
                if (available != FullViewport)
                {
                    fittedOffset = framing.Fit(available, fittedSlope, boardCamera.nearClipPlane, padding,
                        preferredDepth, landscape ? null : FullViewport.center.y);
                }
            }

            Vector2 slope = fittedSlope / zoom;
            if (zoom > 1.0f)
            {
                // A zoomed board can cross a HUD panel even when the fitted playing surface misses it.
                Rect panViewport = landscape && matchHud != null ? matchHud.GetBoardViewport(pixels, FullViewport, true) : available;
                pan = framing.ClampPan(fittedOffset, panViewport, slope, pan);
            }
            else
            {
                pan = Vector2.zero;
            }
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
