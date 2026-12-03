using UnityEngine;
namespace EscapeUNIFRANZ.World
{
    public sealed class OneShotVirusPc : MonoBehaviour,IZoneRuntimeInitializable
    {
        public SpriteRenderer visual;public Sprite[] frames;public float[] durations;public Rect room;public string eventId;
        private ZoneRuntimeContext runtime;private bool running,finished;private int frame;private float clock;
        public void Initialize(ZoneRuntimeContext context){runtime=context;finished=context.Session.State.IsWorldItemDiscovered("virus_pc",eventId);visual.sprite=frames[0];}
        private void Update()
        {
            if(finished||runtime.Session==null||runtime.GameplayMode==null||!runtime.GameplayMode.AllowsMovement)return;
            if(!running)
            {
                if(runtime.SceneFlow?.PlayerBody==null||!room.Contains(runtime.SceneFlow.PlayerBody.position))return;
                if(!runtime.Session.State.DiscoverWorldItem("virus_pc",eventId)){finished=true;return;}running=true;
            }
            clock+=Time.deltaTime;
            while(clock>=durations[frame]){clock-=durations[frame];frame++;if(frame>=frames.Length){visual.sprite=frames[0];finished=true;return;}}
            visual.sprite=frames[frame];
        }
    }
}
