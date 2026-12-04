using System;
using System.Collections;
using System.Collections.Generic;
using EscapeUNIFRANZ.World;
using EscapeUNIFRANZ.Narrative;
using UnityEngine;

namespace EscapeUNIFRANZ.Core
{
    public readonly struct ElevatorJourney
    {
        public int From { get; }
        public int Destination { get; }
        public int DisplayFloor { get; }
        public bool Ascending => Destination > From;
        public ElevatorJourney(int from, int destination, int displayFloor)
        { From = from; Destination = destination; DisplayFloor = displayFloor; }
    }

    public sealed partial class SceneFlowController
    {
        public ElevatorJourney? ActiveElevatorJourney { get; private set; }
        public event Action<ElevatorJourney?> ElevatorJourneyChanged;
        public event Action<int, int> ElevatorTravelCompleted;

        private GameState elevatorState;
        private ElevatorDoorAnimation departingDoor;
        private GameplayMode liftReturnMode;
        private RigidbodyConstraints2D liftBodyConstraints;
        private bool liftBodyFrozen;
        private string departureZone, departureScene, departureSpawn;
        private bool recoveringElevator;
        private readonly List<Collider2D> arrivalObstacles = new List<Collider2D>();

        private void OnEnable()
        {
            if (session == null) return;
            session.StateChanged += BindElevatorState;
            BindElevatorState(session.State);
        }

        private void OnDisable()
        {
            if (session != null) session.StateChanged -= BindElevatorState;
            if (elevatorState != null) elevatorState.InventoryChanged -= OnElevatorInventoryChanged;
            elevatorState = null;
            if (!ActiveElevatorJourney.HasValue) return;
            StopAllCoroutines();
            if (departingDoor != null) departingDoor.CancelTravel();
            RestoreElevatorBody();
            fadeView?.CancelFade();
            IsTransitioning = false;
            gameplayMode?.SetMode(liftReturnMode);
            PublishJourney(null);
        }

        private void BindElevatorState(GameState state)
        {
            if (elevatorState != null) elevatorState.InventoryChanged -= OnElevatorInventoryChanged;
            elevatorState = state;
            if (elevatorState == null) return;
            ElevatorAccess.Refresh(state);
            state.InventoryChanged += OnElevatorInventoryChanged;
        }

        private void OnElevatorInventoryChanged()
        {
            bool coreWasAuthorized = elevatorState.HasFlag(GameFlagId.ElevatorCoreAuthorized);
            int previousFloor = 0;
            for (int index = 1; index < ElevatorAccess.Floors.Count; index++)
                if (elevatorState.HasFlag(ElevatorAccess.Floors[index].Permission)) previousFloor = index;
            ElevatorAccess.Refresh(elevatorState);
            if (!coreWasAuthorized && elevatorState.HasFlag(GameFlagId.ElevatorCoreAuthorized))
                session.ShowMessage("Autorización del núcleo recuperada. El acceso físico está en el laboratorio.");
            else if (previousFloor > 0 && previousFloor + 1 < ElevatorAccess.Floors.Count &&
                elevatorState.HasFlag(ElevatorAccess.Floors[previousFloor + 1].Permission))
                session.ShowMessage(ElevatorAccess.Floors[previousFloor + 1].Label + " autorizado. Regresa al ascensor.");
        }

        internal bool TryElevatorTravel(ElevatorDoorAnimation door, int from, int destination)
        {
            if (IsTransitioning || from < 0 || from==2 || from==3 || from != ElevatorAccess.FloorIndex(session?.ActiveZone?.ZoneId) ||
                destination == from || door == null || !door.ShouldBoard(this) ||
                !ElevatorAccess.IsAuthorized(session?.State, destination)) return false;
            var floor = ElevatorAccess.Floors[destination];
            if (!zoneCatalog.TryResolveScene(floor.Zone, out string path, out _)) return false;
            StartCoroutine(ElevatorTrip(door, from, destination, floor, path));
            return true;
        }

        private IEnumerator ElevatorTrip(ElevatorDoorAnimation door, int from, int destination,
            ElevatorFloor floor, string scenePath)
        {
            IsTransitioning = true;
            departingDoor = door;
            departureZone = session.ActiveZone.ZoneId;
            departureScene = session.ActiveZone.gameObject.scene.path;
            departureSpawn = session.State.CurrentSpawnId;
            if (string.IsNullOrWhiteSpace(departureSpawn)) departureSpawn = session.ActiveZone.DefaultCheckpointSpawnId;
            recoveringElevator = false;
            liftReturnMode = gameplayMode.CurrentMode;
            gameplayMode.SetMode(GameplayMode.Transition);
            liftBodyConstraints = playerBody.constraints;
            playerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            liftBodyFrozen = true;
            PublishJourney(new ElevatorJourney(from, destination, from));
            yield return door.PrepareTravel(playerBody);
            if (door == null || !door.Boarded || !ElevatorAccess.IsAuthorized(session.State, destination))
            {
                session.ShowMessage("Viaje cancelado. Vuelve a entrar por completo en la cabina.");
                FinishZoneTransition(false);
                yield break;
            }

            yield return door.FlickerReadout();
            int direction = Math.Sign(destination - from);
            for (int display = from + direction; ; display += direction)
            {
                yield return new WaitForSecondsRealtime(.23f);
                PublishJourney(new ElevatorJourney(from, destination, display));
                if (display == destination) break;
            }
            yield return new WaitForSecondsRealtime(.15f);
            yield return TransitionRoutine(floor.Zone, floor.Spawn, scenePath, false);
        }

        private void RestoreElevatorBody()
        {
            if (!liftBodyFrozen) return;
            if (playerBody != null) playerBody.constraints = liftBodyConstraints;
            liftBodyFrozen = false;
        }

        private void PublishJourney(ElevatorJourney? journey)
        {
            ActiveElevatorJourney = journey;
            ElevatorJourneyChanged?.Invoke(journey);
        }

        private IEnumerator FailZoneTransition(bool sceneChanged)
        {
            if (sceneChanged && !recoveringStairs && !string.IsNullOrEmpty(stairDepartureScene))
            {
                recoveringStairs = true;
                session.ShowMessage("La escalera de destino está obstruida. Regresando al piso anterior.");
                yield return TransitionRoutine(stairDepartureZone, stairDepartureSpawn, stairDepartureScene, false, true);
                yield break;
            }
            if (sceneChanged && ActiveElevatorJourney.HasValue && !recoveringElevator && !string.IsNullOrEmpty(departureScene))
            {
                recoveringElevator = true;
                session.ShowMessage("El destino no está despejado. Regresando al piso de origen.");
                yield return TransitionRoutine(departureZone, departureSpawn, departureScene, true);
                yield break;
            }
            yield return fadeView.FadeIn();
            FinishZoneTransition(false);
        }

        private void FinishZoneTransition(bool success)
        {
            var journey = ActiveElevatorJourney;
            success &= !recoveringStairs;
            recoveringStairs = false;
            stairDepartureZone = stairDepartureScene = stairDepartureSpawn = null;
            success &= !recoveringElevator;
            recoveringElevator = false;
            if (journey.HasValue)
            {
                ProjectAudioHooks.EndElevatorTravel();
                if (!success && departingDoor != null) departingDoor.CancelTravel();
                departingDoor = null;
                RestoreElevatorBody();
                PublishJourney(null);
            }
            gameplayMode.SetMode(!success && journey.HasValue ? liftReturnMode : GameplayMode.Explore);
            IsTransitioning = false;
            if (success && journey.HasValue)
                ElevatorTravelCompleted?.Invoke(journey.Value.From, journey.Value.Destination);
            ZoneTransitionFinished?.Invoke(success);
        }

        private bool ArrivalPositionIsClear(Vector2 point)
        {
            var collider = playerBody.GetComponent<CapsuleCollider2D>();
            Bounds bounds = collider != null ? collider.bounds : new Bounds(playerBody.position, new Vector2(.38f, .22f));
            Vector2 center = (Vector2)bounds.center + point - playerBody.position;
            var filter = ContactFilter2D.noFilter;
            filter.useTriggers = false;
            Physics2D.OverlapBox(center, (Vector2)bounds.size, 0, filter, arrivalObstacles);
            foreach (var obstacle in arrivalObstacles)
                if (obstacle != null && obstacle.attachedRigidbody != playerBody &&
                    !Physics2D.GetIgnoreLayerCollision(playerBody.gameObject.layer, obstacle.gameObject.layer))
                    return false;
            return true;
        }
    }
}
