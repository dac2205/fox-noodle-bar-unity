using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FoxNoodle
{
    /// <summary>Small helpers for building uGUI hierarchies entirely from code.</summary>
    public static class UI
    {
        static Font font;
        public static Font Font
        {
            get
            {
                if (font == null)
                {
                    try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
                    if (font == null) try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
                }
                return font;
            }
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(.5f, .5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(Transform parent, string name, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            var rt = Rect(parent, name, Vector2.zero, Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Image Img(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size, Color? color = null, bool sliced = false)
        {
            var rt = Rect(parent, name, anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.preserveAspect = !sliced;
            img.color = color ?? Color.white;
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box, TextAnchor align = TextAnchor.MiddleCenter, bool bold = true)
        {
            var rt = Rect(parent, "Text", anchor, pos, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font; t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Candy-style card: dark drop shadow + outlined rounded panel. Returns the face image.</summary>
        public static Image Card(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color fill, int radius = 28, float depth = 10)
        {
            var root = Rect(parent, name, anchor, pos, size);
            var sh = Img(root, "Shadow", Art.Solid(radius), new Vector2(.5f, .5f), new Vector2(0, -depth), size, Art.Ink, true);
            var face = Img(root, "Face", Art.Panel(radius), new Vector2(.5f, .5f), Vector2.zero, size, fill, true);
            face.raycastTarget = true;
            return face;
        }

        /// <summary>Card that responds on pointer-down (snappier than click on mobile) with a press animation.</summary>
        public static Image Button(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color fill, Action onPress, int radius = 28)
        {
            var face = Card(parent, name, anchor, pos, size, fill, radius);
            var root = face.transform.parent.gameObject;
            var press = root.AddComponent<Pressable>();
            press.face = (RectTransform)face.transform;
            press.onPress = onPress;
            // the root needs a raycast target covering the card
            var hit = root.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            return face;
        }

        public static Color C(Color32 c) => c;
    }
}
