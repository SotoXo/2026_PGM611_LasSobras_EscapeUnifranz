using EscapeUNIFRANZ.Input;
using EscapeUNIFRANZ.Narrative;
using UnityEngine;

namespace EscapeUNIFRANZ.Player
{
    /// <summary>
    /// Applies normalized player movement through the Rigidbody2D simulation.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerMovement2D : MonoBehaviour
    {
        private const float MovingThresholdSqr = 0.0001f;

        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField, Min(0f)] private float moveSpeed = 4.5f;

        private Rigidbody2D body;
        private Vector2 movementInput;
        private bool movementEnabled = true;
        private Transform cover;

        public bool IsConcealed => cover != null &&
            ((Vector2)(cover.position - transform.position)).sqrMagnitude <= 1.25f * 1.25f;
        public bool IsUsingCover(Transform target) => cover == target && IsConcealed;
        public void SetCover(Transform target) => cover = target;
        [SerializeField] private AudioSource optionalFootsteps;
        [SerializeField] private AudioClip footstepSound;
        [SerializeField] private float stepInterval=0.38f;
        private float stepDistance, exertion, nextBreathAt;
        [SerializeField] private bool tiledSurface;
        private bool kitchenFloor;
        private AudioCue stepCue = AudioCue.FootstepFloor;
        private Vector2 lastPosition;

        public void SetZoneSurface(string zoneId)
        {
            tiledSurface = zoneId == "entrada" || zoneId == "hall" || zoneId == "arca";
            kitchenFloor = zoneId == "piso2";
            stepCue = zoneId switch
            {
                "practica" => AudioCue.FootstepExterior,
                "aula2" or "piso3_aulas" => AudioCue.FootstepWood,
                "piso4_aulas" or "piso5_aulas" => AudioCue.FootstepDust,
                _ => AudioCue.FootstepFloor
            };
            stepDistance = exertion = 0f;
            nextBreathAt = 0f;
        }

        public Vector2 MovementInput => movementInput;
        public bool MovementEnabled => movementEnabled;
        public bool IsMoving =>
            movementEnabled && moveSpeed > 0f && movementInput.sqrMagnitude > MovingThresholdSqr;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            lastPosition = body.position;

            if (inputReader == null)
            {
                Debug.LogError(
                    $"{nameof(PlayerMovement2D)} on '{name}' requires a {nameof(PlayerInputReader)} reference.",
                    this);
            }
        }

        private void Update()
        {
            movementInput = movementEnabled && inputReader != null
                ? NormalizeMovementInput(inputReader.MoveInput)
                : Vector2.zero;
            if (IsMoving) cover = null;
        }

        private void FixedUpdate()
        {
            Vector2 position = body.position;
            float distance = Vector2.Distance(position, lastPosition);
            lastPosition = position;
            body.linearVelocity = movementEnabled ? movementInput * moveSpeed : Vector2.zero;

            bool moved = IsMoving && distance >= .004f &&
                distance <= moveSpeed * Time.fixedDeltaTime * 1.5f;
            float pace = moved ? Mathf.Clamp01(distance / (moveSpeed * Time.fixedDeltaTime)) : 0f;
            exertion = Mathf.MoveTowards(exertion, pace >= .78f ? 1f : 0f,
                Time.fixedDeltaTime * (pace >= .78f ? .16f : .12f));
            if (movementEnabled && exertion > .56f && Time.time >= nextBreathAt)
            {
                ProjectAudioHooks.Emit(AudioCue.Breathing);
                nextBreathAt = Time.time + Mathf.Lerp(2.5f, 1.15f, exertion);
            }

            if (!moved) return;
            stepDistance += distance;
            float stride = Mathf.Max(.18f, moveSpeed * stepInterval * Mathf.Lerp(.64f, .95f, pace));
            if (stepDistance < stride) return;
            stepDistance = 0f;
            bool tile = tiledSurface || (kitchenFloor && position.x < 10f);
            ProjectAudioHooks.EmitStep(tile ? AudioCue.FootstepTile : stepCue, pace);
        }

        private void OnDisable()
        {
            StopImmediately();
        }

        private void OnValidate()
        {
            moveSpeed = Mathf.Max(0f, moveSpeed);
        }

        /// <summary>
        /// Enables or blocks movement. Blocking always stops the body immediately.
        /// </summary>
        public void SetMovementEnabled(bool isEnabled)
        {
            movementEnabled = isEnabled;

            if (!movementEnabled)
            {
                StopImmediately();
            }
        }

        public static Vector2 NormalizeMovementInput(Vector2 input)
        {
            return input.sqrMagnitude > 1f ? input.normalized : input;
        }

        private void StopImmediately()
        {
            movementInput = Vector2.zero;

            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
            }
        }
    }
}
