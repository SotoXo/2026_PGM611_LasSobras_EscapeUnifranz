using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeUNIFRANZ.UI
{
    /// <summary>Shared burgundy vignette for loading screens and scene fades.</summary>
    [DisallowMultipleComponent]
    public sealed class TransitionBackdrop : BaseMeshEffect
    {
        public static readonly Color32 Edge = new Color32(13, 3, 6, 255);
        public static readonly Color32 Center = new Color32(73, 12, 24, 255);
        public static readonly Color32 Accent = new Color32(169, 37, 54, 255);
        public static readonly Color32 TextColor = new Color32(229, 196, 184, 255);

        internal static void Apply(Image image)
        {
            if (image == null) return;
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.color = Center;
            if (!image.TryGetComponent<TransitionBackdrop>(out _))
                image.gameObject.AddComponent<TransitionBackdrop>();
        }

        internal static void StyleLoading(GameObject screen)
        {
            if (screen == null) return;
            Apply(screen.GetComponent<Image>());
            var mark = screen.transform.Find("Mark");
            if (mark != null)
            {
                if (mark.TryGetComponent<Image>(out var border)) border.color = Accent;
                var core = mark.Find("Core");
                if (core != null && core.TryGetComponent<Image>(out var inset)) inset.color = Edge;
            }

            var label = screen.transform.Find("Label");
            if (label != null && label.TryGetComponent<TMP_Text>(out var text))
            {
                PresentationTheme.StyleText(text);
                text.color = TextColor;
                text.text = "CARGANDO...";
            }
        }

        public override void ModifyMesh(VertexHelper vertices)
        {
            if (!IsActive() || vertices.currentVertCount == 0) return;
            var rect = graphic.rectTransform.rect;
            vertices.Clear();

            const int columns = 8;
            const int rows = 6;
            for (int y = 0; y <= rows; y++)
                for (int x = 0; x <= columns; x++)
                {
                    float u = (float)x / columns;
                    float v = (float)y / rows;
                    float dx = u * 2f - 1f;
                    float dy = v * 2f - 1f;
                    float glow = Mathf.Clamp01(1f - dx * dx - dy * dy);
                    var vertex = UIVertex.simpleVert;
                    vertex.position = new Vector2(rect.xMin + rect.width * u, rect.yMin + rect.height * v);
                    vertex.color = Color32.Lerp(Edge, Center, glow * glow);
                    vertices.AddVert(vertex);
                    if (x == columns || y == rows) continue;
                    int bottomLeft = y * (columns + 1) + x;
                    int topLeft = bottomLeft + columns + 1;
                    vertices.AddTriangle(bottomLeft, topLeft, topLeft + 1);
                    vertices.AddTriangle(bottomLeft, topLeft + 1, bottomLeft + 1);
                }
        }
    }
}
