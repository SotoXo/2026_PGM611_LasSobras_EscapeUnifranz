using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class YellowAutoTests
    {
        [TestCase(3, 2)] [TestCase(4, 1)]
        public void YellowCarsHaveIndependentClearPatrolsAndAllDirectionalAnimationStates(int floor, int count)
        {
            using (var inspection = SceneInspection.Open("Assets/_Project/Scenes/Zones/Z" + (floor + 5).ToString("D2") + "_Piso" + floor + "Aulas.unity"))
            {
                var robots = inspection.Scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<MiniAutoController>()).Where(r => r.directionalArt != null).ToArray();
                Assert.That(robots.Length, Is.EqualTo(count)); Physics2D.SyncTransforms();
                var routes = robots.Select(r => (PatrolPath2D)new SerializedObject(r.GetComponent<PatrolMover2D>()).FindProperty("path").objectReferenceValue).ToArray();
                Assert.That(routes, Is.Unique);
                for (int i = 0; i < robots.Length; i++)
                {
                    var robot = robots[i]; var body = robot.GetComponent<Rigidbody2D>();
                    var collider = robot.GetComponentsInChildren<Collider2D>().First(c => !c.isTrigger && c.attachedRigidbody == body);
                    Vector2 offset = (Vector2)collider.bounds.center - (Vector2)robot.transform.position;
                    var path = routes[i]; Assert.That(Vector2.Distance(path.GetPoint(0), path.GetPoint(1)), Is.GreaterThan(2));
                    for (float t = 0; t <= 1; t += .025f)
                        Assert.That(Physics2D.OverlapBoxAll(Vector2.Lerp(path.GetPoint(0), path.GetPoint(1), t) + offset, collider.bounds.size, 0)
                            .Where(c => !c.isTrigger && !c.transform.IsChildOf(robot.transform)), Is.Empty, robot.name);
                    foreach (var direction in robot.directionalArt.directions)
                    {
                        Assert.That(direction.idle, Is.Not.Null); Assert.That(direction.lightWear, Is.Not.Null); Assert.That(direction.heavyWear, Is.Not.Null);
                        foreach (var clip in new[] { direction.movement, direction.alert, direction.damaged })
                        { Assert.That(clip.Length, Is.EqualTo(4)); Assert.That(clip.All(s => s != null && s.rect.size == new Vector2(64, 64)), Is.True); }
                    }
                }
            }
        }

        [Test] public void YellowCarCanBeImmobilizedDamagedAndDefeatedWithItsOwnArtwork()
        {
            using (var scene = SceneInspection.Open("Assets/_Project/Scenes/Zones/Z09_Piso4Aulas.unity"))
            {
                var car = scene.Scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<MiniAutoController>()).Single(r => r.directionalArt != null);
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(MiniAutoController).GetMethod("Awake", flags).Invoke(car, null);
                var visual = (SpriteRenderer)new SerializedObject(car).FindProperty("carVisual").objectReferenceValue;
                Assert.That(visual.sprite, Is.EqualTo(car.directionalArt.directions[2].idle));
                car.SuspendFor(4); Assert.That(car.HitsRemaining, Is.EqualTo(3)); Assert.That(car.State, Is.EqualTo(MobileThreatState.Disabled));
                Assert.That(car.ReceiveCanHit(), Is.True); Assert.That(car.HitsRemaining, Is.EqualTo(2));
                typeof(MiniAutoController).GetMethod("RenderCar", flags).Invoke(car, new object[] { false });
                Assert.That(visual.sprite, Is.EqualTo(car.directionalArt.directions[2].lightWear));
                car.PlayImpact();
                Assert.That(car.directionalArt.directions[2].damaged, Does.Contain(visual.sprite));
                for (int i = 0; i < 2; i++) { typeof(MiniAutoController).GetField("nextHitAt", flags).SetValue(car, float.NegativeInfinity); Assert.That(car.ReceiveCanHit(), Is.True); }
                Assert.That(car.HitsRemaining, Is.Zero); Assert.That(car.gameObject.activeSelf, Is.False);
            }
        }
    }
}
