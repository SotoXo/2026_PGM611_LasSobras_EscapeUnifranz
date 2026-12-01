using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Input;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EscapeUNIFRANZ.Map
{
    [DefaultExecutionOrder(100)]
    public sealed class CampusMapController : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private GameplayModeController gameplayMode;
        [SerializeField] private GameSessionController session;
        [SerializeField] private CampusMapData mapData;
        [SerializeField] private CampusMapView view;

        private bool opened;
        private bool previousCursor;
        private CursorLockMode previousLock;
        private int closedFrame = -1;

        public bool OwnsEscape => opened || closedFrame == Time.frameCount;

        private void OnEnable()
        {
            if (inputReader != null) inputReader.ToggleMapPressed += OnToggleMapPressed;
            if (gameplayMode != null) gameplayMode.ModeChanged += OnModeChanged;
            if (session != null) session.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            if (inputReader != null) inputReader.ToggleMapPressed -= OnToggleMapPressed;
            if (gameplayMode != null) gameplayMode.ModeChanged -= OnModeChanged;
            if (session != null) session.StateChanged -= OnStateChanged;
            Close(false);
        }

        private void Update()
        {
            if (opened && Keyboard.current?.escapeKey.wasPressedThisFrame == true) CloseIfOpen();
        }

        public bool Toggle()
        {
            if (opened)
            {
                CloseIfOpen();
                return true;
            }

            var map = session != null ? session.Exploration : null;
            if (gameplayMode == null || !gameplayMode.AllowsGameplay || view == null ||
                map == null || session.State.HasFlag(GameFlagId.GameCompleted) || !map.Prepare())
                return false;

            previousCursor = Cursor.visible;
            previousLock = Cursor.lockState;
            opened = true;
            gameplayMode.SetPlayerInputBlocked(true);
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            session.Tutorial?.Complete(TutorialAction.Map);
            view.Show(session.State, map, CloseIfOpen);
            ProjectAudioHooks.Emit(AudioCue.MapOpen);
            return true;
        }

        private void OnToggleMapPressed() => Toggle();

        public void CloseIfOpen() => Close(true);

        private void Close(bool animate)
        {
            if (!opened) return;
            opened = false;
            closedFrame = Time.frameCount;
            view?.Hide(animate);
            gameplayMode?.SetPlayerInputBlocked(false);
            Cursor.visible = previousCursor;
            Cursor.lockState = previousLock;
            if (animate) ProjectAudioHooks.Emit(AudioCue.MapClose);
        }

        private void OnModeChanged(GameplayMode _)
        {
            if (!gameplayMode.AllowsGameplay) Close(false);
        }
        private void OnStateChanged(GameState _) => Close(false);
    }
}
