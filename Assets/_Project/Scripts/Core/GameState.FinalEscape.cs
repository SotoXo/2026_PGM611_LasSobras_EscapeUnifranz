using UnityEngine;
namespace EscapeUNIFRANZ.Core
{
    public sealed partial class GameState
    {
        public const string FinalUsbSequenceId="hacker_final_usb";
        public const float FinalAlertSeconds=1.2f,FinalEscapeSeconds=80f;
        [SerializeField] bool finalServersRed,finalAlarmStarted,finalEscapeExpired,finalEscapeWon;
        [SerializeField] float finalAlertElapsed,finalEscapeRemaining=FinalEscapeSeconds;
        public bool FinalServersRed=>finalServersRed;
        public bool FinalAlarmStarted=>finalAlarmStarted;
        public float FinalAlertElapsed=>finalAlertElapsed;
        public bool FinalEscapeExpired=>finalEscapeExpired;
        public bool FinalEscapeWon=>finalEscapeWon;
        public bool FinalEscapeCinematicPending=>finalEscapeWon&&!HasFlag(GameFlagId.GameCompleted);
        public bool FinalEscapeActive=>finalAlarmStarted&&!finalEscapeExpired&&!finalEscapeWon;
        public float FinalEscapeRemaining=>Mathf.Max(0,finalEscapeRemaining);
        public void MarkFinalServersRed(){if(finalServersRed)return;finalServersRed=true;finalAlertElapsed=0;}
        public void AdvanceFinalEscape(float seconds)
        {
            if(!finalServersRed||finalEscapeExpired||finalEscapeWon||seconds<=0||float.IsNaN(seconds)||float.IsInfinity(seconds))return;
            if(francisEncounterEnabled&&!francisLastWordsDone)return;
            if(!finalAlarmStarted)
            {
                float take=Mathf.Min(seconds,Mathf.Max(0,FinalAlertSeconds-finalAlertElapsed));finalAlertElapsed+=take;seconds-=take;
                if(finalAlertElapsed<FinalAlertSeconds)return;
                finalAlarmStarted=true;finalEscapeRemaining=FinalEscapeSeconds;
            }
            finalEscapeRemaining=Mathf.Max(0,finalEscapeRemaining-seconds);
            if(finalEscapeRemaining<=0)finalEscapeExpired=true;
        }
        public bool TryFinishFinalEscape(string zone)
        {
            if(Lives==0||!FinalEscapeActive||FinalEscapeRemaining<=0||(zone!="entrada"&&zone!="hall"&&zone!="arca"))return false;
            finalEscapeWon=true;return true;
        }
        public bool CompleteFinalEscapeCinematic()=>finalEscapeWon&&SetFlag(GameFlagId.GameCompleted);
        public void ResetFinalEscapeAfterDefeat()
        {if(!finalAlarmStarted||finalEscapeWon)return;finalEscapeExpired=false;finalEscapeRemaining=FinalEscapeSeconds;}
    }
}
