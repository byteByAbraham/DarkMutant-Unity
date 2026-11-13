using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DarkMutant
{
    [RequireComponent(typeof(ScrollRect))]
    public sealed class UIKeepSelectionVisible : MonoBehaviour
    {
        private ScrollRect scroll;
        private readonly Vector3[] viewportCorners = new Vector3[4];
        private readonly Vector3[] selectedCorners = new Vector3[4];
        private void Awake() => scroll = GetComponent<ScrollRect>();
        private void LateUpdate()
        {
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (scroll == null || scroll.content == null || scroll.viewport == null || selected == null ||
                !selected.transform.IsChildOf(scroll.content)) return;
            RectTransform rect = selected.transform as RectTransform;
            if (rect == null) return;
            scroll.viewport.GetWorldCorners(viewportCorners);
            rect.GetWorldCorners(selectedCorners);
            float scale = scroll.content.lossyScale.y;
            if (scale <= .0001f) return;
            Vector2 position = scroll.content.anchoredPosition;
            if (selectedCorners[1].y > viewportCorners[1].y) position.y -= (selectedCorners[1].y - viewportCorners[1].y) / scale;
            else if (selectedCorners[0].y < viewportCorners[0].y) position.y += (viewportCorners[0].y - selectedCorners[0].y) / scale;
            scroll.content.anchoredPosition = position;
        }
    }
}
