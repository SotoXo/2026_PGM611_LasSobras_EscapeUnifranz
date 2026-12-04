using System;
using System.Collections.Generic;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeUNIFRANZ.Map
{
    internal sealed class LocalEvacuationMap
    {
        private static readonly Vector2 TopLeft = new(0, 1);
        private static readonly Vector2 Center = new(.5f, .5f);
        private static readonly Vector2 PanelSize = new(340, 234);
        private const float UnitsAcross = 17f;

        private readonly EvacuationMapTexture texture = new();
        private readonly List<Image> icons = new();
        private readonly RectTransform panel;
        private readonly Canvas canvas;
        private readonly RectTransform window, map;
        private readonly RawImage drawing;
        private readonly Image player;
        private readonly TMP_Text floorLabel, sectorLabel;
        private Image guidance;
        private TMP_Text guidanceLabel;
        private ExploredMapSector displayed;
        private int markerRevision = -1;
        private Rect safeArea;
        private Vector2 screen, layoutSize;

        public LocalEvacuationMap(RectTransform panel, Action open)
        {
            this.panel = panel;
            canvas = panel.GetComponentInParent<Canvas>();
            foreach (Transform old in panel) old.gameObject.SetActive(false);
            var frame = panel.GetComponent<Image>();
            if (frame == null) frame = panel.gameObject.AddComponent<Image>();
            EvacuationStyle.Frame(frame, EvacuationMapPalette.Frame);
            frame.raycastTarget = false;

            Band(panel, "Acento", new Vector2(13, -13), new Vector2(4, 29), EvacuationMapPalette.Blood);
            Label(panel, "Título", "PLANO DE EVACUACIÓN", 19, new Vector2(24, -11), new Vector2(224, 22));
            sectorLabel = Label(panel, "Sector actual", "", 14, new Vector2(24, -32), new Vector2(223, 19));
            sectorLabel.color = EvacuationMapPalette.Muted;
            sectorLabel.textWrappingMode = TextWrappingModes.NoWrap;
            sectorLabel.overflowMode = TextOverflowModes.Ellipsis;

            var badge = Band(panel, "Placa de piso", new Vector2(251, -15), new Vector2(75, 26), EvacuationMapPalette.Floor);
            floorLabel = EvacuationStyle.Text(badge, "Piso actual", "", 15, TextAlignmentOptions.Center);
            floorLabel.color = EvacuationMapPalette.Ink;
            EvacuationStyle.Fill(floorLabel.rectTransform, Vector2.zero, Vector2.zero);

            var rim = Band(panel, "Borde del plano", new Vector2(13, -56), new Vector2(314, 142), EvacuationMapPalette.Blood);
            window = Band(rim, "Ventana del plano", new Vector2(2, -2), new Vector2(310, 138), EvacuationMapPalette.Dark);
            window.gameObject.AddComponent<RectMask2D>();
            map = EvacuationStyle.Rect(window, "Geometría descubierta", typeof(RawImage));
            drawing = map.GetComponent<RawImage>();
            drawing.raycastTarget = false;
            player = EvacuationStyle.Icon(map, MapSymbol.Player);
            player.name = "Jugador";
            player.color = EvacuationMapPalette.Icon(MapSymbol.Player);
            EvacuationStyle.Place(player.rectTransform, Center, Vector2.zero, Vector2.one * 18);

            Legend(MapSymbol.Player, "Tú", 15, EvacuationMapPalette.Icon(MapSymbol.Player));
            Legend(MapSymbol.Item, "Objeto", 66, EvacuationMapPalette.Muted);
            Legend(MapSymbol.Elevator, "Ascensor", 141, EvacuationMapPalette.Icon(MapSymbol.Elevator));

            var buttonRect = Band(panel, "Abrir plano", new Vector2(227, -202), new Vector2(99, 23), EvacuationMapPalette.Floor);
            var button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = buttonRect.GetComponent<Image>();
            button.targetGraphic.raycastTarget = true;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => open());
            var hint = EvacuationStyle.Text(buttonRect, "Control del mapa",
                Application.isMobilePlatform ? "ABRIR" : "M · ABRIR", 15, TextAlignmentOptions.Center);
            hint.color = EvacuationMapPalette.Ink;
            EvacuationStyle.Fill(hint.rectTransform, Vector2.zero, Vector2.zero);
            Fit();
        }

        public void Present(ExploredMapSector sector, Vector2 position, float rotation)
        {
            if (safeArea != Screen.safeArea || screen.x != Screen.width || screen.y != Screen.height ||
                layoutSize != ((RectTransform)panel.parent).rect.size) Fit();

            texture.Render(drawing, sector);
            if (displayed != sector)
            {
                int floor = FloorInfo.MapFloorOf(sector.zoneId);
                floorLabel.text = floor == 0 ? "PB" : FloorInfo.MapNameOf(floor);
                sectorLabel.text = sector.label.ToUpperInvariant();
                float scale = Mathf.Max(window.rect.width / Mathf.Min(UnitsAcross, sector.size.x),
                    window.rect.height / sector.size.y);
                EvacuationStyle.Place(map, Center, Vector2.zero, sector.size * scale);
            }
            if (displayed != sector || markerRevision != sector.Revision)
            {
                DisplayMarkers(sector);
                displayed = sector;
                markerRevision = sector.Revision;
            }

            Vector2 point = Project(sector, position);
            Vector2 travel = Vector2.Max(Vector2.zero, (map.rect.size - window.rect.size) * .5f);
            map.anchoredPosition = new Vector2(Mathf.Clamp(-point.x, -travel.x, travel.x),
                Mathf.Clamp(-point.y, -travel.y, travel.y));
            player.rectTransform.anchoredPosition = point;
            player.rectTransform.localRotation = Quaternion.Euler(0, 0, rotation);
            var goal=sector.FindMarker("campaign:guide");
            if(guidance==null)
            {guidance=EvacuationStyle.Icon(window,MapSymbol.Objective);EvacuationStyle.Place(guidance.rectTransform,Center,Vector2.zero,Vector2.one*18);guidance.raycastTarget=false;guidanceLabel=EvacuationStyle.Text(window,"Guía del objetivo","OBJ",11,TextAlignmentOptions.Center);EvacuationStyle.Place(guidanceLabel.rectTransform,Center,Vector2.zero,new Vector2(45,16));guidanceLabel.raycastTarget=false;}
            guidance.gameObject.SetActive(goal!=null);guidanceLabel.gameObject.SetActive(goal!=null);
            if(goal!=null)
            {var target=Project(sector,goal.position)+map.anchoredPosition;var half=window.rect.size*.5f-Vector2.one*16;var pin=new Vector2(Mathf.Clamp(target.x,-half.x,half.x),Mathf.Clamp(target.y,-half.y,half.y));guidance.rectTransform.anchoredPosition=pin;guidance.color=EvacuationMapPalette.Icon(MapSymbol.Objective,false);guidanceLabel.rectTransform.anchoredPosition=pin+Vector2.down*12;guidance.transform.SetAsLastSibling();guidanceLabel.transform.SetAsLastSibling();}
        }

        public void Release() => texture.Release();

        private void DisplayMarkers(ExploredMapSector sector)
        {
            int index = 0;
            foreach (var marker in sector.markers)
            {
                if (index == icons.Count)
                {
                    var next = EvacuationStyle.Icon(map, marker.symbol);
                    EvacuationStyle.Place(next.rectTransform, Center, Vector2.zero, Vector2.one * 14);
                    icons.Add(next);
                }
                var icon = icons[index++];
                var symbol = marker.blocked && marker.symbol == MapSymbol.Door ? MapSymbol.Lock : marker.symbol;
                icon.sprite = EvacuationStyle.Symbol(symbol);
                icon.color = EvacuationMapPalette.Icon(symbol, marker.blocked);
                icon.rectTransform.anchoredPosition = Project(sector, marker.position);
                icon.gameObject.SetActive(true);
            }
            for (int i = index; i < icons.Count; i++) icons[i].gameObject.SetActive(false);
            player.transform.SetAsLastSibling();
        }

        private Vector2 Project(ExploredMapSector sector, Vector2 world) =>
            Vector2.Scale(MinimapLogic.NormalizePosition(world, sector.Bounds) - Center, map.rect.size);

        private void Fit()
        {
            safeArea = Screen.safeArea;
            screen = new Vector2(Screen.width, Screen.height);
            layoutSize = ((RectTransform)panel.parent).rect.size;
            float scale = canvas != null ? Mathf.Max(.01f, canvas.rootCanvas.scaleFactor) : 1f;
            Vector2 inset = screen.x > 0 && screen.y > 0 && safeArea.width > 0
                ? (screen - safeArea.max) / scale : Vector2.zero;
            Vector2 available = safeArea.width > 0 ? Vector2.Min(layoutSize, safeArea.size / scale) : layoutSize;
            float fit = available.x > 0 && available.y > 0
                ? SafeAreaPanel.FitScale(new Vector2(available.x * .49f, available.y * .43f), PanelSize) : 1f;
            EvacuationStyle.Place(panel, Vector2.one, -new Vector2(20, 20) - inset, PanelSize);
            panel.localScale = Vector3.one * fit;
        }

        private void Legend(MapSymbol symbol, string label, float x, Color color)
        {
            var icon = EvacuationStyle.Icon(panel, symbol);
            icon.color = color;
            EvacuationStyle.Place(icon.rectTransform, TopLeft, new Vector2(x, -204), Vector2.one * 16);
            var text = Label(panel, label, label, 14, new Vector2(x + 17, -204), new Vector2(57, 17));
            text.color = EvacuationMapPalette.Muted;
        }

        private static RectTransform Band(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            var rect = EvacuationStyle.Rect(parent, name, typeof(Image));
            EvacuationStyle.Place(rect, TopLeft, position, size);
            var image = rect.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static TMP_Text Label(Transform parent, string name, string text, float size, Vector2 position, Vector2 bounds)
        {
            var label = EvacuationStyle.Text(parent, name, text, size);
            label.color = EvacuationMapPalette.Ink;
            EvacuationStyle.Place(label.rectTransform, TopLeft, position, bounds);
            return label;
        }
    }
}
