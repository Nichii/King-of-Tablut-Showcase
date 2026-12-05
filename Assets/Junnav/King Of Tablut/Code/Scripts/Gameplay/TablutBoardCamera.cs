using UnityEngine;

namespace Junnav.KingOfTablut
{
    [RequireComponent(typeof(Camera))]
    public sealed class TablutBoardCamera : MonoBehaviour
    {
        [SerializeField] private BoxCollider boardSurface;
        [SerializeField] private Renderer boardModel;
        [SerializeField] private TablutMatchHud matchHud;
        [SerializeField, Min(0.0f)] private float pieceClearance = 0.25f;
        [SerializeField, Range(0.0f, 0.1f)] private float viewportPadding = 0.025f;

        private Camera boardCamera;
        private Vector3 authoredPosition;
        private Quaternion authoredRotation;
        private TablutBoardFraming framing;

        private void Awake()
        {
            boardCamera = GetComponent<Camera>();
            authoredPosition = transform.position;
            authoredRotation = transform.rotation;
        }

        private void Start()
        {
            // The board view has fitted its collider in Awake. Keep these bounds fixed as pieces move.
            Bounds surface = boardSurface.bounds;
            Bounds bounds = boardModel.bounds;
            bounds.Encapsulate(surface);
            bounds.Encapsulate(surface.max + Vector3.up * pieceClearance);
            framing = new TablutBoardFraming(bounds, authoredPosition, authoredRotation);
        }

        private void LateUpdate()
        {
            Rect pixels = boardCamera.pixelRect;
            if (pixels.width <= 0.0f || pixels.height <= 0.0f)
            {
                return;
            }

            float verticalSlope = Mathf.Tan(boardCamera.fieldOfView * Mathf.Deg2Rad * 0.5f);
            Vector2 slope = new(verticalSlope * boardCamera.aspect, verticalSlope);
            Rect fullViewport = new(0.0f, 0.0f, 1.0f, 1.0f);
            Vector3 offset = framing.Fit(fullViewport, slope, boardCamera.nearClipPlane, viewportPadding);

            if (matchHud != null)
            {
                // A wide board can sit beside the HUD. Only reserve a full band when the HUD needs it.
                Rect boardViewport = framing.Project(offset, slope);
                Rect available = matchHud.GetBoardViewport(pixels, boardViewport);
                if (available != fullViewport)
                {
                    offset = framing.Fit(available, slope, boardCamera.nearClipPlane, viewportPadding);
                }
            }

            Vector3 position = authoredPosition + authoredRotation * offset;
            if (transform.position != position)
            {
                transform.position = position;
            }
        }
    }
}
