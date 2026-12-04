using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Interaction;
using EscapeUNIFRANZ.Narrative;
using TMPro;
using UnityEngine;
namespace EscapeUNIFRANZ.World
{
    /// <summary>Demolition charges clear authored debris; proximity mines never activate this barrier.</summary>
    public sealed class ScrapBombBarrier : InteractableBehaviour, IZoneRuntimeInitializable
    {
        public string barrierId="piso5_chatarra";
        public GameObject closedGeometry;
        public SpriteRenderer scrapVisual, explosionVisual, destroyedVisual;
        public bool playsAttachedSequence;
        public TMP_Text chargeLabel;
        public Sprite[] explosionFrames;
        public float[] explosionSeconds;
        public const float DefaultFuseSeconds = 5f;
        public float fuseSeconds=DefaultFuseSeconds;
        public static string FormatCountdown(float seconds)
        { int total = Mathf.CeilToInt(Mathf.Max(0, seconds)); return $"{total / 60:00}:{total % 60:00}"; }
        public float blastRadius=2f;
        public int blastDamage=4;
        private ZoneRuntimeContext runtime;
        public bool IsOpen { get; private set; }
        public override string Prompt=>"[E] Usar bomba en los escombros";
        public override bool CanInteract=>base.CanInteract&&runtime.Session!=null&&!runtime.Session.State.DemolitionBombPlanted(barrierId);
        public void Initialize(ZoneRuntimeContext context)
        {
            runtime=context;BindSession(context.Session);
            // The interaction ray may reach the charge through its own solid debris.
            // Other walls remain outside this hierarchy and still block interaction.
            if(closedGeometry!=null)closedGeometry.transform.SetParent(transform,true);
            if(context.Session!=null&&context.Session.State.DemolitionBombPlanted(barrierId)&&context.Session.State.DemolitionBombAge(barrierId)>=fuseSeconds)
                context.Session.State.TryResolveDemolitionBlast(barrierId);
            RefreshVisuals();
        }
        protected override void PerformInteraction()
        {
            if(!TryPlant())BoundSession?.ShowMessage("Necesitas una BOMBA: "+GameState.BombRecipeText+". Las minas se colocan en el suelo y no destruyen estos escombros.");
        }
        public bool TryPlant()
        {
            if(runtime.Session==null||runtime.GameplayMode!=null&&!runtime.GameplayMode.AllowsMovement||!runtime.Session.State.TryPlantDemolitionBomb(barrierId))return false;
            runtime.Session.ShowMessage("Bomba colocada. Detonación en " + FormatCountdown(fuseSeconds) + ". Aléjate: la explosión quita 4 corazones.");RefreshVisuals();return true;
        }
        private void Update()=>RefreshVisuals(true);
        public void RefreshVisuals(bool playSound=false)
        {
            if(runtime.Session==null)return;
            var state=runtime.Session.State;bool planted=state.DemolitionBombPlanted(barrierId);float age=state.DemolitionBombAge(barrierId);
            bool exploded=planted&&age>=fuseSeconds;
            if(exploded&&state.TryResolveDemolitionBlast(barrierId))
            {
                if(playSound)ProjectAudioHooks.EmitAt(AudioCue.DistantImpact,transform.position);
                var player=runtime.SceneFlow!=null?runtime.SceneFlow.PlayerBody:null;
                if(player!=null&&Vector2.Distance(player.position,transform.position)<=blastRadius)
                    runtime.Session.RequestExplosionDamage(blastDamage,"La explosión de la bomba te alcanzó.");
            }
            IsOpen=exploded;
            if(closedGeometry!=null)closedGeometry.SetActive(!IsOpen);
            if(scrapVisual!=null)scrapVisual.enabled=playsAttachedSequence?!planted:!IsOpen;
            if(chargeLabel!=null){chargeLabel.gameObject.SetActive(planted&&!IsOpen);chargeLabel.text="BOMBA\n"+FormatCountdown(fuseSeconds-age);}
            if(explosionVisual!=null)
            {
                int frame=0;float time=age-fuseSeconds;
                if(playsAttachedSequence)
                {
                    float armingDuration=0;
                    for(int i=0;i<4&&i<explosionSeconds.Length;i++)armingDuration+=explosionSeconds[i];
                    time=exploded?armingDuration+age-fuseSeconds:(armingDuration>0?age%armingDuration:0);
                }
                while(explosionSeconds!=null&&frame<explosionSeconds.Length&&time>=explosionSeconds[frame])time-=explosionSeconds[frame++];
                explosionVisual.enabled=(playsAttachedSequence?planted:exploded)&&explosionFrames!=null&&frame<explosionFrames.Length;
                if(explosionVisual.enabled)explosionVisual.sprite=explosionFrames[frame];
                if(destroyedVisual!=null)destroyedVisual.enabled=exploded&&frame>=explosionFrames.Length;
            }
        }
    }
}
