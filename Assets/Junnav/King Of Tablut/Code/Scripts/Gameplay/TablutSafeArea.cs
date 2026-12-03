using UnityEngine;

namespace Junnav.KingOfTablut
{
    [DisallowMultipleComponent]
    public sealed class TablutSafeArea : MonoBehaviour
    {
        [SerializeField] private RectTransform content;

        internal void Apply(Rect viewport)
        {
            // Both prefabs keep their authored layouts within this stretch container.
            content.anchorMin = viewport.min;
            content.anchorMax = viewport.max;
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
        }
    }
}
