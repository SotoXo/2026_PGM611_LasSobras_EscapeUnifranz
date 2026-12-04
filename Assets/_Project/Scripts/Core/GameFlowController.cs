using System.Collections;
using EscapeUNIFRANZ.Cinematics;
using EscapeUNIFRANZ.Encounters;
using EscapeUNIFRANZ.Map;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace EscapeUNIFRANZ.Core
{
    /// <summary>
    /// Coordinates the persistent presentation flow without owning encounter mechanics.
    /// </summary>
    public sealed class GameFlowController : MonoBehaviour
    {
        [SerializeField] private GameSessionController session;
        [SerializeField] private SceneFlowController sceneFlow;
        [SerializeField] private GameplayModeController gameplayMode;
        [SerializeField] private CampusMapController campusMap;
        [SerializeField] private GameFlowView view;
        [SerializeField] private FadeView fadeView;
        [SerializeField] private IntroCinematic introCinematicPrefab;
        [SerializeField] private EndingCinematic endingCinematic;
        public bool IsEndingCinematicPlaying => endingCinematic != null && endingCinematic.IsPlaying;
        [SerializeField] private string initialZoneId = "entrada";
        [SerializeField] private string initialSpawnId = "entrada_inicio";
        [SerializeField] private string mainMenuScenePath =
            "Assets/_Project/Scenes/UI/MainMenu.unity";

        private readonly PresentationFlowState flow = new PresentationFlowState(3);
        private GameState boundState;
        private EncounterContext pendingEncounter;
        private GameplayMode resumeMode = GameplayMode.Explore;
        private Coroutine outcomeTransition;
        private bool returningToMainMenu;
        private IntroCinematic introCinematic;
        private PresentationScreen? lastAudioScreen;
        public const float DefeatMapSeconds=2f;
        public bool IsDefeatPending {get;private set;}
        private float defeatElapsed;

        public PresentationScreen CurrentScreen => flow.Current;
        public bool ShowsGameplayHud => flow.ShowsGameplayHud&&!IsEndingCinematicPlaying;
        public bool IsTimeFrozen => IsDefeatPending||IsEndingCinematicPlaying||flow.ShouldFreezeTime;
        public bool HasMapAccess => session?.ActiveZone != null;
        public bool HasCheckpoint => session?.State?.HasCheckpoint == true;
        public bool IsPractice => session?.IsPractice == true;
        public bool CanStartTutorial => sceneFlow?.CanLoadZone(EntranceTutorialController.PracticeZoneId) == true;
        public string DefeatReason { get; private set; } = string.Empty;

        private void Awake()
        {
            flow.Changed += OnScreenChanged;
            view?.Bind(this);
        }

        private void OnEnable()
        {
            if (gameplayMode != null)
            {
                gameplayMode.ModeChanged += OnGameplayModeChanged;
            }

            if (session != null)
            {
                session.StateChanged += BindState;
            }

            if (sceneFlow != null)
            {
                sceneFlow.ZoneTransitionFinished += OnZoneTransitionFinished;
                sceneFlow.RespawnFinished += OnRespawnFinished;
            }
        }

        private void Start()
        {
            BindState(session != null ? session.State : null);
            ApplyScreen();

            if (MainMenuController.ConsumeContinueRequest())
            {
                ContinueSavedGame();
            }
            else if (MainMenuController.ConsumeNewGameRequest())
            {
                NewGame();
            }
        }

        private void Update()
        {
            if(IsDefeatPending){AdvanceDefeatDelay(Time.unscaledDeltaTime);return;}
            if(flow.Current==PresentationScreen.Gameplay&&boundState!=null&&boundState.FinalEscapeCinematicPending&&
                (sceneFlow==null||!sceneFlow.IsTransitioning)&&!IsEndingCinematicPlaying)
            {
                if(endingCinematic!=null&&endingCinematic.Play(()=>boundState?.CompleteFinalEscapeCinematic()))
                {gameplayMode?.SetMode(GameplayMode.Ending);Time.timeScale=0;}
            }
            if(IsEndingCinematicPlaying||flow.Current==PresentationScreen.Gameplay&&gameplayMode!=null&&gameplayMode.CurrentMode==GameplayMode.Ending)return;
            if (campusMap != null && campusMap.OwnsEscape) return;
            if (gameplayMode != null &&
                (gameplayMode.CurrentMode == GameplayMode.Puzzle || gameplayMode.CurrentMode == GameplayMode.Dialogue || gameplayMode.CurrentMode == GameplayMode.Inventory || gameplayMode.CurrentMode == GameplayMode.Map)) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (flow.Current == PresentationScreen.Intro)
            {
                if (keyboard.escapeKey.wasPressedThisFrame)
                {
                    SkipIntro();
                }
                return;
            }

            if (!keyboard.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            switch (flow.Current)
            {
                case PresentationScreen.Gameplay:
                    PauseGame();
                    break;
                case PresentationScreen.Pause:
                    ResumeGame();
                    break;
                case PresentationScreen.Controls:
                    CloseControls();
                    break;
                case PresentationScreen.Options:
                    CloseOptions();
                    break;
            }
        }

        private void OnDisable()
        {
            IsDefeatPending=false;defeatElapsed=0;
            if (gameplayMode != null)
            {
                gameplayMode.ModeChanged -= OnGameplayModeChanged;
            }

            if (session != null)
            {
                session.StateChanged -= BindState;
            }

            if (sceneFlow != null)
            {
                sceneFlow.ZoneTransitionFinished -= OnZoneTransitionFinished;
                sceneFlow.RespawnFinished -= OnRespawnFinished;
            }

            UnbindState();
        }

        private void OnDestroy()
        {
            flow.Changed -= OnScreenChanged;
            view?.Unbind(this);
            Time.timeScale = 1f;
        }

        public void NewGame()
        {
            IsDefeatPending=false;defeatElapsed=0;
            if (sceneFlow != null && sceneFlow.IsTransitioning)
            {
                return;
            }

            pendingEncounter = null;
            DefeatReason = string.Empty;
            resumeMode = GameplayMode.Explore;
            session?.StartNewGame();
            flow.StartNewGame();
        }

        private void ContinueSavedGame()
        {
            if (sceneFlow == null || !CheckpointSave.TryLoad(out GameState saved) ||
                saved.HasFlag(GameFlagId.GameCompleted) || !sceneFlow.CanLoadZone(saved.CheckpointZoneId) ||
                !flow.LoadSavedGame())
            {
                ReturnToMainMenu();
                return;
            }

            session.RestoreState(saved);
            if (!sceneFlow.GoToZone(saved.CheckpointZoneId, saved.CheckpointSpawnId, true))
                ReturnToMainMenu();
        }

        public void ContinueIntro()
        {
            if (flow.AdvanceIntro() && flow.Current == PresentationScreen.Intro)
                IntroAudioTrack.LegacyPanel(flow.IntroPanelIndex);
        }

        public void SkipIntro()
        {
            if (introCinematic != null) introCinematic.RequestSkip();
            else flow.SkipIntro();
        }

        private void FinishCinematic() => flow.SkipIntro();

        public void StartTutorial()
        {
            if (CanStartTutorial && flow.BeginStartRoute()) LoadPractice();
        }

        public void StartCampaign()
        {
            if (flow.BeginStartRoute() && !GoToCampaignStart()) flow.FailLoading();
        }

        public void PauseGame()
        {
            if(IsDefeatPending)return;
            if (!PresentationFlowState.CanPause(
                flow.Current,
                sceneFlow != null && sceneFlow.IsTransitioning || gameplayMode?.CurrentMode == GameplayMode.Transition,
                outcomeTransition != null))
            {
                return;
            }

            resumeMode = PresentationFlowState.ResolveResumeMode(
                gameplayMode != null ? gameplayMode.CurrentMode : GameplayMode.Explore);
            campusMap?.CloseIfOpen();
            flow.Pause();
        }

        public void ResumeGame()
        {
            flow.Resume();
        }
        public void OpenInventory() { session?.GetComponent<EscapeUNIFRANZ.Narrative.NarrativeController>()?.ShowInventory(); }
        public void OpenJournal() { session?.GetComponent<EscapeUNIFRANZ.Narrative.NarrativeController>()?.ShowJournal(); }
        public void OpenMap()
        {
            if (gameplayMode?.CurrentMode == GameplayMode.Pause && HasMapAccess) ResumeGame();
            campusMap?.Toggle();
        }

        public void RestartCheckpointFromPause()
        {
            if (session?.State == null || (!IsPractice && !session.State.HasCheckpoint) ||
                !flow.RestartFromPause())
            {
                return;
            }

            pendingEncounter = null;
            if (IsPractice)
            {
                LoadPractice();
                return;
            }
            if (sceneFlow == null || !sceneFlow.RequestRespawn())
            {
                flow.FailLoading();
            }
        }

        public bool ShowDefeat(string reason, EncounterContext encounter)
        {
            if (IsDefeatPending||!PresentationFlowState.CanShowDefeat(
                flow.Current,
                sceneFlow != null && sceneFlow.IsTransitioning,
                outcomeTransition != null))
            {
                return false;
            }

            string acceptedReason = string.IsNullOrWhiteSpace(reason)
                ? "El sistema de seguridad neutralizó al jugador."
                : reason.Trim();

            pendingEncounter=encounter;resumeMode=PresentationFlowState.ResolveResumeMode(gameplayMode!=null?gameplayMode.CurrentMode:GameplayMode.Explore);
            DefeatReason=acceptedReason;IsDefeatPending=true;defeatElapsed=0;campusMap?.CloseIfOpen();
            gameplayMode?.SetMode(GameplayMode.Defeat);Time.timeScale=0f;return true;
        }
        public void AdvanceDefeatDelay(float seconds)
        {
            if(!IsDefeatPending)return;
            defeatElapsed+=Mathf.Max(0,seconds);if(defeatElapsed<DefeatMapSeconds)return;
            IsDefeatPending=false;
            if(flow.ShowDefeat())
            {ProjectAudioHooks.PlayOutcome(AudioCue.MusicDefeat);ApplyScreen();StartOutcomeTransition();}
        }

        public void RetryCheckpoint()
        {
            if (session?.State == null || !session.State.HasCheckpoint ||
                !flow.RetryFromCheckpoint())
            {
                return;
            }

            if (sceneFlow == null || !sceneFlow.RequestRespawn(pendingEncounter))
            {
                flow.FailLoading();
            }
            else session.RestoreLives();
        }

        public void OpenControls()
        {
            flow.OpenControls();
        }

        public void CloseControls()
        {
            flow.CloseControls();
        }

        public void OpenOptions() => flow.OpenOptions();
        public void CloseOptions() => flow.CloseOptions();

        public void OpenCredits()
        {
            flow.OpenCredits();
        }

        public void ReturnToMainMenu()
        {
            IsDefeatPending=false;defeatElapsed=0;
            if (returningToMainMenu || (sceneFlow != null && sceneFlow.IsTransitioning))
            {
                return;
            }

            session?.FlushSave();
            returningToMainMenu = true;
            campusMap?.CloseIfOpen();
            pendingEncounter = null;
            DefeatReason = string.Empty;
            Time.timeScale = 1f;

            ProjectAudioHooks.Emit(AudioCue.MenuCancel);
            ProjectAudioHooks.FadeForExit();
            StartCoroutine(ReturnToMenuAfterFade());
        }

        private IEnumerator ReturnToMenuAfterFade()
        {
            yield return new WaitForSecondsRealtime(.6f);
            GameRuntimeRoot runtime = GameRuntimeRoot.Instance;
            if (runtime != null && runtime.TeardownAndLoadScene(mainMenuScenePath))
            {
                yield break;
            }

            // Defensive fallback for an isolated controller used outside Bootstrap.
            SceneManager.LoadScene(mainMenuScenePath, LoadSceneMode.Single);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            Debug.Log("Salir solicitado. Application.Quit solo cierra una build.", this);
#else
            Application.Quit();
#endif
        }

        private bool GoToCampaignStart() => sceneFlow != null && !sceneFlow.IsTransitioning &&
            sceneFlow.GoToZone(initialZoneId, initialSpawnId);

        private void LoadPractice()
        {
            session.StartPractice();
            if (!sceneFlow.GoToZone(EntranceTutorialController.PracticeZoneId, EntranceTutorialController.PracticeSpawnId))
                flow.FailLoading();
        }

        public bool CompletePractice()
        {
            return flow.Current == PresentationScreen.Gameplay &&
                session?.Tutorial?.TrainingStage == PracticeStage.Exit && StartCampaignFromPractice();
        }

        public void SkipPracticeFromPause()
        {
            if (flow.Current == PresentationScreen.Pause && gameplayMode?.CurrentMode == GameplayMode.Pause)
                StartCampaignFromPractice();
        }

        private bool StartCampaignFromPractice()
        {
            if (!IsPractice || !GoToCampaignStart())
                return false;

            session.StartNewGame();
            return flow.LoadCampaignFromPractice();
        }

        private void OnZoneTransitionFinished(bool succeeded)
        {
            if (flow.Current != PresentationScreen.Loading)
            {
                return;
            }

            if (succeeded)
            {
                resumeMode = GameplayMode.Explore;
                flow.CompleteLoading();
            }
            else
            {
                flow.FailLoading();
                ReturnToMainMenu();
            }
        }

        private void OnRespawnFinished(bool succeeded)
        {
            if (flow.Current != PresentationScreen.Loading)
            {
                return;
            }

            if (succeeded)
            {
                pendingEncounter = null;
                EscapeUNIFRANZ.Narrative.ProjectAudioHooks.RestoreSceneMusic();
                flow.CompleteLoading();
            }
            else
            {
                flow.FailLoading();
            }
        }

        private void BindState(GameState gameState)
        {
            if (ReferenceEquals(boundState, gameState))
            {
                return;
            }

            UnbindState();
            IsDefeatPending=false;defeatElapsed=0;
            boundState = gameState;
            if (boundState != null)
            {
                boundState.FlagChanged += OnFlagChanged;
                if (boundState.HasFlag(GameFlagId.GameCompleted))
                {
                    QueueVictory();
                }
            }
        }

        private void UnbindState()
        {
            if (boundState != null)
            {
                boundState.FlagChanged -= OnFlagChanged;
                boundState = null;
            }
        }

        private void OnFlagChanged(GameFlagId flag)
        {
            if (flag == GameFlagId.GameCompleted)
            {
                QueueVictory();
            }
        }

        private void QueueVictory()
        {
            if (!IsDefeatPending&&outcomeTransition == null && isActiveAndEnabled)
            {
                outcomeTransition = StartCoroutine(ShowVictoryAfterEncounter());
            }
        }

        private IEnumerator ShowVictoryAfterEncounter()
        {
            yield return null;
            outcomeTransition = null;
            if (boundState != null && boundState.HasFlag(GameFlagId.GameCompleted) &&
                flow.ShowVictory())
            {
                EscapeUNIFRANZ.Narrative.ProjectAudioHooks.PlayOutcome(EscapeUNIFRANZ.Narrative.AudioCue.MusicVictory);
                StartOutcomeTransition();
            }
        }

        private void StartOutcomeTransition()
        {
            if (fadeView != null)
            {
                StartCoroutine(OutcomeTransitionRoutine());
            }
        }

        private IEnumerator OutcomeTransitionRoutine()
        {
            yield return fadeView.FadeOut();
            yield return null;
            yield return fadeView.FadeIn();
        }

        private void OnScreenChanged(PresentationScreen _)
        {
            ApplyScreen();
        }

        private void OnGameplayModeChanged(GameplayMode mode)
        {
            // Inventory and journal remember Pause as their return mode.
            // Keep the presentation state paused while giving the modal exclusive UI focus.
            if (flow.Current == PresentationScreen.Pause)
            {
                view?.SetPauseContentVisible(mode == GameplayMode.Pause);
            }
        }

        private void ApplyScreen()
        {
            Time.timeScale = flow.ShouldFreezeTime ? 0f : 1f;
            if(flow.Current!=PresentationScreen.Gameplay)endingCinematic?.Cancel();
            UpdateCinematic();

            if (gameplayMode != null)
            {
                switch (flow.Current)
                {
                    case PresentationScreen.Gameplay:
                        gameplayMode.SetMode(resumeMode);
                        break;
                    case PresentationScreen.Loading:
                        gameplayMode.SetMode(GameplayMode.Transition);
                        break;
                    case PresentationScreen.Pause:
                        gameplayMode.SetMode(GameplayMode.Pause);
                        break;
                    case PresentationScreen.Defeat:
                        gameplayMode.SetMode(GameplayMode.Defeat);
                        break;
                    case PresentationScreen.Victory:
                        gameplayMode.SetMode(GameplayMode.Ending);
                        break;
                    default:
                        gameplayMode.SetMode(GameplayMode.Presentation);
                        break;
                }
            }

            if (lastAudioScreen != flow.Current)
            {
                if (lastAudioScreen == PresentationScreen.Intro) IntroAudioTrack.End();
                if (flow.Current == PresentationScreen.Intro && introCinematic == null) IntroAudioTrack.LegacyPanel(0);
                if (flow.Current == PresentationScreen.Options || flow.Current == PresentationScreen.Controls)
                    ProjectAudioHooks.Emit(AudioCue.MenuOpen);
                lastAudioScreen = flow.Current;
            }

            view?.Render(
                flow.Current,
                flow.IntroPanelIndex,
                flow.IntroPanelCount,
                DefeatReason,
                introCinematic != null);
        }

        private void UpdateCinematic()
        {
            if (flow.Current == PresentationScreen.Intro)
            {
                if (introCinematicPrefab == null || introCinematic != null) return;

                introCinematic = Instantiate(introCinematicPrefab, transform);
                if (introCinematic.Play(FinishCinematic)) return;
            }

            if (introCinematic == null) return;
            introCinematic.gameObject.SetActive(false);
            Destroy(introCinematic.gameObject);
            introCinematic = null;
        }
    }
}
