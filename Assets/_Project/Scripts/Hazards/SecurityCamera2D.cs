using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Map;
using EscapeUNIFRANZ.World;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering.Universal;
using System.Linq;
using System.Collections.Generic;
namespace EscapeUNIFRANZ.Hazards
{
    public sealed class SecurityCamera2D : MonoBehaviour, IZoneRuntimeInitializable
    {
        public DetectionSensor2D sensor;
        public Light2D fieldLight;
        public Light2D ledLight;
        public float baseAngle, sweepDegrees=24f, sweepSpeed=0.35f, phase;
        public GameFlagId disabledFlag=GameFlagId.SecurityNodeDisabled;
        public GameFlagId enabledAfterFlag;
        public UnityEvent onAlert=new UnityEvent(), onClear=new UnityEvent();
        public AudioSource alertAudio;
        private GameSessionController session;
        private GameplayModeController mode;
        private bool disabled;
        private float nextMessageAt;
        private float suspendedUntil, rotatedUntil;
        private float remoteRotation;
        public bool notifyNearestRobot;
        public bool animationDrivenSweep;
        private UpperFloorActor cameraActor;
        // Optical centre measured in pixels from the actual 32x32 camera frames.
        private static readonly Vector2[] LensPixels={
            new Vector2(21.5f,11.278f),new Vector2(20.944f,10.944f),new Vector2(20.167f,10.611f),new Vector2(19.2f,10.4f),new Vector2(17.167f,9.833f),
            new Vector2(16.167f,9.833f),new Vector2(15.167f,9.833f),new Vector2(13.167f,10.278f),new Vector2(12.3f,10.8f),new Vector2(11.1f,11.4f),
            new Vector2(10.833f,11.611f),new Vector2(11.1f,11.4f),new Vector2(12.3f,10.8f),new Vector2(13.167f,10.278f),new Vector2(15.167f,9.833f),
            new Vector2(16.167f,9.833f),new Vector2(17.167f,9.833f),new Vector2(19.2f,10.4f),new Vector2(20.167f,10.611f),new Vector2(20.944f,10.944f)};
        private void AlignLens(int frame)
        {
            if(cameraActor==null)cameraActor=GetComponent<UpperFloorActor>();
            if(cameraActor==null||cameraActor.role!=UpperActorRole.Camera||cameraActor.visual==null)return;
            var visual=cameraActor.visual;var sprite=visual.sprite;
            if(sprite==null||sprite.rect.width!=32||sprite.rect.height!=32||cameraActor.frames==null||cameraActor.frames.Length!=28)return;
            Vector2 local=(LensPixels[frame>=20?5:Mathf.Clamp(frame,0,19)]-sprite.pivot)/sprite.pixelsPerUnit;
            if(visual.flipX)local.x=-local.x;if(visual.flipY)local.y=-local.y;
            Vector3 lens=visual.transform.TransformPoint(local);sensor.transform.position=lens;
            if(fieldLight!=null)fieldLight.transform.position=lens;
        }
        public void SetAnimationPose(int frame)
        {
            animationDrivenSweep=true;
            AlignLens(frame);
            float angle=baseAngle+(frame<20?Mathf.Cos(frame*Mathf.PI/10f)*sweepDegrees:0)+(Time.time<rotatedUntil?remoteRotation:0);
            sensor.transform.localRotation=Quaternion.Euler(0,0,angle);
            if(fieldLight!=null)fieldLight.transform.rotation=sensor.transform.rotation;
        }
        private IReadOnlyList<MiniAutoController> robots;
        private float nextReport;
        public static MiniAutoController NearestRobot(IEnumerable<MiniAutoController> units,Vector2 point)=>units.Where(r=>r!=null&&r.CanBeStunned).OrderBy(r=>((Vector2)r.transform.position-point).sqrMagnitude).FirstOrDefault();
        private void Report(Transform target){if(!notifyNearestRobot||target==null||robots==null)return;NearestRobot(robots,target.position)?.RespondToCamera(target);nextReport=Time.time+.3f;}
        private Narrative.WorldHorrorDirector director;
        public string Status => disabled ? "OFF / AISLADA" : Time.time<suspendedUntil ? "SUSPENDIDA "+Mathf.CeilToInt(suspendedUntil-Time.time)+" s" : sensor.HasTarget ? "ALERT / SUBJECT_DETECTED" : "ONLINE / BARRIDO";
        public void DisableTemporarily(float seconds)
        { suspendedUntil=Time.time+Mathf.Clamp(seconds,1f,15f); sensor.enabled=false; sensor.ClearTarget(); Lost(); }
        public void RotateTemporarily(float degrees,float seconds)
        { remoteRotation=degrees; rotatedUntil=Time.time+Mathf.Clamp(seconds,1f,12f); }
        public void ResetLink() { rotatedUntil=0f; remoteRotation=0f; DisableTemporarily(3f); }
        public void Initialize(ZoneRuntimeContext context)
        {
            session=context.Session; mode=context.GameplayMode; director=context.Zone.GetComponentInChildren<Narrative.WorldHorrorDirector>(true);
            robots=context.Zone.GetComponentsInChildren<MiniAutoController>(true);
            if(fieldLight!=null)
            {
                fieldLight.pointLightInnerRadius=0;
                float scale=Mathf.Max(Mathf.Abs(fieldLight.transform.lossyScale.x),Mathf.Abs(fieldLight.transform.lossyScale.y));
                sensor.ConfigureCameraView(transform,fieldLight.pointLightOuterRadius*scale,fieldLight.pointLightOuterAngle);
            }
            sensor.TargetDetected+=Detected; sensor.TargetLost+=Lost; session.State.FlagChanged+=FlagChanged; ApplyState();
        }
        private void Update()
        {
            if (disabled || mode==null || !mode.AllowsMovement) return;
            bool suspended=Time.time<suspendedUntil;
            if (sensor.enabled==suspended) { sensor.enabled=!suspended; Lost(); }
            if (suspended) return;
            if(!animationDrivenSweep){float angle=baseAngle+(Time.time<rotatedUntil ? remoteRotation : 0f)+Mathf.Sin(Time.time*sweepSpeed+phase)*sweepDegrees;sensor.transform.localRotation=Quaternion.Euler(0f,0f,angle);if(fieldLight!=null)fieldLight.transform.localRotation=sensor.transform.localRotation;}
            if(notifyNearestRobot&&sensor.HasTarget&&Time.time>=nextReport)Report(sensor.CurrentTarget);
        }
        private void Detected(Transform _)
        {
            Report(_);
            Narrative.ProjectAudioHooks.EmitAt(Narrative.AudioCue.CameraDetection,transform.position);
            GetComponent<MinimapTrackable2D>()?.Discover();
            if (fieldLight!=null) { fieldLight.color=new Color(1f,0.08f,0.06f); fieldLight.intensity=0.65f; }
            if (ledLight!=null) { ledLight.color=new Color(1f,0.03f,0.02f); ledLight.intensity=0.6f; }
            if (Time.time>=nextMessageAt) { session.ShowMessage("IA: SUJETO DETECTADO."); director?.Alarm(); nextMessageAt=Time.time+18f; }
            onAlert.Invoke();
        }
        private void Lost()
        {
            if (fieldLight!=null) { fieldLight.color=notifyNearestRobot?new Color(1f,.72f,.12f):new Color(0.7f,0.15f,0.12f); fieldLight.intensity=disabled || Time.time<suspendedUntil ? 0f : notifyNearestRobot ? .22f : .13f; }
            if (ledLight!=null){ledLight.intensity=disabled || Time.time<suspendedUntil ? 0f : 0.25f;if(notifyNearestRobot)ledLight.color=Color.green;}
            onClear.Invoke();
        }
        private void FlagChanged(GameFlagId flag) { if (flag==disabledFlag || flag==enabledAfterFlag) ApplyState(); }
        private void ApplyState()
        { disabled=session.State.HasFlag(disabledFlag) || (enabledAfterFlag!=GameFlagId.None && !session.State.HasFlag(enabledAfterFlag)); sensor.enabled=!disabled && Time.time>=suspendedUntil; Lost(); }
        private void OnDestroy()
        {
            if (sensor!=null) { sensor.TargetDetected-=Detected; sensor.TargetLost-=Lost; }
            if (session!=null) session.State.FlagChanged-=FlagChanged;
        }
    }
}
