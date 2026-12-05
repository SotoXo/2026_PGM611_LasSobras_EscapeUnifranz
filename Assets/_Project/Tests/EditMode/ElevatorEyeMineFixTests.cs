using System.Collections;
using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Encounters;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class ElevatorEyeMineFixTests
    {
        static void Set(object o,string name,object value)=>o.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).SetValue(o,value);
        static void Run(IEnumerator routine){while(routine.MoveNext())if(routine.Current is IEnumerator nested)Run(nested);}
        [Test]public void ClosingDoorAlwaysStaysBehindPassengerArtwork()
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z10_Piso5Aulas.unity"))
            {
                var lift=scene.Scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ElevatorDoorAnimation>()).Single();var actor=new GameObject("DoorDepthPassenger");
                try
                {
                    var body=actor.AddComponent<Rigidbody2D>();body.gravityScale=0;var feet=actor.AddComponent<CapsuleCollider2D>();feet.size=new Vector2(.38f,.22f);feet.offset=Vector2.up*.13f;
                    var art=actor.AddComponent<SpriteRenderer>();art.sortingLayerID=lift.doorRenderer.sortingLayerID;art.sortingOrder=-1200;
                    var flow=actor.AddComponent<SceneFlowController>();var mode=actor.AddComponent<GameplayModeController>();Set(flow,"playerBody",body);Set(flow,"gameplayMode",mode);
                    lift.BeginArrival();Run(lift.Arrive());body.position=lift.cabinBounds.max+Vector2.up;Physics2D.SyncTransforms();lift.ShouldBoard(flow);
                    body.position=lift.cabinCenter;Physics2D.SyncTransforms();Assert.That(lift.ShouldBoard(flow),Is.True);Run(lift.PrepareTravel(body));Assert.That(lift.Boarded,Is.True);
                    Assert.That(lift.doorRenderer.sortingOrder,Is.LessThan(art.sortingOrder));
                    art.sortingOrder=-1300;typeof(ElevatorDoorAnimation).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(lift,null);Assert.That(lift.doorRenderer.sortingOrder,Is.LessThan(art.sortingOrder));
                }
                finally{Object.DestroyImmediate(actor);}
            }
        }
        [Test]public void EyeScreensStayBrightWithoutIlluminatingTheWallAndSurviveReload()
        {
            var root=new GameObject("ScreenSession");
            try
            {
                var session=root.AddComponent<GameSessionController>();session.StartNewGame();
                using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z08_Piso3Aulas.unity"))
                {
                    var wall=scene.Scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<BombBreakableWall>()).Single();
                    var context=new ZoneRuntimeContext(session,null,null,wall.GetComponentInParent<ZoneContext>());wall.Initialize(context);
                    Assert.That(wall.eyeVisual.sharedMaterial.shader.name,Is.EqualTo("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
                    Assert.That(wall.wallVisual.sharedMaterial,Is.Not.SameAs(wall.eyeVisual.sharedMaterial));
                    Assert.That(wall.eyeVisual.GetComponentsInChildren<Light2D>().Any(l=>l.enabled),Is.False);
                    session.State.AddItem(GameState.BombItemId);Assert.That(wall.TryPlant(),Is.True);
                    session.State.AdvanceWorldTime(wall.BlastAge+BombBreakableWall.EyeDelaySeconds-.01f);wall.RefreshVisuals();Assert.That(wall.EyeVisible,Is.False);
                    session.State.AdvanceWorldTime(.02f);wall.RefreshVisuals();Assert.That(wall.EyeVisible,Is.True);
                    session.RestoreState(JsonUtility.FromJson<GameState>(JsonUtility.ToJson(session.State)));wall.Initialize(context);
                    Assert.That(wall.EyeVisible,Is.True);Assert.That(wall.eyeVisual.GetComponentsInChildren<Light2D>().Any(l=>l.enabled),Is.False);
                }
            }
            finally{Object.DestroyImmediate(root);}
        }
        [TestCase(false)][TestCase(true)]public void ArmedMineDetectsAStationaryEnemyWithoutRequiringAnotherTriggerEvent(bool crab)
        {
            var enemy=new GameObject("MineContactEnemy");var player=new GameObject("MineContactPlayer");GameObject obj=null;
            try
            {
                enemy.transform.position=new Vector2(200,200.2f);enemy.AddComponent<Rigidbody2D>().gravityScale=0;var body=enemy.AddComponent<BoxCollider2D>();body.size=new Vector2(.4f,.3f);body.offset=Vector2.up*.15f;
                if(crab)enemy.AddComponent<MechanicalCrabController>();
                else
                {
                    var mover=enemy.AddComponent<PatrolMover2D>();var sensorObject=new GameObject("EnemySensor");sensorObject.transform.SetParent(enemy.transform,false);var sensor=sensorObject.AddComponent<DetectionSensor2D>();var robot=enemy.AddComponent<MiniAutoController>();Set(robot,"mover",mover);Set(robot,"sensor",sensor);
                }
                player.transform.position=new Vector2(200,200);var playerCollider=player.AddComponent<BoxCollider2D>();playerCollider.size=Vector2.one*.25f;
                obj=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Shared/Generated/Misiones/CraftedMine.prefab"),new Vector2(200,200),Quaternion.identity);var mine=obj.GetComponent<CraftedMine>();typeof(CraftedMine).GetMethod("Awake",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(mine,null);Physics2D.SyncTransforms();
                mine.Advance(.5f);Assert.That(mine.Exploded,Is.False);Assert.That(mine.TryDetonate(playerCollider),Is.False);
                mine.Advance(.51f);Assert.That(mine.Exploded,Is.True);Assert.That(enemy.activeSelf,Is.False);Assert.That(player.activeSelf,Is.True);Assert.That(mine.GetComponent<Collider2D>().enabled,Is.False);
                Assert.That(mine.visual.sprite,Is.SameAs(mine.frames[4]));mine.Advance(mine.durations[4]+.001f);Assert.That(mine.visual.sprite,Is.SameAs(mine.frames[5]));
            }
            finally{if(obj!=null)Object.DestroyImmediate(obj);Object.DestroyImmediate(enemy);Object.DestroyImmediate(player);}
        }
        [Test]public void DistantEnemySensorsDoNotTriggerAnArmedMine()
        {
            var enemy=new GameObject("DistantMineSensor");GameObject obj=null;
            try
            {
                enemy.transform.position=new Vector2(203,200);enemy.AddComponent<MechanicalCrabController>();enemy.AddComponent<BoxCollider2D>().size=Vector2.one*.4f;
                var sensor=new GameObject("Sensor");sensor.transform.SetParent(enemy.transform,false);var trigger=sensor.AddComponent<CircleCollider2D>();trigger.radius=5;trigger.isTrigger=true;
                obj=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Shared/Generated/Misiones/CraftedMine.prefab"),new Vector2(200,200),Quaternion.identity);var mine=obj.GetComponent<CraftedMine>();typeof(CraftedMine).GetMethod("Awake",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(mine,null);Physics2D.SyncTransforms();mine.Advance(1.1f);
                Assert.That(mine.Exploded,Is.False);Assert.That(mine.TryDetonate(trigger),Is.False);Assert.That(enemy.activeSelf,Is.True);
            }
            finally{if(obj!=null)Object.DestroyImmediate(obj);Object.DestroyImmediate(enemy);}
        }
    }
}
