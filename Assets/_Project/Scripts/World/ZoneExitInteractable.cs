using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Interaction;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.Puzzles;
using UnityEngine;
using UnityEngine.Events;

namespace EscapeUNIFRANZ.World
{
    /// <summary>
    /// Reusable contextual exit configured with stable destination IDs.
    /// </summary>
    public sealed class ZoneExitInteractable : InteractableBehaviour, IScanStateProvider, EscapeUNIFRANZ.Encounters.IEncounterResettable
    {
        [SerializeField] private string targetZoneId;
        [SerializeField] private string targetSpawnId;
        [SerializeField] private bool escapesAfterShutdown;
        [SerializeField] private GameFlagId requiredFlag;
        [SerializeField] private DoorLockState lockState;
        [SerializeField, TextArea] private string lockedMessage = "Acceso restringido.";
        [SerializeField] private string accessLabel;
        [SerializeField] private DoorPanel2D doorPanel;
        [SerializeField] private AudioSource optionalAudio;
        [SerializeField] private AudioClip openSound, lockedSound;
        public UnityEvent onOpened=new UnityEvent(), onLocked=new UnityEvent();

        private SceneFlowController sceneFlow;
        private GameSessionController session;
        private float alarmLockUntil;
        public SpriteRenderer statusIndicator;
        public UnityEngine.Rendering.Universal.Light2D statusLight;
        public GameFlagId energyRequirement,networkRequirement,authorizationRequirement;
        public Sprite elevatorPanel;
        public Sprite[] elevatorTiles;
        public ItemData elevatorPiece;
        public ElevatorDoorAnimation elevatorAnimation;
        private bool floorMenuOpen;
        private bool suppressFloorMenu;
        private bool boardingHintShown;
        public static readonly string[] ElevatorZones = ElevatorAccess.Floors.Select(floor => floor.Zone).ToArray();
        public static readonly string[] ElevatorLabels = ElevatorAccess.Floors.Select(floor => floor.Label).ToArray();
        public static string ElevatorSpawn(int index) => ElevatorAccess.Floors[index].Spawn;
        public int CurrentElevatorFloor => ElevatorAccess.FloorIndex(session?.ActiveZone?.ZoneId);
        public bool CanSelectFloor(int index) => index != CurrentElevatorFloor && sceneFlow != null &&
            ElevatorAccess.IsAuthorized(session?.State, index) && sceneFlow.CanLoadZone(ElevatorAccess.Floors[index].Zone);
        public string NextFloorRequirement => !ElevatorAccess.CircuitSolved(session?.State) ? "Repara el circuito de planta baja." :
            !ElevatorAccess.ExpressRepaired(session?.State) ? "Busca el kit del piso 2 e instálalo en su ascensor para subir al piso 5." : "Pisos 3 y 4 fuera de servicio. Piso 5 habilitado.";
        public bool IsOutOfServiceElevator => elevatorAnimation!=null&&(ElevatorAccess.FloorIndex(GetComponentInParent<ZoneContext>()?.ZoneId??session?.ActiveZone?.ZoneId)==2||ElevatorAccess.FloorIndex(GetComponentInParent<ZoneContext>()?.ZoneId??session?.ActiveZone?.ZoneId)==3);
        public override bool CanInteract => !IsOutOfServiceElevator && sceneFlow?.IsTransitioning != true && base.CanInteract;
        private ElevatorCircuit circuit;
        private GameState circuitState;
        private bool HasCircuit => elevatorPanel != null;
        private bool CircuitSolved => ElevatorAccess.CircuitSolved(session?.State);
        private bool previousUnlocked;
        private bool statusInitialized;
        private Color statusColor;
        public void LockForAlarm(float seconds) { alarmLockUntil=Mathf.Max(alarmLockUntil,Time.time+seconds); }
        private void Update()
        {
            bool open = IsUnlocked;
            if (elevatorAnimation != null)
            {
                elevatorAnimation.SetAvailable(open);
                if (open) UpdateElevatorBoarding();
            }
            Color color = open ? HorrorPalette.Cyan : Time.time < alarmLockUntil ? HorrorPalette.CriticalRed : HorrorPalette.Amber;
            if (!statusInitialized || statusColor != color)
            {
                statusColor = color;
                if (statusIndicator != null) statusIndicator.color = color;
                if (statusLight != null) { statusLight.color = color; statusLight.intensity = .25f; }
            }
            if (statusInitialized && open && !previousUnlocked && !HasCircuit)
                ProjectAudioHooks.EmitAt(AudioCue.DoorUnlock, transform.position);
            previousUnlocked=open; statusInitialized=true;
        }
        public override string Prompt
        {
            get
            {
                if(IsOutOfServiceElevator)return "Ascensor fuera de servicio · Usa las escaleras";
                if (HasCircuit && !CircuitSolved) return "[E] Revisar circuito del ascensor";
                if (elevatorAnimation != null)
                {
                    switch (elevatorAnimation.State)
                    {
                        case ElevatorState.Opening: return "Abriendo puertas";
                        case ElevatorState.AwaitingPassenger: return "[E] Elegir piso desde el centro";
                        case ElevatorState.AwaitingExit: return "Sal de la cabina para volver a viajar";
                        default: return "[E] Llamar ascensor";
                    }
                }
                if (!IsUnlocked) return string.IsNullOrEmpty(accessLabel) ? "[E] Revisar acceso" : "[E] Revisar acceso a " + accessLabel;
                if (CanEscape) return "[E] Salir por la vía de emergencia";
                if (!string.IsNullOrEmpty(RequiredItem)) return "[E] Usar " + ItemData.Label(RequiredItem);
                return string.IsNullOrEmpty(accessLabel) ? "[E] Abrir" : "[E] Entrar a " + accessLabel;
            }
        }
        public EscapeUNIFRANZ.Map.MinimapExitState MapExitState => IsOutOfServiceElevator?EscapeUNIFRANZ.Map.MinimapExitState.Blocked:IsUnlocked ? EscapeUNIFRANZ.Map.MinimapExitState.Available : Time.time<alarmLockUntil || lockState==DoorLockState.Locked || lockState==DoorLockState.DisabledByAI ? EscapeUNIFRANZ.Map.MinimapExitState.Blocked : EscapeUNIFRANZ.Map.MinimapExitState.Conditional;
        public string MapStatus => IsOutOfServiceElevator?"Fuera de servicio · usa las escaleras":IsUnlocked ? "Disponible" : Time.time<alarmLockUntil ? "Alarma temporal" : "Requiere condición";

        public GameFlagId RequiredFlag => requiredFlag;
        public string TargetZoneId => targetZoneId;
        public string TargetSpawnId => targetSpawnId;
        public bool EscapesAfterShutdown => escapesAfterShutdown;
        private bool CanEscape => escapesAfterShutdown && Meets(GameFlagId.FrancisNetworkPhaseComplete) && Meets(GameFlagId.FrancisHardwarePhaseComplete) && Meets(GameFlagId.FrancisShutdownPhaseComplete);
        public void ResetEncounter() { alarmLockUntil = 0f; }
        private void OnRespawnFinished(bool success) { if(success) ResetEncounter(); }
        private void OnDestroy() { if(sceneFlow!=null) sceneFlow.RespawnFinished-=OnRespawnFinished; }
        public bool IsUnlocked => !IsOutOfServiceElevator && Time.time>=alarmLockUntil && lockState != DoorLockState.Locked && RequirementsMet &&
            (HasCircuit ? CircuitSolved : Meets(requiredFlag)) &&
            (elevatorAnimation != null || ElevatorAccess.CanEnter(session?.State, targetZoneId));
        private bool Meets(GameFlagId flag)=>flag==GameFlagId.None || session?.State.HasFlag(flag)==true;
        private string ReadableBlock(string fallback)
        {
            if(Time.time<alarmLockUntil) return "Alarma temporal. Espera a que el acceso responda.";
            if(!Meets(energyRequirement)) return "Sin energía. Busca la alimentación del acceso.";
            if(!Meets(networkRequirement)) return "Sin conexión con el controlador. Revisa la red del sector.";
            if(!string.IsNullOrEmpty(RequiredItem) && session?.State.HasItem(RequiredItem)!=true) return "Se requiere "+EscapeUNIFRANZ.Narrative.ItemData.Label(RequiredItem)+".";
            if(!Meets(authorizationRequirement)) return "El lector todavía no autoriza el acceso.";
            return ElevatorAccess.ExplainBlock(session?.State, targetZoneId) ?? fallback;
        }
        public string ScanStateText => Time.time<alarmLockUntil ? "[BLOQUEADA / ALARMA TEMPORAL]" :
            "ENERGÍA "+(Meets(energyRequirement) ? "✓" : "✕")+" / RED "+(Meets(networkRequirement) ? "✓" : "✕")+" / AUTORIZACIÓN "+(Meets(authorizationRequirement) && (string.IsNullOrEmpty(RequiredItem) || session?.State.HasItem(RequiredItem)==true) ? "✓" : "✕");

        public void Bind(SceneFlowController controller, GameSessionController gameSession)
        {
            if(sceneFlow!=null) sceneFlow.RespawnFinished-=OnRespawnFinished;
            sceneFlow = controller;
            session = gameSession;
            if(controller!=null) controller.RespawnFinished+=OnRespawnFinished;
            BindSession(gameSession);
            ItemData.RegisterItem(elevatorPiece);
        }

        public bool CompleteElevatorCircuit()
        {
            var state = session?.State;
            if (state == null || CircuitSolved || circuit?.IsPowered() != true || !state.TryUseItem(ElevatorCircuit.ItemId))
                return false;
            state.DiscoverWorldItem("puzzle", ElevatorCircuit.PuzzleId);
            state.SetFlag(GameFlagId.Piso2Unlocked);
            ElevatorAccess.Refresh(state);
            session.ShowMessage("Piso 2 autorizado. Entra al centro de la cabina para elegir destino.");
            ProjectAudioHooks.Emit(AudioCue.ElevatorUnlocked);
            return true;
        }

        protected override void PerformInteraction()
        {
            if (sceneFlow == null)
            {
                Debug.LogError($"{nameof(ZoneExitInteractable)} '{name}' is not bound to SceneFlow.", this);
                return;
            }

            if (HasCircuit && !CircuitSolved)
            {
                if (circuitState != session.State)
                {
                    circuitState = session.State;
                    circuit = new ElevatorCircuit();
                }
                session.GetComponent<NarrativeController>()?.ShowElevatorInteraction(this,
                    circuit, circuitState.HasItem(ElevatorCircuit.ItemId));
                return;
            }

            Travel();
        }

        public void UseRepairedElevator()
        {
            if (HasCircuit && CircuitSolved && sceneFlow != null) Travel();
        }

        private void Travel()
        {
            if (floorMenuOpen || sceneFlow.IsTransitioning) return;
            if (!IsUnlocked)
            {
                ProjectAudioHooks.EmitAt(AudioCue.DoorLock, transform.position);
                session?.ShowMessage(ReadableBlock(lockedMessage)+"\n"+ScanStateText);
                onLocked.Invoke();
                return;
            }

            if (CanEscape)
            {
                if (session.State.SetFlag(GameFlagId.GameCompleted))
                {
                    ProjectAudioHooks.EmitAt(AudioCue.DoorOpen, transform.position);
                    onOpened.Invoke();
                }
                return;
            }

            if (elevatorAnimation != null)
            {
                elevatorAnimation.SetAvailable(true);
                if (elevatorAnimation.RequestOpening(sceneFlow.PlayerBody)) return;
                if (elevatorAnimation.ShouldBoard(sceneFlow)) OpenFloorMenu();
                else session?.ShowMessage(elevatorAnimation.State == ElevatorState.AwaitingExit
                    ? "Sal de la cabina antes de volver a viajar."
                    : "Avanza al centro de la cabina. El selector se abrirá allí.");
                return;
            }
            if (!sceneFlow.GoToZone(targetZoneId, targetSpawnId)) return;
            doorPanel?.Open();
            ProjectAudioHooks.EmitAt(AudioCue.DoorUnlock, transform.position);
            ProjectAudioHooks.EmitAt(AudioCue.DoorOpen, transform.position);
            onOpened.Invoke();
        }

        private void UpdateElevatorBoarding()
        {
            var passenger = sceneFlow?.PlayerBody;
            if (!elevatorAnimation.IsOccupied(passenger))
            {
                suppressFloorMenu = false;
                boardingHintShown = false;
            }
            if (elevatorAnimation.ShouldBoard(sceneFlow))
            {
                if (!suppressFloorMenu) OpenFloorMenu();
                return;
            }
            if (boardingHintShown || elevatorAnimation.State != ElevatorState.AwaitingPassenger ||
                sceneFlow?.ModeController?.AllowsPlayerInput != true || !elevatorAnimation.IsOccupied(passenger)) return;
            boardingHintShown = true;
            session?.ShowMessage("Avanza al centro de la cabina para ver los pisos.");
        }

        private void OpenFloorMenu()
        {
            if (floorMenuOpen) return;
            if(CurrentElevatorFloor==1&&ElevatorAccess.TryRepairExpress(session?.State))
                session.ShowMessage("KIT INSTALADO. Piso 5 habilitado. Los pisos 3 y 4 están fuera de servicio.");
            floorMenuOpen = session?.GetComponent<NarrativeController>()?.ShowElevatorFloors(this) == true;
        }

        public void CancelFloorSelection()
        {
            floorMenuOpen = false;
            suppressFloorMenu = true;
        }

        public void SelectElevatorFloor(int index)
        {
            if (!floorMenuOpen) return;
            CancelFloorSelection();
            if (!IsUnlocked || !CanSelectFloor(index) || elevatorAnimation == null ||
                !sceneFlow.TryElevatorTravel(elevatorAnimation, CurrentElevatorFloor, index))
            {
                ProjectAudioHooks.Emit(AudioCue.ElevatorDenied);
                session?.ShowMessage("No se pudo iniciar el viaje. Comprueba el acceso y vuelve a entrar en la cabina.");
                return;
            }
            ProjectAudioHooks.Emit(AudioCue.ElevatorConfirm);
            onOpened.Invoke();
        }

        protected override void OnRequirementsBlocked(string message)
        {
            session?.ShowMessage(ReadableBlock(message) + "\n" + ScanStateText);
            ProjectAudioHooks.EmitAt(AudioCue.DoorLock, transform.position);
            onLocked.Invoke();
        }
    }
}
