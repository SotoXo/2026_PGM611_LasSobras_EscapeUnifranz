using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.Player;
using EscapeUNIFRANZ.Puzzles;
using EscapeUNIFRANZ.World;
using EscapeUNIFRANZ.UI;
using UnityEngine.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class CartFlashlightTests
    {
        [Test]
        public void FlashlightRevealsNearbyAndForwardCartsWithOcclusion()
        {
            var player = new GameObject("Test flashlight");
            var cart = new GameObject("Test cart");
            var wall = new GameObject("Test wall");
            var lightEffect = new GameObject("Test cart light");
            var unlitRoom = new GameObject("Test adjacent dark room");
            var rooms = (List<RoomLightingController>)typeof(RoomLightingController)
                .GetField("active", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            var room = unlitRoom.AddComponent<RoomLightingController>();
            room.roomBounds = new Rect(197f, 199f, 2.5f, 2f);
            try
            {
                player.transform.position = new Vector2(200, 200);
                var vision = player.AddComponent<PlayerVisionController>();
                vision.ApplyLightConfiguration();
                var beam = player.transform.Find("ForwardVisionLight").GetComponent<Light2D>();
                beam.transform.SetPositionAndRotation(new Vector2(200, 200), Quaternion.Euler(0f, 0f, -90f));
                beam.pointLightOuterRadius = 4f;
                beam.pointLightOuterAngle = 50f;

                var sprite = cart.AddComponent<SpriteRenderer>();
                var body = cart.AddComponent<BoxCollider2D>();
                var shadow = cart.AddComponent<ShadowCaster2D>();
                var particles = new GameObject("Test cart particles");
                particles.transform.SetParent(cart.transform);
                particles.AddComponent<ParticleSystem>();
                var particleRenderer = particles.GetComponent<ParticleSystemRenderer>();
                lightEffect.transform.SetParent(cart.transform);
                var glow = lightEffect.AddComponent<Light2D>();
                var unit = cart.AddComponent<MiniAutoController>();
                Call(unit, "Awake");
                Call(unit, "OnEnable");

                wall.transform.position = new Vector2(201, 200);
                var obstacle = wall.AddComponent<BoxCollider2D>();
                obstacle.size = new Vector2(.2f, 1f);
                obstacle.enabled = false;

                cart.transform.position = new Vector2(202, 200);
                SetLight(false);
                CheckVisible(false);
                SetLight(true);
                CheckVisible(true);

                cart.transform.position = new Vector2(205, 200);
                CheckVisible(false);
                cart.transform.position = new Vector2(202, 202);
                CheckVisible(false);

                cart.transform.position = new Vector2(202, 200);
                obstacle.enabled = true;
                CheckVisible(false);
                obstacle.enabled = false;
                cart.transform.position = new Vector2(198.4f, 200f);
                CheckVisible(false);
                wall.transform.position = new Vector2(199.1f, 200f);
                obstacle.enabled = true;
                CheckVisible(false);
                obstacle.isTrigger = true;
                cart.transform.position = new Vector2(202f, 200f);
                CheckVisible(true);
                room.roomBounds = new Rect(201f, 199f, 2.5f, 2f);
                rooms.Add(room);
                CheckVisible(true);
                room.roomBounds = new Rect(197f, 199f, 4f, 2f);
                CheckVisible(true);
                SetLight(false);
                CheckVisible(false);

                void SetLight(bool on)
                {
                    vision.SetFlashlightState(true, on);
                    beam.pointLightOuterRadius = 4f;
                    beam.pointLightOuterAngle = 50f;
                }

                void CheckVisible(bool visible)
                {
                    typeof(MiniAutoController).GetField("visibleUntil", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(unit, float.NegativeInfinity);
                    Physics2D.SyncTransforms();
                    typeof(MiniAutoController).GetMethod("UpdateFlashlightVisibility",
                        BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { vision });
                    Assert.That(sprite.forceRenderingOff, Is.False);
                    Assert.That(sprite.color.a, Is.EqualTo(visible?1f:MiniAutoController.DarkBodyOpacity).Within(.001f));
                    Assert.That(particleRenderer.forceRenderingOff, Is.EqualTo(!visible));
                    Assert.That(glow.enabled, Is.EqualTo(visible));
                    Assert.That(shadow.enabled, Is.EqualTo(visible));
                    Assert.That(cart.activeSelf && body.enabled && unit.enabled, Is.True);
                }
            }
            finally
            {
                var unit = cart.GetComponent<MiniAutoController>();
                if (unit != null) Call(unit, "OnDisable");
                rooms.Remove(room);
                Object.DestroyImmediate(unlitRoom);
                Object.DestroyImmediate(wall);
                Object.DestroyImmediate(cart);
                if (lightEffect != null) Object.DestroyImmediate(lightEffect);
                Object.DestroyImmediate(player);
                Physics2D.SyncTransforms();
            }
        }

        [Test]
        public void SharedTransitionBackdropKeepsTheCenterRedAndTheEdgesDark()
        {
            var screen = new GameObject("Test transition backdrop", typeof(RectTransform), typeof(Image));
            try
            {
                var backdrop = screen.AddComponent<TransitionBackdrop>();
                using var mesh = new VertexHelper();
                mesh.AddVert(UIVertex.simpleVert);
                backdrop.ModifyMesh(mesh);
                Assert.That(mesh.currentVertCount, Is.EqualTo(63));
                var corner = UIVertex.simpleVert;
                var center = UIVertex.simpleVert;
                mesh.PopulateUIVertex(ref corner, 0);
                mesh.PopulateUIVertex(ref center, 31);
                Assert.That(corner.color, Is.EqualTo(TransitionBackdrop.Edge));
                Assert.That(center.color, Is.EqualTo(TransitionBackdrop.Center));
                Assert.That(center.color.r, Is.GreaterThan(center.color.b * 2));
            }
            finally { Object.DestroyImmediate(screen); }
        }

        [Test]
        public void EntranceHasNoCartBeforeFinalAlarmAndPowerStillUnlocksCctvAndReader()
        {
            using var inspection = SceneInspection.Open("Assets/_Project/Scenes/Zones/Z00_Entrada.unity");
            var roots = inspection.Scene.GetRootGameObjects();
            Assert.That(roots.SelectMany(root => root.GetComponentsInChildren<MiniAutoController>()), Is.Empty);
            Assert.That(roots.SelectMany(root => root.GetComponentsInChildren<EnvironmentalControlInteractable>(true)),
                Is.Empty);
            Physics2D.SyncTransforms();
            // Check the walkable waypoints of the former route beside the authored wall.
            var formerRoute = new[] { new Vector2(12.66f, 6.06f), new Vector2(13.38f, 6.06f), new Vector2(14.7f, 6.30f) };
            foreach (Vector2 waypoint in formerRoute)
            {
                Assert.That(Physics2D.OverlapCircleAll(waypoint, .18f)
                    .Where(collider => collider.gameObject.scene == inspection.Scene && !collider.isTrigger),
                    Is.Empty, $"Clearance at {waypoint}");
            }

            var terminal = roots.SelectMany(root => root.GetComponentsInChildren<SecurityTerminalInteractable>(true))
                .Single(view => view.terminalId == "entrada");
            var reader = roots.SelectMany(root => root.GetComponentsInChildren<PuzzleInteractable>(true))
                .Single(panel => panel.puzzle.id == "entrance_code");
            Assert.That(terminal.powerFlag, Is.EqualTo(GameFlagId.FirstThreatActivated));
            Assert.That(terminal.feeds.Any(feed => feed.clue?.associatedFlag == GameFlagId.EntranceCodeObserved), Is.True);
            Assert.That(reader.puzzle.requiredFlags, Does.Contain(GameFlagId.FirstThreatActivated));

            var actor = new GameObject("Test entrance power sequence");
            try
            {
                var state = new GameState();
                state.SetFlag(GameFlagId.PowerEntranceRestored);
                var session = actor.AddComponent<GameSessionController>();
                SetField(session, "state", state);
                var director = actor.AddComponent<WorldHorrorDirector>();
                director.powerLights = System.Array.Empty<Light2D>();
                director.alarmLights = System.Array.Empty<Light2D>();
                director.alarmDoors = System.Array.Empty<ZoneExitInteractable>();
                SetField(director, "session", session);

                var sequence = (IEnumerator)Call(director, "PowerSequence");
                Assert.That(sequence.MoveNext(), Is.True);
                Assert.That(state.HasFlag(GameFlagId.FirstThreatActivated), Is.False);
                Assert.That(sequence.MoveNext(), Is.False);
                Assert.That(state.HasFlag(GameFlagId.FirstThreatActivated), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(actor);
            }
        }

        [TestCase("Z00_Practica", 1)]
        [TestCase("Z03_Piso2", 1)]
        [TestCase("Z04_Piso3", 2)]
        [TestCase("Z07_Aula2", 3)]
        [TestCase("Z08_Piso3Aulas", 5)]
        [TestCase("Z09_Piso4Aulas", 6)]
        [TestCase("Z10_Piso5Aulas", 6)]
        public void OtherCartsRetainTheirBodiesAndPatrolsWithoutNameLabels(string zone, int count)
        {
            using var inspection = SceneInspection.Open($"Assets/_Project/Scenes/Zones/{zone}.unity");
            var carts = inspection.Scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<MiniAutoController>(true)).ToArray();
            Assert.That(carts.Count(cart => cart.GetComponentInParent<AlarmReinforcements>() == null), Is.EqualTo(count), "Original patrol and factory population before the alarm");
            foreach (var cart in carts)
            {
                Assert.That(cart.GetComponent<PatrolMover2D>(), Is.Not.Null);
                Assert.That(cart.GetComponent<Rigidbody2D>(), Is.Not.Null);
                Assert.That(cart.GetComponentsInChildren<Collider2D>(true), Is.Not.Empty);
                Assert.That(cart.GetComponentsInChildren<Transform>(true).Any(node => node.name == "Nombre"), Is.False);
                using var serialized = new SerializedObject(cart);
                Assert.That(serialized.FindProperty("carVisual").objectReferenceValue, Is.Not.Null);
            }
        }

        private static object Call(object instance, string method) =>
            instance.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(instance, null);

        private static void SetField(object instance, string field, object value) =>
            instance.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, value);
    }
}
