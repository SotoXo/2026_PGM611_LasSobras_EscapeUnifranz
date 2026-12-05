using System;
using System.Reflection;
using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Player;
using EscapeUNIFRANZ.World;
using EscapeUNIFRANZ.Hazards;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class CameraPursuitTests
    {
        [TestCase("Z08_Piso3Aulas")][TestCase("Z10_Piso5Aulas")]
        public void EveryCameraFrameEmitsItsViewFromTheActualLens(string sceneName)
        {
            var root=new GameObject("CameraLensSession");Texture2D sourcePixels=null;
            try
            {
                var session=root.AddComponent<GameSessionController>();session.StartNewGame();var mode=root.AddComponent<GameplayModeController>();
                using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/"+sceneName+".unity"))
                {
                    var cameras=scene.Scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<SecurityCamera2D>()).Where(c=>c.GetComponent<UpperFloorActor>()!=null).ToArray();Assert.That(cameras.Length,Is.GreaterThan(0));
                    sourcePixels=new Texture2D(2,2);sourcePixels.LoadImage(System.IO.File.ReadAllBytes(UnityEditor.AssetDatabase.GetAssetPath(cameras[0].GetComponent<UpperFloorActor>().frames[0].texture)));
                    foreach(var camera in cameras)
                    {
                        var actor=camera.GetComponent<UpperFloorActor>();var context=new ZoneRuntimeContext(session,null,mode,camera.GetComponentInParent<ZoneContext>());camera.Initialize(context);
                        for(int frame=0;frame<actor.frames.Length;frame++)
                        {
                            actor.visual.sprite=actor.frames[frame];camera.SetAnimationPose(frame);var lens=camera.sensor.transform.position;
                            Assert.That(Vector3.Distance(lens,camera.fieldLight.transform.position),Is.LessThan(.0001f));
                            Assert.That(actor.visual.bounds.Contains(lens),Is.True,camera.name+" frame="+frame+" lens must touch its sprite");
                            var local=actor.visual.transform.InverseTransformPoint(lens);var sprite=actor.visual.sprite;var pixel=(Vector2)local*sprite.pixelsPerUnit+sprite.pivot+sprite.rect.position;
                            var color=sourcePixels.GetPixel(Mathf.FloorToInt(pixel.x),Mathf.FloorToInt(pixel.y));
                            Assert.That(color.a,Is.GreaterThan(.9f));Assert.That(frame<20?color.g>color.r:color.r>color.g,Is.True,"Origin must lie on the blue/red lens, not its mount");
                            Assert.That(Quaternion.Angle(camera.sensor.transform.rotation,camera.fieldLight.transform.rotation),Is.LessThan(.001f));
                            Physics2D.SyncTransforms();Assert.That(DetectionSensor2D.HasLineOfSight(lens,lens+camera.sensor.transform.up*.15f,~0,camera.transform),Is.True,camera.name+" has an obstruction immediately ahead of its lens");
                        }
                        var circle=camera.sensor.GetComponent<CircleCollider2D>();Assert.That(circle.radius,Is.EqualTo(camera.fieldLight.pointLightOuterRadius).Within(.001f));Assert.That(camera.fieldLight.pointLightInnerRadius,Is.Zero);
                    }
                }
            }
            finally{if(sourcePixels!=null)Object.DestroyImmediate(sourcePixels);Object.DestroyImmediate(root);}
        }
        [TestCase(.06f)][TestCase(.2f)][TestCase(1f)][TestCase(3.8f)]
        public void CameraDetectsNearItsLensButStillRespectsWalls(float distance)
        {
            var camera=new GameObject("OpticsCamera");var player=new GameObject("OpticsPlayer");var wall=new GameObject("OpticsWall");
            try
            {
                camera.transform.position=new Vector2(200,200);var mode=camera.AddComponent<GameplayModeController>();
                camera.AddComponent<BoxCollider2D>().size=new Vector2(.2f,.2f);
                var sensorObject=new GameObject("Lens");sensorObject.transform.SetParent(camera.transform,false);sensorObject.transform.rotation=Quaternion.Euler(0,0,180);
                var sensor=sensorObject.AddComponent<DetectionSensor2D>();typeof(DetectionSensor2D).GetMethod("Awake",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(sensor,null);
                sensor.Initialize(new ZoneRuntimeContext(null,null,mode,null));sensor.ConfigureCameraView(camera.transform,4,70);
                player.AddComponent<PlayerMovement2D>();var collider=player.AddComponent<CircleCollider2D>();collider.radius=.01f;player.transform.position=sensor.transform.position+Vector3.down*distance;Physics2D.SyncTransforms();
                var trigger=typeof(DetectionSensor2D).GetMethod("OnTriggerEnter2D",BindingFlags.NonPublic|BindingFlags.Instance);var sense=typeof(DetectionSensor2D).GetMethod("FixedUpdate",BindingFlags.NonPublic|BindingFlags.Instance);
                trigger.Invoke(sensor,new object[]{collider});sense.Invoke(sensor,null);Assert.That(sensor.CurrentTarget,Is.SameAs(player.transform));
                player.transform.position=sensor.transform.position+Vector3.down*2;wall.transform.position=sensor.transform.position+Vector3.down;wall.AddComponent<BoxCollider2D>().size=new Vector2(2,.1f);Physics2D.SyncTransforms();
                typeof(DetectionSensor2D).GetField("nextSenseAt",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(sensor,-1f);sense.Invoke(sensor,null);Assert.That(sensor.HasTarget,Is.False);
            }
            finally{Object.DestroyImmediate(wall);Object.DestroyImmediate(player);Object.DestroyImmediate(camera);Physics2D.SyncTransforms();}
        }
        [TestCase(0,212)] [TestCase(5,180)] [TestCase(10,148)] [TestCase(15,180)] [TestCase(20,180)]
        public void SensorAndLightFollowTheSameSpritePose(int frame,float angle)
        {
            var root=new GameObject("CameraPose");
            try
            {
                var camera=root.AddComponent<SecurityCamera2D>();var sensor=new GameObject("Sensor");sensor.transform.SetParent(root.transform);camera.sensor=sensor.AddComponent<DetectionSensor2D>();
                var light=new GameObject("Light");light.transform.SetParent(root.transform);camera.fieldLight=light.AddComponent<Light2D>();camera.baseAngle=180;camera.sweepDegrees=32;
                camera.SetAnimationPose(frame);Assert.That(Mathf.Abs(Mathf.DeltaAngle(camera.sensor.transform.localEulerAngles.z,angle)),Is.LessThan(.01f));Assert.That(Quaternion.Angle(camera.fieldLight.transform.localRotation,camera.sensor.transform.localRotation),Is.LessThan(.01f));Assert.That(camera.animationDrivenSweep,Is.True);
            }
            finally{Object.DestroyImmediate(root);}
        }
        [Test] public void ReportedPlayerDoesNotMakeTheNavigationGoalUnreachable()
        {
            var robot=new GameObject("RadioRobot");var player=new GameObject("RadioPlayer");
            try
            {
                robot.transform.position=new Vector2(100,100);player.transform.position=new Vector2(104,100);var body=player.AddComponent<BoxCollider2D>();body.size=new Vector2(.38f,.22f);Physics2D.SyncTransforms();
                var type=typeof(PatrolMover2D).Assembly.GetType("EscapeUNIFRANZ.Hazards.ObstacleRoute2D");var nav=Activator.CreateInstance(type,true);var next=type.GetMethod("Next");
                var blocked=(Vector2)next.Invoke(nav,new object[]{(Vector2)robot.transform.position,(Vector2)player.transform.position,new Vector2(.36f,.26f),robot.transform,null,.4f,1f});Assert.That(blocked,Is.EqualTo((Vector2)robot.transform.position));
                var target=(Vector2)next.Invoke(nav,new object[]{(Vector2)robot.transform.position,(Vector2)player.transform.position,new Vector2(.36f,.26f),robot.transform,player.transform,.4f,2f});Assert.That(target,Is.EqualTo((Vector2)player.transform.position));
            }
            finally{Object.DestroyImmediate(robot);Object.DestroyImmediate(player);}
        }
    }
}
