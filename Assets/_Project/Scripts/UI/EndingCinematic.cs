using System;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeUNIFRANZ.UI
{
    public sealed class EndingCinematic : MonoBehaviour
    {
        public Sprite[] frames;
        public float[] durations;
        public bool IsPlaying { get; private set; }
        public int CurrentFrame { get; private set; }
        public float Duration { get { float total=0; if(durations!=null)foreach(var d in durations)total+=d; return total; } }
        Canvas canvas;
        Image picture;
        Action onFinished;
        float elapsed;
        public bool Play(Action finished)
        {
            if(IsPlaying||frames==null||frames.Length==0||durations==null||durations.Length!=frames.Length)return false;
            for(int i=0;i<frames.Length;i++)if(frames[i]==null||durations[i]<=0)return false;
            EnsureCanvas();CurrentFrame=0;elapsed=0;onFinished=finished;IsPlaying=true;picture.sprite=frames[0];canvas.gameObject.SetActive(true);canvas.enabled=true;return true;
        }
        void EnsureCanvas()
        {
            if(canvas!=null)return;
            var root=new GameObject("Cinematica_Final",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));root.transform.SetParent(transform,false);
            canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=31000;
            var background=new GameObject("Fondo_Negro",typeof(RectTransform),typeof(Image));background.transform.SetParent(root.transform,false);var black=background.GetComponent<Image>();black.color=Color.black;
            var rect=background.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var image=new GameObject("Universidad",typeof(RectTransform),typeof(Image),typeof(AspectRatioFitter));image.transform.SetParent(root.transform,false);
            rect=image.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            picture=image.GetComponent<Image>();picture.preserveAspect=true;
            var fit=image.GetComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=4f/3f;
        }
        void Update()=>Advance(Time.unscaledDeltaTime);
        public void Advance(float seconds)
        {
            if(!IsPlaying||seconds<=0||float.IsNaN(seconds)||float.IsInfinity(seconds))return;
            elapsed+=seconds;
            while(IsPlaying&&elapsed>=durations[CurrentFrame])
            {
                elapsed-=durations[CurrentFrame];
                if(CurrentFrame+1<frames.Length){CurrentFrame++;picture.sprite=frames[CurrentFrame];}
                else { IsPlaying=false;var callback=onFinished;onFinished=null;callback?.Invoke(); }
            }
            // Hold the last image until the victory screen replaces it.
        }
        public void Cancel(){IsPlaying=false;onFinished=null;if(canvas!=null){canvas.enabled=false;canvas.gameObject.SetActive(false);}}
        void OnDisable()=>Cancel();
    }
}
