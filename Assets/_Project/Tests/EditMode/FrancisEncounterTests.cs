using System.Collections;
using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEngine;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class FrancisEncounterTests
    {
        static void Set(object o,string name,object value)=>o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(o,value);
        [Test]public void CountdownWaitsForLastThreatAcrossSaveAndStartsWithAllEightySeconds()
        {
            var state=new GameState();state.EnableFrancisEncounter();state.CompleteFrancisIntro();state.MarkFinalServersRed();state.AdvanceFinalEscape(90);
            Assert.That(state.FinalAlarmStarted,Is.False);Assert.That(state.FinalAlertElapsed,Is.Zero);
            state=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(state));state.EnableFrancisEncounter();state.AdvanceFinalEscape(90);Assert.That(state.FinalAlarmStarted,Is.False);
            state.CompleteFrancisLastWords();state.AdvanceFinalEscape(GameState.FinalAlertSeconds);
            Assert.That(state.FinalAlarmStarted,Is.True);Assert.That(state.FinalEscapeRemaining,Is.EqualTo(80));
        }
        [Test]public void ExistingEscapesContinueWithoutReplayingTheEncounter()
        {
            var state=new GameState();state.MarkFinalServersRed();state.AdvanceFinalEscape(GameState.FinalAlertSeconds+7);state.EnableFrancisEncounter();
            Assert.That(state.FrancisLastWordsDone,Is.True);state.AdvanceFinalEscape(1);Assert.That(state.FinalEscapeRemaining,Is.EqualTo(72).Within(.001f));
        }
        [Test]public void BubbleContainsBothAuthoredAnimationsAtNativeSizeAndTiming()
        {
            var data=Resources.Load<FrancisEncounterData>("Presentation/FrancisEncounter");Assert.That(data,Is.Not.Null);
            Assert.That(data.appear.Length,Is.EqualTo(12));Assert.That(data.disappear.Length,Is.EqualTo(12));
            Assert.That(data.appearSeconds.Sum(),Is.EqualTo(.615f).Within(.001f));Assert.That(data.disappearSeconds.Sum(),Is.EqualTo(.615f).Within(.001f));
            foreach(var frame in data.appear.Concat(data.disappear)){Assert.That(frame.rect.size,Is.EqualTo(new Vector2(320,64)));Assert.That(frame.texture.filterMode,Is.EqualTo(FilterMode.Point));}
        }
        [Test]public void RealRoomSequenceWalksToSolidServerConsumesOneUsbAndReleasesControlAfterThreat()
        {
            var actor=new GameObject("FrancisSequenceActor");var previous=Physics2D.simulationMode;
            try
            {
                Physics2D.simulationMode=SimulationMode2D.Script;
                var session=actor.AddComponent<GameSessionController>();session.StartNewGame();
                var mode=actor.AddComponent<GameplayModeController>();var flow=actor.AddComponent<SceneFlowController>();var body=actor.AddComponent<Rigidbody2D>();body.gravityScale=0;body.constraints=RigidbodyConstraints2D.FreezeRotation;
                var feet=actor.AddComponent<CapsuleCollider2D>();feet.size=new Vector2(.38f,.22f);feet.offset=Vector2.up*.13f;Set(flow,"playerBody",body);
                using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z08_Piso3Aulas.unity"))
                {
                    var zone=scene.Scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ZoneContext>()).Single();
                    var wall=zone.GetComponentInChildren<BombBreakableWall>();var context=new ZoneRuntimeContext(session,flow,mode,zone);
                    foreach(var terminal in zone.GetComponentsInChildren<WorkshopUsbTerminal>())terminal.Initialize(context);
                    wall.Initialize(context);var encounter=wall.GetComponent<FrancisConfrontation>();
                    session.State.AddItem(GameState.BombItemId);wall.TryPlant();session.State.AdvanceWorldTime(wall.BlastAge+BombBreakableWall.EyeDelaySeconds+.1f);wall.RefreshVisuals();
                    body.position=new Vector2(wall.plantAnchor.position.x,wall.plantAnchor.position.y+.8f);Physics2D.SyncTransforms();
                    Assert.That(encounter.CanStartAt(wall.plantAnchor.position),Is.False);Assert.That(encounter.CanStartAt(body.position),Is.True);
                    session.State.AddItem(WorkshopUsbTerminal.UsbItemId);
                    var routine=(IEnumerator)typeof(FrancisConfrontation).GetMethod("Play",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(encounter,null);
                    bool sawIntro=false,sawRed=false;int steps=0;
                    while(routine.MoveNext())
                    {
                        Assert.That(++steps,Is.LessThan(3000),"Scripted movement failed to reach the actual server");
                        Assert.That(mode.CurrentMode,Is.EqualTo(GameplayMode.Dialogue));
                        // Dialogue playback has its own asset test; emulate reading to completion here.
                        if(routine.Current is IEnumerator){Assert.That(body.constraints.HasFlag(RigidbodyConstraints2D.FreezePosition),Is.True);continue;}
                        if(session.State.FrancisIntroDone)sawIntro=true;
                        session.State.AdvanceWorldTime(.02f);wall.RefreshVisuals();
                        typeof(FrancisConfrontation).GetMethod("FixedUpdate",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(encounter,null);Physics2D.Simulate(.02f);
                        if(session.State.FinalServersRed){sawRed=true;Assert.That(session.State.FinalAlarmStarted,Is.False);Assert.That(session.State.FrancisLastWordsDone,Is.False);}
                    }
                    Assert.That(sawIntro&&sawRed,Is.True,"intro="+sawIntro+" red="+sawRed+" steps="+steps+" position="+body.position+" goal="+typeof(FrancisConfrontation).GetField("goal",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(encounter));Assert.That(session.State.HasItem(WorkshopUsbTerminal.UsbItemId),Is.False);
                    Assert.That(session.State.FrancisLastWordsDone,Is.True);Assert.That(mode.CurrentMode,Is.EqualTo(GameplayMode.Explore));Assert.That(body.constraints,Is.EqualTo(RigidbodyConstraints2D.FreezeRotation));
                    session.State.AdvanceFinalEscape(GameState.FinalAlertSeconds);Assert.That(session.State.FinalEscapeRemaining,Is.EqualTo(80));
                }
            }
            finally{Physics2D.simulationMode=previous;Object.DestroyImmediate(actor);}
        }
    }
}
