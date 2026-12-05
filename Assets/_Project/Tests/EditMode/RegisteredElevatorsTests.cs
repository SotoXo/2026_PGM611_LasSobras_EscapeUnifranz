using System.Collections;
using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class RegisteredElevatorsTests
    {
        static void Run(IEnumerator routine){while(routine.MoveNext())if(routine.Current is IEnumerator nested)Run(nested);}
        [TestCase("Z00_Entrada",1)][TestCase("Z07_Aula2",2)][TestCase("Z08_Piso3Aulas",3)][TestCase("Z09_Piso4Aulas",4)][TestCase("Z10_Piso5Aulas",5)]
        public void AuthoredMarkerControlsBoardingClosingAndArrival(string name,int floor)
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/"+name+".unity"))
            {
                var zone=scene.Scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ZoneContext>()).Single();var lift=zone.GetComponentInChildren<ElevatorDoorAnimation>();
                Assert.That(lift.requireBoardingMarker,Is.True);Assert.That(lift.frames.Length,Is.EqualTo(10));Assert.That(lift.closingFrames.Length,Is.EqualTo(10));Assert.That(lift.frameSeconds.All(t=>t>0),Is.True);Assert.That(lift.closingFrameSeconds.All(t=>t>0),Is.True);
                var plate=zone.GetComponentsInChildren<SpriteRenderer>().Single(s=>s.name=="Ascensor_Suelo");Assert.That(plate.sortingLayerName,Is.EqualTo("Ground"));
                var rect=RegisteredElevatorsSetup.AuthoredRect(floor);float ppu=floor==1?610f/30:32;
                Assert.That(lift.doorRenderer.transform.position.x,Is.EqualTo(rect.x/ppu).Within(.001));Assert.That(lift.doorRenderer.transform.position.y,Is.EqualTo(rect.y/ppu).Within(.001));
                Vector2 markerPixel=floor==1?new Vector2(11.5f,5.5f):floor==2?new Vector2(17.5f,7.5f):new Vector2(24.5f,12);
                Assert.That(Vector2.Distance(lift.cabinCenter,(new Vector2(rect.x,rect.y)+markerPixel)/ppu),Is.LessThan(.001f));
                var actor=new GameObject("RegisteredLiftPassenger");
                try
                {
                    var body=actor.AddComponent<Rigidbody2D>();body.gravityScale=0;var capsule=actor.AddComponent<CapsuleCollider2D>();capsule.size=new Vector2(.38f,.22f);capsule.offset=Vector2.up*.13f;
                    var flow=actor.AddComponent<SceneFlowController>();var mode=actor.AddComponent<GameplayModeController>();typeof(SceneFlowController).GetField("playerBody",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(flow,body);typeof(SceneFlowController).GetField("gameplayMode",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(flow,mode);
                    lift.BeginArrival();Run(lift.Arrive());body.position=lift.cabinBounds.max+Vector2.up;Physics2D.SyncTransforms();Assert.That(lift.ShouldBoard(flow),Is.False);
                    body.position=lift.cabinBounds.center;Physics2D.SyncTransforms();Assert.That(lift.ShouldBoard(flow),Is.False,"The geometric center is not the painted boarding point");
                    body.position=lift.cabinCenter+Vector2.right*.2f;Physics2D.SyncTransforms();Assert.That(lift.ShouldBoard(flow),Is.False);Run(lift.PrepareTravel(body));Assert.That(lift.Boarded,Is.False);
                    body.position=lift.cabinCenter;Physics2D.SyncTransforms();Assert.That(lift.ShouldBoard(flow),Is.True);Assert.That(lift.ArrivalPivot(body),Is.EqualTo(lift.cabinCenter));
                    Assert.That(Physics2D.OverlapBoxAll(body.position+capsule.offset,capsule.size,0).Any(c=>!c.isTrigger&&c.attachedRigidbody!=body),Is.False);
                    Run(lift.PrepareTravel(body));Assert.That(lift.Boarded,Is.True);Assert.That(lift.doorRenderer.sprite,Is.SameAs(lift.closingFrames.Last()));
                    lift.BeginArrival();Run(lift.Arrive());Assert.That(lift.ShouldBoard(flow),Is.False,"Arrival cannot immediately start another journey");
                }
                finally{Object.DestroyImmediate(actor);}
            }
        }
        [TestCase("Z00_Entrada",1)][TestCase("Z07_Aula2",2)][TestCase("Z08_Piso3Aulas",3)][TestCase("Z09_Piso4Aulas",4)][TestCase("Z10_Piso5Aulas",5)]
        public void PathFromTheHallToMarkerIsClearAndEditedMapTexturesAreRegistered(string name,int floor)
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/"+name+".unity"))
            {
                var zone=scene.Scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ZoneContext>()).Single();var lift=zone.GetComponentInChildren<ElevatorDoorAnimation>();
                lift.CancelTravel();
                for(float y=lift.cabinCenter.y;y<=lift.cabinBounds.yMax+.2f;y+=.08f)Assert.That(Physics2D.OverlapBoxAll(new Vector2(lift.cabinCenter.x,y+.13f),new Vector2(.38f,.22f),0).Any(c=>!c.isTrigger),Is.False,"Cabin approach at "+y);
                string folder=RegisteredElevatorsSetup.MapFolder(floor);
                var map=AssetDatabase.LoadAssetAtPath<FloorMapArt>(folder.Substring(0,folder.Length-5)+"MapaDelPiso.asset");Assert.That(map,Is.Not.Null);Assert.That(map.walls,Is.SameAs(AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"muros.png")));
                Assert.That(zone.GetComponentsInChildren<SpriteRenderer>().Any(s=>s.sprite!=null&&AssetDatabase.GetAssetPath(s.sprite).Contains("AscensorIntegrado")),Is.True);
            }
        }
    }
}
