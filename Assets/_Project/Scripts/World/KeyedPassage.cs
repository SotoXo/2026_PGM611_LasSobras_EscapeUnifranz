using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Narrative;
using UnityEngine;

namespace EscapeUNIFRANZ.World
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class KeyedPassage : MonoBehaviour, IZoneRuntimeInitializable
    {
        private GameSessionController session;
        private GameState state;
        private BoxCollider2D barrier;
        public SpriteRenderer visual;
        public Sprite lockedSprite,openSprite;
        public Sprite[] openingFrames;
        public float[] frameSeconds;
        private bool animating;
        private int frame;
        private float clock;
        private bool HasAccess=>state!=null&&(state.HasItem("key")||state.IsWorldItemDiscovered("acquired","key")||state.IsWorldItemDiscovered("access","ground_turnstile"));

        public void Initialize(ZoneRuntimeContext context)
        {
            if (session != null) session.StateChanged -= Bind;
            session = context.Session;
            session.StateChanged += Bind;
            barrier = GetComponent<BoxCollider2D>();
            Bind(session.State);
        }

        private void Bind(GameState next)
        {
            if (state != null) state.InventoryChanged -= Refresh;
            state = next;
            if (state != null) state.InventoryChanged += Refresh;
            if(HasAccess)state.DiscoverWorldItem("access","ground_turnstile");
            barrier.enabled = !HasAccess;
            animating=false;
            if(visual!=null)visual.sprite=barrier.enabled?lockedSprite:openSprite;
        }

        private void Refresh()
        {
            if(HasAccess)state.DiscoverWorldItem("access","ground_turnstile");
            bool locked = !HasAccess;
            if(locked)animating=false;
            if (barrier.enabled && !locked)
            {
                ProjectAudioHooks.EmitAt(AudioCue.DoorUnlock, barrier.bounds.center);
                frame=0;clock=0;animating=openingFrames!=null&&openingFrames.Length>0;
            }
            barrier.enabled = locked;
            if(visual!=null&&!animating)visual.sprite=locked?lockedSprite:openSprite;
        }

        private void Update()
        {
            if(!animating||visual==null)return;
            clock+=Time.deltaTime;
            while(clock>=(frameSeconds!=null&&frame<frameSeconds.Length?frameSeconds[frame]:.1f))
            {clock-=frameSeconds!=null&&frame<frameSeconds.Length?frameSeconds[frame]:.1f;frame++;if(frame>=openingFrames.Length){animating=false;visual.sprite=openSprite;return;}}
            visual.sprite=openingFrames[frame];
        }

        private void OnDestroy()
        {
            if (session != null) session.StateChanged -= Bind;
            if (state != null) state.InventoryChanged -= Refresh;
        }
    }
}
