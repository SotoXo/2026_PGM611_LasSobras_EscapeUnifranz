using System;
using System.Collections.Generic;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.World;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace EscapeUNIFRANZ.Narrative
{
    public enum AudioCue
    {
        ElectricalHum, HVAC, BuildingAmbience, ElectronicInterference, MetalCreak,
        FootstepFloor, FootstepTile, Interaction, Pickup, Breathing,
        Fluorescent, Flicker, Blackout, Electricity,
        DoorLock, DoorUnlock, DoorOpen, DoorClose, ElectronicDoor,
        RobotServo, RobotWheels, RobotPatrol, RobotDetection, RobotAlert, RobotChase, RobotOff, RobotRestart,
        CameraMotor, CameraFeed, CameraDetection, CameraSignalLost,
        CableConnect, CableError, PuzzleSolved, Button, Switch, TerminalBoot, TerminalError,
        DistantImpact, MetallicNoise, TerrorInterference, RedAlarm, Stinger,
        MusicMenu, MusicExplore, MusicTension, MusicChase, MusicCore,
        InventoryOpen, InventoryClose, MapOpen, MapClose, FlashlightOn, FlashlightOff, ObjectUsed, ObjectError, Checkpoint,
        ElectricBuzz, LightRestore, TutorialNotification,
        CanThrow, CanImpact, FrancisBroadcast, FrancisFarewell,
        MenuFocus, PaperOpen, TerminalOpen, MusicDiscovery, MusicVictory, MusicDefeat, AttackImpact,
        ElevatorOpen, ElevatorTravel, ElevatorArrive, VendingDispense, AmbienceFloor0, AmbienceFloor1, AmbienceFloor2,
        AmbienceFloor3, AmbienceFloor4, AmbienceLab, AmbienceCore, AmbienceExterior,
        MenuCancel, MenuOpen, MenuStart, OptionChange, MapSelect, ObjectiveUpdate, ObjectiveComplete,
        CanPickupFull, CanPickupEmpty, CanWall, CanRobot, RobotStun, RobotDamage, RobotDestroyed,
        KeyPickup, CardPickup, MissionPickup, RobotMotor, Heartbeat, DeathImpact, PuzzleStart,
        ElevatorCall, ElevatorSelect, ElevatorConfirm, ElevatorDenied, ElevatorUnlocked, ComputerBoot, RobotCollision,
        FootstepWood, FootstepDust, FootstepExterior, AmbientDrip, AmbientDuct, AmbientRattle, CanSpillSound, AmbienceMenu
    }

    [Serializable]
    public sealed class AudioCueBinding
    {
        public AudioCue cue;
        public AudioClip clip;
        public AudioClip[] variations;
        [Range(0f, 1f)] public float volume = 0.7f;
    }

    [DefaultExecutionOrder(-300)]
    public sealed class ProjectAudioHooks : MonoBehaviour
    {
        private const float WorldRange = 12f;
        private const float MotorRange = 9f;
        private const int MotorLimit = 3;

        // Keep the existing scene bindings and AudioMixer serialization intact.
        public AudioCueBinding[] bindings = Array.Empty<AudioCueBinding>();
        public AudioSource effects, ambience, music;
        public AudioMixer mixer;
        public AudioMixerGroup musicBus, ambienceBus, sfxBus, uiBus, voicesBus;

        private sealed class Voice
        {
            public AudioSource Source;
            public bool Spatial, Cinematic, Paused, Critical;
            public Vector2 Position;
            public float Gain;
        }

        private sealed class Motor
        {
            public AudioSource Source;
            public MiniAutoController Cart;
            public float Pitch, TargetGain;
        }

        private static ProjectAudioHooks instance;
        private readonly System.Random variation = new System.Random();
        private readonly Dictionary<AudioCue, AudioCueBinding> catalog = new();
        private readonly float[] nextCueTime = new float[Enum.GetValues(typeof(AudioCue)).Length];
        private readonly int[] lastVariation = new int[Enum.GetValues(typeof(AudioCue)).Length];
        private int distantEventIndex;
        private readonly Voice[] worldVoices = new Voice[8];
        private readonly Voice[] interfaceVoices = new Voice[3];
        private readonly Motor[] motors = new Motor[MotorLimit];
        private readonly MiniAutoController[] nearest = new MiniAutoController[MotorLimit];
        private readonly float[] nearestDistances = new float[MotorLimit];
        private readonly AudioSource[] beds = new AudioSource[3];
        private static readonly AudioCue[] BedCues = { AudioCue.ElectricalHum, AudioCue.HVAC, AudioCue.BuildingAmbience };

        private AudioSource fadingMusic, floor, fadingFloor, danger, chaseDanger, motorTravel, machinery;
        private Vector2? machineryPosition;
        private AudioCue? sceneMusic;
        private AudioCue alertCue, floorCue, sceneFloorCue;
        private float alertUntil, discoveryUntil, floorGain, musicGain, duck = 1f;
        private float nextSample, nextDistant, tension, tensionTarget, nextBeat;
        private Vector3 bedGains, sceneBedGains;
        private ZoneContext zone;
        private int zoneSceneHandle;
        private Rigidbody2D player;
        private GameplayModeController mode;
        private GameState state;
        private string objectiveId;
        private bool objectiveComplete;
        private bool leaving, cinematic, outcome, menuAtmosphere;
        private bool interfacePaused;
        private Camera fallbackCamera;

        private void OnEnable() => Register();

        private void Register()
        {
            if (instance != null && instance != this) return;
            instance = this;
            catalog.Clear();
            Array.Fill(lastVariation, -1);
            foreach (var binding in bindings) AddBinding(binding);
            var overrides = Resources.Load<HorrorAudioCatalog>("Audio/HorrorAudioCatalog");
            if (overrides != null)
                foreach (var binding in overrides.bindings) AddBinding(binding);

            if (music != null) Configure(music, musicBus, 40);
            if (effects != null) Configure(effects, sfxBus, 100);
            if (ambience != null) Configure(ambience, ambienceBus, 170);
            SceneManager.sceneUnloaded += SceneUnloaded;
        }

        private void AddBinding(AudioCueBinding binding)
        {
            if (binding != null && binding.clip != null) catalog[binding.cue] = binding;
        }

        private void Start()
        {
            if (instance == null) Register();
            if (instance == this) GameOptions.BindMixer(mixer);
        }

        private void OnDisable()
        {
            if (instance != this) return;
            SceneManager.sceneUnloaded -= SceneUnloaded;
            BindState(null);
            StopWorld();
            Stop(interfaceVoices, false);
            music?.Stop();
            fadingMusic?.Stop();
            floor?.Stop();
            fadingFloor?.Stop();
            foreach (var bed in beds) bed?.Stop();
            motorTravel?.Stop();
            danger?.Stop();
            chaseDanger?.Stop();
            instance = null;
        }

        public static void EnterZone(ZoneContext context, Rigidbody2D listener, GameplayModeController gameplayMode,
            GameState gameState)
        {
            if (instance == null) return;
            var audio = instance;
            audio.StopWorld();
            audio.zone = context;
            audio.machineryPosition = null;
            audio.zoneSceneHandle = context.gameObject.scene.handle;
            audio.player = listener;
            audio.mode = gameplayMode;
            audio.BindState(gameState);
            audio.leaving = audio.outcome = audio.menuAtmosphere = false;
            audio.nextDistant = Time.time + audio.Range(5f, 10f);
            audio.distantEventIndex = 0;

            var (track, atmosphere, gains) = context.ZoneId switch
            {
                "practica" => (AudioCue.MusicExplore, AudioCue.AmbienceExterior, new Vector3(.28f, .17f, .48f)),
                "entrada" => (AudioCue.MusicExplore, AudioCue.AmbienceFloor0, new Vector3(.72f, .13f, .34f)),
                "hall" or "arca" => (AudioCue.MusicExplore, AudioCue.AmbienceFloor0, new Vector3(.61f, .45f, .31f)),
                "piso2" or "aula2" => (AudioCue.MusicExplore, AudioCue.AmbienceFloor1, new Vector3(.23f, .65f, .38f)),
                "lab_software" => (AudioCue.MusicExplore, AudioCue.AmbienceLab, new Vector3(.65f, .77f, .18f)),
                "piso4_aulas" => (AudioCue.MusicExplore, AudioCue.AmbienceFloor3, new Vector3(.18f, .39f, .49f)),
                "piso5_aulas" => (AudioCue.MusicExplore, AudioCue.AmbienceFloor4, new Vector3(.44f, .21f, .36f)),
                "nucleo_ia" => (AudioCue.MusicCore, AudioCue.AmbienceCore, new Vector3(.82f, .48f, .29f)),
                _ => (AudioCue.MusicExplore, AudioCue.AmbienceFloor2, new Vector3(.67f, .38f, .39f))
            };
            SetSceneMusic(track, true, gains);
            audio.sceneFloorCue = atmosphere;
            audio.sceneBedGains = gains;
            audio.SetFloor(atmosphere);
        }

        internal static void SetMachineryPosition(Vector2 position)
        {
            if (instance != null) instance.machineryPosition = position;
        }

        public static void SetSceneMusic(AudioCue cue, bool withAmbience = false, Vector3? ambienceGains = null)
        {
            if (instance == null) return;
            var audio = instance;
            audio.sceneMusic = cue;
            audio.alertUntil = audio.discoveryUntil = 0f;
            audio.menuAtmosphere = cue == AudioCue.MusicMenu;
            audio.leaving = false;
            audio.SelectMusic(cue);
            audio.bedGains = audio.menuAtmosphere ? new Vector3(.58f, 0f, .38f) :
                withAmbience ? ambienceGains ?? Vector3.one : Vector3.zero;
            if (audio.menuAtmosphere)
            {
                audio.nextDistant = Time.unscaledTime + audio.Range(2.8f, 4.5f);
                audio.distantEventIndex = 0;
                audio.SetFloor(AudioCue.AmbienceMenu);
            }
        }

        public static void AlertMusic(AudioCue cue, float seconds)
        {
            if (instance == null || instance.zone == null || instance.outcome || instance.leaving) return;
            var audio = instance;
            if (cue == AudioCue.MusicDiscovery)
            {
                if (audio.alertUntil > Time.time || audio.sceneMusic == AudioCue.MusicCore) return;
                audio.discoveryUntil = Time.time + seconds;
                audio.SelectMusic(cue);
                return;
            }
            if (audio.alertUntil > Time.time && ThreatLevel(cue) < ThreatLevel(audio.alertCue)) return;
            if (audio.discoveryUntil > Time.time && audio.sceneMusic.HasValue)
            {
                audio.discoveryUntil = 0f;
                audio.SelectMusic(audio.sceneMusic.Value);
            }
            audio.alertCue = cue;
            audio.alertUntil = Mathf.Max(audio.alertUntil, Time.time + seconds);

        }

        private static float ThreatLevel(AudioCue cue) => cue switch
        {
            AudioCue.MusicChase => 1f,
            AudioCue.MusicTension => .52f,
            _ => 0f
        };

        public static void RestoreSceneMusic()
        {
            if (instance == null) return;
            var audio = instance;
            audio.outcome = audio.leaving = false;
            audio.alertUntil = 0f;
            if (audio.sceneMusic.HasValue) audio.SelectMusic(audio.sceneMusic.Value);
            if (audio.zone != null)
            {
                audio.bedGains = audio.sceneBedGains;
                audio.SetFloor(audio.sceneFloorCue);
            }
        }

        public static void PlayOutcome(AudioCue cue)
        {
            if (instance == null) return;
            var audio = instance;
            audio.outcome = true;
            audio.leaving = audio.menuAtmosphere = false;
            audio.alertUntil = audio.discoveryUntil = 0f;
            audio.StopWorld();
            audio.StopTravel();
            audio.bedGains = Vector3.zero;
            audio.floorGain = 0f;
            audio.SelectMusic(cue);
            if (cue == AudioCue.MusicDefeat) audio.PlayOne(AudioCue.DeathImpact, null, false, 1f, 1f);
        }

        public static void FadeForExit()
        {
            if (instance == null) return;
            instance.leaving = true;
            instance.menuAtmosphere = false;
            instance.musicGain = instance.floorGain = 0f;
            instance.bedGains = Vector3.zero;
            instance.StopWorld();
            instance.StopTravel();
        }

        public static void Emit(AudioCue cue) => instance?.PlayOne(cue, null, false, 1f, 1f);
        public static void EmitAt(AudioCue cue, Vector2 position) => instance?.PlayOne(cue, position, false, 1f, 1f);
        public static void EmitStep(AudioCue cue, float speed) =>
            instance?.PlayOne(cue, null, false, Mathf.Lerp(.8f, 1.04f, speed), Mathf.Lerp(.93f, 1.08f, speed));

        public static void EmitPickup(string itemId) => Emit(itemId switch
        {
            "soda" => AudioCue.CanPickupFull,
            "empty_can" => AudioCue.CanPickupEmpty,
            _ when itemId != null && itemId.IndexOf("card", StringComparison.OrdinalIgnoreCase) >= 0 => AudioCue.CardPickup,
            _ when itemId != null && (itemId.IndexOf("key", StringComparison.OrdinalIgnoreCase) >= 0 ||
                itemId.IndexOf("llave", StringComparison.OrdinalIgnoreCase) >= 0) => AudioCue.KeyPickup,
            _ => AudioCue.MissionPickup
        });

        public static void BeginElevatorTravel(Vector2 position)
        {
            if (instance == null || !instance.catalog.TryGetValue(AudioCue.ElevatorTravel, out var binding)) return;
            var audio = instance;
            audio.motorTravel ??= audio.CreateSource(audio.sfxBus, 48);
            audio.motorTravel.transform.position = position;
            StartLoop(audio.motorTravel, binding.clip, binding.volume);
        }

        public static void EndElevatorTravel() => instance?.StopTravel();

        private void StopTravel() => motorTravel?.Stop();

        internal static void BeginCinematic()
        {
            if (instance == null) return;
            var audio = instance;
            audio.cinematic = true;
            audio.leaving = audio.outcome = audio.menuAtmosphere = false;
            audio.StopWorld();
            audio.musicGain = 0f;
            audio.SetFloor(AudioCue.AmbienceExterior);
            audio.bedGains = new Vector3(.32f, 0f, .12f);
        }

        internal static void CinematicCue(AudioCue cue)
        {
            if (instance != null && instance.cinematic) instance.PlayOne(cue, null, true, 1f, 1f);
        }

        internal static void CinematicIntensity(float intensity)
        {
            if (instance == null || !instance.cinematic) return;
            var audio = instance;
            audio.bedGains = new Vector3(.26f + .53f * intensity, .1f, .14f + .56f * intensity);
        }

        internal static void EndCinematic()
        {
            if (instance == null || !instance.cinematic) return;
            instance.cinematic = false;
            instance.bedGains = Vector3.zero;
            instance.floorGain = 0f;
            Stop(instance.worldVoices, true);
        }

        private void BindState(GameState next)
        {
            if (state == next) return;
            if (state != null) state.ObjectiveChanged -= ObjectiveChanged;
            state = next;
            if (state == null) return;
            objectiveId = state.CurrentObjectiveId;
            objectiveComplete = state.CurrentObjectiveTotal > 0 && state.CurrentObjectiveProgress >= state.CurrentObjectiveTotal;
            state.ObjectiveChanged += ObjectiveChanged;
        }

        private void ObjectiveChanged()
        {
            bool complete = state.CurrentObjectiveTotal > 0 && state.CurrentObjectiveProgress >= state.CurrentObjectiveTotal;
            bool changed = objectiveId != state.CurrentObjectiveId;
            if (mode != null && (mode.AllowsGameplay || mode.CurrentMode == GameplayMode.Puzzle))
            {
                if (complete && (!objectiveComplete || changed)) Emit(AudioCue.ObjectiveComplete);
                else if (changed) Emit(AudioCue.ObjectiveUpdate);
            }
            objectiveId = state.CurrentObjectiveId;
            objectiveComplete = complete;
        }

        private void SceneUnloaded(Scene scene)
        {
            if (zoneSceneHandle == 0 || scene.handle != zoneSceneHandle) return;
            zoneSceneHandle = 0;
            zone = null;
            machineryPosition = null;
            alertUntil = discoveryUntil = 0f;
            bedGains = Vector3.zero;
            floorGain = 0f;
            StopWorld();
        }

        private void SelectMusic(AudioCue cue)
        {
            if (!catalog.TryGetValue(cue, out var binding)) return;
            musicGain = binding.volume;
            if (music != null && music.clip == binding.clip && music.isPlaying) return;
            music ??= CreateSource(musicBus, 40);
            fadingMusic ??= CreateSource(musicBus, 42);
            (music, fadingMusic) = (fadingMusic, music);
            if (music.clip != binding.clip || !music.isPlaying) StartLoop(music, binding.clip, 0f);
        }

        private void SetFloor(AudioCue cue)
        {
            if (!catalog.TryGetValue(cue, out var binding)) return;
            floorGain = binding.volume;
            if (floor != null && floorCue == cue && floor.isPlaying) return;
            floorCue = cue;
            floor ??= CreateSource(ambienceBus, 148);
            fadingFloor ??= CreateSource(ambienceBus, 153);
            (floor, fadingFloor) = (fadingFloor, floor);
            if (floor.clip != binding.clip || !floor.isPlaying) StartLoop(floor, binding.clip, 0f);
        }

        private void PlayOne(AudioCue cue, Vector2? location, bool scoped, float gain, float pitch)
        {
            if (!isActiveAndEnabled || !catalog.TryGetValue(cue, out var entry)) return;
            bool ui = IsInterface(cue);
            bool transition = cue is AudioCue.ElevatorArrive or AudioCue.ElevatorOpen or AudioCue.DoorClose
                or AudioCue.DoorOpen or AudioCue.DoorUnlock;
            if (!ui && !scoped && cue != AudioCue.DeathImpact && (leaving || outcome || !transition && IsInterfacePause())) return;
            if (location.HasValue && SpatialGain(location.Value, WorldRange) < .04f) return;

            float now = Time.unscaledTime;
            int index = (int)cue;
            if (now < nextCueTime[index]) return;
            bool critical = scoped || cue is AudioCue.AttackImpact or AudioCue.DeathImpact or
                AudioCue.FrancisBroadcast or AudioCue.FrancisFarewell or AudioCue.Blackout or AudioCue.ElevatorArrive;
            var bank = ui ? interfaceVoices : worldVoices;
            int slot = FindSlot(bank, critical);
            if (slot < 0) return;
            nextCueTime[index] = now + (cue is AudioCue.Flicker or AudioCue.TerrorInterference ? .42f : cue == AudioCue.OptionChange ? .18f : .09f);

            var group = ui ? uiBus : cue switch
            {
                AudioCue.FrancisBroadcast or AudioCue.FrancisFarewell => voicesBus,
                AudioCue.AmbientDrip or AudioCue.AmbientDuct or AudioCue.AmbientRattle or AudioCue.DistantImpact => ambienceBus,
                _ => sfxBus
            };
            var voice = bank[slot] ??= new Voice { Source = CreateSource(group, ui ? 45 : 100) };
            var source = voice.Source;
            source.Stop();
            source.outputAudioMixerGroup = group;
            source.priority = critical ? 32 : ui ? 45 : location.HasValue ? 112 : 85;
            voice.Cinematic = scoped;
            voice.Paused = false;
            voice.Critical = critical;
            voice.Spatial = location.HasValue;
            voice.Position = location.GetValueOrDefault();
            voice.Gain = entry.volume * gain;
            source.loop = false;
            source.pitch = pitch * Range(.94f, 1.06f);
            source.clip = ChooseClip(entry);
            UpdatePosition(voice);
            source.Play();
        }

        private AudioClip ChooseClip(AudioCueBinding entry)
        {
            if (entry.variations == null || entry.variations.Length == 0) return entry.clip;
            int previous = lastVariation[(int)entry.cue];
            int index = variation.Next(entry.variations.Length + (previous < 0 ? 1 : 0));
            if (previous >= 0 && index >= previous) index++;
            lastVariation[(int)entry.cue] = index;
            return index == 0 ? entry.clip : entry.variations[index - 1] ?? entry.clip;
        }

        private static int FindSlot(Voice[] bank, bool critical)
        {
            int replacement = -1;
            for (int i = 0; i < bank.Length; i++)
            {
                var voice = bank[i];
                if (voice == null || (!voice.Paused && !voice.Source.isPlaying)) return i;
                if (!voice.Critical && (replacement < 0 || voice.Source.volume < bank[replacement].Source.volume))
                    replacement = i;
            }
            return critical ? replacement : -1;
        }

        private static bool IsInterface(AudioCue cue) => cue is AudioCue.MenuFocus or AudioCue.MenuCancel or
            AudioCue.MenuOpen or AudioCue.MenuStart or AudioCue.OptionChange or AudioCue.Button or
            AudioCue.MapOpen or AudioCue.MapClose or AudioCue.MapSelect or AudioCue.InventoryOpen or
            AudioCue.InventoryClose or AudioCue.PaperOpen or AudioCue.TerminalOpen or AudioCue.TutorialNotification or
            AudioCue.ObjectiveUpdate or AudioCue.ObjectiveComplete or AudioCue.ElevatorSelect or AudioCue.ElevatorConfirm
            or AudioCue.ElevatorDenied or AudioCue.PuzzleStart;

        private bool IsInterfacePause() => !cinematic && (mode?.CurrentMode is GameplayMode.Pause or
            GameplayMode.Map or GameplayMode.Inventory || (zone != null && mode?.CurrentMode == GameplayMode.Presentation));

        private Vector2 ListenerPosition
        {
            get
            {
                if (player != null) return player.position;
                if (fallbackCamera == null) fallbackCamera = Camera.main;
                return fallbackCamera != null ? (Vector2)fallbackCamera.transform.position : Vector2.zero;
            }
        }

        private float SpatialGain(Vector2 position, float range) =>
            1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.1f, range, Vector2.Distance(position, ListenerPosition)));

        private void UpdatePosition(Voice voice)
        {
            var source = voice.Source;
            source.panStereo = voice.Spatial ? Mathf.Clamp((voice.Position.x - ListenerPosition.x) / 8f, -.66f, .66f) : 0f;
            source.volume = voice.Gain * (voice.Spatial ? SpatialGain(voice.Position, WorldRange) : 1f);
            if (voice.Spatial) source.transform.position = voice.Position;
        }

        private void Update()
        {
            if (instance != this) return;
            bool paused = IsInterfacePause();
            if (paused != interfacePaused)
            {
                interfacePaused = paused;
                foreach (var voice in worldVoices)
                {
                    if (voice == null || voice.Cinematic) continue;
                    if (paused && voice.Source.isPlaying) { voice.Source.Pause(); voice.Paused = true; }
                    else if (!paused && voice.Paused) { voice.Source.UnPause(); voice.Paused = false; }
                }
            }

            if (discoveryUntil > 0f && Time.time >= discoveryUntil)
            {
                discoveryUntil = 0f;
                if (!outcome && !leaving && sceneMusic.HasValue) SelectMusic(sceneMusic.Value);
            }
            if (motorTravel != null && motorTravel.isPlaying && mode != null && mode.AllowsGameplay)
                StopTravel();

            float dt = Time.unscaledDeltaTime;
            duck = Mathf.MoveTowards(duck, paused ? .37f : motorTravel != null && motorTravel.isPlaying ? .42f : 1f, dt * 1.9f);
            Fade(music, musicGain * duck, dt * .85f, true);
            Fade(fadingMusic, 0f, dt * .85f, true);
            Fade(floor, floorGain * duck * (1f - .25f * tension), dt * .32f, true);
            Fade(fadingFloor, 0f, dt * .32f, true);
            for (int i = 0; i < beds.Length; i++) UpdateBed(i, dt);
            UpdateDanger(dt, paused);
            foreach (var motor in motors)
                if (motor != null) Fade(motor.Source, motor.TargetGain, dt * .95f, true);

            if (Time.unscaledTime >= nextSample)
            {
                nextSample = Time.unscaledTime + .12f;
                foreach (var voice in worldVoices)
                    if (voice != null && voice.Spatial && voice.Source.isPlaying) UpdatePosition(voice);
                SampleCarts(!paused && !leaving && !outcome && mode != null && mode.AllowsMovement);
                UpdateMachinery();
            }
            UpdateDistant();
        }

        private void UpdateMachinery()
        {
            float gain = machineryPosition.HasValue && !outcome && !leaving &&
                state?.HasFlag(GameFlagId.FrancisShutdownPhaseComplete) != true
                ? .16f * duck * SpatialGain(machineryPosition.Value, 7f) : 0f;
            if (gain < .015f || !catalog.TryGetValue(AudioCue.HVAC, out var binding))
            {
                if (machinery != null && machinery.isPlaying) machinery.Stop();
                return;
            }
            Vector2 position = machineryPosition.Value;
            machinery ??= CreateSource(ambienceBus, 168);
            if (!machinery.isPlaying)
            {
                StartLoop(machinery, binding.clip, 0f);
                machinery.time = Range(0f, binding.clip.length * .9f);
            }
            machinery.transform.position = position;
            machinery.panStereo = Mathf.Clamp((position.x - ListenerPosition.x) / 8f, -.56f, .56f);
            machinery.volume = Mathf.Lerp(machinery.volume, gain, .42f);
        }

        private void UpdateBed(int index, float dt)
        {
            if (!catalog.TryGetValue(BedCues[index], out var binding)) return;
            float gain = bedGains[index] * binding.volume * duck;
            if (gain > 0f)
            {
                beds[index] ??= index == 0 && ambience != null ? ambience : CreateSource(ambienceBus, 173 + index);
                if (!beds[index].isPlaying) StartLoop(beds[index], binding.clip, 0f);
            }
            Fade(beds[index], gain, dt * .26f, true);
        }

        private void UpdateDanger(float dt, bool paused)
        {
            float target = paused || leaving || outcome || cinematic || zone == null ? 0f : tensionTarget;
            tension = Mathf.MoveTowards(tension, target, dt * (target > tension ? .64f : .22f));
            float chase = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.59f, 1f, tension));
            UpdateDangerLayer(ref danger, AudioCue.MusicTension, tension * (1f - .7f * chase) * .18f * duck, dt);
            UpdateDangerLayer(ref chaseDanger, AudioCue.MusicChase, chase * .16f * duck, dt);
            if (target < .38f || tension < .3f || Time.time < nextBeat) return;
            nextBeat = Time.time + Mathf.Lerp(1.5f, .59f, tension);
            PlayOne(AudioCue.Heartbeat, null, false, tension, 1f);
        }

        private void UpdateDangerLayer(ref AudioSource source, AudioCue cue, float gain, float dt)
        {
            if (gain > .005f && catalog.TryGetValue(cue, out var binding))
            {
                source ??= CreateSource(musicBus, 62);
                if (!source.isPlaying) StartLoop(source, binding.clip, 0f);
            }
            Fade(source, gain > .005f ? gain : 0f, dt * .21f, true);
        }

        private void SampleCarts(bool active)
        {
            Array.Clear(nearest, 0, nearest.Length);
            float risk = 0f;
            if (active)
            {
                if (alertUntil > Time.time) risk = ThreatLevel(alertCue);
                if (state?.Lives == 1) risk = Mathf.Max(risk, .78f);
                else if (state?.Lives == 2) risk = Mathf.Max(risk, .34f);
                if (zone != null)
                {
                    Vector2 listener = ListenerPosition;
                    var carts = zone.Robots;
                    for (int index = 0; index < carts.Count; index++)
                    {
                        var cart = carts[index];
                        if (cart == null || !cart.isActiveAndEnabled) continue;
                        if (cart.State is MobileThreatState.Alert or MobileThreatState.Chase)
                            risk = Mathf.Max(risk, cart.State == MobileThreatState.Chase ? 1f : .56f);
                        if (!cart.HasAudibleMotor) continue;
                        float distance = ((Vector2)cart.transform.position - listener).sqrMagnitude;
                        if (distance >= MotorRange * MotorRange) continue;
                        for (int i = 0; i < nearest.Length; i++)
                        {
                            if (nearest[i] != null && distance >= nearestDistances[i]) continue;
                            (nearest[i], cart) = (cart, nearest[i]);
                            (nearestDistances[i], distance) = (distance, nearestDistances[i]);
                            if (cart == null) break;
                        }
                    }
                }
            }
            tensionTarget = risk;
            if (!catalog.TryGetValue(AudioCue.RobotMotor, out var binding)) return;
            foreach (var motor in motors)
                if (motor != null && (motor.Cart == null || Array.IndexOf(nearest, motor.Cart) < 0))
                {
                    motor.TargetGain = 0f;
                    motor.Cart = null;
                }

            foreach (var cart in nearest)
            {
                if (cart == null) continue;
                var motor = GetMotor(cart, binding.clip);
                bool chase = cart.State == MobileThreatState.Chase;
                var position = (Vector2)cart.transform.position;
                motor.Source.transform.position = position;
                motor.Source.panStereo = Mathf.Clamp((position.x - ListenerPosition.x) / 10f, -.52f, .52f);
                motor.Source.pitch = motor.Pitch * (chase ? 1.2f : 1f) * (cart.HasWornMotor ? .91f : 1f);
                motor.TargetGain = binding.volume * SpatialGain(position, MotorRange) * (chase ? 1f : .7f);
            }
        }

        private Motor GetMotor(MiniAutoController cart, AudioClip clip)
        {
            int free = -1;
            for (int i = 0; i < motors.Length; i++)
            {
                if (motors[i]?.Cart == cart) return motors[i];
                if (free < 0 && motors[i]?.Cart == null) free = i;
            }
            var motor = motors[free] ??= new Motor { Source = CreateSource(sfxBus, 126) };
            motor.Cart = cart;
            motor.Pitch = .87f + Mathf.Abs(cart.GetInstanceID() % 21) * .013f;
            motor.TargetGain = 0f;
            StartLoop(motor.Source, clip, 0f);
            motor.Source.time = Range(0f, clip.length * .9f);
            return motor;
        }

        private void UpdateDistant()
        {
            if (leaving || outcome || cinematic) return;
            if (menuAtmosphere)
            {
                if (Time.unscaledTime < nextDistant) return;
                nextDistant = Time.unscaledTime + Range(7f, 13f);
                var cue = (distantEventIndex++ % 3) switch
                {
                    0 => AudioCue.AmbientDuct,
                    1 => AudioCue.DistantImpact,
                    _ => AudioCue.ElectronicInterference
                };
                Vector2 offset = new Vector2(variation.NextDouble() < .5f ? -3.6f : 3.6f, 0f);
                PlayOne(cue, ListenerPosition + offset, false, .85f, .9f);
                return;
            }

            if (zone == null || mode?.CurrentMode != GameplayMode.Explore || Time.time < nextDistant || tension >= .43f)
                return;
            nextDistant = Time.time + Range(9f, 19f);
            int index = distantEventIndex++ % 4;
            var accent = index switch
            {
                0 => floorCue == AudioCue.AmbienceExterior ? AudioCue.AmbientDuct : AudioCue.DistantImpact,
                1 => floorCue == AudioCue.AmbienceLab || floorCue == AudioCue.AmbienceCore
                    ? AudioCue.ElectronicInterference : AudioCue.AmbientRattle,
                2 => AudioCue.AmbientDrip,
                _ => floorCue == AudioCue.AmbienceFloor0 ? AudioCue.MetalCreak : AudioCue.AmbientDuct
            };
            Vector2 displacement = new Vector2(variation.NextDouble() < .5f ? -4.9f : 4.9f, 2.3f);
            PlayOne(accent, ListenerPosition + displacement, false, .82f, .9f);
        }

        private void StopWorld()
        {
            Stop(worldVoices, false);
            foreach (var motor in motors)
                if (motor != null) { motor.Source.Stop(); motor.Cart = null; motor.TargetGain = 0f; }
            machinery?.Stop();
            tensionTarget = tension = 0f;
            danger?.Stop();
            chaseDanger?.Stop();
        }

        private float Range(float start, float end) => Mathf.Lerp(start, end, (float)variation.NextDouble());

        private static void Stop(Voice[] bank, bool cinematicOnly)
        {
            foreach (var voice in bank)
                if (voice != null && (!cinematicOnly || voice.Cinematic))
                {
                    voice.Source.Stop();
                    voice.Paused = false;
                }
        }

        private AudioSource CreateSource(AudioMixerGroup group, int priority)
        {
            var child = new GameObject("Voz de audio");
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            Configure(source, group, priority);
            return source;
        }

        private static void Configure(AudioSource source, AudioMixerGroup group, int priority)
        {
            source.playOnAwake = false;
            source.outputAudioMixerGroup = group;
            source.priority = priority;
            source.spatialBlend = 0f; // Posición, estéreo y caída calculados en el plano XY.
            source.dopplerLevel = 0f;
        }

        private static void Fade(AudioSource source, float target, float step, bool stopAtZero = false)
        {
            if (source == null) return;
            source.volume = Mathf.MoveTowards(source.volume, target, step);
            if (stopAtZero && target <= 0f && source.volume <= 0f && source.isPlaying) source.Stop();
        }

        private static void StartLoop(AudioSource source, AudioClip clip, float volume)
        {
            source.Stop();
            source.clip = clip;
            source.loop = true;
            source.volume = volume;
            source.Play();
        }
    }
}
