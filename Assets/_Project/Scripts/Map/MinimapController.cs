using System.Collections.Generic;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.Interaction;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.Player;
using EscapeUNIFRANZ.World;
using UnityEngine;
using TMPro;

namespace EscapeUNIFRANZ.Map
{
    // Shares each sector's survey between the HUD and the full evacuation plan.
    public sealed class MinimapController : MonoBehaviour
    {
        private sealed class Marker
        {
            public InteractableBehaviour Interaction;
            public MinimapTrackable2D Trackable;
            public string Id;
            public MapSymbol Symbol;
            public bool Temporary;
        }

        [SerializeField] private GameplayModeController gameplayMode;
        [SerializeField] private Transform player;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform content, playerMarker;
        [SerializeField] private MinimapMarkerView markerTemplate;
        [SerializeField] private TMP_Text zoneLabel;

        private const float SampleInterval = .18f;
        private readonly List<Marker> markers = new List<Marker>();
        private readonly List<RaycastHit2D> sightHits = new List<RaycastHit2D>(16);
        private readonly HashSet<string> markerIds = new HashSet<string>();
        private GameState state;
        private ZoneContext zone;
        private PlayerVisionController vision;
        private Collider2D playerBody;
        private MinimapFloorPlan plan;
        private Vector2 lastSample;
        private bool sampled;
        private float nextSample;
        private LocalEvacuationMap localView;
        private CampusMapController campusMap;

        public ExploredMapSector CurrentSector { get; private set; }
        public Vector2 PlayerPosition => player != null ? (Vector2)player.position : Vector2.zero;
        public float PlayerRotation => vision == null ? 0 : PlayerVisionController.ResolveRotationDegrees(vision.CurrentDirection);

        private void Awake()
        {
            if (root != null) root.SetActive(false);
            campusMap = GetComponent<CampusMapController>();
            if (player == null) return;
            vision = player.GetComponent<PlayerVisionController>();
            playerBody = player.GetComponent<Collider2D>();
        }

        public void Bind(GameState next)
        {
            SetZone(null);
            state = next;
        }

        public void SetZone(ZoneContext next)
        {
            if (CurrentSector != null)
                foreach (var marker in markers)
                    if (marker.Temporary) CurrentSector.Forget(marker.Id);

            zone = next;
            markers.Clear();
            markerIds.Clear();
            plan = zone != null ? MinimapFloorPlan.Build(zone) : null;
            CurrentSector = null;
            sampled = false;
            nextSample = 0;
            if (plan == null) return;
            foreach (var item in zone.GetComponentsInChildren<InteractableBehaviour>(true))
                Register(item, false);
        }

        public bool Prepare()
        {
            if (plan == null || state == null || player == null) return false;
            if (CurrentSector == null)
            {
                CurrentSector = state.GetOrCreateMapSector(zone.ZoneId, zone.DisplayName,
                    plan.Bounds, plan.Width, plan.Height);
                // Old checkpoints may contain a stale marker for a pickup that was just collected.
                for (int i = CurrentSector.markers.Count - 1; i >= 0; i--)
                    if (!markerIds.Contains(CurrentSector.markers[i].id))
                        CurrentSector.Forget(CurrentSector.markers[i].id);
            }

            if (!sampled) Sample();
            return true;
        }

        public void RegisterThrownCan(ThrownCanPickup pickup)
        {
            if (plan != null && zone != null && pickup.transform.IsChildOf(zone.transform))
                Register(pickup, true);
        }

        private void OnEnable()
        {
            if (gameplayMode != null) gameplayMode.ModeChanged += OnModeChanged;
        }

        private void OnDisable()
        {
            if (gameplayMode != null) gameplayMode.ModeChanged -= OnModeChanged;
            if (root != null) root.SetActive(false);
        }

        private void OnModeChanged(GameplayMode mode)
        {
            if (mode != GameplayMode.Transition || CurrentSector == null || zone == null) return;
            Sample();
            foreach (var marker in markers)
                if (marker.Temporary) CurrentSector.Forget(marker.Id);
        }

        private void Update()
        {
            bool exploring = gameplayMode != null && gameplayMode.AllowsMovement;
            if (exploring && Time.unscaledTime >= nextSample && Prepare() && Time.unscaledTime >= nextSample)
                Sample();

            bool show = exploring && !gameplayMode.IsPlayerInputBlocked && CurrentSector != null;
            if (root == null) return;
            if (root.activeSelf != show) root.SetActive(show);
            if (!show || !root.activeInHierarchy) return;
            localView ??= new LocalEvacuationMap((RectTransform)root.transform, () =>
            {
                if (campusMap != null) campusMap.Toggle();
            });
            localView.Present(CurrentSector, PlayerPosition, PlayerRotation);
        }

        private void OnDestroy() => localView?.Release();

        private void Sample()
        {
            nextSample = Time.unscaledTime + SampleInterval;
            Vector2 origin = playerBody != null ? (Vector2)playerBody.bounds.center : PlayerPosition;
            if (!sampled || (origin - lastSample).sqrMagnitude >= .12f * .12f)
            {
                plan.Explore(CurrentSector, origin, player, sightHits);
                sampled = true;
                lastSample = origin;
            }
            for (int i = markers.Count - 1; i >= 0; i--)
            {
                var marker = markers[i];
                if (marker.Interaction == null)
                {
                    CurrentSector.Forget(marker.Id);
                    markers.RemoveAt(i);
                    continue;
                }
                Observe(marker, origin);
            }
        }

        private void Register(InteractableBehaviour item, bool temporary)
        {
            if (!item.enabled) return;
            var trackable = item.GetComponent<MinimapTrackable2D>();
            if (trackable != null && (trackable.ShowAsThreat || trackable.pointKind == KnownPointKind.Camera))
                return;
            if (!TrySymbol(item, trackable, out MapSymbol symbol)) return;

            string id = temporary ? "temporary:" + item.GetInstanceID() :
                item is ItemPickupInteractable pickup && !string.IsNullOrEmpty(pickup.pickupId)
                    ? "pickup:" + pickup.pickupId : HierarchyId(item.transform);
            if (!temporary && item is not ItemPickupInteractable && !string.IsNullOrEmpty(trackable?.MarkerId))
            {
                string authoredId = "world:" + trackable.MarkerId;
                if (!markerIds.Contains(authoredId)) id = authoredId;
            }
            if (!markerIds.Add(id)) return;
            markers.Add(new Marker { Interaction = item, Trackable = trackable, Id = id, Symbol = symbol, Temporary = temporary });
        }

        private string HierarchyId(Transform target)
        {
            string path = target.name + ":" + target.GetSiblingIndex();
            for (Transform parent = target.parent; parent != null && parent != zone.transform; parent = parent.parent)
                path = parent.name + ":" + parent.GetSiblingIndex() + "/" + path;
            return path;
        }

        private static bool TrySymbol(InteractableBehaviour item, MinimapTrackable2D trackable, out MapSymbol symbol)
        {
            switch (item)
            {
                case ZoneExitInteractable exit:
                    symbol = exit.elevatorAnimation != null || exit.elevatorPanel != null ? MapSymbol.Elevator :
                        (exit.name.IndexOf("escalera", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                         exit.name.StartsWith("Subir al piso", System.StringComparison.OrdinalIgnoreCase) ||
                         exit.name.StartsWith("Bajar al piso", System.StringComparison.OrdinalIgnoreCase)) ? MapSymbol.Stairs :
                        exit.EscapesAfterShutdown ? MapSymbol.Exit : MapSymbol.Door;
                    return true;
                case InteriorDoorInteractable: symbol = MapSymbol.Door; return true;
                case ItemPickupInteractable pickup:
                    symbol = pickup.ItemId switch
                    {
                        "key" or GameState.ThirdFloorKey => MapSymbol.Key,
                        "soda" => MapSymbol.FullCan,
                        ThrowableCanController.EmptyCanItemId => MapSymbol.EmptyCan,
                        _ => MapSymbol.Item
                    };
                    return true;
                case VendingMachineInteractable: symbol = MapSymbol.FullCan; return true;
                case TrashBinInteractable or ThrownCanPickup: symbol = MapSymbol.EmptyCan; return true;
                case ClueInteractable: symbol = MapSymbol.Document; return true;
                case SecurityTerminalInteractable or EscapeUNIFRANZ.Puzzles.PuzzleInteractable or PracticeStation:
                    symbol = MapSymbol.Terminal; return true;
                case CraftSupplyPickup or EnvironmentalControlInteractable or ProgressionFlagInteractable:
                    symbol = MapSymbol.Item; return true;
                default:
                    symbol = MapSymbol.Item;
                    return trackable != null && !string.IsNullOrEmpty(trackable.ObjectiveId);
            }
        }

        private void Observe(Marker marker, Vector2 origin)
        {
            var item = marker.Interaction;
            var known = CurrentSector.FindMarker(marker.Id);
            Vector2 position = item.transform.position;
            if (!item.isActiveAndEnabled ||
                item is TrashBinInteractable trash && trash.Remaining == 0 ||
                item is VendingMachineInteractable machine && !machine.HasMapStock)
            {
                if (known != null) CurrentSector.Forget(marker.Id);
                return;
            }
            if (known != null && (known.position - position).sqrMagnitude > .1f * .1f)
            {
                CurrentSector.Forget(marker.Id);
                known = null;
            }

            if (known == null && (marker.Trackable != null && marker.Trackable.IsSecret &&
                    marker.Symbol is not (MapSymbol.Key or MapSymbol.Item or MapSymbol.Document) ||
                (origin - position).sqrMagnitude > 2.75f * 2.75f ||
                !plan.IsNearExplored(CurrentSector, position) || vision == null ||
                !vision.CanSeePoint(position, item.transform))) return;

            bool blocked = item is ZoneExitInteractable exit ? !exit.IsUnlocked :
                item is InteriorDoorInteractable && !item.RequirementsMet;
            CurrentSector.Record(marker.Id, known != null ? known.position : position, marker.Symbol, blocked,
                marker.Trackable != null ? marker.Trackable.ObjectiveId : null,
                (item as ZoneExitInteractable)?.TargetZoneId, marker.Temporary);
        }
    }
}
