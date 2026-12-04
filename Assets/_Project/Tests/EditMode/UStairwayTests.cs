using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEngine;

namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class UStairwayTests
    {
        [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void EachFloorHasThreeSpritesSafeArrivalsAndWalkableFlights(int floor)
        {
            using (var scene = SceneInspection.Open(Path(floor)))
            {
                var zone = scene.Scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<ZoneContext>()).Single();
                var stairs = zone.GetComponentsInChildren<UStairway>().Single(s=>s.routeId=="original");
                Assert.That(stairs.floor, Is.EqualTo(floor));
                Assert.That(stairs.firstFlight.transform.position,Is.EqualTo(new Vector3(862f/32,100f/32,0)));
                Assert.That(stairs.lastFlight.transform.position,Is.EqualTo(new Vector3(789f/32,99f/32,0)));
                Assert.That(stairs.landing.transform.position,Is.EqualTo(new Vector3(789f/32,53f/32,0)));
                foreach (var sprite in new[] { stairs.firstFlight, stairs.landing, stairs.lastFlight })
                { Assert.That(sprite.sprite, Is.Not.Null); Assert.That(sprite.sprite.pixelsPerUnit, Is.EqualTo(32)); }
                Assert.That(stairs.GetComponentsInChildren<SpawnPoint>().Where(s=>!s.SpawnId.StartsWith("checkpoint_stairs_")).Select(s => s.SpawnId), Is.EquivalentTo(new[] { UStairway.DownArrival, UStairway.UpArrival }));
                if(stairs.CanTravel(true)||stairs.CanTravel(false))Assert.That(stairs.exitCheckpoint,Is.Not.Null);
                foreach (bool down in new[] { true, false }) Clear(stairs.ArrivalPosition(down));
                Assert.That(stairs.firstFlight.flipY,Is.False);Assert.That(stairs.lastFlight.flipY,Is.False);
                Assert.That(stairs.firstFlight.sprite.rect.size,Is.EqualTo(new Vector2(61,62)));Assert.That(stairs.firstFlight.transform.localScale,Is.EqualTo(Vector3.one));
                stairs.Initialize(new ZoneRuntimeContext(null,null,null,zone));
                Vector2[] route = floor!=5?new[]{new Vector2(stairs.rightFlight.center.x,1.7f),new Vector2(stairs.rightFlight.center.x,3.65f)}:new[]{new Vector2(stairs.rightFlight.center.x,3.65f),new Vector2(stairs.rightFlight.center.x,3.2f),new Vector2(stairs.rightFlight.center.x,1.1f),new Vector2(stairs.leftFlight.center.x,1.1f),new Vector2(stairs.leftFlight.center.x,1.7f)};
                if(floor!=5)stairs.BeginArrival(true);
                for (int i = 1; i < route.Length; i++)
                    for (int n = 0; n <= 20; n++){var point=stairs.transform.TransformPoint(Vector2.Lerp(route[i - 1], route[i], n / 20f));stairs.Step(point);Clear(point);}
                stairs.RestoreVisibility();
                Assert.That(stairs.CanTravel(true), Is.EqualTo(floor==5));
                Assert.That(stairs.CanTravel(false), Is.EqualTo(floor==4));
            }
        }
        [TestCase(5, true)] [TestCase(4, true)]
        public void LandingHidesPreviousMapAndFirstFlightUntilDestinationFlight(int floor, bool down)
        {
            using (var scene = SceneInspection.Open(Path(floor)))
            {
                var zone = scene.Scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<ZoneContext>()).Single();
                var stairs = zone.GetComponentsInChildren<UStairway>().Single(s=>s.routeId==(floor==4?"middle":"original")); stairs.Initialize(new ZoneRuntimeContext(null, null, null, zone));
                var map = zone.transform.Find("GroupLevelArt/Piso").GetComponent<SpriteRenderer>();
                float x = stairs.rightFlight.center.x;
                float other = stairs.leftFlight.center.x;
                float entryY=stairs.rightFlight.yMax-.15f,backY=1.7f,targetY=1.7f;
                Vector2 P(float px, float py) => stairs.transform.TransformPoint(new Vector2(px, py));
                Assert.That(stairs.Step(P(x, entryY)), Is.False); Assert.That(map.forceRenderingOff, Is.False);
                Assert.That(stairs.Step(P(x, 1.1f)), Is.False); Assert.That(stairs.IsDark, Is.True);
                Assert.That(map.forceRenderingOff, Is.True); Assert.That(stairs.darkness.enabled, Is.True);
                Assert.That(stairs.firstFlight.enabled, Is.False);Assert.That(stairs.lastFlight.enabled, Is.True);Assert.That(stairs.landing.enabled,Is.True);
                // Stepping back restores the floor; it does not teleport or leak the blackout.
                Assert.That(stairs.Step(P(x, backY)), Is.False); Assert.That(map.forceRenderingOff, Is.False);
                stairs.Step(P(x, 1.1f)); stairs.Step(P(other, 1.1f));
                Assert.That(stairs.Step(P(other, targetY)), Is.True); Assert.That(stairs.Descending, Is.EqualTo(down));
                stairs.RestoreVisibility();
            }
        }
        [TestCase(3)] [TestCase(4)]public void DestinationMapAppearsOnlyAfterFinishingTheSecondFlight(int floor)
        {
            using(var scene=SceneInspection.Open(Path(floor)))
            {
                var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var stairs=zone.GetComponentsInChildren<UStairway>().Single(s=>s.routeId==(floor==3?"middle":"original"));stairs.Initialize(new ZoneRuntimeContext(null,null,null,zone));
                var map=zone.transform.Find("GroupLevelArt/Piso").GetComponent<SpriteRenderer>();stairs.BeginArrival(true);
                Assert.That(stairs.MapVisible,Is.False);Assert.That(map.forceRenderingOff,Is.True);Assert.That(stairs.incomingFlight.enabled,Is.True);
                Assert.That(stairs.Step(stairs.ArrivalPosition(true)),Is.False);Assert.That(stairs.CurrentPhase,Is.EqualTo(UStairway.Phase.Arrival));
                stairs.Step(stairs.transform.TransformPoint(new Vector2(stairs.rightFlight.center.x,stairs.rightFlight.yMax+.21f)));
                Assert.That(stairs.MapVisible,Is.True);Assert.That(map.forceRenderingOff,Is.False);Assert.That(stairs.incomingFlight.enabled,Is.False);Assert.That(stairs.firstFlight.enabled,Is.True);
            }
        }
        [Test] public void StairsOnlyConnectAdjacentUpperFloorsAndDoNotUnlockTheElevator()
        {
            Assert.That(UStairway.Connects(5, 4), Is.True); Assert.That(UStairway.Connects(4, 3), Is.True);
            Assert.That(UStairway.Connects(5, 3), Is.False); Assert.That(UStairway.Connects(3, 2), Is.False); Assert.That(UStairway.Connects(5, 6), Is.False);
            var state = new GameState(); Assert.That(ElevatorAccess.IsAuthorized(state, 2), Is.False); Assert.That(ElevatorAccess.IsAuthorized(state, 3), Is.False);
        }
        static string Path(int floor) => "Assets/_Project/Scenes/Zones/Z" + (floor + 5).ToString("D2") + "_Piso" + floor + "Aulas.unity";
        static void Clear(Vector2 root)
        {
            Physics2D.SyncTransforms();
            var hits = Physics2D.OverlapBoxAll(root + Vector2.up * .13f, new Vector2(.38f, .38f), 0).Where(c => !c.isTrigger).ToArray();
            Assert.That(hits.Length, Is.Zero, "Blocked walking point " + root + ": " + string.Join(",", hits.Select(h => h.name)));
        }
    }
}
