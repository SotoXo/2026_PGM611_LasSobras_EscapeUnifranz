using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Encounters;
using EscapeUNIFRANZ.Player;
using System.Collections.Generic;
using UnityEngine.Rendering.Universal;
using EscapeUNIFRANZ.World;
using EscapeUNIFRANZ.Narrative;
using UnityEngine;
using System.Linq;
namespace EscapeUNIFRANZ.Hazards
{
    public enum MobileThreatState { Idle, Patrol, Suspicious, Alert, Chase, Search, Return, Disabled }
    public sealed class MiniAutoController : MonoBehaviour, IZoneRuntimeInitializable, IEncounterResettable
    {
        [SerializeField] private PatrolMover2D mover;
        [SerializeField] private DetectionSensor2D sensor;
        [SerializeField, Min(0f)] private float chaseSpeed=3.5f;
        [SerializeField, Min(0f)] private float chaseSeconds=1.5f;
        public AudioSource optionalAudio;
        public AudioClip alertSound;
        public ThreatFeedback2D feedback;
        [Header("Mini-auto art")]
        [SerializeField] private SpriteRenderer carVisual;
        [SerializeField] private Texture2D movementArt;
        [SerializeField] private Texture2D verticalArt;
        [SerializeField] private Texture2D impactArt;
        public DirectionalMiniAutoArt directionalArt;
        private float directionalArtTime;
        private bool HasCarArt => directionalArt != null || spriteSet != null;
        [SerializeField] private MiniAutoWear wear;
        private GameplayModeController mode;
        private float transitionAt;
        private Transform visibleTarget;
        private Vector2 lastSeen;
        private bool operational=true;
        private float disabledUntil;
        private float distractionUntil;
        private bool investigatingCan;
        private Vector2 canLanding;
        private float canSearchSeconds;
        private float startupUntil;
        private EscapeUNIFRANZ.UI.EntranceTutorialController tutorial;
        private static readonly HashSet<MiniAutoController> activeCarts = new HashSet<MiniAutoController>();
        private readonly List<Renderer> renderers = new List<Renderer>();
        private Behaviour[] visualEffects;
        private SpriteRenderer[] bodyVisuals;
        private readonly Dictionary<SpriteRenderer,float> bodyAlpha = new Dictionary<SpriteRenderer,float>();
        public const float DarkBodyOpacity = .3f;
        private bool beamVisible = true;
        private float visibleUntil = float.NegativeInfinity;
        internal const float FlashlightMemorySeconds = 1.5f;
        private MiniAutoSpriteSet spriteSet;
        private float movementTime;
        private bool factoryMotion;
        private Vector2 factoryFacing;
        public void SetFactoryMotion(Vector2 direction,bool active)
        {factoryMotion=active;if(direction.sqrMagnitude>.001f)factoryFacing=direction.normalized;}
        private float impactTime = -1f;
        internal bool HasAudibleMotor => operational && !destroyedByHits && mover != null && mover.IsMoving;
        internal bool HasWornMotor => wear == MiniAutoWear.Heavy;
        [SerializeField, Min(0.1f)] private float reactionSeconds = 0.65f;
        [SerializeField, Min(1f)] private float maxChaseSeconds = 9f;
        [SerializeField, Min(0)] private int maxHits;
        private float chaseUntil, nextDistractionAt;
        private bool operationalBeforeSuspend;
        private bool followingVisibleTarget;
        private bool cameraPursuit;
        private Vector2 cameraPosition;
        private Transform cameraTarget;
        private int hitsRemaining;
        private bool destroyedByHits;
        private float nextHitAt;
        public int HitsRemaining => hitsRemaining;
        public void ReceiveMineHit(){if(destroyedByHits)return;hitsRemaining=0;destroyedByHits=true;disabledUntil=0;PlayAudio(AudioCue.RobotDestroyed);SetOperational(false);gameObject.SetActive(false);}
        public void RespondToCamera(Transform target)
        {
            if(target==null||!CanBeStunned||(State==MobileThreatState.Chase&&!cameraPursuit&&visibleTarget!=null))return;
            cameraTarget=target;cameraPosition=lastSeen=target.position;cameraPursuit=true;investigatingCan=false;
            sensor.enabled=true;sensor.InvestigatingNoise=false;State=MobileThreatState.Chase;Contact(true);
            mover.Investigate(cameraPosition,chaseSpeed,target);feedback?.Show(ThreatVisualState.Attack);
        }
        public bool CanBeStunned => operational && !destroyedByHits && startupUntil <= 0f && isActiveAndEnabled;
        public bool ReceiveCanHit()
        {
            if (maxHits <= 0 || destroyedByHits || (!operational && disabledUntil <= 0f) || Time.time < nextHitAt) return false;
            nextHitAt = Time.time + .6f;
            hitsRemaining = Mathf.Max(0, hitsRemaining - 1);
            PlayAudio(hitsRemaining == 0 ? AudioCue.RobotDestroyed : AudioCue.RobotDamage);
            wear = hitsRemaining <= 1 ? MiniAutoWear.Heavy : MiniAutoWear.Light;
            if (hitsRemaining == 0)
            {
                destroyedByHits = true;
                disabledUntil = 0f;
                SetOperational(false);
                impactTime = 0f;
                gameObject.SetActive(false);
            }
            else SuspendFor(3f);
            return true;
        }

        private void Awake()
        {
            hitsRemaining = maxHits;
            if (carVisual != null && directionalArt == null)
                spriteSet = MiniAutoSpriteSet.Create(movementArt, verticalArt, impactArt);

            bodyVisuals = GetComponentsInChildren<SpriteRenderer>(true)
                .Where(renderer => renderer.enabled || (HasCarArt && renderer == carVisual))
                .ToArray();
            foreach(var body in bodyVisuals)if(!bodyAlpha.ContainsKey(body))bodyAlpha.Add(body,body.color.a);
            GetComponentsInChildren(true, renderers);
            visualEffects = GetComponentsInChildren<Light2D>(true).Cast<Behaviour>()
                .Concat(GetComponentsInChildren<ShadowCaster2D>(true))
                .Concat(GetComponentsInChildren<Canvas>(true))
                .Where(effect => effect.enabled)
                .ToArray();
            SetBeamVisibility(false);
            RenderCar(false);
        }

        private void OnEnable() => activeCarts.Add(this);

        private void OnDisable()
        {
            activeCarts.Remove(this);
            visibleUntil = float.NegativeInfinity;
            SetBeamVisibility(false);
        }

        internal static void UpdateFlashlightVisibility(PlayerVisionController vision)
        {
            bool beamActive = vision != null && vision.FlashlightActive;
            foreach (var cart in activeCarts)
            {
                if (vision == null)
                {
                    cart.visibleUntil = float.NegativeInfinity;
                    cart.SetBeamVisibility(false);
                    continue;
                }

                // Test the visible body, away from the feet pivot. The sprite itself can change every frame.
                Vector2 point = cart.carVisual != null && cart.carVisual.sprite != null
                    ? cart.carVisual.bounds.center
                    : cart.transform.position;
                cart.UpdateBeamMemory(beamActive && vision.RevealsCart(point, cart.transform), Time.time);
            }
        }

        internal void UpdateBeamMemory(bool illuminated, float now)
        {
            if (illuminated) visibleUntil = now + FlashlightMemorySeconds;
            SetBeamVisibility(illuminated || now < visibleUntil);
        }

        internal void RegisterVisual(Renderer renderer)
        {
            if (renderer == null) return;
            if (!renderers.Contains(renderer)) renderers.Add(renderer);
            renderer.forceRenderingOff = !beamVisible;
        }

        private void SetBeamVisibility(bool visible)
        {
            beamVisible = visible;
            foreach (var renderer in renderers)
                if (renderer != null && !(renderer is SpriteRenderer sprite && bodyAlpha.ContainsKey(sprite))) renderer.forceRenderingOff = !visible;
            ApplyBodyOpacity();
            if(visualEffects==null)return;
            foreach (var effect in visualEffects)
                if (effect != null) effect.enabled = visible;
        }
        private void ApplyBodyOpacity()
        {
            foreach(var pair in bodyAlpha)
            {
                if(pair.Key==null)continue;
                var color=pair.Key.color;color.a=pair.Value*(beamVisible?1f:DarkBodyOpacity);pair.Key.color=color;
                // forceRenderingOff belongs to scene/stair hiding; never clear it for a faint body.
            }
        }

        public MobileThreatState State { get; private set; }=MobileThreatState.Patrol;
        public string ReadableState => State==MobileThreatState.Disabled ? "DESACTIVADO / DISABLED" : State==MobileThreatState.Chase ? "PERSIGUIENDO" : State==MobileThreatState.Alert || State==MobileThreatState.Suspicious ? "TE VIO / AVISO" : State==MobileThreatState.Search ? "BUSCANDO" : State==MobileThreatState.Return ? "VOLVIENDO" : "PATRULLA";
        public void Initialize(ZoneRuntimeContext context)
        {
            mode=context.GameplayMode;
            tutorial=context.Session.GetComponent<EscapeUNIFRANZ.UI.EntranceTutorialController>();
            Contact(false);
            if (sensor!=null) { sensor.TargetDetected+=Detected; sensor.TargetLost+=Lost; }
        }
        public void SetOperational(bool value,bool hide=false,float startupSeconds=0f)
        {
            cameraPursuit=false;cameraTarget=null;
            investigatingCan=false;
            if (sensor != null) sensor.InvestigatingNoise=false;
            impactTime = -1f;
            if (!hide && operational != value && !destroyedByHits) PlayAudio(value ? AudioCue.RobotRestart :
                disabledUntil > 0f ? AudioCue.RobotStun : AudioCue.RobotOff);
            operational=value; State=value ? MobileThreatState.Patrol : MobileThreatState.Disabled;
            startupUntil=value && startupSeconds>0 ? Time.time+startupSeconds : 0;
            mover.enabled=value; sensor.enabled=value;
            Contact(false);
            if (bodyVisuals!=null) foreach(var renderer in bodyVisuals) if (renderer!=null) renderer.enabled=!hide;
            if (feedback!=null) { if (feedback.marker!=null) feedback.marker.gameObject.SetActive(!hide); feedback.Show(value ? ThreatVisualState.Patrol : ThreatVisualState.Disabled); }
            GetComponent<Rigidbody2D>().linearVelocity=Vector2.zero;
            if (!value) { visibleTarget=null; mover.ResumePatrol(); sensor.ClearTarget(); }
            if(value && startupSeconds>0) { State=MobileThreatState.Idle; mover.enabled=false; sensor.enabled=false; feedback?.Show(ThreatVisualState.Alert); }
        }
        private void Contact(bool value) { foreach(var contact in GetComponentsInChildren<HazardContact2D>(true)) contact.SetContactAllowed(value); }
        private void PlayAudio(AudioCue cue) => ProjectAudioHooks.EmitAt(cue, transform.position);
        public void PlayImpact() { impactTime=0f; RenderCar(false); }
        public void SuspendFor(float seconds)
        {
            bool wasOperational = operational;
            if (disabledUntil<=0f) operationalBeforeSuspend=operational;
            disabledUntil = Mathf.Max(disabledUntil,Time.time + Mathf.Max(1f, seconds));
            SetOperational(false);
            if (wasOperational && HasCarArt)
                impactTime = 0f;
        }

        private void LateUpdate()
        {
            ApplyBodyOpacity();
            if (!HasCarArt || mode == null || !mode.AllowsMovement)
                return;
            directionalArtTime += Time.deltaTime;

            bool moving = factoryMotion || mover != null && mover.isActiveAndEnabled && mover.IsMoving;
            if (!moving)
                movementTime = 0f;
            RenderCar(moving);
            if (moving)
                movementTime = Mathf.Repeat(movementTime + Time.deltaTime, MiniAutoSpriteSet.CycleSeconds);

            if (impactTime >= 0f)
            {
                impactTime += Time.deltaTime;
                if (impactTime >= MiniAutoSpriteSet.CycleSeconds)
                    impactTime = -1f;
            }
        }

        private void RenderCar(bool moving)
        {
            if (!HasCarArt || carVisual == null)
                return;

            Vector2 facing = factoryMotion ? factoryFacing : mover != null ? mover.Facing : Vector2.down;
            if (directionalArt != null)
            {
                carVisual.sprite = directionalArt.Frame(facing, wear, moving, State, directionalArtTime, impactTime >= 0);
                carVisual.flipX = false;
                return;
            }
            carVisual.sprite = spriteSet.Frame(facing, wear, moving, movementTime, impactTime, out bool flipX);
            carVisual.flipX = flipX;
        }
        public void DistractAt(Vector2 point,float seconds)
        {
            if (!operational || startupUntil > 0f || (sensor != null && sensor.TargetIlluminatesSensor)) return;
            cameraPursuit=false;cameraTarget=null;
            sensor.ClearTarget(); sensor.enabled=true; sensor.InvestigatingNoise=true;
            investigatingCan=true; canLanding=point; canSearchSeconds=Mathf.Max(1f,seconds);
            distractionUntil=0f; visibleTarget=null; lastSeen=point; State=MobileThreatState.Search; transitionAt=float.PositiveInfinity;
            Contact(false); mover.Investigate(point,1.4f); feedback?.Show(ThreatVisualState.Alert);
        }
        private void Update()
        {
            if (mode==null || !mode.AllowsMovement) return;
            if(startupUntil>0) { if(Time.time<startupUntil) return; startupUntil=0; SetOperational(true); }
            if (!operational) { if (disabledUntil>0f && Time.time>=disabledUntil) { disabledUntil=0f; SetOperational(true); } return; }
            if(cameraPursuit)
            {
                if(sensor.HasTarget&&sensor.IsTargetVisible){cameraPursuit=false;visibleTarget=cameraTarget;cameraTarget=null;State=MobileThreatState.Chase;FollowTarget();}
                else {if(Vector2.Distance(transform.position,cameraPosition)>.25f)return;cameraPursuit=false;cameraTarget=null;State=MobileThreatState.Search;Contact(false);transitionAt=Time.time+chaseSeconds;}
            }
            if (investigatingCan)
            {
                if (Vector2.Distance(transform.position,canLanding) > .4f) return;
                investigatingCan=false; sensor.InvestigatingNoise=false;
                transitionAt=Time.time+canSearchSeconds;
            }
            if (distractionUntil>0f && Time.time>=distractionUntil) { distractionUntil=0f; sensor.enabled=true; }
            if (sensor.transform!=mover.transform && mover.Facing.sqrMagnitude>0f)
                sensor.transform.localRotation=Quaternion.Euler(0f,0f,Vector2.SignedAngle(Vector2.up,mover.Facing));
            if (visibleTarget!=null && sensor.IsTargetVisible) lastSeen=visibleTarget.position;
            if (State==MobileThreatState.Chase && visibleTarget!=null)
            {
                if (sensor.HasTarget)
                {
                    if (followingVisibleTarget != sensor.IsTargetVisible) FollowTarget();
                    return;
                }
                sensor.ClearTarget();
                sensor.enabled = false;
                distractionUntil = Time.time + chaseSeconds;
            }
            if (Time.time<transitionAt) return;
            if (State==MobileThreatState.Suspicious && visibleTarget!=null)
            { State=MobileThreatState.Alert; transitionAt=Time.time+reactionSeconds; feedback?.Show(ThreatVisualState.Alert); EscapeUNIFRANZ.Narrative.ProjectAudioHooks.EmitAt(EscapeUNIFRANZ.Narrative.AudioCue.RobotAlert, transform.position); }
            else if (State==MobileThreatState.Alert && visibleTarget!=null)
            {
                State = MobileThreatState.Chase;
                chaseUntil = Time.time + maxChaseSeconds;
                Contact(true);
                feedback?.Show(ThreatVisualState.Attack);
                EscapeUNIFRANZ.Narrative.ProjectAudioHooks.EmitAt(EscapeUNIFRANZ.Narrative.AudioCue.RobotChase, transform.position);
                EscapeUNIFRANZ.Narrative.ProjectAudioHooks.AlertMusic(EscapeUNIFRANZ.Narrative.AudioCue.MusicChase, 6f);
                FollowTarget();
            }
            else if (State==MobileThreatState.Search)
            { State=MobileThreatState.Return; Contact(false); feedback?.Show(ThreatVisualState.Patrol); mover.ResumePatrol(); transitionAt=Time.time+0.5f; }
            else if (State==MobileThreatState.Return) State=MobileThreatState.Patrol;
        }
        private void FollowTarget()
        {
            followingVisibleTarget = sensor.IsTargetVisible;
            if (followingVisibleTarget) mover.SetChaseTarget(visibleTarget, chaseSpeed);
            else mover.Investigate(lastSeen, chaseSpeed,visibleTarget);
        }
        private void Detected(Transform target)
        { if(cameraPursuit){cameraPursuit=false;cameraTarget=null;visibleTarget=target;lastSeen=target.position;State=MobileThreatState.Chase;Contact(true);FollowTarget();return;} investigatingCan=false; sensor.InvestigatingNoise=false; distractionUntil=0f; tutorial?.Offer(EscapeUNIFRANZ.UI.TutorialAction.AvoidThreat); visibleTarget=target; lastSeen=target.position; State=MobileThreatState.Suspicious; transitionAt=Time.time+0.25f; Contact(false); feedback?.Show(ThreatVisualState.Alert); mover.Investigate(lastSeen,0f); }
        private void Lost()
        {
            if(cameraPursuit){visibleTarget=null;return;}
            visibleTarget=null; if (!operational) return;
            tutorial?.Complete(EscapeUNIFRANZ.UI.TutorialAction.AvoidThreat);
            State=MobileThreatState.Search; Contact(false); feedback?.Show(ThreatVisualState.Patrol); transitionAt=Time.time+chaseSeconds; mover.Investigate(lastSeen,chaseSpeed*0.5f);
        }
        public void ResetEncounter()
        {
            if (destroyedByHits)
            {
                destroyedByHits = false;
                gameObject.SetActive(true);
                SetOperational(true);
            }
            else if (disabledUntil > 0f)
            {
                SetOperational(operationalBeforeSuspend);
            }
            hitsRemaining = maxHits;
            nextHitAt = 0f;
            if (maxHits > 0) wear = MiniAutoWear.Healthy;
            impactTime = -1f;
            movementTime = 0f;
            directionalArtTime = 0f;
            visibleTarget = null;
            followingVisibleTarget = false;
            cameraPursuit=false;cameraTarget=null;
            investigatingCan=false; sensor.InvestigatingNoise=false;
            distractionUntil = disabledUntil = startupUntil = nextDistractionAt = chaseUntil = 0f;
            if (mover != null) mover.enabled = operational;
            sensor?.ClearTarget();
            if (sensor != null) sensor.enabled = operational && startupUntil <= 0f;
            mover?.ResetEncounter();
            State = operational ? MobileThreatState.Patrol : MobileThreatState.Disabled;
            transitionAt = 0f;
            Contact(false);
            feedback?.Show(operational ? ThreatVisualState.Patrol : ThreatVisualState.Disabled);
        }
        private void OnDestroy()
        {
            if (sensor!=null) { sensor.TargetDetected-=Detected; sensor.TargetLost-=Lost; }
            spriteSet?.Dispose();
        }
    }
}
