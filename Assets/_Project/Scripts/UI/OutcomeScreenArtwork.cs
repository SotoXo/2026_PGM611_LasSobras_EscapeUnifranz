using UnityEngine;
namespace EscapeUNIFRANZ.UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class OutcomeScreenArtwork : MonoBehaviour
    {
        public RectTransform artwork;
        void OnEnable()=>Fit();
        void LateUpdate()=>Fit();
        public void Fit()
        {
            if(artwork==null)return;
            var rect=(RectTransform)transform;
            artwork.anchorMin=artwork.anchorMax=new Vector2(.5f,.5f);artwork.pivot=new Vector2(.5f,.5f);
            artwork.anchoredPosition=Vector2.zero;artwork.sizeDelta=new Vector2(640,360);
            float scale=Mathf.Max(.01f,Mathf.Min(rect.rect.width/640f,rect.rect.height/360f));
            artwork.localScale=Vector3.one*scale;
        }
    }
}
