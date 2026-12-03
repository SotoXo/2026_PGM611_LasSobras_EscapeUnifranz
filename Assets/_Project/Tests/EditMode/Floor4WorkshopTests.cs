using System.Collections.Generic;
using System.Linq;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class Floor4WorkshopTests
    {
        [Test] public void BothAssemblyStationsRunTheirCompleteAnimationWithoutPaintedDuplicates()
        {
            using (var scene = SceneInspection.Open("Assets/_Project/Scenes/Zones/Z09_Piso4Aulas.unity"))
            {
                var stations = scene.Scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<WorkshopAssemblyAnimation>()).ToArray();
                Assert.That(stations.Length, Is.EqualTo(2));
                foreach (var station in stations)
                {
                    Assert.That(station.frames.Length, Is.EqualTo(24));
                    Assert.That(station.frames.All(s => s != null && s.rect.size == new Vector2(96, 72)), Is.True);
                    station.Initialize(default);station.Advance(40);
                    Assert.That(station.CurrentFrame,Is.LessThan(16),"The idle assembly loop must keep its cabinet closed.");
                    station.BeginDelivery();
                    Assert.That(station.visual.sprite, Is.EqualTo(station.frames[16]));
                    station.Advance(.76f);Assert.That(station.CurrentFrame,Is.EqualTo(20));station.Advance(3);Assert.That(station.CurrentFrame,Is.EqualTo(20));
                    station.FinishDelivery();station.Advance(station.durations.Skip(20).Sum()+.01f);
                    Assert.That(station.visual.sprite, Is.EqualTo(station.frames[0]));
                }
            }
        }

        [Test] public void PlayerCanReachBothMachinesFromTheWorkshopEntrance()
        {
            using (var scene = SceneInspection.Open("Assets/_Project/Scenes/Zones/Z09_Piso4Aulas.unity"))
            {
                // Geometry after authorization; card enforcement is covered by MetalFactoryTests.
                var metalDoor=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MetalFactoryDoor>()).Single();
                metalDoor.barrier.enabled=false;
                Physics2D.SyncTransforms();
                var start = new Vector2(30.25f, 8.0625f);
                Assert.That(Physics2D.OverlapBoxAll(start,new Vector2(.38f,.38f),0).Where(c=>!c.isTrigger),Is.Empty,"The workshop doorway must be open");
                var visited = new HashSet<Vector2Int>(); var queue = new Queue<Vector2Int>();
                queue.Enqueue(Vector2Int.zero); visited.Add(Vector2Int.zero);
                while (queue.Count > 0)
                {
                    var cell = queue.Dequeue();
                    foreach (var direction in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    {
                        var next = cell + direction; var p = start + (Vector2)next * .125f;
                        if (p.x < 30f || p.x > 36.5f || p.y < 7.5f || p.y > 15.4f || visited.Contains(next)) continue;
                        if (Physics2D.OverlapBoxAll(p, new Vector2(.38f, .38f), 0).Any(c => !c.isTrigger)) continue;
                        visited.Add(next); queue.Enqueue(next);
                    }
                }
                foreach (var target in new[] { new Vector2(32.25f, 10.9f), new Vector2(33.75f, 8.65f) })
                    Assert.That(visited.Any(c => Vector2.Distance(start + (Vector2)c * .125f, target) < .2f), Is.True, "No route to " + target);
            }
        }
    }
}
