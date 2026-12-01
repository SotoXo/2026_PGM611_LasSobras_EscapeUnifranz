using EscapeUNIFRANZ.Interaction;
namespace EscapeUNIFRANZ.World
{
    public sealed class UntieRescueInteractable : InteractableBehaviour
    {
        public UpperFloorActor actor;
        public override bool CanInteract=>base.CanInteract&&actor!=null&&!actor.Released;
        public override string Prompt=>actor.CanUntie?"[E] Desatar a la persona":"Primero derrota a los dos cangrejos";
        protected override void PerformInteraction()
        {
            if(actor.TryUntie())BoundSession.ShowMessage("Estás desatando a la persona.");
            else BoundSession.ShowMessage("Todavía hay cangrejos activos. Derrota a los dos antes de desatar a la persona.");
        }
    }
}
