using System.Collections;
using EscapeUNIFRANZ.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EscapeUNIFRANZ.UI
{
    /// <summary>
    /// One persistent view for mutually exclusive application screens.
    /// </summary>
    public sealed class GameFlowView : MonoBehaviour
    {
        private static readonly string[] IntroTitles =
        {
            "EL ÚLTIMO TURNO",
            "CORTE DE ENERGÍA",
            "SALIDA CANCELADA"
        };

        private static readonly string[] IntroBodies =
        {
            "La última clase terminó hace una hora. Solo tu mochila sigue junto a las mesas de recepción.",
            "Los fluorescentes se apagan. En el altavoz, una voz conocida lee tu nombre con una pausa que nunca le habías oído.",
            "FRANCIS: Por favor, permanezca en el edificio. Su salida ha sido cancelada.\n\nBusca una linterna y el cuadro eléctrico de recepción."
        };

        [Header("Layers")]
        [SerializeField] private GameObject gameplayHudRoot;
        [SerializeField] private GameObject introRoot;
        [SerializeField] private StartRouteView startRoutePrefab;
        [SerializeField] private GameObject loadingRoot;
        [SerializeField] private GameObject pauseRoot;
        [SerializeField] private GameObject controlsRoot;
        [SerializeField] private GameObject optionsRoot;
        [SerializeField] private GameObject defeatRoot;
        [SerializeField] private GameObject victoryRoot;
        [SerializeField] private GameObject creditsRoot;

        [Header("Dynamic copy")]
        [SerializeField] private TMP_Text introTitle;
        [SerializeField] private TMP_Text introBody;
        [SerializeField] private TMP_Text introCounter;
        [SerializeField] private TMP_Text defeatReason;

        [Header("Intro")]
        [SerializeField] private Button introNextButton;
        [SerializeField] private Button introSkipButton;

        [Header("Pause")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseControlsButton;
        [SerializeField] private Button pauseMenuButton;
        [SerializeField] private Button pauseInventoryButton, pauseMapButton, pauseJournalButton;

        [Header("Controls")]
        [SerializeField] private Button controlsBackButton;
        [SerializeField] private Button pauseOptionsButton, optionsBackButton;

        [Header("Defeat")]
        [SerializeField] private Button retryButton;
        [SerializeField] private Button defeatMenuButton;
        [SerializeField] private Image defeatSelectionCursor;

        [Header("Victory")]
        [SerializeField] private Button victoryCreditsButton;
        [SerializeField] private Button victoryMenuButton;
        [SerializeField] private Image victorySelectionCursor;

        [Header("Credits")]
        [SerializeField] private Button creditsMenuButton;

        private GameFlowController controller;
        private Coroutine selectionRoutine;
        private StartRouteView startRouteView;
        private GameObject pauseSelection;
        private Button pausePracticeExitButton;
        private static void StyleInterface(GameObject screen, string cardName)
        {
            if (screen == null) return;
            foreach (var label in screen.GetComponentsInChildren<TMP_Text>(true))
                if (label.gameObject.activeSelf) PresentationTheme.StyleText(label);
            var card = screen.transform.Find(cardName);
            if (card != null && card.GetComponent<SafeAreaPanel>() == null)
                card.gameObject.AddComponent<SafeAreaPanel>();
        }

        private void Awake()
        {
            TransitionBackdrop.StyleLoading(loadingRoot);
            StyleInterface(pauseRoot, "PauseCard");
            StyleInterface(controlsRoot, "ControlsCard");
            if (pauseMapButton != null && pauseMapButton.image != null)
                EvacuationStyle.Frame(pauseMapButton.image, EvacuationMapPalette.Frame);
            if (Application.isMobilePlatform && controlsRoot != null)
            {
                string[] touch = { "PALANCA", "INTERACTUAR", "LINTERNA", "INVENTARIO", "DIARIO", "ESCÁNER", "MAPA", "PAUSA" };
                for (int i = 0; i < touch.Length; i++)
                {
                    var key = controlsRoot.transform.Find($"ControlsCard/Row_{i}/Key")?.GetComponent<TMP_Text>();
                    if (key != null) key.text = touch[i];
                }
            }
            if (gameplayHudRoot == null) return;
            foreach (var label in gameplayHudRoot.GetComponentsInChildren<TMP_Text>(true))
                PresentationTheme.StyleText(label);
        }

        private void LateUpdate()
        {
            UpdateSelectionCursor(defeatSelectionCursor, retryButton, defeatMenuButton);
            UpdateSelectionCursor(victorySelectionCursor, victoryCreditsButton, victoryMenuButton);
        }

        private static void UpdateSelectionCursor(Image marker, Button first, Button second)
        {
            if (marker == null || first == null || !first.gameObject.activeInHierarchy) return;

            GameObject selected = EventSystem.current != null
                ? EventSystem.current.currentSelectedGameObject : null;
            Button target = selected == second?.gameObject ? second : first;
            if (Mouse.current != null)
            {
                Vector2 pointer = Mouse.current.position.ReadValue();
                Canvas canvas = first.GetComponentInParent<Canvas>();
                Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)first.transform, pointer, camera))
                    target = first;
                else if (second != null && RectTransformUtility.RectangleContainsScreenPoint(
                    (RectTransform)second.transform, pointer, camera)) target = second;
            }

            RectTransform rect = marker.rectTransform;
            if (rect.parent == target.transform) return;
            rect.SetParent(target.transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-18f, 0f);
        }

        public void Bind(GameFlowController target)
        {
            if (controller == target)
            {
                return;
            }

            if (controller != null)
            {
                Unbind(controller);
            }

            controller = target;
            if (controller == null)
            {
                return;
            }

            Add(introNextButton, OnIntroNext);
            Add(introSkipButton, OnIntroSkip);
            Add(resumeButton, controller.ResumeGame);
            Add(pauseRestartButton, controller.RestartCheckpointFromPause);
            Add(pauseControlsButton, controller.OpenControls);
            Add(pauseMenuButton, controller.ReturnToMainMenu);
            Add(pauseInventoryButton, controller.OpenInventory);
            Add(pauseMapButton, controller.OpenMap);
            if (pauseMapButton != null && pausePracticeExitButton == null)
            {
                // Practice has no campus map. Use that slot for its own action.
                pausePracticeExitButton = Instantiate(pauseMapButton, pauseMapButton.transform.parent);
                pausePracticeExitButton.name = "PausePracticeExit";
                pausePracticeExitButton.onClick = new Button.ButtonClickedEvent();
                pausePracticeExitButton.interactable = true;
                pausePracticeExitButton.gameObject.SetActive(false);
                var label = pausePracticeExitButton.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = "IR AL NIVEL 1";
            }
            Add(pausePracticeExitButton, controller.SkipPracticeFromPause);
            Add(pauseJournalButton, controller.OpenJournal);
            Add(controlsBackButton, controller.CloseControls);
            Add(pauseOptionsButton, controller.OpenOptions);
            Add(optionsBackButton, controller.CloseOptions);
            Add(retryButton, controller.RetryCheckpoint);
            Add(defeatMenuButton, controller.ReturnToMainMenu);
            Add(victoryCreditsButton, controller.OpenCredits);
            Add(victoryMenuButton, controller.ReturnToMainMenu);
            Add(creditsMenuButton, controller.ReturnToMainMenu);

        }

        public void Unbind(GameFlowController target)
        {
            if (controller != target || controller == null)
            {
                return;
            }

            Remove(introNextButton, OnIntroNext);
            Remove(introSkipButton, OnIntroSkip);
            Remove(resumeButton, controller.ResumeGame);
            Remove(pauseRestartButton, controller.RestartCheckpointFromPause);
            Remove(pauseControlsButton, controller.OpenControls);
            Remove(pauseMenuButton, controller.ReturnToMainMenu);
            Remove(pauseInventoryButton, controller.OpenInventory);
            Remove(pauseMapButton, controller.OpenMap);
            Remove(pausePracticeExitButton, controller.SkipPracticeFromPause);
            Remove(pauseJournalButton, controller.OpenJournal);
            Remove(controlsBackButton, controller.CloseControls);
            Remove(pauseOptionsButton, controller.OpenOptions);
            Remove(optionsBackButton, controller.CloseOptions);
            Remove(retryButton, controller.RetryCheckpoint);
            Remove(defeatMenuButton, controller.ReturnToMainMenu);
            Remove(victoryCreditsButton, controller.OpenCredits);
            Remove(victoryMenuButton, controller.ReturnToMainMenu);
            Remove(creditsMenuButton, controller.ReturnToMainMenu);
            if (startRouteView != null) startRouteView.gameObject.SetActive(false);
            controller = null;
        }

        public void Render(
            PresentationScreen screen,
            int introPanelIndex,
            int introPanelCount,
            string reason,
            bool cinematicPlaying = false)
        {
            bool choosingRoute = screen == PresentationScreen.StartChoice;
            bool showLegacyRoute = choosingRoute && !ShowStartRoute();
            if (!choosingRoute && startRouteView != null) startRouteView.gameObject.SetActive(false);
            bool showIntro = screen == PresentationScreen.Intro && !cinematicPlaying;
            SetActive(introRoot, showIntro || showLegacyRoute);
            SetActive(loadingRoot, screen == PresentationScreen.Loading);
            SetActive(pauseRoot, screen == PresentationScreen.Pause);
            SetActive(controlsRoot, screen == PresentationScreen.Controls);
            SetActive(optionsRoot, screen == PresentationScreen.Options);
            SetActive(defeatRoot, screen == PresentationScreen.Defeat);
            SetActive(victoryRoot, screen == PresentationScreen.Victory);
            SetActive(creditsRoot, screen == PresentationScreen.Credits);
            SetActive(gameplayHudRoot, screen == PresentationScreen.Gameplay);
            if (screen == PresentationScreen.Pause) RefreshPauseActions();

            if (showIntro || showLegacyRoute)
                RenderIntro(introPanelIndex, introPanelCount, choosingRoute);

            if (defeatReason != null)
            {
                defeatReason.text = string.IsNullOrWhiteSpace(reason)
                    ? "El sistema de seguridad neutralizó al jugador."
                    : reason;
            }

            if (!cinematicPlaying) SelectDefaultButton(screen);
            else if (selectionRoutine != null)
            {
                StopCoroutine(selectionRoutine);
                selectionRoutine = null;
            }
        }

        private bool ShowStartRoute()
        {
            if (startRoutePrefab == null || controller == null) return false;

            if (startRouteView == null)
                startRouteView = Instantiate(startRoutePrefab, transform, false);

            startRouteView.Show(controller);
            return true;
        }

        private void RenderIntro(int panelIndex, int panelCount, bool choosingRoute)
        {
            int index = Mathf.Clamp(panelIndex, 0, IntroBodies.Length - 1);
            if (introTitle != null) introTitle.text = choosingRoute ? "ELIGE CÓMO EMPEZAR" : IntroTitles[index];
            if (introBody != null) introBody.text = choosingRoute
                ? "Practica los controles en la sala de calibración o empieza la campaña en Recepción."
                : IntroBodies[index];
            if (introCounter != null) introCounter.text = choosingRoute ? "NUEVA PARTIDA" : $"REGISTRO {index + 1:00} / {panelCount:00}";

            SetActive(introRoot?.transform.Find("IntroCard/Hint")?.gameObject, !choosingRoute);
            SetButtonLabel(introNextButton, choosingRoute ? "JUGAR TUTORIAL" : "CONTINUAR");
            SetButtonLabel(introSkipButton, choosingRoute ? "IR AL PRIMER NIVEL" : "OMITIR INTRO");
            if (introNextButton != null)
                introNextButton.interactable = !choosingRoute || controller?.CanStartTutorial == true;
        }

        private void OnIntroNext()
        {
            if (controller.CurrentScreen == PresentationScreen.StartChoice) controller.StartTutorial();
            else controller.ContinueIntro();
        }

        private void OnIntroSkip()
        {
            if (controller.CurrentScreen == PresentationScreen.StartChoice) controller.StartCampaign();
            else controller.SkipIntro();
        }

        public void SetPauseContentVisible(bool visible)
        {
            if (pauseRoot == null) return;
            EventSystem events = EventSystem.current;
            if (!visible)
            {
                GameObject selected = events != null ? events.currentSelectedGameObject : null;
                pauseSelection = selected != null && selected.transform.IsChildOf(pauseRoot.transform)
                    ? selected : null;
                if (selectionRoutine != null)
                {
                    StopCoroutine(selectionRoutine);
                    selectionRoutine = null;
                }
                SetActive(pauseRoot, false);
                if (pauseSelection != null) events.SetSelectedGameObject(null);
                return;
            }

            SetActive(pauseRoot, true);
            RefreshPauseActions();
            Button target = pauseSelection != null ? pauseSelection.GetComponent<Button>() : resumeButton;
            if (target == null || !target.isActiveAndEnabled || !target.interactable) target = resumeButton;
            if (events != null) events.SetSelectedGameObject(target != null ? target.gameObject : null);
        }

        private void RefreshPauseActions()
        {
            bool practicing = controller?.IsPractice == true;
            SetActive(pausePracticeExitButton != null ? pausePracticeExitButton.gameObject : null, practicing);
            if (pauseMapButton != null)
            {
                SetActive(pauseMapButton.gameObject, !practicing);
                pauseMapButton.interactable = controller != null && controller.HasMapAccess;
                TMP_Text label = pauseMapButton.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = pauseMapButton.interactable ? "CONTINUAR Y VER MAPA" : "MAPA NO DISPONIBLE";
            }
            if (pauseRestartButton != null)
            {
                pauseRestartButton.interactable = controller != null && (controller.HasCheckpoint || controller.IsPractice);
                TMP_Text label = pauseRestartButton.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = practicing ? "REINICIAR PRÁCTICA" :
                    pauseRestartButton.interactable ? "REINICIAR CHECKPOINT" : "SIN CHECKPOINT";
            }

            // Explicit navigation must skip actions disabled by progression/checkpoint availability.
            Button[] actions = { resumeButton, pauseRestartButton, pauseControlsButton,
                pauseInventoryButton, practicing ? pausePracticeExitButton : pauseMapButton,
                pauseJournalButton, pauseOptionsButton, pauseMenuButton };
            for (int index = 0; index < actions.Length; index++)
            {
                Button button = actions[index];
                if (button == null) continue;
                Button previous = null;
                Button next = null;
                for (int offset = 1; offset < actions.Length; offset++)
                {
                    Button candidate = actions[(index + offset) % actions.Length];
                    if (next == null && candidate != null && candidate.interactable) next = candidate;
                    candidate = actions[(index + actions.Length - offset) % actions.Length];
                    if (previous == null && candidate != null && candidate.interactable) previous = candidate;
                }
                button.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                    selectOnUp = previous, selectOnDown = next, selectOnLeft = previous, selectOnRight = next };
            }
        }

        private void SelectDefaultButton(PresentationScreen screen)
        {
            if (selectionRoutine != null)
            {
                StopCoroutine(selectionRoutine);
            }

            ApplyDefaultSelection(screen);
            selectionRoutine = StartCoroutine(SelectDefaultButtonNextFrame(screen));
        }

        private IEnumerator SelectDefaultButtonNextFrame(PresentationScreen screen)
        {
            yield return null;
            selectionRoutine = null;
            ApplyDefaultSelection(screen);
        }

        private void ApplyDefaultSelection(PresentationScreen screen)
        {
            Button target = null;
            switch (screen)
            {
                case PresentationScreen.Intro:
                    target = introNextButton;
                    break;
                case PresentationScreen.StartChoice:
                    target = startRouteView != null && startRouteView.isActiveAndEnabled
                        ? startRouteView.DefaultButton
                        : (introNextButton != null && introNextButton.interactable ? introNextButton : introSkipButton);
                    break;
                case PresentationScreen.Pause:
                    target = resumeButton;
                    break;
                case PresentationScreen.Controls:
                    target = controlsBackButton;
                    break;
                case PresentationScreen.Options:
                    target = optionsBackButton;
                    break;
                case PresentationScreen.Defeat:
                    target = retryButton;
                    break;
                case PresentationScreen.Victory:
                    target = victoryCreditsButton;
                    break;
                case PresentationScreen.Credits:
                    target = creditsMenuButton;
                    break;
            }

            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return;
            }

            if (target != null && target.isActiveAndEnabled && target.interactable)
            {
                eventSystem.SetSelectedGameObject(target.gameObject);
            }
            else
            {
                eventSystem.SetSelectedGameObject(null);
            }
        }

        private static void SetActive(GameObject target, bool active)
        {
            target?.SetActive(active);
        }

        private static void SetButtonLabel(Button button, string caption)
        {
            var label = button?.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = caption;
        }

        private static void Add(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null) return;
            button.onClick.AddListener(PlayButton);
            button.onClick.AddListener(action);
        }

        private static void PlayButton() => EscapeUNIFRANZ.Narrative.ProjectAudioHooks.Emit(EscapeUNIFRANZ.Narrative.AudioCue.Button);

        private static void Remove(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null) return;
            button.onClick.RemoveListener(PlayButton);
            button.onClick.RemoveListener(action);
        }
    }
}
