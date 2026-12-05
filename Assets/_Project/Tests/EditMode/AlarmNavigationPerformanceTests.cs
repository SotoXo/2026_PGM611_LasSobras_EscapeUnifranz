using System;
using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEngine;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class AlarmNavigationPerformanceTests
    {
        static Type Navigator=>typeof(PatrolMover2D).Assembly.GetType("EscapeUNIFRANZ.Hazards.ObstacleRoute2D");
        [Test]public void FiveBlockedRobotsHaveBoundedPhysicsWorkPerUpdate()
        {
            var wall=new GameObject("PerformanceSealedWall");var actors=new GameObject[5];
            try
            {
                wall.transform.position=new Vector2(102,100);wall.AddComponent<BoxCollider2D>().size=new Vector2(.4f,60);Physics2D.SyncTransforms();
                var navs=Enumerable.Range(0,5).Select(_=>Activator.CreateInstance(Navigator,true)).ToArray();var next=Navigator.GetMethod("Next");
                for(int i=0;i<5;i++){actors[i]=new GameObject("PerformanceRobot"+i);actors[i].transform.position=new Vector2(100,100+i*.5f);}
                for(int tick=0;tick<30;tick++)for(int i=0;i<5;i++)
                {
                    Vector2 start=actors[i].transform.position;var point=(Vector2)next.Invoke(navs[i],new object[]{start,start+Vector2.right*4,Vector2.one*.3f,actors[i].transform,null,.4f,tick*.02f});
                    Assert.That(point,Is.EqualTo(start));Assert.That((int)Navigator.GetProperty("LastExpansionCount").GetValue(navs[i]),Is.LessThanOrEqualTo(16));
                    Assert.That((int)Navigator.GetProperty("LastQueryCount").GetValue(navs[i]),Is.LessThanOrEqualTo(148));
                }
            }
            finally{Object.DestroyImmediate(wall);foreach(var actor in actors)if(actor!=null)Object.DestroyImmediate(actor);}
        }
        [Test]public void FifthFloorAlarmRefreshReusesItsCachesWithoutRecurringAllocations()
        {
            var root=new GameObject("AlarmPerformanceSession");
            try
            {
                var session=root.AddComponent<GameSessionController>();session.StartNewGame();
                using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z10_Piso5Aulas.unity"))
                {
                    var zone=scene.Scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ZoneContext>()).Single();var guards=zone.GetComponentInChildren<AlarmReinforcements>();var context=new ZoneRuntimeContext(session,null,null,zone);
                    foreach(var init in guards.GetComponentsInChildren<MonoBehaviour>(true).OfType<IZoneRuntimeInitializable>())init.Initialize(context);
                    session.State.MarkFinalServersRed();session.State.AdvanceFinalEscape(1.2f);for(int i=0;i<4;i++)guards.Refresh();
                    Assert.That(guards.cars.Count(c=>c.gameObject.activeSelf),Is.EqualTo(5));
                    long before=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<200;i++)guards.Refresh();long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
                    Assert.That(bytes,Is.LessThanOrEqualTo(1024),"Steady alarm refresh must not scan the hierarchy or allocate keys/LINQ arrays.");
                    guards.cars[0].ReceiveMineHit();guards.Refresh();guards.Refresh();Assert.That(guards.cars.Count(c=>c.gameObject.activeSelf),Is.EqualTo(4));
                    Debug.Log("ALARM_REFRESH_PERF iterations=200 bytes="+bytes);
                }
            }
            finally{Object.DestroyImmediate(root);}
        }
    }
}
