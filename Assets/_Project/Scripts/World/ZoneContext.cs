using System.Collections.Generic;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Encounters;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace EscapeUNIFRANZ.World
{
    /// <summary>
    /// Declares one zone and initializes its local objects from the persistent session.
    /// </summary>
    public sealed class ZoneContext : MonoBehaviour
    {
        [SerializeField] private string zoneId;
        [SerializeField] private string displayName;
        [SerializeField] private string defaultCheckpointSpawnId;
        [SerializeField] private string objectiveId;
        [SerializeField, TextArea] private string objectiveText;
        [SerializeField, Min(0)] private int objectiveTotal;
        [SerializeField] private Vector2 minimapCenter = Vector2.zero;
        [SerializeField] private Vector2 minimapSize = new Vector2(16f, 9f);
        [SerializeField] private Texture2D minimapFloorMask;

        private SpawnPoint[] spawnPoints;
        private readonly List<string> spawnIds = new List<string>();
        private readonly Dictionary<Light2D, float> ambientLights = new Dictionary<Light2D, float>();
        private readonly List<MiniAutoController> robots = new List<MiniAutoController>();
        private readonly List<RobotDogEncounterController> dogs = new List<RobotDogEncounterController>();
        public IReadOnlyList<MiniAutoController> Robots => robots;
        public IReadOnlyList<RobotDogEncounterController> RobotDogs => dogs;

        public string ZoneId => zoneId;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? zoneId : displayName;
        public string DefaultCheckpointSpawnId => defaultCheckpointSpawnId;
        public string ResolveCheckpointSpawnId(GameState state)
        {
            if (zoneId=="nucleo_ia" && state!=null)
            {
                if (state.HasFlag(GameFlagId.FrancisHardwarePhaseComplete)) return "francis_fase3";
                if (state.HasFlag(GameFlagId.FrancisNetworkPhaseComplete)) return "francis_fase2";
            }
            return defaultCheckpointSpawnId;
        }
        public Rect MinimapBounds => new Rect(minimapCenter - minimapSize * 0.5f, minimapSize);
        public Texture2D MinimapFloorMask => minimapFloorMask;

        public bool Initialize(
            GameSessionController session,
            SceneFlowController sceneFlow,
            ObjectiveController objectiveController,
            out string error)
        {
            if (session == null || sceneFlow == null || string.IsNullOrWhiteSpace(zoneId))
            {
                error = $"ZoneContext '{name}' is missing its runtime or ZoneId.";
                return false;
            }

            CacheSpawns();
            if (spawnPoints.Length == 0)
            {
                error = $"Zone '{zoneId}' has no SpawnPoint components.";
                return false;
            }

            BindAmbientLighting();
            ZoneExitInteractable[] exits = GetComponentsInChildren<ZoneExitInteractable>(true);
            for (int index = 0; index < exits.Length; index++)
            {
                exits[index].Bind(sceneFlow, session);
            }

            ZoneRuntimeContext runtime = new ZoneRuntimeContext(
                session,
                sceneFlow,
                sceneFlow.ModeController,
                this);
            MonoBehaviour[] behaviours = GetComponentsInChildren<MonoBehaviour>(true);
            robots.Clear();
            dogs.Clear();
            EscapeUNIFRANZ.Narrative.ProjectAudioHooks.EnterZone(this, sceneFlow.PlayerBody, sceneFlow.ModeController, session.State);
            objectiveController?.SetCurrent(objectiveId, objectiveText, 0, objectiveTotal);
            for (int index = 0; index < behaviours.Length; index++)
            {
                if (behaviours[index] is EscapeUNIFRANZ.Interaction.InteractableBehaviour interactive)
                    interactive.BindSession(session);
                if (zoneId == "lab_software" && behaviours[index] is RoomLightingController room && room.roomId == "servidor")
                    EscapeUNIFRANZ.Narrative.ProjectAudioHooks.SetMachineryPosition(room.roomBounds.center);
                if (zoneId == "nucleo_ia" && behaviours[index] is FrancisSystemNodeInteractable node && node.IsServer)
                    EscapeUNIFRANZ.Narrative.ProjectAudioHooks.SetMachineryPosition(node.transform.position);
                if (behaviours[index] is MiniAutoController robot) robots.Add(robot);
                if (behaviours[index] is RobotDogEncounterController dog) dogs.Add(dog);
                if (behaviours[index] is IZoneRuntimeInitializable initializable)
                {
                    initializable.Initialize(runtime);
                }
            }

            GameFlagId visitedFlag = ResolveVisitedFlag(zoneId);
            session.State.DiscoverZone(zoneId);

            if (session.State.SetFlag(visitedFlag))
            {
                Debug.Log($"Flag set: {visitedFlag}", this);
            }

            session.BindZonePresentation(this);
            error = null;
            return true;
        }

        private void BindAmbientLighting()
        {
            if (ambientLights.Count != 0) return;
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
                foreach (var light in root.GetComponentsInChildren<Light2D>())
                    if (light.enabled && light.lightType == Light2D.LightType.Global)
                        ambientLights.Add(light, light.intensity);
            if (ambientLights.Count == 0) return;
            GameOptions.BrightnessChanged += ApplyAmbientLighting;
            ApplyAmbientLighting();
        }

        private void ApplyAmbientLighting()
        {
            foreach (var entry in ambientLights)
                if (entry.Key != null)
                    entry.Key.intensity = GameOptions.AmbientIntensity(entry.Value, GameOptions.Brightness);
        }

        private void OnDestroy() => GameOptions.BrightnessChanged -= ApplyAmbientLighting;

        public static GameFlagId ResolveVisitedFlag(string id)
        {
            switch (id)
            {
                case "entrada": return GameFlagId.EntranceVisited;
                case "hall": return GameFlagId.HallVisited;
                case "arca": return GameFlagId.ArcaVisited;
                case "piso2": return GameFlagId.Piso2Visited;
                case "piso3": return GameFlagId.Piso3Visited;
                case "lab_software": return GameFlagId.LabSoftwareVisited;
                case "nucleo_ia": return GameFlagId.NucleoVisited;
                default: return GameFlagId.None;
            }
        }

        public bool TryGetSpawn(string spawnId, out SpawnPoint spawnPoint, out string error)
        {
            CacheSpawns();
            if (SpawnIdResolver.TryResolveIndex(spawnIds, spawnId, out int index, out error))
            {
                spawnPoint = spawnPoints[index];
                return true;
            }

            spawnPoint = null;
            error = $"Zone '{zoneId}': {error}";
            return false;
        }

        private void CacheSpawns()
        {
            spawnPoints = GetComponentsInChildren<SpawnPoint>(true);
            spawnIds.Clear();

            for (int index = 0; index < spawnPoints.Length; index++)
            {
                spawnIds.Add(spawnPoints[index].SpawnId);
            }
        }
    }
}
