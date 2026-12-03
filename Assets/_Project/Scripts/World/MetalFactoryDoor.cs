using System.Linq;
using EscapeUNIFRANZ.Interaction;
using UnityEngine;

namespace EscapeUNIFRANZ.World
{
    // The physical player barrier is independent of the animated car opening.
    public sealed class MetalFactoryDoor : InteractableBehaviour, IZoneRuntimeInitializable
    {
        public const string SecurityCardId = "workshop_security_card";
        public string doorId;
        public bool acceptsCard;
        public SpriteRenderer visual;
        public Sprite[] frames;
        public int openFrame=8;
        public BoxCollider2D barrier;
        public bool CarPassing { get; set; }
        public bool Unlocked { get; private set; }
        public int Frame { get; private set; }
        float clock;
        ZoneRuntimeContext runtime;
        public override bool CanInteract => acceptsCard && !Unlocked && base.CanInteract;
        public override string Prompt => "[E] Usar tarjeta de seguridad del taller";
        public void Initialize(ZoneRuntimeContext context)
        {
            runtime=context;BindSession(context.Session);
            Unlocked=context.Session.State.IsWorldItemDiscovered("factory_door",doorId);
            foreach(var cart in context.Zone.GetComponentsInChildren<EscapeUNIFRANZ.Hazards.MiniAutoController>(true))
                if(cart.gameObject.activeInHierarchy)AllowCart(cart);
            Frame=Unlocked?openFrame:0;clock=0;Refresh();
        }
        public void AllowCart(EscapeUNIFRANZ.Hazards.MiniAutoController cart)
        {foreach(var body in cart.GetComponentsInChildren<Collider2D>(true))if(body.enabled)Physics2D.IgnoreCollision(barrier,body,true);}
        protected override void PerformInteraction()
        {
            if(!BoundSession.State.HasItem(SecurityCardId)){BoundSession.ShowMessage("Necesitas la tarjeta de seguridad del taller.");return;}
            BoundSession.State.DiscoverWorldItem("factory_door",doorId);Unlocked=true;
            BoundSession.ShowMessage("Acceso autorizado. La puerta del taller permanecerá abierta.");
        }
        void Update()
        {
            if(runtime.GameplayMode!=null&&!runtime.GameplayMode.AllowsMovement)return;
            Advance(Time.deltaTime);
        }
        public void Advance(float seconds)
        {
            bool nearby=runtime.Zone!=null&&runtime.Zone.GetComponentsInChildren<EscapeUNIFRANZ.Hazards.MiniAutoController>()
                .Any(c=>Vector2.Distance(c.transform.position,transform.position)<1.3f);
            int target=Unlocked||CarPassing||nearby?openFrame:0;
            clock+=Mathf.Max(0,seconds);
            while(clock>=.1f){clock-=.1f;Frame=(int)Mathf.MoveTowards(Frame,target,1);}
            Refresh();
        }
        void Refresh(){if(visual!=null&&frames!=null&&frames.Length>Frame)visual.sprite=frames[Frame];if(barrier!=null)barrier.enabled=!Unlocked;}
    }
}
