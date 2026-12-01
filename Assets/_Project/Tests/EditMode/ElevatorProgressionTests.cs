using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.Puzzles;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class ElevatorProgressionTests
    {
        [Test]
        public void CredentialsAreSequentialAndCoreAlsoRequiresTheStoryRoute()
        {
            var state = new GameState();
            state.SetFlag(GameFlagId.Piso2Unlocked); // This story flag also belongs to the stairs from ARCA.
            Assert.That(ElevatorAccess.IsAuthorized(state, 1), Is.False);
            state.DiscoverWorldItem("puzzle", ElevatorCircuit.PuzzleId);
            Assert.That(ElevatorAccess.IsAuthorized(state, 1), Is.True);
            Assert.That(ElevatorAccess.IsAuthorized(state, 2), Is.False);
            Assert.That(state.DiscoverWorldItem("puzzle", ElevatorCircuit.PuzzleId), Is.False);

            state.TryCollectPickup(ElevatorAccess.Module, ElevatorAccess.Module);
            Assert.That(ElevatorAccess.IsAuthorized(state, 4), Is.False);
            state.TryCollectPickup(ElevatorAccess.Card, ElevatorAccess.Card);
            Assert.That(ElevatorAccess.IsAuthorized(state, 2), Is.True);
            Assert.That(ElevatorAccess.IsAuthorized(state, 3), Is.False);
            state.TryCollectPickup(ElevatorAccess.Fuse, ElevatorAccess.Fuse);
            Assert.That(ElevatorAccess.IsAuthorized(state, 4), Is.True);

            state.SetFlag(GameFlagId.NucleoUnlocked);
            state.SetFlag(GameFlagId.SecurityNodeDisabled);
            Assert.That(ElevatorAccess.CanEnter(state, "nucleo_ia"), Is.False);
            Assert.That(state.TryCollectPickup(ElevatorAccess.CoreClearance, ElevatorAccess.CoreClearance), Is.True);
            Assert.That(state.TryCollectPickup(ElevatorAccess.CoreClearance, ElevatorAccess.CoreClearance), Is.False);
            Assert.That(ElevatorAccess.CanEnter(state, "nucleo_ia"), Is.True);

            state.SetLocation("piso5_aulas", "from_elevator");
            var restored = JsonUtility.FromJson<GameState>(JsonUtility.ToJson(state));
            Assert.That(restored.CurrentZoneId, Is.EqualTo("piso5_aulas"));
            Assert.That(ElevatorAccess.IsAuthorized(restored, 0), Is.True);
            Assert.That(ElevatorAccess.IsAuthorized(restored, 2), Is.True);
            Assert.That(ElevatorAccess.CanEnter(restored, "nucleo_ia"), Is.True);
            Assert.That(ElevatorAccess.IsAuthorized(new GameState(), 4), Is.False);
        }

        [Test]
        public void SceneFlowRejectsLockedDestinationsEvenWithAnExistingScene()
        {
            var root = new GameObject("Elevator progression test");
            try
            {
                var session = root.AddComponent<GameSessionController>();
                session.StartNewGame();
                var flow = root.AddComponent<SceneFlowController>();
                Set(flow, "session", session);
                Set(flow, "zoneCatalog", AssetDatabase.LoadAssetAtPath<ZoneCatalog>("Assets/_Project/Data/Zones/ZoneCatalog.asset"));
                foreach (var zone in ElevatorAccess.Floors.Skip(1).Select(floor => floor.Zone).Append("nucleo_ia"))
                {
                    Assert.That(flow.CanLoadZone(zone), Is.True);
                    Assert.That(flow.GoToZone(zone, "from_elevator"), Is.False);
                    Assert.That(flow.GoToZone(zone, "from_elevator", true), Is.False);
                }
                typeof(SceneFlowController).GetMethod("BindElevatorState", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(flow, new object[] { session.State });
                session.State.DiscoverWorldItem("puzzle", ElevatorCircuit.PuzzleId);
                session.State.TryCollectPickup(ElevatorAccess.Card, ElevatorAccess.Card);
                Assert.That(session.State.HasFlag(GameFlagId.ElevatorFloor3Authorized), Is.True);
                Assert.That(session.State.HasFlag(GameFlagId.ElevatorFloor4Authorized), Is.False);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase(1, ElevatorAccess.Card)]
        [TestCase(2, ElevatorAccess.Fuse)]
        [TestCase(3, ElevatorAccess.Module)]
        [TestCase(4, ElevatorAccess.CoreClearance)]
        public void MissionPickupsHaveReachablePositionsAndUseDurableKeyItems(int floor, string itemId)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ZoneCatalog>("Assets/_Project/Data/Zones/ZoneCatalog.asset");
            Assert.That(catalog.TryResolveScene(ElevatorAccess.Floors[floor].Zone, out string path, out _), Is.True);
            using var inspection = SceneInspection.Open(path);
            var zone = inspection.Scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<ZoneContext>()).Single();
            var pickup = zone.GetComponentsInChildren<ItemPickupInteractable>().Single(item => item.ItemId == itemId);
            Assert.That(pickup.item.category, Is.EqualTo(ItemCategory.KeyItem));
            Assert.That(pickup.item.consumable, Is.False);
            Assert.That(pickup.item.icon, Is.Not.Null);
            var marker = pickup.GetComponent<EscapeUNIFRANZ.Map.MinimapTrackable2D>();
            Assert.That(marker.IsDiscovered, Is.False);
            Assert.That(marker.MarkerId, Is.EqualTo(itemId));
            var spawn = zone.GetComponentsInChildren<SpawnPoint>().Single(point => point.SpawnId == ElevatorAccess.Floors[floor].Spawn);
            Assert.That(ElevatorProgressionSetup.TryFindReachable(zone, spawn.Position, pickup.transform.position,
                System.Array.Empty<Vector2>(), out var reachable), Is.True);
            Assert.That(Vector2.Distance(reachable, pickup.transform.position), Is.LessThan(.05f));
        }

        [Test]
        public void ClosedThresholdHasPhysicalAndLightOcclusionAndFreesBothOnArrival()
        {
            var actor = new GameObject("Door threshold test");
            try
            {
                var door = actor.AddComponent<ElevatorDoorAnimation>();
                door.cabinBounds = new Rect(0, 0, 1, 1);
                door.SetAvailable(true);
                Assert.That(door.State, Is.EqualTo(ElevatorState.Closed));
                door.BeginArrival();
                var threshold = actor.GetComponentInChildren<BoxCollider2D>();
                var shadow = actor.GetComponentInChildren<UnityEngine.Rendering.Universal.ShadowCaster2D>();
                Assert.That(threshold.enabled && !threshold.isTrigger, Is.True);
                Assert.That(shadow.enabled && shadow.castsShadows, Is.True);
                Assert.That(shadow.shapePath.Length, Is.EqualTo(4));
                Run(door.Arrive());
                Assert.That(threshold.enabled, Is.False);
                Assert.That(shadow.enabled, Is.False);
            }
            finally { Object.DestroyImmediate(actor); }
        }

        [TestCase("Z00_Entrada")]
        [TestCase("Z01_Hall")]
        [TestCase("Z02_ARCA")]
        [TestCase("Z07_Aula2")]
        [TestCase("Z08_Piso3Aulas")]
        [TestCase("Z09_Piso4Aulas")]
        [TestCase("Z10_Piso5Aulas")]
        public void AuthoredDoorsHaveAClearPassageAlongTheirCabinAxis(string zone)
        {
            using var inspection = SceneInspection.Open("Assets/_Project/Scenes/Zones/" + zone + ".unity");
            var door = inspection.Scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ElevatorDoorAnimation>()).Single();
            Assert.That(door.frames.Length, Is.EqualTo(10));
            Assert.That(door.frames.All(sprite => sprite != null), Is.True);
            var hull = new Vector2(.38f, .22f);
            Vector2 inside = door.cabinCenter + Vector2.up * .13f;
            Assert.That(ElevatorDoorAnimation.IsDeepInside(door.cabinBounds, new Bounds(inside, hull), door.boardingDepth, door.entranceAtTop), Is.True);
            float outsideY = door.entranceAtTop ? door.cabinBounds.yMax + .24f : door.cabinBounds.yMin - .24f;
            var outside = new Vector2(inside.x, outsideY);
            Vector2 delta = inside - outside;
            var filter = ContactFilter2D.noFilter;
            filter.useTriggers = false;
            var hits = new System.Collections.Generic.List<RaycastHit2D>();
            Physics2D.SyncTransforms();
            Physics2D.BoxCast(outside, hull, 0, delta.normalized, filter, hits, delta.magnitude);
            Assert.That(hits.Where(hit => hit.collider.gameObject.scene == inspection.Scene), Is.Empty);
        }

        [Test]
        public void RepairOpensForAnAlreadyCenteredPassengerAndArmsTheSelector()
        {
            var root = new GameObject("Test lift");
            var player = new GameObject("Test passenger");
            try
            {
                var animation = root.AddComponent<ElevatorDoorAnimation>();
                animation.cabinBounds = new Rect(-.55f, -.4f, 1.1f, .9f);
                var body = player.AddComponent<Rigidbody2D>();
                var hull = player.AddComponent<CapsuleCollider2D>();
                hull.size = new Vector2(.38f, .22f);
                hull.offset = new Vector2(0, .13f);
                var flow = player.AddComponent<SceneFlowController>();
                Set(flow, "playerBody", body);
                Set(flow, "gameplayMode", player.AddComponent<GameplayModeController>());
                Physics2D.SyncTransforms();

                var begin = typeof(ElevatorDoorAnimation).GetMethod("BeginOpening", BindingFlags.NonPublic | BindingFlags.Instance);
                Assert.That(begin.Invoke(animation, new object[] { body }), Is.False);
                animation.SetAvailable(true);
                Assert.That(begin.Invoke(animation, new object[] { body }), Is.True);
                Assert.That(animation.State, Is.EqualTo(ElevatorState.Opening));
                Assert.That(animation.ShouldBoard(flow), Is.False);
                var open = typeof(ElevatorDoorAnimation).GetMethod("OpenForBoarding", BindingFlags.NonPublic | BindingFlags.Instance);
                Run((System.Collections.IEnumerator)open.Invoke(animation, null));
                Assert.That(animation.ShouldBoard(flow), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void CompactServicePanelStillAcceptsTheOriginalPuzzleSolution()
        {
            Sprite panel;
            Sprite[] tiles;
            using (var entrance = SceneInspection.Open("Assets/_Project/Scenes/Zones/Z00_Entrada.unity"))
            {
                var exit = entrance.Scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ZoneExitInteractable>(true))
                    .Single(e => e.elevatorAnimation != null);
                panel = exit.elevatorPanel;
                tiles = exit.elevatorTiles;
            }

            using var bootstrap = SceneInspection.Open("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity");
            var view = bootstrap.Scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<NarrativePanelView>(true)).Single();
            var circuit = new ElevatorCircuit();
            bool completed = false;
            view.ShowElevatorCircuit(panel, tiles, circuit, true, () => completed = true);
            var cabinet = view.GetComponentsInChildren<RectTransform>(true).Single(rect => rect.name == "Cuadro de servicio del ascensor");
            var buttons = cabinet.GetComponentsInChildren<UnityEngine.UI.Button>();
            Assert.That(buttons.Length, Is.EqualTo(17));
            buttons.Single(button => button.name == "Pieza " + (ElevatorCircuit.Missing + 1)).onClick.Invoke();
            int[] turns = { 0, 1, 2, 1, 1, 2, 0, 3, 1, 1, 0, 1, 0, 2, 1, 1 };
            for (int index = 0; index < turns.Length; index++)
            {
                var button = buttons.Single(choice => choice.name == "Pieza " + (index + 1));
                for (int turn = 0; turn < turns[index]; turn++) button.onClick.Invoke();
            }
            Assert.That(completed, Is.True);
            Object.DestroyImmediate(cabinet.gameObject);
        }

        private static void Run(System.Collections.IEnumerator routine)
        {
            while (routine.MoveNext())
                if (routine.Current is System.Collections.IEnumerator nested) Run(nested);
        }

        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
    }
}
