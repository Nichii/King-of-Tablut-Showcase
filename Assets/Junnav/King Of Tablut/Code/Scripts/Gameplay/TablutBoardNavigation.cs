using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Junnav.KingOfTablut
{
    // Apply the two-finger gesture once, after input dispatch and before the camera moves.
    [DefaultExecutionOrder(-1)]
    public sealed class TablutBoardNavigation : MonoBehaviour, IScrollHandler, IPointerDownHandler, IPointerUpHandler,
        IBeginDragHandler, IDragHandler
    {
        [SerializeField] private TablutBoardCamera boardCamera;
        [SerializeField, Min(0.0f)] private float wheelZoomSensitivity = 0.035f;

        private readonly List<(int id, Vector2 position)> touches = new();
        private Vector2 pinchCenter;
        private float pinchDistance;
        private bool usedPinch;
        private int suppressedReleaseFrame = -1;
        private int suppressedReleaseId;

        public void OnScroll(PointerEventData eventData)
        {
            boardCamera.ZoomAt(eventData.position, Mathf.Exp(eventData.scrollDelta.y * wheelZoomSensitivity));
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!IsTouch(eventData))
            {
                return;
            }

            touches.Add((eventData.pointerId, eventData.position));
            if (touches.Count == 2)
            {
                usedPinch = true;
                ReadPinch(out pinchCenter, out pinchDistance);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            int index = FindTouch(eventData.pointerId);
            if (index < 0)
            {
                return;
            }

            if (usedPinch)
            {
                // The event module can still dispatch a tap for a finger that stayed still during a pinch.
                suppressedReleaseFrame = Time.frameCount;
                suppressedReleaseId = eventData.pointerId;
            }

            touches.RemoveAt(index);
            if (index < 2 && touches.Count >= 2)
            {
                ReadPinch(out pinchCenter, out pinchDistance);
            }
            if (touches.Count == 0)
            {
                usedPinch = false;
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                eventData.eligibleForClick = false;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            int index = FindTouch(eventData.pointerId);
            if (index >= 0)
            {
                touches[index] = (eventData.pointerId, eventData.position);
                if (touches.Count >= 2)
                {
                    return;
                }
            }

            boardCamera.Pan(eventData.delta);
        }

        internal bool SuppressesClick(int pointerId)
        {
            return suppressedReleaseFrame == Time.frameCount && suppressedReleaseId == pointerId;
        }

        private void LateUpdate()
        {
            if (touches.Count < 2)
            {
                return;
            }

            ReadPinch(out Vector2 center, out float distance);
            if (distance > 0.0f && pinchDistance > 0.0f)
            {
                boardCamera.ZoomAt(pinchCenter, distance / pinchDistance);
            }
            boardCamera.Pan(center - pinchCenter);
            pinchCenter = center;
            pinchDistance = distance;
        }

        private void OnDisable()
        {
            touches.Clear();
            usedPinch = false;
            suppressedReleaseFrame = -1;
        }

        private static bool IsTouch(PointerEventData eventData)
        {
            return eventData is ExtendedPointerEventData { pointerType: UIPointerType.Touch };
        }

        private int FindTouch(int pointerId)
        {
            for (int i = 0; i < touches.Count; i++)
            {
                if (touches[i].id == pointerId)
                {
                    return i;
                }
            }
            return -1;
        }

        private void ReadPinch(out Vector2 center, out float distance)
        {
            Vector2 first = touches[0].position;
            Vector2 second = touches[1].position;
            center = (first + second) * 0.5f;
            distance = Vector2.Distance(first, second);
        }
    }
}
