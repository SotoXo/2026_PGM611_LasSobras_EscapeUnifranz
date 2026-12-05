using EscapeUNIFRANZ.Narrative;
using UnityEngine;
namespace EscapeUNIFRANZ.World
{
    public sealed class WorkshopServerShutdown : MonoBehaviour,IZoneRuntimeInitializable
    {
        [System.Serializable] public sealed class Bank { public SpriteRenderer visual; public Sprite[] frames; }
        public const float SequenceSeconds=1.96f;
        public const float InsertionSeconds=.35f;
        public SpriteRenderer usbVisual;
        public TimedCartFactory factory;
        public Bank[] banks;
        public bool startsFinalEscape;
        ZoneRuntimeContext runtime;
        string SequenceId=>startsFinalEscape?EscapeUNIFRANZ.Core.GameState.FinalUsbSequenceId:factory.factoryId;
        public bool IsStarted=>runtime.Session!=null&&runtime.Session.State.HasWorkshopUsbSequence(SequenceId);
        public bool IsRed=>runtime.Session!=null&&(startsFinalEscape?runtime.Session.State.FinalServersRed:factory.IsProductionDisabled);
        public bool IsProcessing=>IsStarted&&!IsRed;
        public int CurrentFrame {get;private set;}
        public void Initialize(ZoneRuntimeContext context){runtime=context;Refresh();}
        public bool TryBegin(WorkshopUsbTerminal terminal=null)
        {
            if(runtime.Session==null||!startsFinalEscape&&factory==null)return false;
            int bank=0;if(terminal!=null&&banks.Length>1&&Mathf.Abs(terminal.transform.position.x-banks[1].visual.bounds.center.x)<Mathf.Abs(terminal.transform.position.x-banks[0].visual.bounds.center.x))bank=1;
            var slot=UsbSlot(bank);var player=runtime.SceneFlow!=null?runtime.SceneFlow.PlayerBody:null;
            Vector2 start=player!=null?player.position+Vector2.up*.4f:slot+Vector2.down*.65f;
            if(!runtime.Session.State.TryStartWorkshopUsbSequence(SequenceId,bank,start))return false;
            Refresh();return true;
        }
        Vector2 UsbSlot(int bank)
        {var bounds=banks[bank].visual.bounds;return new Vector2(bounds.center.x,bounds.min.y+bounds.size.y*.25f);}
        void Update()
        {if(runtime.GameplayMode==null||runtime.GameplayMode.AllowsMovement)Refresh();}
        public void Refresh()
        {
            if(runtime.Session==null||!startsFinalEscape&&factory==null)return;
            var state=runtime.Session.State;
            float age=state.WorkshopUsbAge(SequenceId);
            bool disabled=IsRed;
            float colorAge=Mathf.Max(0,age-InsertionSeconds);
            CurrentFrame=disabled?12:!IsStarted?0:colorAge<1.6f?Mathf.Clamp(Mathf.FloorToInt(colorAge/.16f),0,9):colorAge<SequenceSeconds?10+Mathf.Clamp(Mathf.FloorToInt((colorAge-1.6f)/.18f),0,1):12;
            if(usbVisual!=null)
            {
                usbVisual.enabled=(IsStarted||disabled)&&(startsFinalEscape||!disabled);
                if(usbVisual.enabled)
                {
                    int bank=Mathf.Clamp(state.WorkshopUsbBank(SequenceId),0,banks.Length-1);
                    float t=disabled?1:Mathf.Clamp01(age/InsertionSeconds);
                    usbVisual.transform.position=Vector2.Lerp(state.WorkshopUsbStart(SequenceId),UsbSlot(bank),t);
                    usbVisual.transform.localScale=Vector3.one*Mathf.Lerp(1,.5f,t);
                    usbVisual.sortingLayerID=banks[bank].visual.sortingLayerID;usbVisual.sortingOrder=banks[bank].visual.sortingOrder+2;
                }
            }
            if(banks!=null)foreach(var bank in banks)
                if(bank.visual!=null&&bank.frames!=null&&bank.frames.Length==13)bank.visual.sprite=bank.frames[CurrentFrame];
            // Paint the final red frame first; only then stop both assembly stations.
            if(CurrentFrame==12&&!disabled&&IsStarted&&startsFinalEscape)
            {state.MarkFinalServersRed();if(!state.FrancisEncounterEnabled||state.FrancisLastWordsDone)runtime.Session.ShowMessage("Núcleo desactivado. ¡Prepárate para volver a la salida de planta baja!");}
            else if(CurrentFrame==12&&!disabled&&IsStarted&&factory.DisableProduction())
            {
                ProjectAudioHooks.EmitAt(AudioCue.RobotOff,banks!=null&&banks.Length>0&&banks[0].visual!=null?banks[0].visual.transform.position:transform.position);
                runtime.Session.ShowMessage("Servidores en rojo. Los brazos y la fabricación de robots están desactivados.");
            }
            if(!startsFinalEscape&&IsRed&&state.DiscoverWorldItem("factory_usb_returned",factory.factoryId))
            {
                if(!state.HasItem(WorkshopUsbTerminal.UsbItemId)&&!state.HasWorkshopUsbSequence(EscapeUNIFRANZ.Core.GameState.FinalUsbSequenceId))state.AddItem(WorkshopUsbTerminal.UsbItemId);
                if(usbVisual!=null)usbVisual.enabled=false;
                runtime.Session.ShowMessage("Fábrica apagada. Recuperaste el USB: úsalo en los servidores del piso 3.");
            }
        }
    }
}
