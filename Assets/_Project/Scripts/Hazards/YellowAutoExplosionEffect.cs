using EscapeUNIFRANZ.Core;
using UnityEngine;
namespace EscapeUNIFRANZ.Hazards
{
    public sealed class YellowAutoExplosionEffect : MonoBehaviour
    {
        private SpriteRenderer visual;private Sprite[] frames;private float[] seconds;private GameplayModeController mode;private int frame;private float clock;
        public bool IsArming {get;private set;}
        public int FrameIndex=>frame;
        public void Bind(SpriteRenderer renderer,Sprite[] sprites,float[] durations,GameplayModeController gameplay,bool arming=false,Material material=null)
        {
            visual=renderer;frames=sprites;seconds=durations;mode=gameplay;IsArming=arming;frame=arming?0:2;
            if(material!=null)visual.sharedMaterial=material;
            if(frames==null||frames.Length<=frame||seconds==null||seconds.Length!=frames.Length){Destroy(gameObject);return;}
            visual.sprite=frames[frame];
        }
        public void PlayExplosion(){IsArming=false;frame=2;clock=0;visual.sprite=frames[frame];}
        private void Update()=>AdvanceAnimation(mode!=null&&mode.CurrentMode==GameplayMode.Defeat?Time.unscaledDeltaTime:Time.deltaTime);
        public void AdvanceAnimation(float elapsed)
        {
            if(frames==null||mode!=null&&!mode.AllowsMovement&&mode.CurrentMode!=GameplayMode.Defeat)return;
            clock+=Mathf.Max(0,elapsed);
            if(IsArming)
            {
                while(clock>=seconds[frame]){clock-=seconds[frame];frame=(frame+1)%2;}
                visual.sprite=frames[frame];return;
            }
            while(frame<frames.Length&&clock>=seconds[frame])clock-=seconds[frame++];
            if(frame>=frames.Length){Destroy(gameObject);return;}visual.sprite=frames[frame];
        }
    }
}
