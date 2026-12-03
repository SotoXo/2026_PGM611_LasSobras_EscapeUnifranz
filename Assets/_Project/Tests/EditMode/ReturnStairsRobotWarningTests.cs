using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class ReturnStairsRobotWarningTests
    {
        [TestCase(3,"middle",false,4)] [TestCase(4,"middle",true,3)]
        [TestCase(4,"original",false,5)] [TestCase(5,"original",true,4)]
        public void BothStairPairsAllowReturningWithoutAnArrivalBounce(int floor,string route,bool down,int target)
        {
            string spawn;
            using(var scene=SceneInspection.Open(Path(floor)))
            {
                var zone=Zone(scene);var stairs=zone.GetComponentsInChildren<UStairway>().Single(s=>s.routeId==route);stairs.Initialize(new ZoneRuntimeContext(null,null,null,zone));
                Assert.That(stairs.CanTravel(down),Is.True);spawn=down?stairs.downArrivalSpawnId:stairs.upArrivalSpawnId;
                Vector2 P(float x,float y)=>stairs.transform.TransformPoint(new Vector2(x,y));
                stairs.Step(P(stairs.rightFlight.center.x,stairs.rightFlight.yMax-.15f));Assert.That(stairs.Descending,Is.EqualTo(down));
                stairs.Step(P(stairs.rightFlight.center.x,1.1f));stairs.Step(P(stairs.leftFlight.center.x,1.1f));Assert.That(stairs.Step(P(stairs.leftFlight.center.x,1.7f)),Is.True);stairs.RestoreVisibility();
            }
            using(var scene=SceneInspection.Open(Path(target)))
            {
                var zone=Zone(scene);var stairs=UStairway.FindForSpawn(zone,spawn);Assert.That(stairs,Is.Not.Null);Assert.That(stairs.routeId,Is.EqualTo(route));
                stairs.Initialize(new ZoneRuntimeContext(null,null,null,zone));stairs.BeginArrival(down);Assert.That(stairs.Step(stairs.ArrivalPosition(down)),Is.False);Assert.That(stairs.MapVisible,Is.False);
                stairs.Step(stairs.transform.TransformPoint(new Vector2(stairs.rightFlight.center.x,stairs.rightFlight.yMax+.21f)));Assert.That(stairs.MapVisible,Is.True);
                Assert.That(stairs.CanTravel(!down),Is.True);stairs.Step(stairs.transform.TransformPoint(new Vector2(stairs.rightFlight.center.x,stairs.rightFlight.yMax-.15f)));Assert.That(stairs.Descending,Is.EqualTo(!down));
            }
        }
        [TestCase(false)] [TestCase(true)]public void RobotWarningAllowsEscapingOrCancellingWithAFullCan(bool stun)
        {
            var root=new GameObject("WarningSession");var actor=new GameObject("WarningPlayer");
            try
            {
                var session=root.AddComponent<GameSessionController>();session.StartNewGame();var flow=root.AddComponent<SceneFlowController>();var body=actor.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;
                var settings=new SerializedObject(flow);settings.FindProperty("playerBody").objectReferenceValue=body;settings.ApplyModifiedPropertiesWithoutUndo();
                using(var scene=SceneInspection.Open(Path(4)))
                {
                    var zone=Zone(scene);var cart=zone.GetComponentsInChildren<MiniAutoController>().Single(c=>c.directionalArt!=null);typeof(MiniAutoController).GetMethod("Awake",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(cart,null);
                    var bomb=cart.GetComponent<YellowAutoExplosion>();bomb.Initialize(new ZoneRuntimeContext(session,flow,null,zone));actor.transform.position=cart.transform.position+Vector3.right*.7f;Physics2D.SyncTransforms();
                    Assert.That(bomb.TryDetonate(),Is.False);Assert.That(bomb.IsArming,Is.True);Assert.That(cart.GetComponent<PatrolMover2D>().MovementLocked,Is.True);Assert.That(bomb.explosionMaterial,Is.Not.Null);
                    if(stun){cart.SuspendFor(4);Assert.That(bomb.Advance(.5f),Is.False);Assert.That(bomb.IsArming,Is.False);Assert.That(cart.GetComponent<PatrolMover2D>().MovementLocked,Is.False);Assert.That(bomb.Exploded,Is.False);}
                    else {bomb.Advance(.5f);actor.transform.position=cart.transform.position+Vector3.right*2.5f;Physics2D.SyncTransforms();Assert.That(bomb.Advance(.51f),Is.True);Assert.That(bomb.Exploded,Is.True);}
                    Assert.That(session.State.Lives,Is.EqualTo(5));
                }
            }
            finally{Object.DestroyImmediate(actor);Object.DestroyImmediate(root);}
        }
        static ZoneContext Zone(SceneInspection scene)=>scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
        static string Path(int floor)=>"Assets/_Project/Scenes/Zones/Z"+(floor+5).ToString("D2")+"_Piso"+floor+"Aulas.unity";
    }
}
