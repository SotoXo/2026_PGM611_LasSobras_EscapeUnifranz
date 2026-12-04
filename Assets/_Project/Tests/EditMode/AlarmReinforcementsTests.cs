using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class AlarmReinforcementsTests
    {
        [TestCase("Z00_Entrada")][TestCase("Z01_Hall")][TestCase("Z02_ARCA")]
        [TestCase("Z07_Aula2")][TestCase("Z08_Piso3Aulas")][TestCase("Z09_Piso4Aulas")][TestCase("Z10_Piso5Aulas")]
        public void FiveSeparatedGuardsAppearOnlyDuringAlarmAndStayDefeatedAcrossVisits(string name)
        {
            var root = new GameObject("AlarmTestSession");
            try
            {
                var session = root.AddComponent<GameSessionController>(); session.StartNewGame();
                var mode = root.AddComponent<GameplayModeController>(); mode.SetMode(GameplayMode.Explore);
                using (var scene = SceneInspection.Open("Assets/_Project/Scenes/Zones/" + name + ".unity"))
                {
                    var zone = scene.Scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ZoneContext>()).Single();
                    var guards = zone.GetComponentInChildren<AlarmReinforcements>(); Assert.That(guards, Is.Not.Null); Assert.That(guards.cars.Length, Is.EqualTo(5));
                    Assert.That(guards.cars.All(c => !c.gameObject.activeSelf), Is.True);
                    Physics2D.SyncTransforms();
                    for (int i = 0; i < 5; i++)
                    {
                        Assert.That(AlarmReinforcements.PostIsFree(guards.posts[i]), Is.True, "Spawn must be physically clear " + i);
                        Assert.That(AlarmReinforcementsSetup.OutsideStairRoute(zone, guards.posts[i]), Is.True, "Guard must stand outside the stair walking route");
                        for (int j = 0; j < i; j++) Assert.That(Vector2.Distance(guards.posts[i], guards.posts[j]), Is.GreaterThanOrEqualTo(1.59f));
                        foreach (var hit in guards.cars[i].GetComponentsInChildren<HazardContact2D>(true)) Assert.That(new SerializedObject(hit).FindProperty("encounter").objectReferenceValue, Is.Not.Null);
                        Assert.That(new SerializedObject(guards.cars[i].GetComponent<PatrolMover2D>()).FindProperty("path").objectReferenceValue, Is.Not.Null);
                    }
                    var context = new ZoneRuntimeContext(session, null, mode, zone);
                    foreach (var init in guards.GetComponentsInChildren<MonoBehaviour>(true).OfType<IZoneRuntimeInitializable>()) init.Initialize(context);
                    guards.Refresh(); Assert.That(guards.cars.All(c => !c.gameObject.activeSelf), Is.True);
                    session.State.MarkFinalServersRed(); session.State.AdvanceFinalEscape(1.2f); guards.Refresh();
                    Assert.That(guards.cars.Count(c => c.gameObject.activeSelf), Is.EqualTo(5));
                    guards.cars[0].ReceiveMineHit(); guards.Refresh(); Assert.That(session.State.IsWorldItemDiscovered("alarm_enemy_dead", "alarm_floor_" + guards.floor + "_0"), Is.True);
                    guards.Initialize(context); guards.Refresh(); Assert.That(guards.cars.Count(c => c.gameObject.activeSelf), Is.EqualTo(4));
                }
            }
            finally { Object.DestroyImmediate(root); }
        }
        [TestCase("Z00_Entrada")][TestCase("Z01_Hall")][TestCase("Z02_ARCA")][TestCase("Z09_Piso4Aulas")]
        public void WallCabinetRestoresAllFiveLivesAndDoesNotWasteFullHealthSupplies(string name)
        {
            var root = new GameObject("MedicalTestSession");
            try
            {
                var session = root.AddComponent<GameSessionController>(); session.StartNewGame();
                using (var scene = SceneInspection.Open("Assets/_Project/Scenes/Zones/" + name + ".unity"))
                {
                    var zone = scene.Scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ZoneContext>()).Single();
                    var med = zone.GetComponentsInChildren<MedicalCabinetInteractable>().Single(); med.Initialize(new ZoneRuntimeContext(session, null, null, zone));
                    Assert.That(med.frames.Length, Is.EqualTo(15)); Assert.That(med.durations.Length, Is.EqualTo(15)); Physics2D.SyncTransforms();
                    Assert.That(Physics2D.OverlapBoxAll(med.transform.position + Vector3.down * .3f, new Vector2(.38f, .38f), 0).Any(c => !c.isTrigger), Is.False);
                    Assert.That(Physics2D.RaycastAll(med.transform.position, Vector2.up, .5f).Any(h => !h.collider.isTrigger), Is.True, "The cabinet must touch its wall");
                    med.Interact(); med.AdvanceAnimation(10); med.Interact(); Assert.That(med.Used, Is.False);
                    session.State.LoseLives(4); med.Interact(); Assert.That(session.State.Lives, Is.EqualTo(5)); Assert.That(med.Used, Is.True);
                    session.State.LoseLives(1); med.Interact(); Assert.That(session.State.Lives, Is.EqualTo(4), "Spent cabinets cannot heal twice");
                }
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
