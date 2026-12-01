using System;
using System.Reflection;
using EscapeUNIFRANZ.Hazards;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class CameraPursuitTests
    {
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
