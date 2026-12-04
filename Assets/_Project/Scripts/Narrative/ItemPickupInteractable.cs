using EscapeUNIFRANZ.Interaction;
using EscapeUNIFRANZ.World;
using UnityEngine;
namespace EscapeUNIFRANZ.Narrative
{
    public sealed class ItemPickupInteractable : InteractableBehaviour, IZoneRuntimeInitializable, IScanStateProvider
    {
        public string pickupId, itemId;
        public ItemData item;
        public string ItemId => item!=null ? item.id : itemId;
        public override bool CanInteract=>base.CanInteract&&(ItemId!=EscapeUNIFRANZ.Core.GameState.ThirdFloorKey||BoundSession?.State.CampaignFactoryOff==true);
        public override string Prompt => "[E] Recoger "+Label(ItemId);
        public string ScanStateText => "[RECOLECTABLE]";
        public void Initialize(ZoneRuntimeContext context)
        {
            ItemData.RegisterItem(item);
            if (context.Session.State.IsWorldItemDiscovered("pickup",pickupId) || context.Session.State.HasItem(ItemId) || context.Session.State.IsWorldItemDiscovered("acquired",ItemId)) gameObject.SetActive(false);
        }
        protected override void PerformInteraction()
        {
            if (BoundSession.State.TryCollectPickup(pickupId,ItemId))
            { ProjectAudioHooks.EmitPickup(ItemId); var worldSprite=GetComponent<SpriteRenderer>(); InteractionFx.Pickup(worldSprite!=null && worldSprite.sprite!=null ? worldSprite.sprite : ItemData.Find(ItemId)?.icon, transform.position, Label(ItemId)); BoundSession.GetComponent<NarrativeController>()?.NotifyPickup(ItemId); GetComponent<EscapeUNIFRANZ.Map.MinimapTrackable2D>()?.Record("Recogido"); gameObject.SetActive(false); }
        }
        public static string Label(string id)
        { return ItemData.Label(id); }
    }
}
