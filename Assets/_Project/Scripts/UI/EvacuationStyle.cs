using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Narrative;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeUNIFRANZ.UI
{
    internal static class EvacuationMapPalette
    {
        public static readonly Color32 Ink = new(252, 226, 222, 255);
        public static readonly Color32 Muted = new(214, 168, 172, 255);
        public static readonly Color32 Accent = new(236, 153, 160, 255);
        public static readonly Color32 Blood = new(154, 52, 68, 255);
        public static readonly Color32 Danger = new(255, 116, 102, 255);
        public static readonly Color32 Access = new(220, 189, 231, 255);
        public static readonly Color32 Frame = new(255, 143, 167, 255);
        public static readonly Color32 Tab = new(200, 115, 139, 255);
        public static readonly Color32 CurrentTab = new(255, 217, 231, 255);

        public static readonly Color32 Dark = new(21, 9, 14, 255);
        public static readonly Color32 Grid = new(36, 16, 25, 255);
        public static readonly Color32 Floor = new(102, 45, 61, 255);
        public static readonly Color32 FloorWear = new(89, 37, 52, 255);
        public static readonly Color32 Walls = new(190, 119, 132, 255);

        public static Color Icon(MapSymbol symbol, bool blocked = false) => blocked || symbol == MapSymbol.Lock
            ? Danger
            : symbol switch
            {
                MapSymbol.Player => Ink,
                MapSymbol.Elevator or MapSymbol.Exit or MapSymbol.Stairs => Access,
                MapSymbol.Objective => Accent,
                MapSymbol.Key or MapSymbol.FullCan or MapSymbol.EmptyCan => Color.white,
                _ => Muted
            };
    }

    internal static class EvacuationStyle
    {
        public static readonly Color32 Ink = new(235, 222, 187, 255);
        public static readonly Color32 Faded = new(181, 172, 145, 255);
        public static readonly Color32 Green = new(172, 191, 140, 255);
        public static readonly Color32 Red = new(188, 99, 86, 255);
        public static readonly Color32 Paper = new(33, 30, 26, 255);
        public static readonly Color32 Well = new(17, 16, 14, 255);

        private static readonly Sprite[] icons = new Sprite[(int)MapSymbol.Close + 1];
        private static Sprite frame;

        public static Sprite Symbol(MapSymbol symbol)
        {
            Sprite original = symbol switch
            {
                MapSymbol.Key => ItemData.Find("key")?.icon,
                MapSymbol.FullCan => ItemData.Find("soda")?.icon,
                MapSymbol.EmptyCan => ItemData.Find("empty_can")?.icon,
                _ => null
            };
            int index = (int)symbol;
            return original != null ? original : icons[index] ??= Resources.Load<Sprite>("UI/Evacuacion/" + symbol);
        }

        public static void Frame(Image image, Color tint)
        {
            frame ??= Resources.Load<Sprite>("UI/Evacuacion/Marco");
            image.sprite = frame;
            image.type = frame != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = tint;
        }

        public static RectTransform Rect(Transform parent, string name, params System.Type[] components)
        {
            var target = new GameObject(name, typeof(RectTransform));
            foreach (var component in components) target.AddComponent(component);
            var rect = (RectTransform)target.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        public static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static void Fill(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = min;
            rect.offsetMax = max;
        }

        public static TMP_Text Text(Transform parent, string name, string value, float size,
            TextAlignmentOptions alignment = TextAlignmentOptions.Left)
        {
            var label = Rect(parent, name, typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            label.font = PresentationTheme.PixelFont;
            label.text = value;
            label.alignment = alignment;
            label.fontSize = size;
            label.color = Ink;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return label;
        }

        public static Image Icon(Transform parent, MapSymbol symbol)
        {
            var image = Rect(parent, symbol.ToString(), typeof(Image)).GetComponent<Image>();
            image.sprite = Symbol(symbol);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }
    }
}
