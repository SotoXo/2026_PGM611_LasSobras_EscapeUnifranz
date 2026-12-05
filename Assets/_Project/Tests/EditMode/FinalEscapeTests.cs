using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Interaction;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class FinalEscapeTests
    {
        [Test]public void AlertThenEightySecondsPersistsAndTimeoutCannotWinAndCanRetry()
        {
            var state=new GameState();state.MarkFinalServersRed();state.AdvanceFinalEscape(.6f);Assert.That(state.FinalAlarmStarted,Is.False);
            state.AdvanceFinalEscape(.6f);Assert.That(state.FinalAlarmStarted,Is.True);Assert.That(state.FinalEscapeRemaining,Is.EqualTo(80).Within(.001f));
            state.AdvanceFinalEscape(10);state=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(state));Assert.That(state.FinalEscapeRemaining,Is.EqualTo(70).Within(.001f));
            Assert.That(state.TryFinishFinalEscape("piso3_aulas"),Is.False);state.AdvanceFinalEscape(70);Assert.That(state.FinalEscapeExpired,Is.True);Assert.That(state.TryFinishFinalEscape("entrada"),Is.False);
            state.LoseLives(GameState.MaximumLives);state.RestoreLives();Assert.That(state.FinalEscapeExpired,Is.False);Assert.That(state.FinalEscapeRemaining,Is.EqualTo(80));
            Assert.That(FinalEscapeController.CountsTime(GameplayMode.Transition),Is.True);Assert.That(FinalEscapeController.CountsTime(GameplayMode.Pause),Is.False);Assert.That(FinalEscapeController.CountsTime(GameplayMode.Inventory),Is.False);
        }
        [TestCase("Z00_Entrada")][TestCase("Z01_Hall")][TestCase("Z02_ARCA")]
        public void VictoryRequiresReachingTheMarkedGroundExitBeforeZero(string name)
        {
            var root=new GameObject("EscapeGoalSession");var actor=new GameObject("ExitTestActor");
            try
            {
                var session=root.AddComponent<GameSessionController>();session.StartNewGame();var mode=root.AddComponent<GameplayModeController>();mode.SetMode(GameplayMode.Explore);
                var flow=root.AddComponent<SceneFlowController>();var data=new UnityEditor.SerializedObject(flow);data.FindProperty("playerBody").objectReferenceValue=actor.AddComponent<Rigidbody2D>();data.ApplyModifiedPropertiesWithoutUndo();
                using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/"+name+".unity"))
                {
                    var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var goal=zone.GetComponentInChildren<FinalEscapeExit>();Assert.That(goal,Is.Not.Null);
                    goal.Initialize(new ZoneRuntimeContext(session,flow,mode,zone));Physics2D.SyncTransforms();
                    Vector2 center=goal.area.bounds.center;
                    Assert.That(Physics2D.OverlapBoxAll(center+Vector2.up*.13f,new Vector2(.38f,.22f),0).Any(c=>!c.isTrigger),Is.False,"The marked exit must be walkable.");
                    Assert.That(goal.TryArrive(center),Is.False);session.State.MarkFinalServersRed();session.State.AdvanceFinalEscape(1.2f);
                    actor.transform.position=center+Vector2.down*.15f;Physics2D.SyncTransforms();
                    typeof(FinalEscapeExit).GetMethod("Update",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(goal,null);
                    Assert.That(session.State.FinalEscapeWon,Is.False,"Walking to the door must not finish the game without E");
                    Assert.That(goal.TryArrive(center+Vector2.right*20),Is.False);
                    var sensorObject=new GameObject("ExitSensor");sensorObject.transform.SetParent(actor.transform,false);sensorObject.AddComponent<CircleCollider2D>().isTrigger=true;var sensor=sensorObject.AddComponent<InteractionSensor>();
                    typeof(InteractionSensor).GetMethod("OnTriggerEnter2D",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(sensor,new object[]{goal.area});Assert.That(sensor.ResolveCurrent(actor.transform.position),Is.SameAs(goal));
                    goal.Interact();Assert.That(session.State.HasFlag(GameFlagId.GameCompleted),Is.False);Assert.That(session.State.FinalEscapeCinematicPending,Is.True);Assert.That(session.State.FinalEscapeWon,Is.True);Assert.That(mode.CurrentMode,Is.EqualTo(GameplayMode.Ending));
                }
            }
            finally{Object.DestroyImmediate(actor);Object.DestroyImmediate(root);}
        }
        [Test]public void FinalUsbWaitsForVeinsThenRedThenExclamationThenStartsEscape()
        {
            var root=new GameObject("FinalUsbSession");var actor=new GameObject("FinalUsbActor");var sensorObject=new GameObject("FinalUsbSensor");
            try
            {
                var session=root.AddComponent<GameSessionController>();session.StartNewGame();sensorObject.transform.SetParent(actor.transform,false);sensorObject.AddComponent<CircleCollider2D>().isTrigger=true;var sensor=sensorObject.AddComponent<InteractionSensor>();
                using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z08_Piso3Aulas.unity"))
                {
                    var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var context=new ZoneRuntimeContext(session,null,null,zone);
                    var wall=zone.GetComponentInChildren<BombBreakableWall>();wall.Initialize(context);var terminals=zone.GetComponentsInChildren<WorkshopUsbTerminal>();Assert.That(terminals.Length,Is.EqualTo(2));foreach(var t in terminals)t.Initialize(context);
                    session.State.AddItem(WorkshopUsbTerminal.UsbItemId);Assert.That(terminals[0].TryInsertUsb(),Is.False);Assert.That(session.State.HasItem(WorkshopUsbTerminal.UsbItemId),Is.True);
                    session.State.DetonateHackerBomb(wall.BlastAge+BombBreakableWall.EyeDelaySeconds+30);wall.RefreshVisuals();Assert.That(wall.CurrentEyeFrame,Is.EqualTo(20));
                    foreach(var t in terminals)
                    {
                        actor.transform.position=t.transform.position+Vector3.down*.55f;Physics2D.SyncTransforms();
                        typeof(InteractionSensor).GetMethod("OnTriggerEnter2D",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(sensor,new object[]{t.GetComponent<CircleCollider2D>()});Assert.That(sensor.ResolveCurrent(actor.transform.position),Is.SameAs(t));
                    }
                    var shutdown=terminals[1].shutdown;Assert.That(shutdown.usbVisual,Is.Not.Null);Assert.That(terminals[1].TryInsertUsb(),Is.True);Assert.That(session.State.HasItem(WorkshopUsbTerminal.UsbItemId),Is.False);
                    Assert.That(shutdown.usbVisual.enabled,Is.True);var insertionStart=shutdown.usbVisual.transform.position;
                    session.State.AdvanceWorldTime(WorkshopServerShutdown.InsertionSeconds);shutdown.Refresh();Assert.That(Vector3.Distance(insertionStart,shutdown.usbVisual.transform.position),Is.GreaterThan(.1f));
                    session.State.AdvanceWorldTime(WorkshopServerShutdown.SequenceSeconds-.01f);shutdown.Refresh();wall.RefreshVisuals();Assert.That(session.State.FinalServersRed,Is.False);Assert.That(wall.CurrentEyeFrame,Is.EqualTo(20));
                    session.State.AdvanceWorldTime(.03f);shutdown.Refresh();Assert.That(shutdown.CurrentFrame,Is.EqualTo(12));Assert.That(session.State.FinalServersRed,Is.True);Assert.That(session.State.FinalAlarmStarted,Is.False);
                    wall.RefreshVisuals();Assert.That(wall.CurrentEyeFrame,Is.EqualTo(21));session.State.AdvanceFinalEscape(1.2f);wall.RefreshVisuals();Assert.That(wall.CurrentEyeFrame,Is.EqualTo(23));Assert.That(session.State.FinalEscapeRemaining,Is.EqualTo(80).Within(.001f));
                }
            }
            finally{Object.DestroyImmediate(sensorObject);Object.DestroyImmediate(actor);Object.DestroyImmediate(root);}
        }
        [Test]public void WorkshopComputersHaveFourSolidBodies()
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z09_Piso4Aulas.unity"))
            {var group=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>()).Single(t=>t.name=="Computadoras_Solidas_Taller");var boxes=group.GetComponentsInChildren<BoxCollider2D>();Assert.That(boxes.Length,Is.EqualTo(4));Assert.That(boxes.All(b=>b.enabled&&!b.isTrigger),Is.True);}
        }
    }
}
