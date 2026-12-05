using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Interaction;
using EscapeUNIFRANZ.Narrative;
using UnityEngine;
using TMPro;
using UnityEngine.Rendering.Universal;

namespace EscapeUNIFRANZ.World
{
    public sealed class BombBreakableWall : InteractableBehaviour, IZoneRuntimeInitializable
    {
        public SpriteRenderer wallVisual, eyeVisual, chargeVisual;
        public TMP_Text chargeLabel;
        public Sprite[] chargeFrames;
        public float[] chargeSeconds;
        public Sprite[] wallFrames, eyeFrames;
        public float[] wallSeconds, eyeSeconds;
        public GameObject closedGeometry;
        public Transform plantAnchor;
        public float fuseSeconds = 2f;
        public const float EyeDelaySeconds = 3f;
        private ZoneRuntimeContext runtime;
        private bool opened;
        private Light2D screenGlow;
        private int encounterEyeFrame=-1;
        public void SetEncounterEyeFrame(int frame){encounterEyeFrame=frame;RefreshVisuals();}
        public Light2D ScreenGlow=>screenGlow;
        public float BlastAge => fuseSeconds + wallSeconds.Take(4).Sum();
        public bool IsOpen => opened;
        public bool EyeVisible => eyeVisual != null && eyeVisual.enabled;
        public int CurrentEyeFrame {get;private set;}=-1;
        public override bool CanInteract => base.CanInteract && runtime.Session != null && !runtime.Session.State.HackerBombPlanted;
        public override string Prompt => "[E] Colocar bomba";

        public void Initialize(ZoneRuntimeContext context)
        {
            runtime = context; BindSession(context.Session); EnsureScreenGlow(); RefreshVisuals(false);
            if(context.SceneFlow!=null&&context.SceneFlow.PlayerBody!=null)
            {
                var encounter=GetComponent<FrancisConfrontation>();
                if(encounter==null)encounter=gameObject.AddComponent<FrancisConfrontation>();
                encounter.Initialize(context,this);
            }
        }
        protected override void PerformInteraction()
        {
            if (!TryPlant()) BoundSession?.ShowMessage("Necesitas una bomba. Receta: "+GameState.BombRecipeText+".");
        }
        public bool TryPlant()
        {
            if (runtime.Session == null || (runtime.GameplayMode != null && !runtime.GameplayMode.AllowsMovement)
                || !runtime.Session.State.TryPlantHackerBomb()) return false;
            runtime.Session.ShowMessage("Bomba colocada en el muro. Aléjate de la explosión.");
            RefreshVisuals(false); return true;
        }
        private void Update() => RefreshVisuals(true);
        public void RefreshVisuals(bool playSound = false)
        {
            if (runtime.Session == null || wallFrames == null || wallFrames.Length == 0) return;
            var state = runtime.Session.State; float age = state.HackerBombAge;
            bool detonated = state.HackerBombPlanted && age >= BlastAge;
            if (playSound && detonated && !opened) ProjectAudioHooks.EmitAt(AudioCue.DistantImpact, plantAnchor.position);
            opened = detonated; closedGeometry.SetActive(!opened);
            if (chargeVisual != null) chargeVisual.enabled = state.HackerBombPlanted && !opened;
            if(chargeVisual!=null&&chargeFrames!=null&&chargeFrames.Length>0&&chargeSeconds!=null&&chargeSeconds.Length==chargeFrames.Length)
            {
                float cycle=chargeSeconds.Sum();
                if(cycle>0)chargeVisual.sprite=chargeFrames[FrameAt(age%cycle,chargeSeconds)];
            }
            if(chargeLabel!=null){chargeLabel.gameObject.SetActive(state.HackerBombPlanted&&!opened);chargeLabel.text="BOMBA\n"+Mathf.Max(0,BlastAge-age).ToString("F1");}
            wallVisual.sprite = wallFrames[state.HackerBombPlanted ? FrameAt(age - fuseSeconds, wallSeconds) : 0];
            eyeVisual.enabled = opened && age >= BlastAge + EyeDelaySeconds;
            if(screenGlow!=null)screenGlow.enabled=false;
            CurrentEyeFrame=-1;
            if (eyeVisual.enabled)
            {
                CurrentEyeFrame=encounterEyeFrame>=0?Mathf.Clamp(encounterEyeFrame,0,eyeFrames.Length-1):state.FinalServersRed?FrameAt(state.FinalAlertElapsed,eyeSeconds,21,eyeFrames.Length-1):FrameAt(age-BlastAge-EyeDelaySeconds,eyeSeconds,0,Mathf.Min(20,eyeFrames.Length-1));
                eyeVisual.sprite=eyeFrames[CurrentEyeFrame];
            }
        }
        private void EnsureScreenGlow()
        {
            if(eyeVisual==null)return;
            var old=eyeVisual.transform.Find("Luz_Pantallas_Ojo");
            if(old!=null){screenGlow=old.GetComponent<Light2D>();if(screenGlow!=null)screenGlow.enabled=false;}
            var material=Resources.Load<Material>("Presentation/FrancisScreensUnlit");
            if(material!=null)eyeVisual.sharedMaterial=material;
        }
        static int FrameAt(float time, float[] seconds,int start=0,int end=-1)
        {
            int frame = start;if(end<0)end=seconds.Length-1;
            while (frame < end && time >= seconds[frame]) time -= seconds[frame++];
            return frame;
        }
    }
}
