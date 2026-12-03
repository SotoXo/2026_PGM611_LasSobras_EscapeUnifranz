using EscapeUNIFRANZ.Interaction;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.Player;
using UnityEngine;

namespace EscapeUNIFRANZ.World
{
    public sealed class TrashBinInteractable : InteractableBehaviour, IZoneRuntimeInitializable, IScanStateProvider
    {
        public const int Capacity=6;
        [SerializeField] private string binId;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite[] remainingFrames;
        private int displayed=-1;
        public bool refillCans;
        public float refillSeconds=120f;
        public ItemData hiddenItem;
        public bool HasHiddenItem => hiddenItem!=null&&BoundSession?.State!=null&&!BoundSession.State.IsWorldItemDiscovered("trash_bin_hidden_item",binId);
        private string CanSlot(int i)=>binId+(refillCans?":cycle"+BoundSession.State.BinCycle(binId):"")+":"+i;
        private string BatteryFloor => EscapeUNIFRANZ.Map.FloorInfo.FloorOf(BoundSession?.State.CurrentZoneId).ToString();
        public bool HasBattery => BoundSession?.State!=null && !BoundSession.State.IsWorldItemDiscovered("bin_battery",binId) &&
            !(BoundSession.State.IsWorldItemDiscovered("floor_battery",BatteryFloor+":0") && BoundSession.State.IsWorldItemDiscovered("floor_battery",BatteryFloor+":1"));
        public int Remaining
        {
            get
            {
                int count=Capacity;
                if(BoundSession?.State!=null)
                    for(int i=0;i<Capacity;i++)if(BoundSession.State.IsWorldItemDiscovered("trash_bin",CanSlot(i)))count--;
                return count;
            }
        }
        public override bool CanInteract=>base.CanInteract && BoundSession?.State!=null && !string.IsNullOrWhiteSpace(binId);
        public override string Prompt=>HasHiddenItem ? "[E] Revisar basurero" : HasBattery ? "[E] Buscar batería en el basurero" : Remaining>0 ? "[E] Sacar lata vacía ("+Remaining+" / 6)" : "Basurero sin latas ni batería";
        public string ScanStateText=>"[BASURERO · "+Remaining+" LATAS VACÍAS]";
        public void Initialize(ZoneRuntimeContext context){if(hiddenItem!=null)ItemData.RegisterItem(hiddenItem);Refresh();}
        private void LateUpdate(){if(Remaining!=displayed)Refresh();}
        private void Refresh()
        {
            displayed=Remaining;
            if(body!=null && remainingFrames!=null && remainingFrames.Length>displayed)body.sprite=remainingFrames[displayed];
        }
        protected override void PerformInteraction()
        {
            if(HasHiddenItem)
            {
                if(!BoundSession.State.DiscoverWorldItem("trash_bin_hidden_item",binId))return;
                ItemData.RegisterItem(hiddenItem);BoundSession.State.AddItem(hiddenItem.id);
                BoundSession.GetComponent<NarrativeController>()?.NotifyPickup(hiddenItem.id);
                InteractionFx.Pickup(hiddenItem.icon,transform.position,hiddenItem.displayName);
                ProjectAudioHooks.Emit(AudioCue.Pickup);BoundSession.ShowMessage("Encontraste: "+hiddenItem.displayName+".");return;
            }
            if(HasBattery)
            {
                var state=BoundSession.State;state.DiscoverWorldItem("bin_battery",binId);
                for(int i=0;i<2;i++)if(state.DiscoverWorldItem("floor_battery",BatteryFloor+":"+i))break;
                state.AddItem("battery");BoundSession.GetComponent<NarrativeController>()?.NotifyPickup("battery");
                InteractionFx.Pickup(ItemData.Find("battery")?.icon,transform.position,"Batería");ProjectAudioHooks.Emit(AudioCue.Pickup);return;
            }
            for(int i=0;i<Capacity;i++)
            {
                if(!BoundSession.State.DiscoverWorldItem("trash_bin",CanSlot(i)))continue;
                if(refillCans)BoundSession.State.StartBinRefill(binId,refillSeconds);
                BoundSession.State.AddItem(ThrowableCanController.EmptyCanItemId);
                var item=ItemData.Find(ThrowableCanController.EmptyCanItemId);
                InteractionFx.Pickup(item?.icon,transform.position,"Lata vacía");
                ProjectAudioHooks.Emit(AudioCue.CanPickupEmpty);
                BoundSession.ShowMessage("LATA VACÍA · G: lanzar para atacar. No deja charcos.");
                Refresh();return;
            }
            BoundSession.ShowMessage("Este basurero ya no tiene latas.");
        }
    }
}
