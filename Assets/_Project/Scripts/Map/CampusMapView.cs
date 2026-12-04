using System;
using System.Collections.Generic;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EscapeUNIFRANZ.Map
{
    public sealed class CampusMapView : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        // Retain the authored references for the existing scene-builder tools.
        [SerializeField] private List<CampusMapNodeView> nodeViews;
        [SerializeField] private TMP_Text detail, objective;
        [SerializeField] private Button closeButton;
        [SerializeField] private Image[] connectionLines;

        private static readonly Vector2 TopLeft = new(0, 1);
        private static readonly Vector2 TopRight = Vector2.one;
        private static readonly Vector2 BottomLeft = Vector2.zero;
        private static readonly Vector2 Center = new(.5f, .5f);
        private static readonly (MapSymbol Symbol, string Label)[] Legend =
        {
            (MapSymbol.Player, "Tu posición"), (MapSymbol.Objective, "Guía del objetivo"),
            (MapSymbol.Key, "Llave"), (MapSymbol.FullCan, "Lata llena"),
            (MapSymbol.EmptyCan, "Lata vacía"), (MapSymbol.Elevator, "Ascensor"),
            (MapSymbol.Stairs, "Escaleras"), (MapSymbol.Door, "Puerta"),
            (MapSymbol.Lock, "Acceso bloqueado"), (MapSymbol.Exit, "Salida"),
            (MapSymbol.Terminal, "Terminal / panel"), (MapSymbol.Item, "Objeto"),
            (MapSymbol.Document, "Documento")
        };

        private readonly List<int> floors = new List<int>();
        private readonly List<ExploredMapSector> sectors = new List<ExploredMapSector>();
        private readonly List<Image> markers = new List<Image>();
        private readonly List<Image> objectiveMarkers = new List<Image>();
        private readonly Button[] floorTabs = new Button[5];
        private readonly Button[] sectorTabs = new Button[6];
        private GameState state;
        private MinimapController exploration;
        private ExploredMapSector selected, painted;
        private int paintedRevision = -1;
        private readonly EvacuationMapTexture texture = new();
        private string paintedObjective;
        private CanvasGroup group;
        private Button dismiss;
        private TMP_Text location, destination;
        private RectTransform mapArea;
        private RawImage drawing;
        private Image player;
        private Action onClose;
        private GameObject previousSelection;
        private bool visible;
        private float targetAlpha;

        public bool IsVisible => visible;

        private void Awake() => root?.SetActive(false);

        public void Show(GameState gameState, MinimapController map, Action close)
        {
            if (root == null) return;
            if (group == null) Build();
            state = gameState;
            exploration = map;
            onClose = close;
            selected = map.CurrentSector;
            visible = true;
            targetAlpha = 1;
            group.blocksRaycasts = true;
            group.interactable = true;
            root.transform.SetAsLastSibling();
            root.SetActive(true);
            var events = EventSystem.current;
            if (events != null)
            {
                previousSelection = events.currentSelectedGameObject;
                events.SetSelectedGameObject(dismiss.gameObject);
            }
            RefreshTabs();
            Present();
        }

        private void Update()
        {
            if (group == null || !root.activeSelf) return;
            group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, Time.unscaledDeltaTime * 8f);
            if (visible) Present();
            else if (group.alpha <= 0f) root.SetActive(false);
        }

        public void Hide(bool animate = false)
        {
            visible = false;
            targetAlpha = 0;
            state = null;
            exploration = null;
            onClose = null;
            if (group != null)
            {
                group.blocksRaycasts = false;
                group.interactable = false;
            }
            var events = EventSystem.current;
            if (root != null && events != null && events.currentSelectedGameObject != null &&
                events.currentSelectedGameObject.transform.IsChildOf(root.transform))
                events.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy
                    ? previousSelection : null);
            previousSelection = null;
            if (!animate)
            {
                if (group != null) group.alpha = 0;
                root?.SetActive(false);
            }
        }

        private void OnDisable() => Hide();
        private void OnDestroy() => texture.Release();

        private void Build()
        {
            var rootRect = (RectTransform)root.transform;
            foreach (Transform child in rootRect) child.gameObject.SetActive(false);
            foreach (var fitter in root.GetComponents<SafeAreaPanel>()) fitter.enabled = false;
            rootRect.localScale = Vector3.one;
            EvacuationStyle.Fill(rootRect, Vector2.zero, Vector2.zero);
            var shade = root.GetComponent<Image>();
            if (shade == null) shade = root.AddComponent<Image>();
            shade.sprite = null;
            shade.type = Image.Type.Simple;
            shade.color = new Color32(12, 4, 8, 242);
            shade.raycastTarget = true;

            group = root.GetComponent<CanvasGroup>();
            if (group == null) group = root.AddComponent<CanvasGroup>();
            group.alpha = 0;
            var card = EvacuationStyle.Rect(rootRect, "Plano de evacuación", typeof(Image));
            EvacuationStyle.Place(card, Center, Vector2.zero, new Vector2(1240, 738));
            EvacuationStyle.Frame(card.GetComponent<Image>(), EvacuationMapPalette.Frame);
            card.gameObject.AddComponent<SafeAreaPanel>();

            AddIcon(card, MapSymbol.Map, TopLeft, new Vector2(26, -23), 48).color = EvacuationMapPalette.Accent;
            AddIcon(card, MapSymbol.Floor, TopLeft, new Vector2(59, -72), 25).color = EvacuationMapPalette.Accent;
            var title = EvacuationStyle.Text(card, "Título", "PLANO DE EVACUACIÓN", 45);
            title.color = EvacuationMapPalette.Ink;
            EvacuationStyle.Place(title.rectTransform, TopLeft, new Vector2(85, -18), new Vector2(820, 52));
            location = EvacuationStyle.Text(card, "Ubicación", "", 24);
            location.color = EvacuationMapPalette.Accent;
            EvacuationStyle.Place(location.rectTransform, TopLeft, new Vector2(87, -69), new Vector2(1020, 31));
            dismiss = Button(card, "Cerrar", TopRight, new Vector2(-28, -24), new Vector2(150, 56),
                () => onClose?.Invoke());
            var closeIcon = AddIcon(dismiss.transform, MapSymbol.Close, TopLeft, new Vector2(13, -14), 28);
            closeIcon.color = EvacuationMapPalette.Ink;
            ButtonLabel(dismiss).alignment = TextAlignmentOptions.MidlineRight;
            ButtonLabel(dismiss).rectTransform.offsetMax = new Vector2(-16, 0);
            ButtonLabel(dismiss).text = "CERRAR";

            for (int i = 0; i < floorTabs.Length; i++)
            {
                int index = i;
                floorTabs[i] = Button(card, "Piso", TopLeft, new Vector2(26 + 234 * i, -112),
                    new Vector2(220, 49), () => SelectFloor(index));
            }
            for (int i = 0; i < sectorTabs.Length; i++)
            {
                int index = i;
                sectorTabs[i] = Button(card, "Sector", TopLeft, new Vector2(26 + 197 * i, -173),
                    new Vector2(190, 44), () => SelectSector(index));
                ButtonLabel(sectorTabs[i]).fontSize = 19;
            }

            var well = EvacuationStyle.Rect(card, "Área del plano", typeof(Image));
            EvacuationStyle.Place(well, BottomLeft, new Vector2(26, 28), new Vector2(885, 477));
            well.GetComponent<Image>().color = EvacuationMapPalette.Dark;
            well.GetComponent<Image>().raycastTarget = false;
            destination = EvacuationStyle.Text(well, "Conexión", "", 20);
            destination.color = EvacuationMapPalette.Muted;
            EvacuationStyle.Place(destination.rectTransform, BottomLeft, new Vector2(12, 8), new Vector2(860, 25));
            mapArea = EvacuationStyle.Rect(well, "Geometría", typeof(RawImage));
            drawing = mapArea.GetComponent<RawImage>();
            drawing.raycastTarget = false;

            var header = EvacuationStyle.Text(card, "Simbología", "LEYENDA", 25);
            header.color = EvacuationMapPalette.Ink;
            EvacuationStyle.Place(header.rectTransform, TopLeft, new Vector2(933, -237), new Vector2(255, 32));
            for (int i = 0; i < Legend.Length; i++)
            {
                float y = -278 - 31 * i;
                var icon = AddIcon(card, Legend[i].Symbol, TopLeft, new Vector2(934, y), 24);
                ApplyColor(icon, Legend[i].Symbol, false);
                var label = EvacuationStyle.Text(card, Legend[i].Label, Legend[i].Label, 22);
                label.color = EvacuationMapPalette.Muted;
                EvacuationStyle.Place(label.rectTransform, TopLeft, new Vector2(970, y + 2), new Vector2(246, 29));
            }
            player = AddIcon(mapArea, MapSymbol.Player, Center, Vector2.zero, 27);
            ApplyColor(player, MapSymbol.Player, false);
        }

        private static Image AddIcon(Transform parent, MapSymbol symbol, Vector2 anchor, Vector2 position, float size)
        {
            var icon = EvacuationStyle.Icon(parent, symbol);
            EvacuationStyle.Place(icon.rectTransform, anchor, position, Vector2.one * size);
            return icon;
        }

        private static Button Button(Transform parent, string name, Vector2 anchor, Vector2 position,
            Vector2 size, Action action)
        {
            var rect = EvacuationStyle.Rect(parent, name, typeof(Image), typeof(Button));
            EvacuationStyle.Place(rect, anchor, position, size);
            var button = rect.GetComponent<Button>();
            var image = rect.GetComponent<Image>();
            EvacuationStyle.Frame(image, EvacuationMapPalette.Tab);
            button.targetGraphic = image;
            button.colors = new ColorBlock
            {
                normalColor = Color.white, highlightedColor = EvacuationMapPalette.CurrentTab,
                pressedColor = EvacuationMapPalette.Blood,
                selectedColor = EvacuationMapPalette.Accent, disabledColor = Color.gray,
                colorMultiplier = 1, fadeDuration = .09f
            };
            button.onClick.AddListener(() => action());
            var label = EvacuationStyle.Text(rect, "Texto", "", 22, TextAlignmentOptions.Center);
            label.color = EvacuationMapPalette.Ink;
            EvacuationStyle.Fill(label.rectTransform, new Vector2(6, 0), new Vector2(-6, 0));
            return button;
        }

        private static TMP_Text ButtonLabel(Button button) => button.GetComponentInChildren<TMP_Text>(true);

        private void SelectFloor(int index)
        {
            if (index >= floors.Count) return;
            int floor = floors[index];
            string previous = selected.zoneId;
            selected = FloorInfo.MapFloorOf(exploration.CurrentSector.zoneId) == floor
                ? exploration.CurrentSector : sectors.Find(sector => FloorInfo.MapFloorOf(sector.zoneId) == floor);
            if (selected.zoneId != previous) EscapeUNIFRANZ.Narrative.ProjectAudioHooks.Emit(EscapeUNIFRANZ.Narrative.AudioCue.MapSelect);
            RefreshTabs();
        }

        private void SelectSector(int index)
        {
            int floor = FloorInfo.MapFloorOf(selected.zoneId);
            foreach (var sector in sectors)
                if (FloorInfo.MapFloorOf(sector.zoneId) == floor && index-- == 0)
                {
                    if (selected.zoneId != sector.zoneId)
                        EscapeUNIFRANZ.Narrative.ProjectAudioHooks.Emit(EscapeUNIFRANZ.Narrative.AudioCue.MapSelect);
                    selected = sector;
                    RefreshTabs();
                    return;
                }
        }

        private void RefreshTabs()
        {
            destination.text = string.Empty;
            floors.Clear();
            sectors.Clear();
            foreach (var sector in state.ExploredMapSectors)
            {
                int floor = FloorInfo.MapFloorOf(sector.zoneId);
                if (floor == FloorInfo.PracticeFloor && exploration.CurrentSector.zoneId != EntranceTutorialController.PracticeZoneId)
                    continue;
                sectors.Add(sector);
                if (!floors.Contains(floor)) floors.Add(floor);
            }
            floors.Sort();
            int currentFloor = FloorInfo.MapFloorOf(exploration.CurrentSector.zoneId);
            int selectedFloor = FloorInfo.MapFloorOf(selected.zoneId);
            location.text = "ESTÁS EN " + FloorInfo.MapNameOf(currentFloor) + "  /  CONSULTANDO " + FloorInfo.MapNameOf(selectedFloor);

            for (int i = 0; i < floorTabs.Length; i++)
            {
                bool shown = i < floors.Count;
                var tab = floorTabs[i];
                tab.gameObject.SetActive(shown);
                if (shown)
                    Tab(tab, FloorInfo.MapNameOf(floors[i]) + (floors[i] == currentFloor ? "  · AQUÍ" : ""),
                        floors[i] == selectedFloor);
            }

            int next = 0;
            foreach (var sector in sectors)
                if (FloorInfo.MapFloorOf(sector.zoneId) == selectedFloor && next < sectorTabs.Length)
                {
                    var tab = sectorTabs[next++];
                    tab.gameObject.SetActive(true);
                    Tab(tab, sector.label, sector == selected);
                }
            for (int i = next; i < sectorTabs.Length; i++) sectorTabs[i].gameObject.SetActive(false);
        }

        private static void Tab(Button button, string label, bool active)
        {
            var text = ButtonLabel(button);
            text.text = label;
            text.color = active ? EvacuationMapPalette.Accent : EvacuationMapPalette.Ink;
            button.image.color = active ? EvacuationMapPalette.CurrentTab : EvacuationMapPalette.Tab;
        }

        private void Present()
        {
            if (selected == null) return;
            if (painted != selected)
            {
                Vector2 fit = mapArea.parent.GetComponent<RectTransform>().rect.size - new Vector2(34, 74);
                float scale = Mathf.Min(fit.x / selected.size.x, fit.y / selected.size.y);
                EvacuationStyle.Place(mapArea, Center, Vector2.zero, selected.size * scale);
            }
            texture.Render(drawing, selected);
            if (painted != selected || paintedRevision != selected.Revision || paintedObjective != state.CurrentObjectiveId)
            {
                RedrawMarkers();
                painted = selected;
                paintedRevision = selected.Revision;
                paintedObjective = state.CurrentObjectiveId;
            }
            bool here = selected == exploration.CurrentSector && selected.Bounds.Contains(exploration.PlayerPosition);
            if (player.gameObject.activeSelf != here) player.gameObject.SetActive(here);
            if (!here) return;
            Position(player.rectTransform, exploration.PlayerPosition);
            player.rectTransform.localRotation = Quaternion.Euler(0, 0, exploration.PlayerRotation);
        }

        private void RedrawMarkers()
        {
            for (int i = 0; i < selected.markers.Count; i++)
            {
                var marker = selected.markers[i];
                if (i == markers.Count)
                {
                    int index = i;
                    var image = AddIcon(mapArea, marker.symbol, Center, Vector2.zero, 23);
                    var button = image.gameObject.AddComponent<Button>();
                    button.transition = Selectable.Transition.None;
                    button.onClick.AddListener(() => ShowConnection(index));
                    markers.Add(image);
                    objectiveMarkers.Add(AddIcon(image.transform, MapSymbol.Objective, TopRight, new Vector2(6, 6), 14));
                }
                var icon = markers[i];
                var symbol = marker.blocked && marker.symbol == MapSymbol.Door ? MapSymbol.Lock : marker.symbol;
                icon.sprite = EvacuationStyle.Symbol(symbol);
                ApplyColor(icon, symbol, marker.blocked);
                bool connection = KnownTarget(marker) != null;
                icon.raycastTarget = connection;
                icon.GetComponent<Button>().interactable = connection;
                var outline = objectiveMarkers[i];
                outline.color = EvacuationMapPalette.Accent;
                outline.gameObject.SetActive(!string.IsNullOrEmpty(marker.objectiveId) &&
                    marker.objectiveId == state.CurrentObjectiveId);
                Position(icon.rectTransform, marker.position);
                icon.gameObject.SetActive(true);
            }
            for (int i = selected.markers.Count; i < markers.Count; i++) markers[i].gameObject.SetActive(false);
            player.transform.SetAsLastSibling();
        }

        private ExploredMapSector KnownTarget(ExploredMapMarker marker) =>
            marker.symbol == MapSymbol.Elevator || string.IsNullOrEmpty(marker.targetZoneId)
                ? null : sectors.Find(sector => sector.zoneId == marker.targetZoneId && sector != selected);

        private void ShowConnection(int index)
        {
            if (selected == null || index >= selected.markers.Count) return;
            var marker = selected.markers[index];
            var target = KnownTarget(marker);
            if (target == null) return;
            destination.text = "Conexión con " + target.label + (marker.blocked ? " · acceso bloqueado" : "");
            destination.color = marker.blocked ? EvacuationMapPalette.Danger : EvacuationMapPalette.Muted;
        }

        private void Position(RectTransform rect, Vector2 world)
        {
            Vector2 uv = MinimapLogic.NormalizePosition(world, selected.Bounds);
            Vector2 extent = mapArea.rect.size * .5f;
            Vector2 point = Vector2.Scale(2f * uv - Vector2.one, extent);
            rect.anchoredPosition = point;
        }

        private static void ApplyColor(Image image, MapSymbol symbol, bool blocked) =>
            image.color = EvacuationMapPalette.Icon(symbol, blocked);
    }
}
