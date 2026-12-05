using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using EscapeUNIFRANZ.UI;
namespace EscapeUNIFRANZ.Narrative
{
    public sealed class FrancisSpeechBubble : MonoBehaviour
    {
        Image image;
        TMP_Text text;
        RectTransform panel,canvasRect;
        Vector2 lastCanvasSize;
        FrancisEncounterData data;
        bool advance;
        public void Advance()=>advance=true;
        public void Initialize(FrancisEncounterData source)
        {
            data=source;
            var canvasObject=new GameObject("Dialogo_Francis",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform,false);
            var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=25000;
            canvasRect=canvasObject.GetComponent<RectTransform>();
            var scaler=canvasObject.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            var bubble=new GameObject("Burbuja_animada",typeof(RectTransform),typeof(Image),typeof(Button));bubble.transform.SetParent(canvasObject.transform,false);
            panel=bubble.GetComponent<RectTransform>();panel.anchorMin=panel.anchorMax=new Vector2(.42f,.22f);panel.pivot=new Vector2(.5f,.5f);panel.anchoredPosition=Vector2.zero;
            image=bubble.GetComponent<Image>();image.color=Color.white;image.raycastTarget=Application.isMobilePlatform;
            if(Application.isMobilePlatform)bubble.GetComponent<Button>().onClick.AddListener(Advance);
            var label=new GameObject("Dialogo",typeof(RectTransform),typeof(TextMeshProUGUI));label.transform.SetParent(panel,false);
            var rect=label.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=new Vector2(35,22);rect.offsetMax=new Vector2(-35,-18);
            text=label.GetComponent<TextMeshProUGUI>();text.font=PresentationTheme.PixelFont;text.fontStyle=FontStyles.Bold;text.fontWeight=FontWeight.Bold;text.fontSize=30;text.color=Color.black;text.textWrappingMode=TextWrappingModes.Normal;text.raycastTarget=false;
            // This material belongs to the label; the rest of the game's font stays unchanged.
            if(text.fontMaterial.HasProperty(ShaderUtilities.ID_FaceDilate))text.fontMaterial.SetFloat(ShaderUtilities.ID_FaceDilate,.1f);
            RefreshLayout();
            panel.gameObject.SetActive(false);
        }
        void LateUpdate()=>RefreshLayout();
        void RefreshLayout()
        {
            if(panel==null||text==null)return;
            var size=canvasRect.rect.size;if(size==lastCanvasSize&&panel.sizeDelta.x>0)return;lastCanvasSize=size;
            float width=Mathf.Min(960,Mathf.Max(1,size.x)*.8f),scale=width/960;
            panel.sizeDelta=new Vector2(width,width/5);panel.anchoredPosition=Vector2.zero;
            text.rectTransform.offsetMin=new Vector2(35,22)*scale;text.rectTransform.offsetMax=new Vector2(-35,-18)*scale;text.fontSize=30*scale;
        }
        bool Pressed()=>advance||Keyboard.current?.spaceKey.wasPressedThisFrame==true;
        public IEnumerator Say(string speaker,string line,bool francis)
        {
            RefreshLayout();panel.gameObject.SetActive(true);text.enabled=false;advance=false;
            yield return Animate(data.appear,data.appearSeconds);
            string hint=Application.isMobilePlatform?"[TOCA PARA CONTINUAR]":"[ESPACIO PARA CONTINUAR]";
            text.text="<color="+(francis?"#9D202B":"#20496F")+"><b>"+speaker+"</b></color>\n"+line+"\n<size=65%><color=#555555>"+hint+"</color></size>";
            text.ForceMeshUpdate();int count=text.textInfo.characterCount;text.maxVisibleCharacters=0;text.enabled=true;
            float elapsed=0;advance=false;
            while(elapsed<count/38f){elapsed+=Time.unscaledDeltaTime;text.maxVisibleCharacters=(int)(elapsed*38);if(Pressed())break;yield return null;}
            text.maxVisibleCharacters=int.MaxValue;advance=false;
            // A press that completes typing must not also dismiss the same line.
            yield return null;
            advance=false;
            while(!Pressed())yield return null;
            text.enabled=false;advance=false;yield return Animate(data.disappear,data.disappearSeconds);panel.gameObject.SetActive(false);
        }
        IEnumerator Animate(Sprite[] frames,float[] times)
        {for(int i=0;i<frames.Length;i++){image.sprite=frames[i];yield return new WaitForSecondsRealtime(times[i]);}}
    }
}
