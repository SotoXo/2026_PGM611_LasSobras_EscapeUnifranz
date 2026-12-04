using System.Linq;
using EscapeUNIFRANZ.Interaction;
using EscapeUNIFRANZ.Narrative;
using UnityEngine;
namespace EscapeUNIFRANZ.World
{
    public sealed class MedicalCabinetInteractable : InteractableBehaviour, IZoneRuntimeInitializable, IScanStateProvider
    {
        public string cabinetId;
        public SpriteRenderer visual;
        public Sprite[] frames;
        public float[] durations;
        private ZoneRuntimeContext runtime;
        private bool opening;
        private float clock;
        public bool Used => BoundSession!=null&&BoundSession.State.IsWorldItemDiscovered("medical_cabinet_used",cabinetId);
        private bool Opened => BoundSession!=null&&BoundSession.State.IsWorldItemDiscovered("medical_cabinet_open",cabinetId);
        public override bool CanInteract => base.CanInteract&&BoundSession!=null&&!Used&&!opening;
        public override string Prompt => Opened?"[E] Usar botiquín (recuperar todas las vidas)":"[E] Abrir botiquín";
        public string ScanStateText => Used?"[BOTIQUÍN VACÍO]":"[BOTIQUÍN]";
        public void Initialize(ZoneRuntimeContext context)
        {runtime=context;BindSession(context.Session);opening=false;clock=0;RefreshVisual();}
        protected override void PerformInteraction()
        {
            if(!Opened){BoundSession.State.DiscoverWorldItem("medical_cabinet_open",cabinetId);opening=true;clock=0;ProjectAudioHooks.EmitAt(AudioCue.DoorOpen,transform.position);}
            else if(BoundSession.State.TryUseMedicalCabinet(cabinetId)){ProjectAudioHooks.Emit(AudioCue.ObjectUsed);BoundSession.ShowMessage("Salud recuperada: 5/5 vidas. El botiquín quedó vacío.");}
            else BoundSession.ShowMessage("Ya tienes la salud completa. El botiquín conserva sus suministros.");
            RefreshVisual();
        }
        private void Update()
        {if(runtime.GameplayMode==null||runtime.GameplayMode.AllowsMovement)AdvanceAnimation(Time.deltaTime);}
        public void AdvanceAnimation(float seconds)
        {
            clock+=Mathf.Max(0,seconds);
            if(opening&&clock>=durations.Skip(2).Take(7).Sum()){opening=false;clock=0;}
            RefreshVisual();
        }
        private void RefreshVisual()
        {
            if(visual==null||frames==null||frames.Length!=15||BoundSession==null)return;
            if(Used){visual.sprite=frames[14];return;}
            if(!Opened){visual.sprite=frames[0];return;}
            int start=opening?2:9,end=opening?8:13;float elapsed=opening?clock:Mathf.Repeat(clock,durations.Skip(9).Take(5).Sum());
            while(start<end&&elapsed>=durations[start])elapsed-=durations[start++];visual.sprite=frames[start];
        }
    }
}
