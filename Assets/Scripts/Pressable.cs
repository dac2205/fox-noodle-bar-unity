using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FoxNoodle
{
    public class Pressable : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public RectTransform face;
        public Action onPress;
        public bool interactable = true;

        public void OnPointerDown(PointerEventData e)
        {
            if (!interactable) return;
            if (face) face.anchoredPosition = new Vector2(0, -7);
            onPress?.Invoke();
        }
        public void OnPointerUp(PointerEventData e) { if (face) face.anchoredPosition = Vector2.zero; }
        public void OnPointerExit(PointerEventData e) { if (face) face.anchoredPosition = Vector2.zero; }
    }
}
