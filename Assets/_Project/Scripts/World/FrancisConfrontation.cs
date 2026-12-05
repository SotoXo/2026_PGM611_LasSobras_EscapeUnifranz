using System.Collections;
using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.Player;
using UnityEngine;
namespace EscapeUNIFRANZ.World
{
    [DefaultExecutionOrder(100)]
    public sealed class FrancisConfrontation : MonoBehaviour
    {
        ZoneRuntimeContext runtime;
        BombBreakableWall wall;
        FrancisEncounterData data;
        FrancisSpeechBubble bubble;
        Rigidbody2D body;
        PlayerVisualController visual;
        WorkshopUsbTerminal[] terminals;
        RigidbodyConstraints2D savedConstraints;
        GameplayMode savedMode;
        readonly ObstacleRoute2D route=new ObstacleRoute2D();
        readonly RaycastHit2D[] hits=new RaycastHit2D[16];
        bool busy,moving,locked,waitForApproachExit;
        Vector2 goal;
        public bool IsPlaying=>busy;
        public void Initialize(ZoneRuntimeContext context,BombBreakableWall source)
        {
            runtime=context;wall=source;body=context.SceneFlow.PlayerBody;
            data=Resources.Load<FrancisEncounterData>("Presentation/FrancisEncounter");
            if(data==null||body==null)return;
            context.Session.State.EnableFrancisEncounter();visual=body.GetComponent<PlayerVisualController>();
            terminals=context.Zone.GetComponentsInChildren<WorkshopUsbTerminal>(true).Where(t=>t.shutdown!=null&&t.shutdown.startsFinalEscape).ToArray();
            if(bubble==null){bubble=gameObject.AddComponent<FrancisSpeechBubble>();bubble.Initialize(data);}
            HoldEye();
        }
        void HoldEye()
        {
            var state=runtime.Session?.State;if(state==null||data==null)return;
            wall.SetEncounterEyeFrame(state.FrancisLastWordsDone?-1:state.FrancisIntroDone?20:8);
        }
        public bool CanStartAt(Vector2 position)
        {
            if(data==null||busy||body==null||runtime.Session.State.FrancisLastWordsDone||!wall.IsOpen||!wall.EyeVisible||runtime.SceneFlow.IsTransitioning)return false;
            if(runtime.GameplayMode!=null&&(!runtime.GameplayMode.AllowsPlayerInput||runtime.GameplayMode.IsPlayerInputBlocked))return false;
            var bounds=wall.eyeVisual.bounds;
            return position.y>=wall.plantAnchor.position.y+.75f&&position.x>bounds.min.x&&position.x<bounds.max.x;
        }
        void Update()
        {
            if(waitForApproachExit&&!busy&&body!=null&&body.position.y<wall.plantAnchor.position.y+.65f)waitForApproachExit=false;
            if(CanStartAt(body!=null?body.position:Vector2.zero))
            {
                var state=runtime.Session.State;
                if(!waitForApproachExit&&(!state.FrancisIntroDone||state.HasWorkshopUsbSequence(GameState.FinalUsbSequenceId)||state.HasItem(WorkshopUsbTerminal.UsbItemId)&&(!state.CampaignProgressionEnabled||state.CampaignCrabsCleared)))StartEncounter();
            }
        }
        public bool StartEncounter()
        {
            if(busy||data==null||body==null||runtime.Session.State.FrancisLastWordsDone)return false;
            busy=true;StartCoroutine(Play());return true;
        }
        void Lock()
        {
            locked=true;savedConstraints=body.constraints;savedMode=runtime.GameplayMode!=null?runtime.GameplayMode.CurrentMode:GameplayMode.Explore;
            runtime.GameplayMode?.SetMode(GameplayMode.Dialogue);Freeze();
        }
        void Freeze(){moving=false;body.linearVelocity=Vector2.zero;body.constraints=savedConstraints|RigidbodyConstraints2D.FreezePosition;visual?.SetCinematicPose(true,Vector2.up);}
        void Release()
        {
            moving=false;if(!locked)return;locked=false;
            if(body!=null){body.constraints=savedConstraints;body.linearVelocity=Vector2.zero;}
            if(visual!=null)visual.SetCinematicPose(false,Vector2.zero);
            if(runtime.GameplayMode!=null&&runtime.GameplayMode.CurrentMode==GameplayMode.Dialogue)runtime.GameplayMode.SetMode(savedMode);
        }
        void OnDisable(){StopAllCoroutines();Release();busy=false;}
        IEnumerator Play()
        {
            Lock();var state=runtime.Session.State;
            try
            {
                if(!state.FrancisIntroDone)
                {
                    wall.SetEncounterEyeFrame(8);
                    yield return bubble.Say("FRANCIS",data.recognition,true);
                    for(int frame=9;frame<=20;frame++){wall.SetEncounterEyeFrame(frame);yield return new WaitForSecondsRealtime(wall.eyeSeconds[frame]);}
                    yield return bubble.Say("FRANCIS",data.challenge,true);
                    yield return bubble.Say("TÚ",data.reply,false);
                    state.CompleteFrancisIntro();
                }
                if(!state.HasWorkshopUsbSequence(GameState.FinalUsbSequenceId))
                {
                    if(!state.HasItem(WorkshopUsbTerminal.UsbItemId)||state.CampaignProgressionEnabled&&!state.CampaignCrabsCleared)
                    {runtime.Session.ShowMessage(!state.HasItem(WorkshopUsbTerminal.UsbItemId)?"Busca el USB del taller y vuelve al servidor de FRANCIS.":"Derrota a los dos cangrejos antes de insertar el USB.");yield break;}
                    var terminal=terminals.OrderBy(t=>Vector2.Distance(body.position,t.transform.position)).FirstOrDefault();
                    if(terminal==null)yield break;
                    goal=(Vector2)terminal.transform.position+Vector2.down*.55f;route.Clear();body.constraints=savedConstraints;moving=true;
                    float startedAt=Time.realtimeSinceStartup;
                    while(Vector2.Distance(body.position,goal)>.09f&&Time.realtimeSinceStartup-startedAt<20)yield return null;
                    Freeze();if(Vector2.Distance(body.position,goal)>.12f){runtime.Session.ShowMessage("Acércate al servidor e inserta el USB con E.");yield break;}
                    visual?.PlayAction(PlayerVisualController.ActionPose.Use);
                    if(!state.TryUseItem(WorkshopUsbTerminal.UsbItemId))yield break;
                    if(!terminal.shutdown.TryBegin(terminal)){state.AddItem(WorkshopUsbTerminal.UsbItemId);yield break;}
                    ProjectAudioHooks.Emit(AudioCue.ObjectUsed);
                }
                var shutdown=terminals.FirstOrDefault()?.shutdown;if(shutdown==null)yield break;
                while(!state.FinalServersRed){state.AdvanceWorldTime(Time.unscaledDeltaTime);shutdown.Refresh();yield return null;}
                yield return new WaitForSecondsRealtime(.8f);
                yield return bubble.Say("FRANCIS",data.threat,true);
                state.CompleteFrancisLastWords();wall.SetEncounterEyeFrame(-1);
            }
            finally{Release();busy=false;waitForApproachExit=true;}
        }
        void FixedUpdate()
        {
            if(!moving||body==null)return;
            var offset=Vector2.up*.13f;
            Vector2 target=route.Next(body.position+offset,goal+offset,new Vector2(.38f,.22f),body.transform,null,.2f,Time.unscaledTime)-offset;
            Vector2 delta=target-body.position;float distance=Mathf.Min(delta.magnitude,2.5f*Time.fixedDeltaTime);
            if(distance<.001f){visual?.SetCinematicPose(true,Vector2.up);return;}
            var filter=ContactFilter2D.noFilter;filter.useTriggers=false;
            int count=body.Cast(delta.normalized,filter,hits,distance+.01f);
            for(int i=0;i<count;i++)if(hits[i].collider!=null&&!hits[i].transform.IsChildOf(body.transform))distance=Mathf.Min(distance,Mathf.Max(0,hits[i].distance-.01f));
            visual?.SetCinematicPose(true,delta.normalized,distance>.001f);body.MovePosition(body.position+delta.normalized*distance);
        }
    }
}
