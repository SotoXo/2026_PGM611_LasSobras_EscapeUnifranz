using EscapeUNIFRANZ.Core;
using UnityEngine;

namespace EscapeUNIFRANZ.World
{
    public sealed class WorkshopAssemblyAnimation : MonoBehaviour, IZoneRuntimeInitializable
    {
        public SpriteRenderer visual;
        public Sprite[] frames;
        public float[] durations;
        public float startDelay;
        public bool productionControlled;
        private bool deliveryRequested;
        private GameplayModeController gameplayMode;
        private float clock;
        private int frame;
        public int CurrentFrame=>frame;
        public bool IsProductionStopped { get; private set; }
        public void StopProduction()
        { IsProductionStopped = true; deliveryRequested = false; HoldDoorOpen = false; clock = 0; }
        public bool HoldDoorOpen {get;set;}
        public event System.Action DoorOpened;

        public void Initialize(ZoneRuntimeContext context)
        {
            gameplayMode = context.GameplayMode;
            IsProductionStopped = false;
            clock = -startDelay;
            frame = 0;
            HoldDoorOpen=false;
            deliveryRequested=false;
            if (visual != null && frames != null && frames.Length > 0) visual.sprite = frames[0];
        }
        public void BeginDelivery()
        {if(IsProductionStopped)return;deliveryRequested=true;HoldDoorOpen=true;frame=16;clock=0;if(visual!=null)visual.sprite=frames[frame];}
        public void FinishDelivery(){HoldDoorOpen=false;}

        private void Update()
        {
            if (gameplayMode == null || !gameplayMode.AllowsMovement) return;
            Advance(Time.deltaTime);
        }

        public void Advance(float seconds)
        {
            if (IsProductionStopped || visual == null || frames == null || frames.Length == 0 || durations == null || durations.Length != frames.Length) return;
            clock += Mathf.Max(0f, seconds);
            if(frame==20&&HoldDoorOpen){clock=0;visual.sprite=frames[20];return;}
            while (clock >= Mathf.Max(.01f, durations[frame]))
            {
                clock -= Mathf.Max(.01f, durations[frame]);
                frame = productionControlled&&!deliveryRequested&&frame==15?0:(frame + 1) % frames.Length;
                if(frame==0)deliveryRequested=false;
                if(frame==20)DoorOpened?.Invoke();
                if(frame==20&&HoldDoorOpen){clock=0;break;}
            }
            visual.sprite = frames[frame];
        }
    }
}
