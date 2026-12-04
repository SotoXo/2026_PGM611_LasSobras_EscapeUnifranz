using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Interaction;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class BombInteractionDamageTests
    {
        [TestCase(.9f,1)] [TestCase(2.1f,5)]
        public void EPlacesThroughOwnDebrisAndBlastDealsFourHeartsOnlyOnce(float distance,int remaining)
        {
            var root=new GameObject("BombDamageSession");var actor=new GameObject("BombPlayer");var sensorObject=new GameObject("RealInteractionSensor");
            try
            {
                var session=root.AddComponent<GameSessionController>();session.StartNewGame();var body=actor.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;
                var flow=root.AddComponent<SceneFlowController>();var data=new SerializedObject(flow);data.FindProperty("playerBody").objectReferenceValue=body;data.ApplyModifiedPropertiesWithoutUndo();
                sensorObject.transform.SetParent(actor.transform,false);sensorObject.AddComponent<CircleCollider2D>().isTrigger=true;var sensor=sensorObject.AddComponent<InteractionSensor>();
                using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z10_Piso5Aulas.unity"))
                {
                    var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var barrier=zone.GetComponentInChildren<ScrapBombBarrier>();var context=new ZoneRuntimeContext(session,flow,null,zone);barrier.Initialize(context);
                    actor.transform.position=new Vector2(30.0625f,8.8f);Physics2D.SyncTransforms();session.State.AddItem(GameState.BombItemId);
                    typeof(InteractionSensor).GetMethod("OnTriggerEnter2D",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(sensor,new object[]{barrier.GetComponent<BoxCollider2D>()});
                    var target=sensor.ResolveCurrent(actor.transform.position);Assert.That(target,Is.SameAs(barrier),"The real E resolver must ignore the barrier's own solid scrap.");
                    // A different wall still blocks interaction, even though own debris is ignored.
                    var otherWall=new GameObject("UnrelatedWall");otherWall.transform.position=new Vector2(30.0625f,9.05f);otherWall.AddComponent<BoxCollider2D>().size=new Vector2(1,.1f);
                    Physics2D.SyncTransforms();Assert.That(sensor.ResolveCurrent(actor.transform.position),Is.Null);
                    Object.DestroyImmediate(otherWall);
                    Physics2D.SyncTransforms();target=sensor.ResolveCurrent(actor.transform.position);Assert.That(target,Is.SameAs(barrier));target.Interact();Assert.That(session.State.HasItem(GameState.BombItemId),Is.False);Assert.That(session.State.DemolitionBombPlanted(barrier.barrierId),Is.True);
                    actor.transform.position=barrier.transform.position+Vector3.down*distance;
                    Physics2D.SyncTransforms();
                    session.State.AdvanceWorldTime(barrier.fuseSeconds-.01f);barrier.RefreshVisuals();Assert.That(session.State.Lives,Is.EqualTo(5));Assert.That(barrier.IsOpen,Is.False);Assert.That(barrier.chargeLabel.text,Does.Contain("1"));
                    session.State.AdvanceWorldTime(.02f);barrier.RefreshVisuals();Assert.That(session.State.Lives,Is.EqualTo(remaining));Assert.That(barrier.IsOpen,Is.True);
                    barrier.RefreshVisuals();Assert.That(session.State.Lives,Is.EqualTo(remaining));session.RestoreState(JsonUtility.FromJson<GameState>(JsonUtility.ToJson(session.State)));barrier.Initialize(context);barrier.RefreshVisuals();Assert.That(session.State.Lives,Is.EqualTo(remaining));
                }
            }
            finally{Object.DestroyImmediate(sensorObject);Object.DestroyImmediate(actor);Object.DestroyImmediate(root);}
        }
        [Test] public void MultiHeartDamageClampsAtZeroAndUpdatesHudOnce()
        {
            var state=new GameState();state.LoseLives(2);int changes=0;state.LivesChanged+=()=>changes++;
            Assert.That(state.LoseLives(4),Is.True);Assert.That(state.Lives,Is.Zero);Assert.That(changes,Is.EqualTo(1));Assert.That(state.LoseLives(4),Is.False);
        }
    }
}
