using System.Linq;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class MiddleStairTests
    {
        [TestCase(3)] [TestCase(4)]public void MiddleRouteHasUniqueArrivalAndPreservesTheOriginalConnection(int floor)
        {
            using(var scene=SceneInspection.Open(Path(floor)))
            {
                var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var stairs=zone.GetComponentsInChildren<UStairway>().Single(s=>s.routeId=="middle");var corner=zone.GetComponentsInChildren<UStairway>().Single(s=>s.routeId=="original");
                Assert.That(stairs.firstFlight.transform.position,Is.EqualTo(new Vector3(478f/32,182f/32,0)));Assert.That(stairs.firstFlight.sprite.rect.size,Is.EqualTo(new Vector2(38,68)));
                Assert.That(stairs.downArrivalSpawnId,Is.EqualTo(MiddleStairSetup.DownSpawn));Assert.That(UStairway.FindForSpawn(zone,MiddleStairSetup.DownSpawn),Is.SameAs(stairs));Assert.That(UStairway.FindForSpawn(zone,UStairway.DownArrival),Is.SameAs(corner));
                Assert.That(zone.GetComponentsInChildren<SpawnPoint>().Select(s=>s.SpawnId),Is.Unique);Assert.That(stairs.CanTravel(true),Is.EqualTo(floor==4));Assert.That(corner.CanTravel(true),Is.False);
                Assert.That(corner.firstFlight.transform.position,Is.EqualTo(new Vector3(862f/32,100f/32,0)));Clear(stairs.ArrivalPosition(true));
            }
        }
        [Test]public void FourthFloorMiddleStairIsTraversableThroughTheLandingToTheSecondFlight()
        {
            using(var scene=SceneInspection.Open(Path(4)))
            {
                var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var stairs=zone.GetComponentsInChildren<UStairway>().Single(s=>s.routeId=="middle");stairs.Initialize(new ZoneRuntimeContext(null,null,null,zone));
                var points=new[]{new Vector2(stairs.rightFlight.center.x,stairs.rightFlight.yMax+.21f),new Vector2(stairs.rightFlight.center.x,stairs.rightFlight.yMax-.15f),new Vector2(stairs.rightFlight.center.x,1.1f),new Vector2(stairs.leftFlight.center.x,1.1f),new Vector2(stairs.leftFlight.center.x,1.7f)};
                bool ready=false;
                for(int i=1;i<points.Length;i++)for(int n=0;n<=30;n++)
                {var p=stairs.transform.TransformPoint(Vector2.Lerp(points[i-1],points[i],n/30f));ready|=stairs.Step(p);Clear(p);}
                Assert.That(ready,Is.True);Assert.That(stairs.IsDark,Is.True);Assert.That(stairs.downArrivalSpawnId,Is.EqualTo(MiddleStairSetup.DownSpawn));stairs.RestoreVisibility();
            }
        }
        static string Path(int floor)=>"Assets/_Project/Scenes/Zones/Z"+(floor+5).ToString("D2")+"_Piso"+floor+"Aulas.unity";
        static void Clear(Vector2 point)
        {
            Physics2D.SyncTransforms();var blocked=Physics2D.OverlapBoxAll(point+Vector2.up*.13f,new Vector2(.38f,.38f),0).Where(c=>!c.isTrigger).ToArray();
            Assert.That(blocked,Is.Empty,"Blocked central stair at "+point+": "+string.Join(",",blocked.Select(c=>c.name)));
        }
    }
}
