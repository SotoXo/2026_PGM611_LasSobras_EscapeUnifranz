using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Interaction;
using EscapeUNIFRANZ.Narrative;
using UnityEngine;

namespace EscapeUNIFRANZ.World
{
    public sealed class WorkshopUsbTerminal : InteractableBehaviour, IZoneRuntimeInitializable
    {
        public const string UsbItemId = "workshop_usb";
        public TimedCartFactory factory;
        public WorkshopServerShutdown shutdown;
        public BombBreakableWall hackerWall;
        private ZoneRuntimeContext runtime;
        bool IsFinal=>shutdown!=null&&shutdown.startsFinalEscape;
        public bool IsDisabled => IsFinal?shutdown.IsRed:factory != null && factory.IsProductionDisabled;
        public override string Prompt => IsDisabled ? "Máquinas desactivadas" : shutdown!=null&&shutdown.IsProcessing ? "Procesando USB…" : "[E] Insertar USB";
        public override bool CanInteract => base.CanInteract && (IsFinal||factory != null) && !IsDisabled && !(shutdown!=null&&shutdown.IsProcessing);

        public void Initialize(ZoneRuntimeContext context)
        { runtime = context; BindSession(context.Session);if(shutdown!=null)shutdown.Initialize(context); }

        public bool TryInsertUsb()
        {
            var state = runtime.Session?.State;
            if (state == null || !IsFinal&&factory == null || IsDisabled || shutdown!=null&&shutdown.IsProcessing ||
                runtime.GameplayMode != null && !runtime.GameplayMode.AllowsMovement ||
                state.CheckContextItem(UsbItemId) != ContextItemResult.Ready) return false;
            if(hackerWall!=null&&hackerWall.CurrentEyeFrame<20)return false;
            if(IsFinal&&state.CampaignProgressionEnabled&&!state.CampaignCrabsCleared)return false;
            if(IsFinal&&hackerWall!=null)
            {
                var encounter=hackerWall.GetComponent<FrancisConfrontation>();
                if(encounter!=null&&state.FrancisEncounterEnabled&&!state.FrancisLastWordsDone)return encounter.StartEncounter();
            }
            if (!state.TryUseItem(UsbItemId)) return false;
            if (shutdown!=null ? shutdown.TryBegin(this) : factory.DisableProduction()) return true;
            state.AddItem(UsbItemId);
            return false;
        }

        protected override void PerformInteraction()
        {
            if (TryInsertUsb())
            {
                if(hackerWall!=null&&hackerWall.GetComponent<FrancisConfrontation>()?.IsPlaying==true)return;
                ProjectAudioHooks.Emit(AudioCue.ObjectUsed);
                InteractionFx.Use(transform.position, "Memoria USB");
                BoundSession.ShowMessage(shutdown!=null?"USB insertado. Espera a que los servidores queden en rojo.":"USB insertado. Las máquinas del piso 4 están desactivadas y dejarán de fabricar robots.");
                return;
            }
            if(IsFinal&&BoundSession?.State.CampaignProgressionEnabled==true&&!BoundSession.State.CampaignCrabsCleared)BoundSession.ShowMessage("Derrota a los dos cangrejos antes de destruir a FRANCIS.");
            else if(hackerWall!=null&&hackerWall.CurrentEyeFrame<20)BoundSession?.ShowMessage("Espera a que el ojo muestre sus venas antes de insertar el USB.");
            else if (BoundSession?.State.CheckContextItem(UsbItemId) == ContextItemResult.WrongSelection)
                BoundSession.ShowMessage("Selecciona la memoria USB o quita la selección del otro objeto.");
            else
                BoundSession?.ShowMessage("Necesitas la memoria USB del taller para desactivar estas máquinas.");
        }
    }
}
