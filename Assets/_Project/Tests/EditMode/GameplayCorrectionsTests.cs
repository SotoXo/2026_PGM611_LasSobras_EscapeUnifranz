using System;
using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class GameplayCorrectionsTests
    {
        [Test]public void CorrectedMonitorsContainTheChairAndUseAllNewFrames()
        {
            using(var inspection=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z07_Aula2.unity"))
            {
                var pcs=inspection.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<OneShotVirusPc>()).ToArray();Assert.That(pcs.Length,Is.EqualTo(36));
                foreach(var pc in pcs){Assert.That(pc.frames.Length,Is.EqualTo(32));Assert.That(pc.frames.All(f=>f.rect.size==new Vector2(23,33)),Is.True);Assert.That(pc.transform.localPosition,Is.EqualTo(Vector3.zero));Assert.That(pc.transform.parent.GetComponent<SpriteRenderer>().enabled,Is.False);}
            }
        }
        [Test]public void CameraTargetsHaveAUsableRouteFromTheNearestCart()
        {
            using(var inspection=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z10_Piso5Aulas.unity"))
            {
                Physics2D.SyncTransforms();var roots=inspection.Scene.GetRootGameObjects();var carts=roots.SelectMany(o=>o.GetComponentsInChildren<MiniAutoController>()).ToArray();
                foreach(var camera in roots.SelectMany(o=>o.GetComponentsInChildren<SecurityCamera2D>()))
                {
                    Vector2 origin=camera.sensor.transform.position;Vector2? valid=null;
                    for(float distance=.1f;distance<3f&&!valid.HasValue;distance+=.1f)for(float side=-.5f;side<=.5f;side+=.1f)
                    {var p=origin+new Vector2(side,-distance);if(DetectionSensor2D.IsInField(origin,p,camera.sensor.transform.up,4,70)&&!Physics2D.OverlapCircleAll(p,.2f).Any(c=>!c.isTrigger)&&DetectionSensor2D.HasLineOfSight(origin,p,~0,camera.transform)) {valid=p;break;}}
                    Assert.That(valid.HasValue,Is.True,camera.name+" cannot see a walkable target");Vector2 goal=valid.Value;
                    var cart=SecurityCamera2D.NearestRobot(carts,goal);var body=cart.GetComponent<Rigidbody2D>();var collider=cart.GetComponentsInChildren<Collider2D>().First(c=>!c.isTrigger&&c.attachedRigidbody==body);Vector2 start=collider.bounds.center;Vector2 offset=start-(Vector2)cart.transform.position;
                    var type=typeof(PatrolMover2D).Assembly.GetType("EscapeUNIFRANZ.Hazards.ObstacleRoute2D");var nav=Activator.CreateInstance(type,true);
                    Vector2 next=start;
                    for(int tick=0;tick<120&&Vector2.Distance(start,next)<.001f;tick++)next=(Vector2)type.GetMethod("Next").Invoke(nav,new object[]{start,goal+offset,(Vector2)collider.bounds.size+Vector2.one*.02f,cart.transform,null,.4f,1f+tick/60f});
                    Assert.That(Vector2.Distance(start,next),Is.GreaterThan(.001f),camera.name+" / "+cart.name+" start="+start+" goal="+goal);
                }
            }
        }
    }
}
