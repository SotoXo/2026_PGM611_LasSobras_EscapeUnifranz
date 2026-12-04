using System;
using System.Collections;
using EscapeUNIFRANZ.Player;
using EscapeUNIFRANZ.Encounters;
using EscapeUNIFRANZ.UI;
using EscapeUNIFRANZ.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EscapeUNIFRANZ.Core
{
    /// <summary>
    /// Runs one guarded Single-scene transition and initializes the destination zone.
    /// </summary>
    public sealed partial class SceneFlowController : MonoBehaviour
    {
        [SerializeField] private ZoneCatalog zoneCatalog;
        [SerializeField] private GameSessionController session;
        [SerializeField] private GameplayModeController gameplayMode;
        [SerializeField] private ObjectiveController objectiveController;
        [SerializeField] private PlayerMovement2D playerMovement;
        [SerializeField] private Rigidbody2D playerBody;
        [SerializeField] private FadeView fadeView;

        public bool IsTransitioning { get; private set; }
        public GameplayModeController ModeController => gameplayMode;
        public Rigidbody2D PlayerBody => playerBody;
        public event Action<bool> ZoneTransitionFinished;
        public event Action<bool> RespawnFinished;

        public bool CanLoadZone(string zoneId) =>
            zoneCatalog != null && zoneCatalog.TryResolveScene(zoneId, out _, out _);

        public bool GoToZone(string zoneId, string spawnId, bool allowCheckpointFallback = false)
        {
            if (IsTransitioning)
            {
                Debug.LogWarning("A zone transition is already active.", this);
                return false;
            }

            var state = session?.State;
            bool resumingCheckpoint = allowCheckpointFallback && state?.HasCheckpoint == true &&
                state.CheckpointZoneId == zoneId && state.CheckpointSpawnId == spawnId;
            string accessBlock = ElevatorAccess.ExplainBlock(state, zoneId);
            if (!resumingCheckpoint && accessBlock != null)
            {
                session?.ShowMessage(accessBlock);
                return false;
            }

            string scenePath = null;
            string error = "ZoneCatalog is not assigned.";
            if (zoneCatalog == null ||
                !zoneCatalog.TryResolveScene(zoneId, out scenePath, out error))
            {
                Debug.LogError($"Cannot load zone '{zoneId}': {error}", this);
                return false;
            }

            if (string.IsNullOrWhiteSpace(spawnId))
            {
                Debug.LogError($"Cannot load zone '{zoneId}' with an empty SpawnId.", this);
                return false;
            }

            StartCoroutine(TransitionRoutine(zoneId, spawnId, scenePath, allowCheckpointFallback));
            return true;
        }

        public bool RequestRespawn(EncounterContext encounter = null)
        {
            if (IsTransitioning || session?.State == null ||
                !session.State.HasCheckpoint)
            {
                return false;
            }

            if (encounter == null)
            {
                EncounterContext[] encounters = UnityEngine.Object.FindObjectsByType<EncounterContext>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None);
                encounter = ResolveCheckpointEncounter(
                    encounters,
                    session.State.CheckpointSpawnId);
            }

            StartCoroutine(RespawnRoutine(encounter));
            return true;
        }

        public static EncounterContext ResolveCheckpointEncounter(
            EncounterContext[] encounters,
            string checkpointSpawnId)
        {
            if (encounters == null || string.IsNullOrWhiteSpace(checkpointSpawnId))
            {
                return null;
            }

            EncounterContext checkpointFallback = null;
            EncounterContext activeFallback = null;
            EncounterContext soleIncompleteFallback = null;
            int incompleteCount = 0;
            for (int index = 0; index < encounters.Length; index++)
            {
                EncounterContext candidate = encounters[index];
                if (candidate == null || candidate.IsCompleted)
                {
                    continue;
                }

                incompleteCount++;
                soleIncompleteFallback = incompleteCount == 1 ? candidate : null;

                if (candidate.IsActive && activeFallback == null)
                {
                    activeFallback = candidate;
                }

                if (!string.Equals(
                    candidate.CheckpointSpawnId,
                    checkpointSpawnId,
                    StringComparison.Ordinal))
                {
                    continue;
                }

                if (candidate.IsActive)
                {
                    return candidate;
                }

                checkpointFallback ??= candidate;
            }

            return checkpointFallback ?? activeFallback ?? soleIncompleteFallback;
        }

        private IEnumerator RespawnRoutine(EncounterContext encounter)
        {
            bool succeeded = false;
            IsTransitioning = true;
            gameplayMode.SetMode(GameplayMode.Transition);
            playerMovement.SetMovementEnabled(false);
            playerBody.linearVelocity = Vector2.zero;
            yield return fadeView.FadeOut();

            if (!TryFindSingleZoneContext(out ZoneContext zoneContext, out string contextError))
            {
                Debug.LogError(contextError, this);
            }
            else if (zoneContext.ZoneId != session.State.CheckpointZoneId)
            {
                Debug.LogError("Checkpoint belongs to a different zone.", this);
            }
            else if (!zoneContext.TryGetSpawn(
                session.State.CheckpointSpawnId,
                out SpawnPoint spawnPoint,
                out string spawnError))
            {
                Debug.LogError(spawnError, this);
            }
            else
            {
                foreach(var stairs in zoneContext.GetComponentsInChildren<UStairway>(true))stairs.ResetToMap();
                playerBody.position = spawnPoint.Position;
                playerBody.linearVelocity = Vector2.zero;
                playerMovement.SetCover(null);
                encounter?.ResetLocalState();
                succeeded = true;
            }

            yield return fadeView.FadeIn();
            gameplayMode.SetMode(GameplayMode.Explore);
            IsTransitioning = false;
            RespawnFinished?.Invoke(succeeded);
        }

        private IEnumerator TransitionRoutine(
            string zoneId, string spawnId, string scenePath, bool allowCheckpointFallback, bool viaStairs = false)
        {
            IsTransitioning = true;
            gameplayMode.SetMode(GameplayMode.Transition);
            playerMovement.SetMovementEnabled(false);
            playerBody.linearVelocity = Vector2.zero;

            if (!viaStairs) yield return fadeView.FadeOut();

            AsyncOperation loadOperation = null;
            try { loadOperation = BeginSceneLoad(scenePath); }
            catch (Exception failure) { Debug.LogException(failure, this); }
            if (loadOperation == null)
            {
                Debug.LogError($"Unity could not begin loading scene '{scenePath}'.", this);
                yield return FailZoneTransition(false);
                yield break;
            }

            yield return loadOperation;

            if (!TryFindSingleZoneContext(out ZoneContext zoneContext, out string contextError))
            {
                Debug.LogError(contextError, this);
                yield return FailZoneTransition(true);
                yield break;
            }

            if (!zoneContext.TryGetSpawn(spawnId, out SpawnPoint spawnPoint, out string spawnError) &&
                (!allowCheckpointFallback || !zoneContext.TryGetSpawn(
                    zoneContext.ResolveCheckpointSpawnId(session.State), out spawnPoint, out spawnError)))
            {
                Debug.LogError(spawnError, zoneContext);
                yield return FailZoneTransition(true);
                yield break;
            }

            var arrivalPosition = spawnPoint.Position;
            UStairway arrivalStairs = viaStairs ? UStairway.FindForSpawn(zoneContext,spawnId) : null;
            if (viaStairs && (arrivalStairs == null || !ArrivalPositionIsClear(arrivalPosition)))
            {
                Debug.LogError("La escalera de destino no tiene una llegada libre.", zoneContext);
                yield return FailZoneTransition(true);
                yield break;
            }
            ElevatorDoorAnimation arrivalDoor = null;
            foreach (var exit in zoneContext.GetComponentsInChildren<ZoneExitInteractable>(true))
            {
                var door = exit.elevatorAnimation;
                if (door == null || !door.cabinBounds.Contains(arrivalPosition)) continue;
                arrivalDoor = door;
                break;
            }
            if (arrivalDoor != null)
            {
                Physics2D.SyncTransforms();
                if (!arrivalDoor.FitsAt(playerBody, arrivalPosition) || !ArrivalPositionIsClear(arrivalPosition))
                    arrivalPosition = arrivalDoor.ArrivalPivot(playerBody);
            }
            bool requiresCabin = ActiveElevatorJourney.HasValue && !recoveringElevator;
            bool unsafeArrival = (requiresCabin && arrivalDoor == null) ||
                (arrivalDoor != null && (!arrivalDoor.FitsAt(playerBody, arrivalPosition) || !ArrivalPositionIsClear(arrivalPosition)));
            if (requiresCabin && unsafeArrival)
            {
                yield return FailZoneTransition(true);
                yield break;
            }
            if (unsafeArrival)
            {
                arrivalDoor = null;
                if (!zoneContext.TryGetSpawn(zoneContext.ResolveCheckpointSpawnId(session.State), out var safeSpawn, out _) ||
                    !ArrivalPositionIsClear(safeSpawn.Position))
                {
                    Vector2 pivot = spawnPoint.Position;
                    bool found = false;
                    for (int radius = 1; radius <= 8 && !found; radius++)
                        for (int direction = 0; direction < 8 && !found; direction++)
                        {
                            Vector2 candidate = pivot + (Vector2)(Quaternion.Euler(0, 0, direction * 45) * Vector3.up) * (.25f * radius);
                            if (!zoneContext.MinimapBounds.Contains(candidate) || !ArrivalPositionIsClear(candidate)) continue;
                            arrivalPosition = candidate;
                            found = true;
                        }
                    if (!found)
                    {
                        Debug.LogError("El ascensor no tiene un punto de llegada libre.", zoneContext);
                        yield return FailZoneTransition(true);
                        yield break;
                    }
                }
                else arrivalPosition = safeSpawn.Position;
                session.ShowMessage("La cabina está obstruida. Se usó el acceso seguro del piso.");
            }
            // Rebind after an Editor scene load as managed references can be reconstructed.
            objectiveController.Bind(session.State);

            if (!zoneContext.Initialize(session, this, objectiveController, out string initError))
            {
                Debug.LogError(initError, zoneContext);
                yield return FailZoneTransition(true);
                yield break;
            }

            playerBody.position = arrivalPosition;
            playerBody.linearVelocity = Vector2.zero;
            if (arrivalStairs != null) arrivalStairs.BeginArrival(spawnId == arrivalStairs.downArrivalSpawnId);
            arrivalDoor?.BeginArrival();
            GetComponentInChildren<PlayerCameraFollow2D>(true)?.SetZoneBounds(zoneContext.MinimapBounds);
            playerMovement.SetZoneSurface(zoneId);
            session.State.SetLocation(zoneId, spawnPoint.SpawnId);
            string resolvedCheckpoint=zoneContext.ResolveCheckpointSpawnId(session.State);
            string checkpointId = arrivalStairs!=null&&arrivalStairs.exitCheckpoint!=null ? arrivalStairs.exitCheckpoint.SpawnId : string.IsNullOrWhiteSpace(resolvedCheckpoint)
                ? spawnId
                : resolvedCheckpoint;
            if (!session.IsPractice) session.State.SetCheckpoint(zoneId, checkpointId);

            Debug.Log($"Loaded zone: {zoneId} | Spawn: {spawnId}", zoneContext);

            if (!viaStairs) yield return fadeView.FadeIn();

            if (arrivalDoor != null) yield return arrivalDoor.Arrive();

            FinishZoneTransition(true);
        }

        private static AsyncOperation BeginSceneLoad(string scenePath)
        {
#if UNITY_EDITOR
            if (!Application.CanStreamedLevelBeLoaded(scenePath))
            {
                return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                    scenePath,
                    new LoadSceneParameters(LoadSceneMode.Single));
            }
#endif
            return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Single);
        }

        private static bool TryFindSingleZoneContext(
            out ZoneContext zoneContext,
            out string error)
        {
            ZoneContext[] contexts = UnityEngine.Object.FindObjectsByType<ZoneContext>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            if (contexts.Length != 1)
            {
                zoneContext = null;
                error = $"The loaded zone must contain exactly one ZoneContext; found {contexts.Length}.";
                return false;
            }

            zoneContext = contexts[0];
            error = null;
            return true;
        }
    }
}
