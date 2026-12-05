using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Junnav.KingOfTablut
{
    public sealed class TablutTutorialScroll : MonoBehaviour, IScrollHandler
    {
        [SerializeField] private ScrollRect scrollView;
        [SerializeField, Min(0.0f), Tooltip("Scroll distance per second while holding an arrow key.")]
        private float keyboardScrollSpeed = 420.0f;

        public void OnScroll(PointerEventData eventData)
        {
            // The viewport handles its own events. Forward events from the rest of the guide card.
            scrollView.OnScroll(eventData);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || scrollView.content == null)
            {
                return;
            }

            // Read the arrows even if clicking the guide has cleared the selected button.
            int direction = (keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.downArrowKey.isPressed ? 1 : 0);
            if (direction == 0)
            {
                return;
            }

            float scrollRange = scrollView.content.rect.height - scrollView.viewport.rect.height;
            if (scrollRange <= 0.0f)
            {
                return;
            }

            // Scroll at the same speed on short and long lessons, using the scrollbar's normalized range.
            scrollView.StopMovement();
            float step = direction * keyboardScrollSpeed * Time.unscaledDeltaTime / scrollRange;
            scrollView.verticalNormalizedPosition = Mathf.Clamp01(scrollView.verticalNormalizedPosition + step);
        }
    }
}
