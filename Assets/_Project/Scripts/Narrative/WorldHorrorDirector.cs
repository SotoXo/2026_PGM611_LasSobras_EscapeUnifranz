using System.Collections;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Encounters;
using EscapeUNIFRANZ.World;
using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace EscapeUNIFRANZ.Narrative
{
    public sealed class WorldHorrorDirector : MonoBehaviour, IZoneRuntimeInitializable
    {
        public RobotDogEncounterController alarmDog;
        public Light2D[] powerLights, alarmLights;
        public ZoneExitInteractable[] alarmDoors;
        public GameFlagId localPowerFlag;
        public RoomLightingController[] revealRooms=new RoomLightingController[0],alarmRooms=new RoomLightingController[0];
        public AudioSource optionalAudio;
        public AudioClip powerSound, alarmSound;
        public AudioSource ambientAudio;
        public AudioClip electricalBuzz;
        private GameSessionController session;
        private ScreenGlitchController glitch;
        private float alarmUntil;
        private Color[] originalColors;
        private float[] originalIntensity;
        private bool sequenceRunning;
        private bool controlsEntrancePower;
        private GameplayModeController mode;
        public void Initialize(ZoneRuntimeContext context)
        {
            session=context.Session; mode=context.GameplayMode; glitch=session.GetComponentInChildren<ScreenGlitchController>(true);
            if ((context.Zone.ZoneId=="piso3" || context.Zone.ZoneId=="nucleo_ia") && session.State.DiscoverWorldItem("event","corruption_enter_"+context.Zone.ZoneId)) StartCoroutine(ArrivalPulse());
            originalColors=new Color[alarmLights.Length]; originalIntensity=new float[alarmLights.Length];
            for(int i=0;i<alarmLights.Length;i++) if (alarmLights[i]!=null) { originalColors[i]=alarmLights[i].color; originalIntensity[i]=alarmLights[i].intensity; }
            session.State.FlagChanged+=Changed;
            if (localPowerFlag!=GameFlagId.None) foreach(var light in powerLights) if (light!=null)
                SetPower(light,session.State.HasFlag(localPowerFlag) ? 0.42f : 0f);
            controlsEntrancePower = context.Zone.ZoneId == "entrada";
            if (controlsEntrancePower)
            {
                if (session.State.HasFlag(GameFlagId.PowerEntranceRestored))
                {
                    StartEntrancePowerSequence();
                }
                else
                {
                    foreach (var lamp in powerLights)
                        if (lamp != null) SetPower(lamp, 0f);
                }
            }
        }
        private void Changed(GameFlagId flag)
        {
            if (flag == GameFlagId.PowerEntranceRestored && controlsEntrancePower) StartEntrancePowerSequence();
            else if (flag==localPowerFlag && localPowerFlag!=GameFlagId.None) StartCoroutine(RestoreSector());
            else if (flag == GameFlagId.FrancisNetworkPhaseComplete)
            {
                glitch?.Pulse();
                foreach (var room in alarmRooms) if (room != null) room.EmergencyFor(4f);
            }
            else if (flag == GameFlagId.FrancisHardwarePhaseComplete || flag == GameFlagId.FrancisShutdownPhaseComplete)
            {
                foreach (var room in alarmRooms) if (room != null) room.BeginRestorationReading();
            }
            else if (flag == GameFlagId.FrancisEncounterStarted || flag == GameFlagId.TechnologyNetworkRestored)
                glitch?.Pulse();
        }
        private IEnumerator ArrivalPulse()
        {
            while (mode != null && !mode.AllowsMovement) yield return null;
            yield return new WaitForSeconds(0.8f);
            glitch?.Pulse();
            ProjectAudioHooks.Emit(AudioCue.FrancisBroadcast);
            session.ShowMessage("FRANCIS: Reconozco esa voz. Por favor, acércate.");
        }
        private IEnumerator RestoreSector()
        {
            ProjectAudioHooks.EmitAt(AudioCue.Electricity, transform.position);
            foreach(var light in powerLights) if (light!=null) { SetPower(light,0.42f); yield return new WaitForSeconds(0.25f); }
            glitch?.Pulse(); session.ShowMessage("ENERGÍA OK / RED OK. Los actuadores necesitan validación física.");
        }
        private void StartEntrancePowerSequence()
        {
            if (!sequenceRunning && !session.State.HasFlag(GameFlagId.FirstThreatActivated))
                StartCoroutine(PowerSequence());
        }

        private IEnumerator PowerSequence()
        {
            sequenceRunning=true;
            while(mode!=null && !mode.AllowsMovement || System.Array.Exists(revealRooms,r=>r!=null && r.isActiveAndEnabled && !r.Initialized)) yield return null;
            ProjectAudioHooks.Emit(AudioCue.Electricity);
            foreach(var room in revealRooms) if(room!=null && room.isActiveAndEnabled) room.BeginRestorationReading();
            foreach(var light in powerLights) if (light!=null) { SetPower(light,0.42f); yield return new WaitForSeconds(0.25f); }
            session.ShowMessage("La terminal tiene energía. El edificio sigue a oscuras.");
            if(System.Array.Exists(revealRooms,r=>r!=null && r.isActiveAndEnabled))
            { while(System.Array.Exists(revealRooms,r=>r!=null && r.isActiveAndEnabled && r.SequenceRunning)) yield return null; }
            else yield return new WaitForSeconds(1f);
            glitch?.Pulse(); session.ShowMessage("FRANCIS: Actividad humana detectada. Permanece donde estás.");
            // Existing saves, cameras, CCTV and the reader share this progression flag.
            session.State.SetFlag(GameFlagId.FirstThreatActivated);
            Alarm(false);
            sequenceRunning = false;
        }
        public void Alarm(bool activateDog=true)
        {
            if (session==null) return;
            alarmUntil=Time.time+5f; glitch?.Pulse(true);
            foreach(var room in alarmRooms) if(room!=null) room.EmergencyFor(5f);
            ProjectAudioHooks.Emit(AudioCue.RedAlarm); ProjectAudioHooks.AlertMusic(AudioCue.MusicTension, 5f);
            foreach(var door in alarmDoors) if (door!=null) door.LockForAlarm(5f);
            if (activateDog && alarmDog!=null) alarmDog.ActivateFromAlarm();
            for(int i=0;i<alarmLights.Length;i++) if (alarmLights[i]!=null)
            { alarmLights[i].GetComponent<GroupLampFlicker2D>()?.SetOverride(true,0.55f); alarmLights[i].color=new Color(1f,0.08f,0.04f); alarmLights[i].intensity=0.55f; }
        }
        private void Update()
        {
            if (alarmUntil<=0f || Time.time<alarmUntil) return;
            alarmUntil=0f;
            for(int i=0;i<alarmLights.Length;i++) if (alarmLights[i]!=null)
            { alarmLights[i].GetComponent<GroupLampFlicker2D>()?.SetOverride(false); alarmLights[i].color=originalColors[i]; alarmLights[i].intensity=originalIntensity[i]; }
        }
        private void OnDestroy() { if (session!=null) session.State.FlagChanged-=Changed; }
        private static void SetPower(Light2D light,float level) { light.GetComponent<GroupLampFlicker2D>()?.SetExternalPower(level); light.intensity=level; }
        public void InspectCorruptedMonitor(SpriteRenderer monitor,string eventId)
        {
            if(session==null || !session.State.DiscoverWorldItem("event",eventId)) return;
            glitch?.Pulse(false,true); session.ShowMessage("ERROR — ERROR — TE VEO. El monitor pierde la señal.");
            session.GetComponentInChildren<EscapeUNIFRANZ.Player.PlayerVisionController>(true)?.InterfereFor(.2f);
            if(monitor!=null) monitor.color=new Color(.12f,.15f,.17f);
        }
    }
}
