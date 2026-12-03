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
    public sealed class YellowAutoExplosionTests
    {
        [TestCase(3,2)] [TestCase(4,1)] public void OnlyYellowCarsHaveProximityExplosions(int floor,int count)
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z"+(floor+5).ToString("D2")+"_Piso"+floor+"Aulas.unity"))
            {
                var cars=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MiniAutoController>()).ToArray();Assert.That(cars.Count(c=>c.GetComponent<YellowAutoExplosion>()!=null),Is.EqualTo(count));
                foreach(var car in cars.Where(c=>c.directionalArt!=null))
                {Assert.That(car.GetComponentsInChildren<HazardContact2D>(true).All(h=>!h.enabled),Is.True);foreach(var direction in car.directionalArt.directions){Assert.That(direction.explosion.Length,Is.EqualTo(16));Assert.That(direction.explosionSeconds.Length,Is.EqualTo(16));}}
                Assert.That(cars.Where(c=>c.directionalArt==null).All(c=>c.GetComponent<YellowAutoExplosion>()==null),Is.True);
            }
        }
        [Test] public void YellowCarExplodesAtCloseRangeOnceAndDealsFourHearts()
        {
            var root=new GameObject("YellowBlastSession");var actor=new GameObject("Player");
            try
            {
                var session=root.AddComponent<GameSessionController>();session.StartNewGame();var flow=root.AddComponent<SceneFlowController>();var body=actor.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;
                var settings=new SerializedObject(flow);settings.FindProperty("playerBody").objectReferenceValue=body;settings.ApplyModifiedPropertiesWithoutUndo();
                using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z09_Piso4Aulas.unity"))
                {
                    var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var car=zone.GetComponentsInChildren<MiniAutoController>().Single(c=>c.directionalArt!=null);
                    typeof(MiniAutoController).GetMethod("Awake",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(car,null);
                    var explosion=car.GetComponent<YellowAutoExplosion>();explosion.Initialize(new ZoneRuntimeContext(session,flow,null,zone));
                    actor.transform.position=car.transform.position+Vector3.right*2;Physics2D.SyncTransforms();Assert.That(explosion.TryDetonate(),Is.False);Assert.That(session.State.Lives,Is.EqualTo(5));
                    actor.transform.position=car.transform.position+Vector3.right*.7f;Physics2D.SyncTransforms();car.SuspendFor(4);Assert.That(explosion.TryDetonate(),Is.False);
                    car.SetOperational(true);Assert.That(explosion.TryDetonate(),Is.False);Assert.That(explosion.IsArming,Is.True);Assert.That(session.State.Lives,Is.EqualTo(5));
                    var warning=zone.GetComponentInChildren<YellowAutoExplosionEffect>();Assert.That(warning.IsArming,Is.True);warning.AdvanceAnimation(.2f);Assert.That(warning.FrameIndex,Is.EqualTo(1));
                    Assert.That(explosion.Advance(.99f),Is.False);Assert.That(session.State.Lives,Is.EqualTo(5));Assert.That(explosion.Advance(.02f),Is.True);Assert.That(session.State.Lives,Is.EqualTo(1));Assert.That(car.gameObject.activeSelf,Is.False);Assert.That(explosion.TryDetonate(),Is.False);Assert.That(session.State.Lives,Is.EqualTo(1));
                    var effect=zone.GetComponentInChildren<YellowAutoExplosionEffect>();Assert.That(effect,Is.Not.Null);Assert.That(effect.GetComponent<SpriteRenderer>().sprite,Is.Not.Null);
                }
            }
            finally{Object.DestroyImmediate(actor);Object.DestroyImmediate(root);}
        }
    }
}
