using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.UI;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeUNIFRANZ.Map
{
    // Paints the saved survey for the HUD and the full-floor view.
    internal sealed class EvacuationMapTexture
    {
        private ExploredMapSector painted;
        private int revision = -1;
        private Texture2D texture;
        private Color32[] colors;

        public void Render(RawImage drawing, ExploredMapSector sector)
        {
            if (painted == sector && revision == sector.GeometryRevision) return;
            if (texture == null)
            {
                texture = new Texture2D(sector.width, sector.height, TextureFormat.RGBA32, false)
                {
                    name = "Plano de evacuación",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                drawing.texture = texture;
            }
            else if (texture.width != sector.width || texture.height != sector.height)
                texture.Reinitialize(sector.width, sector.height);

            var pixels = sector.Pixels;
            if (colors == null || colors.Length != pixels.Length) colors = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                int x = i % sector.width;
                int y = i / sector.width;
                colors[i] = pixels[i] switch
                {
                    2 => EvacuationMapPalette.Walls,
                    1 => (x * 13 + y * 17) % 29 == 0
                        ? EvacuationMapPalette.FloorWear : EvacuationMapPalette.Floor,
                    _ => x % 8 == 0 || y % 8 == 0
                        ? EvacuationMapPalette.Grid : EvacuationMapPalette.Dark
                };
            }
            texture.SetPixels32(colors);
            texture.Apply(false);
            painted = sector;
            revision = sector.GeometryRevision;
        }

        public void Release()
        {
            if (texture == null) return;
            if (Application.isPlaying) Object.Destroy(texture);
            else Object.DestroyImmediate(texture);
        }
    }
}
