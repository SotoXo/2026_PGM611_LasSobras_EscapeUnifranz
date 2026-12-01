using UnityEngine;

namespace EscapeUNIFRANZ.Narrative
{
    /// <summary>Audio timeline driven by the intro controller's unscaled shot clock.</summary>
    public static class IntroAudioTrack
    {
        private readonly struct Marker
        {
            public readonly float Time;
            public readonly AudioCue Cue;

            public Marker(float time, AudioCue cue)
            {
                Time = time;
                Cue = cue;
            }
        }

        private static readonly Marker[][] Shots =
        {
            new[] { new Marker(.55f, AudioCue.Fluorescent), new Marker(.62f, AudioCue.DistantImpact) },
            new[] { new Marker(.12f, AudioCue.ComputerBoot), new Marker(.31f, AudioCue.TerminalBoot),
                new Marker(.73f, AudioCue.ElectronicInterference) },
            new[] { new Marker(.14f, AudioCue.FrancisBroadcast), new Marker(.62f, AudioCue.TerrorInterference) },
            new[] { new Marker(.25f, AudioCue.Flicker), new Marker(.42f, AudioCue.Blackout),
                new Marker(.52f, AudioCue.RedAlarm) },
            new[] { new Marker(.13f, AudioCue.RobotRestart), new Marker(.29f, AudioCue.RobotChase),
                new Marker(.56f, AudioCue.DoorClose), new Marker(.76f, AudioCue.MetallicNoise) },
            new[] { new Marker(.21f, AudioCue.TerrorInterference), new Marker(.76f, AudioCue.TerminalError) }
        };

        private static bool active, animated;
        private static int shot, nextMarker;

        public static void Begin()
        {
            active = animated = true;
            shot = -1;
            nextMarker = 0;
            ProjectAudioHooks.BeginCinematic();
        }

        public static void Render(int shotIndex, float normalizedTime)
        {
            if (!active || !animated || (uint)shotIndex >= Shots.Length) return;
            if (shot != shotIndex)
            {
                shot = shotIndex;
                nextMarker = 0;
            }
            var markers = Shots[shotIndex];
            while (nextMarker < markers.Length && markers[nextMarker].Time <= normalizedTime)
            {
                var marker = markers[nextMarker++];
                // A skipped or hitch-delayed beat must not arrive over a later image.
                if (normalizedTime - marker.Time < .21f) ProjectAudioHooks.CinematicCue(marker.Cue);
            }

            ProjectAudioHooks.CinematicIntensity(Mathf.Clamp01((shotIndex + normalizedTime) / Shots.Length));
        }

        internal static void LegacyPanel(int index)
        {
            if (animated) return;
            if (!active)
            {
                active = true;
                ProjectAudioHooks.BeginCinematic();
            }

            ProjectAudioHooks.CinematicIntensity(Mathf.Clamp01(index * .43f));
            ProjectAudioHooks.CinematicCue(index switch
            {
                0 => AudioCue.ElectricalHum,
                1 => AudioCue.Blackout,
                _ => AudioCue.FrancisBroadcast
            });
        }

        public static void End()
        {
            if (!active) return;
            active = animated = false;
            ProjectAudioHooks.EndCinematic();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => active = animated = false;
    }
}
