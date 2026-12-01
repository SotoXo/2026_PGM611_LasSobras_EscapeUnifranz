using System.Collections.Generic;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Map;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class MinimapLogicTests
    {
        [Test]
        public void SurveyOnlyPaintsThePlayersSideOfASolidWall()
        {
            var root = new GameObject("Sector de prueba");
            try
            {
                var zone = root.AddComponent<ZoneContext>();
                var editable = new SerializedObject(zone);
                var center = new Vector2(120, 155);
                editable.FindProperty("minimapCenter").vector2Value = center;
                editable.FindProperty("minimapSize").vector2Value = new Vector2(6, 4);
                editable.ApplyModifiedPropertiesWithoutUndo();
                var wall = new GameObject("Muro");
                wall.transform.SetParent(root.transform);
                wall.transform.position = center;
                wall.AddComponent<BoxCollider2D>().size = new Vector2(.24f, 4);
                var left = new GameObject("Aparición izquierda");
                left.transform.SetParent(root.transform);
                left.transform.position = center + Vector2.left * .6f;
                left.AddComponent<SpawnPoint>();
                var right = new GameObject("Aparición derecha");
                right.transform.SetParent(root.transform);
                right.transform.position = center + Vector2.right * .6f;
                right.AddComponent<SpawnPoint>();

                var raster = typeof(MinimapController).Assembly.GetType("EscapeUNIFRANZ.Map.MinimapFloorPlan");
                var plan = raster.GetMethod("Build").Invoke(null, new object[] { zone });
                var sector = new GameState().GetOrCreateMapSector("prueba", "Prueba", zone.MinimapBounds,
                    (int)raster.GetProperty("Width").GetValue(plan), (int)raster.GetProperty("Height").GetValue(plan));
                var explore = raster.GetMethod("Explore");
                var hits = new List<RaycastHit2D>();
                explore.Invoke(plan, new object[] { sector, (Vector2)left.transform.position, left.transform, hits });
                int ActualCell(Vector2 world)
                {
                    Vector2 uv = MinimapLogic.NormalizePosition(world, zone.MinimapBounds);
                    return (int)(uv.y * sector.height) * sector.width + (int)(uv.x * sector.width);
                }

                int leftCell = ActualCell(left.transform.position);
                int rightCell = ActualCell(right.transform.position);
                Assert.That(sector.Pixels[leftCell], Is.EqualTo(1));
                Assert.That(sector.Pixels[rightCell], Is.Zero);
                explore.Invoke(plan, new object[] { sector, (Vector2)right.transform.position, right.transform, hits });
                Assert.That(sector.Pixels[leftCell], Is.EqualTo(1));
                Assert.That(sector.Pixels[rightCell], Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void EveryAuthoredSectorProducesABoundedStartingSurvey()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ZoneCatalog>("Assets/_Project/Data/Zones/ZoneCatalog.asset");
            var raster = typeof(MinimapController).Assembly.GetType("EscapeUNIFRANZ.Map.MinimapFloorPlan");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (var entry in catalog.Zones)
                {
                    var scene = EditorSceneManager.OpenScene(entry.ScenePath, OpenSceneMode.Single);
                    var zone = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ZoneContext>()).Single();
                    var spawn = zone.GetComponentsInChildren<SpawnPoint>().First(point => zone.MinimapBounds.Contains(point.Position));
                    var plan = raster.GetMethod("Build").Invoke(null, new object[] { zone });
                    var sector = new GameState().GetOrCreateMapSector(entry.ZoneId, zone.DisplayName, zone.MinimapBounds,
                        (int)raster.GetProperty("Width").GetValue(plan), (int)raster.GetProperty("Height").GetValue(plan));
                    raster.GetMethod("Explore").Invoke(plan,
                        new object[] { sector, spawn.Position, spawn.transform, new List<RaycastHit2D>() });

                    int floor = sector.Pixels.Count(cell => cell == 1);
                    Assert.That(floor, Is.GreaterThan(1), entry.ZoneId);
                    Assert.That(floor, Is.LessThan(sector.Pixels.Length / 5), entry.ZoneId);
                }
            }
            finally
            {
                if (setup.Any(entry => entry.isLoaded && !string.IsNullOrEmpty(entry.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
                else
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void MapViewOnlyBuildsTabsForSurveyedFloors()
        {
            var ui = new GameObject("HUD de prueba", typeof(RectTransform), typeof(Canvas));
            try
            {
                var exploration = ui.AddComponent<MinimapController>();
                var view = ui.AddComponent<CampusMapView>();
                var overlay = new GameObject("Plano", typeof(RectTransform));
                overlay.transform.SetParent(ui.transform, false);
                var settings = new SerializedObject(view);
                settings.FindProperty("root").objectReferenceValue = overlay;
                settings.ApplyModifiedPropertiesWithoutUndo();
                var state = new GameState();
                var bounds = new Rect(-1f, -1f, 2f, 2f);
                var current = state.GetOrCreateMapSector("piso5_aulas", "Aulas", bounds, 8, 8);
                current.Reveal(0, 1);
                state.GetOrCreateMapSector("entrada", "Entrada", bounds, 8, 8).Reveal(4, 2);
                state.DiscoverWorldItem("sector", "piso4_aulas");
                typeof(MinimapController).GetProperty("CurrentSector").SetValue(exploration, current);

                view.Show(state, exploration, () => view.Hide());
                Assert.That(view.IsVisible, Is.True);
                Assert.That(overlay.GetComponentsInChildren<Button>().Count(button => button.name == "Piso"), Is.EqualTo(2));
                Assert.That(overlay.GetComponentInChildren<RawImage>().texture.filterMode, Is.EqualTo(FilterMode.Point));
                overlay.GetComponentsInChildren<Button>().First(button => button.name == "Cerrar").onClick.Invoke();
                Assert.That(view.IsVisible, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(ui);
            }
        }

        [Test]
        public void LocalMapUsesTheSurveyAndReplacesTheOldHud()
        {
            var hud = new GameObject("HUD", typeof(RectTransform), typeof(Canvas));
            object view = null;
            var type = typeof(MinimapController).Assembly.GetType("EscapeUNIFRANZ.Map.LocalEvacuationMap");
            try
            {
                var panel = new GameObject("Minimap", typeof(RectTransform), typeof(Image));
                panel.transform.SetParent(hud.transform, false);
                var legacy = new GameObject("MAPA LOCAL");
                legacy.transform.SetParent(panel.transform, false);
                var state = new GameState();
                var sector = state.GetOrCreateMapSector("piso5_aulas", "Aulas", new Rect(-15, -7, 30, 14), 40, 24);
                sector.Reveal(850, 1);
                sector.Record("ascensor", Vector2.one, MapSymbol.Elevator, false);
                bool opened = false;

                view = System.Activator.CreateInstance(type, (RectTransform)panel.transform, (System.Action)(() => opened = true));
                type.GetMethod("Present").Invoke(view, new object[] { sector, Vector2.zero, 90f });

                Assert.That(legacy.activeSelf, Is.False);
                Assert.That(panel.GetComponentsInChildren<TMP_Text>().Select(label => label.text), Does.Contain("PISO 5"));
                var raw = panel.GetComponentInChildren<RawImage>();
                var mapTexture = (Texture2D)raw.texture;
                Assert.That(mapTexture.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(mapTexture.GetPixel(10, 21), Is.Not.EqualTo(mapTexture.GetPixel(11, 21)));
                Assert.That(panel.GetComponentInChildren<RectMask2D>(), Is.Not.Null);
                Assert.That(raw.transform.Find("Elevator"), Is.Not.Null);
                sector.Forget("ascensor");
                type.GetMethod("Present").Invoke(view, new object[] { sector, Vector2.right, 0f });
                Assert.That(raw.transform.Find("Elevator").gameObject.activeSelf, Is.False);
                Assert.That(raw.texture, Is.SameAs(mapTexture));
                panel.GetComponentInChildren<Button>().onClick.Invoke();
                Assert.That(opened, Is.True);
            }
            finally
            {
                if (view != null) type.GetMethod("Release").Invoke(view, null);
                Object.DestroyImmediate(hud);
            }
        }

        [Test]
        public void CurrentZone_UsesStableZoneId()
        {
            var state = new GameState();
            state.SetLocation("hall", "from_entrada");

            Assert.That(MinimapLogic.IsCurrentZone(state, "hall"), Is.True);
            Assert.That(MinimapLogic.IsCurrentZone(state, "entrada"), Is.False);
        }

        [Test]
        public void CurrentCheckpoint_RequiresMatchingZoneAndSpawn()
        {
            var state = new GameState();
            state.SetCheckpoint("piso2", "piso2_antes_exoleg");

            Assert.That(MinimapLogic.IsCurrentCheckpoint(
                state, "piso2", "piso2_antes_exoleg"), Is.True);
            Assert.That(MinimapLogic.IsCurrentCheckpoint(
                state, "piso3", "piso2_antes_exoleg"), Is.False);
        }

        [Test]
        public void LockedExit_ChangesToAvailableAfterFlag()
        {
            var state = new GameState();

            Assert.That(MinimapLogic.ResolveExitState(
                state, GameFlagId.Piso2Unlocked, true, false),
                Is.EqualTo(MinimapExitState.Blocked));

            state.SetFlag(GameFlagId.Piso2Unlocked);

            Assert.That(MinimapLogic.ResolveExitState(
                state, GameFlagId.Piso2Unlocked, true, false),
                Is.EqualTo(MinimapExitState.Available));
        }

        [Test]
        public void UnknownOrSecretExit_IsNotShown()
        {
            var state = new GameState();

            Assert.That(MinimapLogic.ResolveExitState(
                state, GameFlagId.None, false, false),
                Is.EqualTo(MinimapExitState.Unknown));
            Assert.That(MinimapLogic.ResolveExitState(
                state, GameFlagId.None, true, true),
                Is.EqualTo(MinimapExitState.Unknown));
        }
    }
}
