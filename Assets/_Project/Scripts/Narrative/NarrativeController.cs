using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Player;
using EscapeUNIFRANZ.Puzzles;
using UnityEngine;
using UnityEngine.InputSystem;
namespace EscapeUNIFRANZ.Narrative
{
    [DefaultExecutionOrder(100)]
    public sealed partial class NarrativeController : MonoBehaviour
    {
        [SerializeField] private GameSessionController session;
        [SerializeField] private GameplayModeController mode;
        [SerializeField] private NarrativePanelView view;
        [SerializeField] private PlayerVisionController vision;
        [SerializeField] private ItemData[] itemCatalog;
        [SerializeField] private TMPro.TMP_Text equipmentLabel, pickupLabel;
        [SerializeField] private UnityEngine.UI.Image pickupIcon;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip correctSound, incorrectSound;
        private GameState state;
        private PuzzleInteractable activePuzzle;
        private PuzzleModel model;
        private string selectedPort;
        private bool modalOpen, previousCursor;
        private CursorLockMode previousLock;
        private GameplayMode returnMode;
        private float previousTimeScale;
        private GameplayMode modalMode;
        private void Awake() { ItemData.Register(itemCatalog); }
        private SceneFlowController elevatorFlow;
        private void OnEnable()
        {
            session.StateChanged += Bind;
            mode.ModeChanged += OnModeChanged;
            elevatorFlow = session.GetComponent<SceneFlowController>();
            if (elevatorFlow != null) elevatorFlow.ElevatorJourneyChanged += view.ShowElevatorJourney;
        }
        private void Start() { view.Bind(this); Bind(session.State); }
        private void Update()
        {
            if(state!=null&&mode.AllowsMovement&&!mode.IsPlayerInputBlocked)state.AdvanceWorldTime(Time.deltaTime);
            if(!modalOpen && mode.AllowsPlayerInput && !mode.IsPlayerInputBlocked && Keyboard.current?.qKey.wasPressedThisFrame==true)
            {
                if(state?.HasItem("crafted_mine")==true)EscapeUNIFRANZ.World.MineInventoryController.Instance?.TryPlace(session,session.GetComponent<SceneFlowController>());
                else session.ShowMessage("Q coloca minas en el suelo. Receta: "+GameState.MineRecipeText+". La bomba se usa con E junto a los escombros.");
            }
            if(state!=null && mode.AllowsMovement && !mode.IsPlayerInputBlocked && !session.IsPractice && state.DrainFlashlight(Time.deltaTime))
                session.ShowMessage("Batería agotada. Abre el inventario y usa un repuesto para recargar la linterna.");
            if (modalOpen && Keyboard.current?.escapeKey.wasPressedThisFrame==true) HandleClose();
            else if (!modalOpen && Keyboard.current!=null)
            { if (Keyboard.current.jKey.wasPressedThisFrame) ShowJournal(); else if (Keyboard.current.iKey.wasPressedThisFrame) ShowInventory(); else if (mode.AllowsPlayerInput && Keyboard.current.fKey.wasPressedThisFrame) ToggleFlashlight(); }
            if(inventoryExplanationUntil>0 && Time.unscaledTime>inventoryExplanationUntil) { inventoryExplanationUntil=0; if(modalOpen && modalMode==GameplayMode.Inventory && !examiningItem) view.Feedback("Examina o selecciona el objeto. Esc para cerrar.",false); }
            if (pickupLabel!=null && Time.unscaledTime>pickupToastUntil) { pickupLabel.gameObject.SetActive(false); if (pickupIcon!=null) pickupIcon.gameObject.SetActive(false); }
        }
        private void OnDisable()
        {
            session.StateChanged-=Bind; mode.ModeChanged-=OnModeChanged;
            if (elevatorFlow != null) elevatorFlow.ElevatorJourneyChanged -= view.ShowElevatorJourney;
            if (state != null)
            {
                state.InventoryChanged -= ApplyEquipment;
                state.FlagChanged -= ApplyElevatorPermissions;
            }
            if (modalOpen) Close();
        }
        private void Bind(GameState next)
        {
            if (modalOpen) Close();
            if (state != null)
            {
                state.InventoryChanged -= ApplyEquipment;
                state.FlagChanged -= ApplyElevatorPermissions;
            }
            state=next;
            if (state != null)
            {
                state.InventoryChanged += ApplyEquipment;
                state.FlagChanged += ApplyElevatorPermissions;
            }
            ApplyEquipment();
        }
        private void ApplyElevatorPermissions(GameFlagId _) => view.RefreshElevatorSelector();

        private void ApplyEquipment()
        {
            bool hasFlashlight = state?.HasItem("flashlight") == true;
            bool lightOn = state?.HasActiveFlashlight == true;
            vision?.SetFlashlightState(hasFlashlight, lightOn);
            if (equipmentLabel == null) return;

            string status = string.IsNullOrEmpty(state?.SelectedItemId) ? "" : "OBJETO: " + ItemData.Label(state.SelectedItemId);
            if (hasFlashlight)
            {
                if (status.Length > 0) status += "   •   ";
                status += (Application.isMobilePlatform ? "" : "[F] ") + "LINTERNA · " + state.FlashlightBatteryPercent + "% · " + (lightOn ? "ENCENDIDA" : "APAGADA");
            }
            equipmentLabel.text = status;
            equipmentLabel.gameObject.SetActive(status.Length > 0);
        }
        private bool Open(GameplayMode next)
        {
            if (modalOpen || (!mode.AllowsPlayerInput && mode.CurrentMode!=GameplayMode.Pause)) return false;
            previousTimeScale=Time.timeScale; previousCursor=Cursor.visible; previousLock=Cursor.lockState;
            journalReading=false; reviewingPuzzleHint=false; examiningItem=false; returnMode=mode.CurrentMode; modalMode=next; modalOpen=true;
            mode.SetMode(next); Time.timeScale=0f; Cursor.lockState=CursorLockMode.None; Cursor.visible=true; return true;
        }
        public void ShowClue(ClueData clue)
        {
            if (!Open(GameplayMode.Dialogue)) return;
            activePuzzle=null; model=null; selectedPort=null; view.ShowClue(clue);
        }
        public void ShowTrainingBriefing()
        {
            if (!session.IsPractice || !Open(GameplayMode.Dialogue)) return;
            view.Options("CANAL DE EMERGENCIA",
                "FRANCIS • Enlace parcial. El objetivo del HUD indica la acción pendiente. Acércate a dispositivos para ver qué puedes hacer. Lee cada panel antes de actuar.",
                new[] { "Ir al primer nivel" }, _ =>
                {
                    Close();
                    session.Tutorial?.PracticeConfirmBriefing();
                    session.GetComponent<GameFlowController>()?.CompletePractice();
                }, Application.isMobilePlatform ? "Confirma para ir a Recepción" : "Esc para volver");
        }
        public void ShowPuzzle(PuzzleInteractable owner)
        {
            if (!PuzzleModel.Validate(owner.puzzle,out string error)) { Debug.LogError(error,owner); return; }
            if (!Open(GameplayMode.Puzzle)) return;
            activePuzzle=owner; model=new PuzzleModel(owner.puzzle); selectedPort=null;
            ProjectAudioHooks.Emit(AudioCue.PuzzleStart);
            view.ShowPuzzle(owner.puzzle);
        }
        private System.Action elevatorMenuClosed;
        public bool ShowElevatorFloors(World.ZoneExitInteractable owner)
        {
            if(!Open(GameplayMode.Dialogue))return false;
            elevatorMenuClosed=owner.CancelFloorSelection;
            view.ShowElevatorFloorSelector(owner, index =>
            {
                elevatorMenuClosed = null;
                Close();
                owner.SelectElevatorFloor(index);
            });
            return true;
        }

        public void ShowElevatorInteraction(World.ZoneExitInteractable owner, ElevatorCircuit circuit, bool hasPiece)
        {
            if (circuit == null || !Open(GameplayMode.Puzzle)) return;
            ProjectAudioHooks.Emit(AudioCue.PuzzleStart);
            view.ShowElevatorCircuit(owner.elevatorPanel, owner.elevatorTiles, circuit, hasPiece, () =>
            {
                if (!owner.CompleteElevatorCircuit()) return;
                Close();
                owner.UseRepairedElevator();
            });
        }
        public void SelectPort(string id)
        {
            if (!modalOpen || activePuzzle==null || model==null) return;
            PuzzleSubmission result;
            if (activePuzzle.puzzle.IsConnectionPuzzle)
            {
                if (selectedPort==null) { ProjectAudioHooks.Emit(AudioCue.OptionChange); selectedPort=id; view.SelectPort(id); return; }
                if (selectedPort==id) { ProjectAudioHooks.Emit(AudioCue.MenuCancel); selectedPort=null; view.SelectPort(null); return; }
                result=model.Connect(selectedPort,id); selectedPort=null; view.SelectPort(null);
                view.RenderConnections(model.Connected);
            }
            else result=model.Command(id);
            if (!activePuzzle.puzzle.IsConnectionPuzzle) view.RenderCommandProgress(model.CompletedCommands);
            if (result == PuzzleSubmission.Rejected)
            {
                ProjectAudioHooks.Emit(activePuzzle.puzzle.IsConnectionPuzzle ? AudioCue.CableError : AudioCue.TerminalError);
                view.Feedback("No coincide. Revisa la pista. Progreso válido: "+model.Progress+" / "+model.Total,true);
                return;
            }
            if (result == PuzzleSubmission.Accepted) ProjectAudioHooks.Emit(AudioCue.CableConnect);
            view.Feedback("Validado "+model.Progress+" / "+model.Total,false);
            if (result==PuzzleSubmission.Completed)
            {
                var owner=activePuzzle;
                if (!owner.Complete())
                { if (modalOpen) { ResetPuzzle(); view.Feedback("El dispositivo no acepta cambios en este estado.",true); } return; }
                ProjectAudioHooks.Emit(AudioCue.PuzzleSolved); if (modalOpen) Close();
            }
        }
        public void ResetPuzzle()
        {
            if (model==null) return;
            model.Reset(); selectedPort=null; view.SelectPort(null); view.RenderConnections(model.Connected);
            if (activePuzzle!=null && !activePuzzle.puzzle.IsConnectionPuzzle) view.RenderCommandProgress(model.CompletedCommands);
            view.Feedback("Panel reiniciado. Consulta el registro antes de conectar.",false);
        }
        public void Close()
        {
            if (!modalOpen) return;
            if (modalMode==GameplayMode.Inventory)
            {
                session.Tutorial?.PracticeCloseInventory();
                ProjectAudioHooks.Emit(AudioCue.InventoryClose);
            }
            modalOpen=false; activePuzzle=null; model=null; selectedPort=null; view.Hide();
            Time.timeScale=previousTimeScale; Cursor.visible=previousCursor; Cursor.lockState=previousLock;
            if (mode.CurrentMode==modalMode) mode.SetMode(returnMode);
            var closed=elevatorMenuClosed;elevatorMenuClosed=null;closed?.Invoke();
        }
        private void OnModeChanged(GameplayMode next)
        {
            if (!modalOpen || next==modalMode) return;
            modalOpen=false; activePuzzle=null; model=null; view.Hide();
            var closed = elevatorMenuClosed;
            elevatorMenuClosed = null;
            if (mode.AllowsMovement || closed != null) { Time.timeScale=previousTimeScale; Cursor.visible=previousCursor; Cursor.lockState=previousLock; }
            closed?.Invoke();
        }
    }
}
