using TMPro;
using EscapeUNIFRANZ.Interaction;
using UnityEngine;
namespace EscapeUNIFRANZ.World
{
    public sealed class FinalEscapeExit : InteractableBehaviour,IZoneRuntimeInitializable
    {
        public BoxCollider2D area;
        public TMP_Text sign;
        ZoneRuntimeContext runtime;
        public override string Prompt => "[E] Salir de la universidad";
        public override bool CanInteract => base.CanInteract && runtime.Session != null && runtime.Session.State.FinalEscapeActive &&
            (runtime.GameplayMode == null || runtime.GameplayMode.AllowsInteraction) &&
            (runtime.SceneFlow == null || !runtime.SceneFlow.IsTransitioning && area.OverlapPoint(runtime.SceneFlow.PlayerBody.position));
        public void Initialize(ZoneRuntimeContext context){runtime=context;BindSession(context.Session);RefreshSign();}
        void Update() => RefreshSign();
        protected override void PerformInteraction()
        {if(runtime.SceneFlow!=null)TryArrive(runtime.SceneFlow.PlayerBody.position);}
        void RefreshSign(){if(sign!=null)sign.gameObject.SetActive(runtime.Session!=null&&runtime.Session.State.FinalEscapeActive);}
        public bool TryArrive(Vector2 position)
        {
            if(!CanInteract||area==null||!area.OverlapPoint(position)||!runtime.Session.State.TryFinishFinalEscape(runtime.Zone.ZoneId))return false;
            runtime.GameplayMode?.SetMode(EscapeUNIFRANZ.Core.GameplayMode.Ending);
            RefreshSign();return true;
        }
    }
}
