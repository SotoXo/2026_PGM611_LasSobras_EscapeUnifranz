using System.Collections.Generic;
using EscapeUNIFRANZ.Core;
using UnityEngine;

namespace EscapeUNIFRANZ.World
{
    /// <summary>Walking route across a flight, darkened landing, then the neighbouring floor.</summary>
    public sealed class UStairway : MonoBehaviour, IZoneRuntimeInitializable
    {
        public const string DownArrival = "stairs_from_above", UpArrival = "stairs_from_below";
        public enum Phase { Outside, FirstFlight, Landing, Arrival }
        public int floor;
        public string routeId="original";
        public bool allowDeparture=true;
        public bool allowAscent;
        public string downArrivalSpawnId=DownArrival, upArrivalSpawnId=UpArrival;
        public SpriteRenderer firstFlight, landing, lastFlight, darkness, incomingFlight;
        public BoxCollider2D arrivalGate;
        public SpawnPoint exitCheckpoint;
        private GameSessionController session;
        public Rect leftFlight = new Rect(0, 1.4375f, 1.90625f, 1.9375f);
        public Rect rightFlight = new Rect(2.28125f, 1.46875f, 1.90625f, 1.9375f);
        public Rect landingArea = new Rect(0, 0, 4.1875f, 1.5f);
        public Phase CurrentPhase { get; private set; }
        public bool Descending { get; private set; }
        public bool IsDark => CurrentPhase == Phase.Landing;
        private SceneFlowController flow;
        private GameplayModeController mode;
        private ZoneContext zone;
        private Rigidbody2D player;
        private readonly Dictionary<Renderer, bool> hidden = new Dictionary<Renderer, bool>();
        private readonly Dictionary<Collider2D, bool> suspendedColliders = new Dictionary<Collider2D, bool>();
        private readonly Dictionary<Behaviour, bool> suspendedActors = new Dictionary<Behaviour, bool>();
        private bool blockedRequest;
        public bool MapVisible => CurrentPhase != Phase.Landing && CurrentPhase != Phase.Arrival;

        public void Initialize(ZoneRuntimeContext context)
        {
            RestoreVisibility(); session=context.Session; flow = context.SceneFlow; mode = context.GameplayMode; zone = context.Zone;
            player = flow != null ? flow.PlayerBody : null; CurrentPhase = Phase.Outside;
            SetStairVisuals();
            if (flow != null) { flow.ZoneTransitionFinished -= OnTransitionFinished; flow.ZoneTransitionFinished += OnTransitionFinished; }
        }
        public static bool Connects(int from, int to) => from >= 3 && from <= 5 && to >= 3 && to <= 5 && Mathf.Abs(from - to) == 1;
        public bool CanTravel(bool down) => (down?allowDeparture:allowAscent)&&Connects(floor, floor + (down ? -1 : 1));
        public static UStairway FindForSpawn(ZoneContext zone,string spawnId)
        {
            foreach(var stairs in zone.GetComponentsInChildren<UStairway>(true))
                foreach(var spawn in stairs.GetComponentsInChildren<SpawnPoint>(true))
                    if(spawn.SpawnId==spawnId)return stairs;
            return null;
        }
        // The incoming flight aligns with the destination map's original stair opening.
        // Its camera follows the player, reproducing the Mapa4 layer's offset in the reference.
        public Vector2 ArrivalPosition(bool descending) => transform.TransformPoint(new Vector2(rightFlight.center.x,rightFlight.yMin+.22f));
        public void BeginArrival(bool descending)
        {
            RestoreVisibility(); Descending = descending; CurrentPhase = Phase.Arrival;
            HideDepartingFloor();SetStairVisuals();
        }
        private void Update()
        {
            if (player == null || flow.IsTransitioning || mode != null && !mode.AllowsMovement) return;
            if (Step(player.position) && !flow.GoThroughStairs(this, Descending))
                blockedRequest=true;
        }
        /// <returns>True when the far flight is reached after crossing the landing.</returns>
        public bool Step(Vector2 worldPosition)
        {
            var p = (Vector2)transform.InverseTransformPoint(worldPosition);
            if (CurrentPhase == Phase.Arrival)
            {
                if(p.y>=rightFlight.yMax+.2f)
                {RestoreVisibility();CurrentPhase=Phase.Outside;SetStairVisuals();if(session!=null&&!session.IsPractice&&exitCheckpoint!=null)session.State.SetCheckpoint(zone.ZoneId,exitCheckpoint.SpawnId);}
                return false;
            }
            if (CurrentPhase == Phase.Outside)
            {
                if (rightFlight.Contains(p) && p.y>=rightFlight.yMax-.3f && (CanTravel(true)||CanTravel(false))) Descending = CanTravel(true);
                else return false;
                CurrentPhase = Phase.FirstFlight;blockedRequest=false;SetStairVisuals();
            }
            if(CurrentPhase==Phase.FirstFlight&&p.y>rightFlight.yMax+.2f)
            {CurrentPhase=Phase.Outside;SetStairVisuals();return false;}
            if (CurrentPhase == Phase.FirstFlight && landingArea.Contains(p) && p.y<rightFlight.yMin)
            { CurrentPhase = Phase.Landing; HideDepartingFloor();SetStairVisuals(); }
            else if (CurrentPhase == Phase.Landing && p.y>landingArea.yMax)
            {
                if (rightFlight.Contains(p)) { RestoreVisibility(); CurrentPhase = Phase.FirstFlight;blockedRequest=false;SetStairVisuals(); }
                else if (leftFlight.Contains(p)) return !blockedRequest;
            }
            return false;
        }
        private void HideDepartingFloor()
        {
            if (zone != null)
                foreach (var root in zone.gameObject.scene.GetRootGameObjects())
                    foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                        if (!renderer.transform.IsChildOf(transform)) Hide(renderer);
            if(zone!=null)foreach(var root in zone.gameObject.scene.GetRootGameObjects())
            {
                foreach(var collider in root.GetComponentsInChildren<Collider2D>(true))
                    if(!collider.transform.IsChildOf(transform)&&!suspendedColliders.ContainsKey(collider))
                    {suspendedColliders.Add(collider,collider.enabled);collider.enabled=false;}
                foreach(var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    string ns=behaviour.GetType().Namespace??"";
                    if(behaviour.transform.IsChildOf(transform)||suspendedActors.ContainsKey(behaviour))continue;
                    if(ns=="EscapeUNIFRANZ.Hazards"||ns=="EscapeUNIFRANZ.Encounters"||behaviour is EscapeUNIFRANZ.Interaction.InteractableBehaviour||behaviour is UnityEngine.Rendering.Universal.ShadowCaster2D)
                    {suspendedActors.Add(behaviour,behaviour.enabled);behaviour.enabled=false;}
                }
            }
            if (darkness != null) darkness.enabled = true;
        }
        private void SetStairVisuals()
        {
            if(firstFlight!=null)firstFlight.enabled=MapVisible;
            if(landing!=null)landing.enabled=CurrentPhase==Phase.Landing;
            if(lastFlight!=null)lastFlight.enabled=CurrentPhase==Phase.Landing;
            if(incomingFlight!=null)incomingFlight.enabled=CurrentPhase==Phase.Arrival;
            foreach(var collider in GetComponentsInChildren<Collider2D>(true))collider.enabled=IsDark||CurrentPhase==Phase.Arrival;
            if(arrivalGate!=null)arrivalGate.enabled=CurrentPhase==Phase.Arrival;
        }
        private void Hide(Renderer renderer)
        {
            if (renderer == null || hidden.ContainsKey(renderer)) return;
            hidden.Add(renderer, renderer.forceRenderingOff); renderer.forceRenderingOff = true;
        }
        public void RestoreVisibility()
        {
            foreach(var pair in suspendedActors)if(pair.Key!=null)pair.Key.enabled=pair.Value;
            foreach(var pair in suspendedColliders)if(pair.Key!=null)pair.Key.enabled=pair.Value;
            suspendedActors.Clear();suspendedColliders.Clear();
            foreach (var pair in hidden) if (pair.Key != null) pair.Key.forceRenderingOff = pair.Value;
            hidden.Clear(); if (darkness != null) darkness.enabled = false;
        }
        public void ResetToMap(){RestoreVisibility();CurrentPhase=Phase.Outside;blockedRequest=false;SetStairVisuals();}
        private void OnTransitionFinished(bool success)
        { if(!success)blockedRequest=true; }
        private void OnDisable()
        {
            RestoreVisibility(); if (flow != null) flow.ZoneTransitionFinished -= OnTransitionFinished;
        }
    }
}
