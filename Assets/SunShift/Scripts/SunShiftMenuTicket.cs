using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SunShift
{
    // The two modal tickets use artwork for the printed paper and real UI for text and input.
    internal static class SunShiftMenuTicket
    {
        public static readonly Color Ink = new Color32(80, 57, 45, 255);
        public static readonly Color Muted = new Color32(121, 98, 76, 255);
        public static readonly Color Cream = new Color32(255, 243, 215, 255);

        static RectTransform Place(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        public static RectTransform Backdrop(Transform parent, string name, float opacity)
        {
            var rect = Place(parent, name, 0, 0, 0, 0);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, opacity);
            return rect;
        }

        public static RectTransform Paper(Transform parent, string name, string asset, float width, float height)
        {
            var rect = Artwork(parent, name, asset, 0, 0, width, height);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            return rect;
        }

        public static RectTransform Artwork(Transform parent, string name, string asset, float x, float y, float width, float height)
        {
            var rect = Place(parent, name, x, y, width, height);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>("SunShift/Tickets/" + asset);
            image.raycastTarget = false;
            return rect;
        }

        public static TMP_Text Label(Transform parent, string value, float x, float y, float width, float height,
            float size, Color color, bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var text = Place(parent, value, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = SunShiftPhoneTypography.Font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.color = color;
            text.alignment = align;
            text.enableWordWrapping = false;
            text.raycastTarget = false;
            return text;
        }

        public static Button Action(Transform parent, string title, Rect bounds, float size, float labelOffset, UnityAction action)
        {
            var rect = Place(parent, title, bounds.x, bounds.y, bounds.width, bounds.height);
            rect.gameObject.AddComponent<Image>().color = Color.clear;
            Label(rect, title, labelOffset, 0, bounds.width, bounds.height, size, Ink, true, TextAlignmentOptions.Midline);
            float lineWidth = size * title.Length;
            var line = Place(rect, "Focus underline", (bounds.width - lineWidth) * .5f + labelOffset,
                (bounds.height + size) * .5f + 3, lineWidth, 3).gameObject.AddComponent<Image>();
            line.raycastTarget = false;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = line;
            var colors = button.colors;
            colors.normalColor = Color.clear;
            colors.highlightedColor = colors.selectedColor = new Color32(139, 78, 31, 230);
            colors.pressedColor = Ink;
            colors.fadeDuration = .07f;
            button.colors = colors;
            button.onClick.AddListener(action);
            return button;
        }

        public static void Navigation(Button button, Button up = null, Button down = null, Button left = null, Button right = null)
        {
            button.navigation = new Navigation
            {
                mode = UnityEngine.UI.Navigation.Mode.Explicit,
                selectOnUp = up, selectOnDown = down, selectOnLeft = left, selectOnRight = right
            };
        }
    }
}
