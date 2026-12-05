using System.Collections;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Narrative;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace EscapeUNIFRANZ.World
{
    public enum ElevatorState { Unavailable, Opening, AwaitingPassenger, Closing, Travelling, Arriving, AwaitingExit, Closed }

    public sealed class ElevatorDoorAnimation : MonoBehaviour
    {
        public SpriteRenderer doorRenderer;
        public Sprite[] frames;
        public float[] frameSeconds;
        public Sprite[] closingFrames;
        public float[] closingFrameSeconds;
        public Rect cabinBounds;
        public Vector2 cabinCenter;
        public bool requireBoardingMarker;
        [Min(.02f)] public float boardingMarkerRadius = .12f;
        [Min(0f)] public float boardingDepth = .12f;
        public bool entranceAtTop = true;
        public ElevatorState State { get; private set; }
        public bool Boarded => State == ElevatorState.Travelling;

        private bool armed, available;
        private Coroutine opening;
        private Rigidbody2D assessedPlayer;
        private Collider2D playerFootprint;
        private static GameObject thresholdPrefab;
        private BoxCollider2D threshold;
        private ShadowCaster2D thresholdShadow;
        private int originalOrder;
        private SpriteRenderer passengerRenderer;

        private void Awake()
        {
            if (doorRenderer != null) originalOrder = doorRenderer.sortingOrder;
        }

        private void OnEnable() => SetThreshold(true);

        public void SetAvailable(bool value)
        {
            available = value;
            if (State == ElevatorState.Unavailable && available) State = ElevatorState.Closed;
            else if (State == ElevatorState.Closed && !available) State = ElevatorState.Unavailable;
        }

        public bool RequestOpening(Rigidbody2D passenger)
        {
            if (!BeginOpening(passenger)) return false;
            ProjectAudioHooks.EmitAt(AudioCue.ElevatorCall, cabinBounds.center);
            ProjectAudioHooks.EmitAt(AudioCue.ElevatorOpen, cabinBounds.center);
            opening = StartCoroutine(OpenForBoarding());
            return true;
        }

        private bool BeginOpening(Rigidbody2D passenger)
        {
            if (!available || State != ElevatorState.Closed) return false;
            State = ElevatorState.Opening;
            // Repair can finish with the passenger already inside a previously loaded cabin.
            armed = passenger != null;
            SetThreshold(true);
            return true;
        }

        private IEnumerator OpenForBoarding()
        {
            yield return Play(true);
            SetThreshold(false);
            State = ElevatorState.AwaitingPassenger;
            opening = null;
        }

        public bool IsOccupied(Rigidbody2D actor)
        {
            if (actor == null) return false;
            Bounds footprint = GetFootprint(actor);
            return cabinBounds.Contains(actor.position) ||
                cabinBounds.Overlaps(Rect.MinMaxRect(footprint.min.x, footprint.min.y, footprint.max.x, footprint.max.y));
        }

        public bool ShouldBoard(SceneFlowController flow)
        {
            if (flow == null || flow.PlayerBody == null) return false;
            if (!IsOccupied(flow.PlayerBody))
            {
                armed = true;
                if (State == ElevatorState.AwaitingExit) State = ElevatorState.AwaitingPassenger;
            }
            return armed && available && State == ElevatorState.AwaitingPassenger && !flow.IsTransitioning &&
                flow.ModeController?.AllowsPlayerInput == true &&
                IsDeepInside(cabinBounds, GetFootprint(flow.PlayerBody), boardingDepth, entranceAtTop) &&
                IsAtBoardingPoint(flow.PlayerBody);
        }

        public bool IsAtBoardingPoint(Rigidbody2D player) => player != null &&
            Vector2.Distance(player.position, requireBoardingMarker ? cabinCenter : cabinBounds.center) <=
            (requireBoardingMarker ? boardingMarkerRadius : Mathf.Min(cabinBounds.width,cabinBounds.height)*.2f);

        public static bool IsFullyInside(Rect cabin, Bounds footprint, float margin = .015f) =>
            footprint.min.x >= cabin.xMin + margin && footprint.max.x <= cabin.xMax - margin &&
            footprint.min.y >= cabin.yMin + margin && footprint.max.y <= cabin.yMax - margin;

        public static bool IsDeepInside(Rect cabin, Bounds footprint, float depth, bool entranceAtTop = true) =>
            IsFullyInside(cabin, footprint) && (entranceAtTop
                ? footprint.max.y <= cabin.yMax - Mathf.Max(.015f, depth)
                : footprint.min.y >= cabin.yMin + Mathf.Max(.015f, depth));

        public bool FitsAt(Rigidbody2D player, Vector2 pivot)
        {
            var hull = GetFootprint(player);
            hull.center += (Vector3)(pivot - player.position);
            return IsFullyInside(cabinBounds, hull);
        }

        public Vector2 ArrivalPivot(Rigidbody2D player)
        {
            var hull=GetFootprint(player);
            Vector2 low=cabinBounds.min+Vector2.one*.025f-((Vector2)hull.min-player.position);
            Vector2 high=cabinBounds.max-Vector2.one*.025f-((Vector2)hull.max-player.position);
            if(low.x>high.x||low.y>high.y)return cabinBounds.center-((Vector2)hull.center-player.position);
            Vector2 target=requireBoardingMarker?cabinCenter:cabinBounds.center;
            return new Vector2(Mathf.Clamp(target.x,low.x,high.x),Mathf.Clamp(target.y,low.y,high.y));
        }

        public IEnumerator PrepareTravel(Rigidbody2D player)
        {
            if (!armed || !available || State != ElevatorState.AwaitingPassenger || player == null ||
                !IsDeepInside(cabinBounds, GetFootprint(player), boardingDepth, entranceAtTop) ||
                requireBoardingMarker && !IsAtBoardingPoint(player)) yield break;
            if(requireBoardingMarker)
            {
                if(!FitsAt(player,cabinCenter))yield break;
                player.position=cabinCenter;
                Physics2D.SyncTransforms();
            }
            State = ElevatorState.Closing;
            armed = false;
            player.linearVelocity = Vector2.zero;
            SetThreshold(true);
            ProjectAudioHooks.EmitAt(AudioCue.DoorClose, cabinBounds.center);
            yield return Play(false);
            if (player != null && IsFullyInside(cabinBounds, GetFootprint(player)))
            {
                State = ElevatorState.Travelling;
                ProjectAudioHooks.BeginElevatorTravel(cabinBounds.center);
            }
        }

        public IEnumerator FlickerReadout()
        {
            if (doorRenderer == null || GameOptions.ReduceFlashes) yield break;
            Color color = doorRenderer.color;
            doorRenderer.color = color * new Color(.72f, .72f, .70f, 1f);
            try { yield return new WaitForSecondsRealtime(.13f); }
            finally { if (doorRenderer != null) doorRenderer.color = color; }
        }

        public void BeginArrival()
        {
            StopOpening();
            State = ElevatorState.Arriving;
            ProjectAudioHooks.EndElevatorTravel();
            ProjectAudioHooks.EmitAt(AudioCue.ElevatorArrive, cabinBounds.center);
            armed = false;
            SetThreshold(true);
            Show(0);
        }

        public IEnumerator Arrive()
        {
            ProjectAudioHooks.EmitAt(AudioCue.ElevatorOpen, cabinBounds.center);
            yield return Play(true);
            available = true;
            SetThreshold(false);
            State = ElevatorState.AwaitingExit;
        }

        public void CancelTravel()
        {
            ProjectAudioHooks.EndElevatorTravel();
            StopOpening();
            State = ElevatorState.AwaitingExit;
            armed = false;
            if (frames != null) Show(frames.Length - 1);
            SetThreshold(false);
        }

        private Bounds GetFootprint(Rigidbody2D player)
        {
            if (assessedPlayer != player)
            {
                assessedPlayer = player;
                playerFootprint = player.GetComponent<CapsuleCollider2D>();
                if (playerFootprint == null) playerFootprint = player.GetComponent<Collider2D>();
                passengerRenderer=player.GetComponentInChildren<SpriteRenderer>(true);
            }
            // Arrival clearance uses the solid body. Sprite frames can contain transparent
            // margins larger than a compact cabin and must not cancel a valid trip.
            return playerFootprint != null ? playerFootprint.bounds : new Bounds(player.position, Vector3.zero);
        }

        private void SetThreshold(bool closed)
        {
            if (threshold == null && closed && cabinBounds.width > 0f)
            {
                if (thresholdPrefab == null) thresholdPrefab = Resources.Load<GameObject>("Presentation/ElevatorThreshold");
                var position = new Vector3(cabinBounds.center.x, EntranceY, transform.position.z);
                var barrier = Instantiate(thresholdPrefab, position, Quaternion.identity);
                barrier.name = "Umbral del ascensor";
                barrier.layer = gameObject.layer;
                barrier.transform.localScale = new Vector3(cabinBounds.width + .1f, 1f, 1f);
                barrier.transform.SetParent(transform, true);
                threshold = barrier.GetComponent<BoxCollider2D>();
                thresholdShadow = barrier.GetComponent<ShadowCaster2D>();
            }
            if (threshold != null) threshold.enabled = closed;
            if (thresholdShadow != null) thresholdShadow.enabled = closed;
            if (doorRenderer != null)
            {
                UpdatePassengerDepth();
            }
        }

        private void LateUpdate()=>UpdatePassengerDepth();
        private void UpdatePassengerDepth()
        {
            if(doorRenderer==null)return;
            int order=originalOrder;
            if(passengerRenderer!=null&&assessedPlayer!=null&&IsOccupied(assessedPlayer)&&doorRenderer.sortingLayerID==passengerRenderer.sortingLayerID)
                order=Mathf.Min(order,passengerRenderer.sortingOrder-1);
            if(doorRenderer.sortingOrder!=order)doorRenderer.sortingOrder=order;
        }

        private float EntranceY => entranceAtTop ? cabinBounds.yMax + .05f : cabinBounds.yMin - .05f;

        private IEnumerator Play(bool open)
        {
            if (frames == null || frames.Length == 0 || doorRenderer == null) yield break;
            bool authoredClose=!open&&closingFrames!=null&&closingFrames.Length>0;
            var sequence=authoredClose?closingFrames:frames;
            var timing=authoredClose?closingFrameSeconds:frameSeconds;
            for (int step = 0; step < sequence.Length; step++)
            {
                int index = open||authoredClose ? step : sequence.Length - 1 - step;
                doorRenderer.sprite=sequence[index];
                float seconds = timing != null && index < timing.Length ? timing[index] : .07f;
                yield return new WaitForSecondsRealtime(Mathf.Max(.01f, seconds));
            }
        }

        private void Show(int index)
        {
            if (doorRenderer != null && frames != null && index >= 0 && index < frames.Length)
                doorRenderer.sprite = frames[index];
        }

        private void StopOpening()
        {
            if (opening != null) StopCoroutine(opening);
            opening = null;
        }

        private void OnDisable()
        {
            StopOpening();
            State = ElevatorState.Unavailable;
            armed = available = false;
            SetThreshold(false);
            Show(0);
        }
    }
}
