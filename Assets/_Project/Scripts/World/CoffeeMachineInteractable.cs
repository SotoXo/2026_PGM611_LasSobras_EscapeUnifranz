using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Interaction;
using EscapeUNIFRANZ.Narrative;
using UnityEngine;
namespace EscapeUNIFRANZ.World
{
    public sealed class CoffeeMachineInteractable : InteractableBehaviour, IZoneRuntimeInitializable, IScanStateProvider
    {
        public string stationId;
        public ItemData coffee;
        public SpriteRenderer visual;
        public Sprite[] frames;
        public float[] durations;
        private ZoneRuntimeContext runtime;
        private bool resetting;
        private float resetClock;
        public float PreparationSeconds => durations.Skip(1).Take(9).Sum();
        public int Remaining=>BoundSession!=null?BoundSession.State.CoffeeRemaining(stationId):GameState.CoffeeCapacity;
        public bool Ready => BoundSession != null && BoundSession.State.IsCoffeeServing(stationId) && BoundSession.State.CoffeeElapsed(stationId) >= PreparationSeconds;
        public override bool CanInteract => base.CanInteract && BoundSession != null && Remaining>0 && !resetting && (!BoundSession.State.IsCoffeeServing(stationId) || Ready);
        public override string Prompt => Remaining==0?"Cafetera agotada (2 / 2)":Ready ? "[E] Recoger café (+1 vida al beber)" : "[E] Servir café ("+Remaining+" / 2)";
        public string ScanStateText => Remaining==0?"[CAFETERA AGOTADA]":Ready ? "[CAFÉ LISTO]" : "[CAFETERA · "+Remaining+" / 2]";
        public void Initialize(ZoneRuntimeContext context)
        { runtime=context; BindSession(context.Session); ItemData.RegisterItem(coffee); resetting=false; RefreshVisual(); }
        protected override void PerformInteraction()
        {
            if(Ready)
            {
                if(!BoundSession.State.TryCollectCoffee(stationId,PreparationSeconds))return;
                resetting=true;resetClock=0;ProjectAudioHooks.Emit(AudioCue.Pickup);
                BoundSession.GetComponent<NarrativeController>()?.NotifyPickup("coffee");
                BoundSession.ShowMessage("Café recogido. Bébelo desde el inventario para recuperar una vida.");
            }
            else if(BoundSession.State.TryStartCoffee(stationId))ProjectAudioHooks.EmitAt(AudioCue.VendingDispense,transform.position);
            RefreshVisual();
        }
        private void Update()
        {
            if(runtime.GameplayMode!=null&&!runtime.GameplayMode.AllowsMovement)return;
            AdvanceAnimation(Time.deltaTime);
        }
        public void AdvanceAnimation(float seconds)
        {
            if(resetting){resetClock+=Mathf.Max(0,seconds);if(resetClock>=durations.Skip(11).Sum())resetting=false;}
            RefreshVisual();
        }
        public void RefreshVisual()
        {
            if(visual==null||frames==null||frames.Length!=14||BoundSession==null)return;
            int frame=resetting?FrameAt(resetClock,11,13):Ready?10:BoundSession.State.IsCoffeeServing(stationId)?FrameAt(BoundSession.State.CoffeeElapsed(stationId),1,9):0;
            visual.sprite=frames[frame];
            visual.color=Remaining==0&&!resetting?Color.gray:Color.white;
        }
        private int FrameAt(float elapsed,int start,int end)
        {while(start<end&&elapsed>=durations[start])elapsed-=durations[start++];return start;}
    }
}
