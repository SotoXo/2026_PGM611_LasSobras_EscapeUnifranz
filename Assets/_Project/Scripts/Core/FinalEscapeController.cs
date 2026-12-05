using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace EscapeUNIFRANZ.Core
{
    public sealed class FinalEscapeController : MonoBehaviour
    {
        public GameSessionController session;
        public GameFlowController flow;
        public GameplayModeController mode;
        Canvas canvas;
        Image flash;
        TMP_Text countdown;
        GameState observed;
        bool defeatSent;
        bool alarmNotified;
        int lastBeep=-1;
        int displayedSecond=-1;
        public static bool CountsTime(GameplayMode value)=>value==GameplayMode.Explore||value==GameplayMode.Encounter||value==GameplayMode.Transition;
        void Awake()
        {
            if(!Application.isPlaying)return;
            var root=new GameObject("Alarma_Escape",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));root.transform.SetParent(transform,false);
            canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=24000;
            var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            var overlay=new GameObject("Parpadeo_Rojo",typeof(RectTransform),typeof(Image));overlay.transform.SetParent(root.transform,false);flash=overlay.GetComponent<Image>();flash.raycastTarget=false;
            var rect=overlay.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var panel=new GameObject("Marco_Cuenta_Atras",typeof(RectTransform),typeof(Image));panel.transform.SetParent(root.transform,false);var image=panel.GetComponent<Image>();image.color=new Color(.05f,.02f,.03f,.9f);image.raycastTarget=false;
            var panelRect=panel.GetComponent<RectTransform>();panelRect.anchorMin=panelRect.anchorMax=new Vector2(.5f,1);panelRect.pivot=new Vector2(.5f,1);panelRect.anchoredPosition=new Vector2(0,-120);panelRect.sizeDelta=new Vector2(1030,80);
            var label=new GameObject("Cuenta_Atras",typeof(RectTransform),typeof(TextMeshProUGUI));label.transform.SetParent(root.transform,false);countdown=label.GetComponent<TextMeshProUGUI>();countdown.font=PresentationTheme.PixelFont;countdown.fontSize=30;countdown.alignment=TextAlignmentOptions.Center;countdown.raycastTarget=false;
            rect=label.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.pivot=new Vector2(.5f,1);rect.anchoredPosition=new Vector2(0,-120);rect.sizeDelta=new Vector2(1150,80);flash.color=Color.clear;canvas.enabled=false;root.SetActive(false);
        }
        void Update()
        {
            var state=session!=null?session.State:null;if(state==null)return;
            if(observed!=state){observed=state;defeatSent=false;alarmNotified=false;lastBeep=-1;displayedSecond=-1;}
            if(!state.FinalEscapeExpired)defeatSent=false;
            bool gameplay=flow!=null&&flow.CurrentScreen==PresentationScreen.Gameplay&&!flow.IsDefeatPending;
            if(gameplay&&mode!=null&&CountsTime(mode.CurrentMode))state.AdvanceFinalEscape(Time.unscaledDeltaTime);
            if(gameplay&&state.FinalEscapeExpired&&!defeatSent)
            {state.LoseLives(GameState.MaximumLives);defeatSent=session.RequestDefeat(null,"Se agotó el minuto para llegar a la salida de planta baja.");}
            bool visible=gameplay&&state.FinalEscapeActive;if(canvas!=null){if(canvas.enabled!=visible)canvas.enabled=visible;if(canvas.gameObject.activeSelf!=visible)canvas.gameObject.SetActive(visible);}
            if(!visible)return;
            if(!alarmNotified){alarmNotified=true;session.ShowMessage("¡Alarma! Tienes 1 minuto y 20 segundos: vuelve por las escaleras y el ascensor del piso 5 a la salida de planta baja.");}
            int seconds=Mathf.CeilToInt(state.FinalEscapeRemaining);
            if(displayedSecond!=seconds){displayedSecond=seconds;countdown.text="¡ALARMA! · SALIDA DE PLANTA BAJA · "+$"{seconds/60:00}:{seconds%60:00}";}
            if(flash.color.a==0)flash.color=Color.red;
            flash.canvasRenderer.SetAlpha(.07f+.1f*(.5f+.5f*Mathf.Sin(Time.unscaledTime*Mathf.PI*2)));
            if(lastBeep!=seconds){lastBeep=seconds;if(seconds%2==0)ProjectAudioHooks.Emit(AudioCue.RedAlarm);}
        }
    }
}
