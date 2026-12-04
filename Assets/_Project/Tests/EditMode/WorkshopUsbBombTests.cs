using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.Interaction;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEngine;

namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class WorkshopUsbBombTests
    {
        [Test]
        public void USBRequiresCorrectItemStopsBothMachinesAndPersistsAfterReload()
        {
            var root = new GameObject("USB session");
            try
            {
                var session = root.AddComponent<GameSessionController>(); session.StartNewGame();
                using (var inspected = SceneInspection.Open("Assets/_Project/Scenes/Zones/Z09_Piso4Aulas.unity"))
                {
                    var zone = inspected.Scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<ZoneContext>()).Single();
                    var context = new ZoneRuntimeContext(session, null, null, zone);
                    var factory = zone.GetComponentInChildren<TimedCartFactory>();
                    var stations = zone.GetComponentsInChildren<WorkshopAssemblyAnimation>();
                    foreach (var station in stations) station.Initialize(context);
                    factory.Initialize(context); factory.door.Initialize(context);
                    var terminals = zone.GetComponentsInChildren<WorkshopUsbTerminal>();
                    Assert.That(terminals.Length, Is.EqualTo(2));
                    foreach (var terminal in terminals) terminal.Initialize(context);
                    var server = terminals[0];
                    Assert.That(server.Prompt, Is.EqualTo("[E] Insertar USB"));
                    Assert.That(server.TryInsertUsb(), Is.False);
                    session.State.AddItem(WorkshopUsbTerminal.UsbItemId);
                    session.State.AddItem(GameState.MineItemId); session.State.SelectItem(GameState.MineItemId);
                    Assert.That(server.TryInsertUsb(), Is.False);
                    Assert.That(session.State.HasItem(WorkshopUsbTerminal.UsbItemId), Is.True);
                    session.State.SelectItem(WorkshopUsbTerminal.UsbItemId);
                    var resident = zone.GetComponentsInChildren<MiniAutoController>().First();
                    Assert.That(server.TryInsertUsb(), Is.True);
                    var shutdown=server.shutdown;Assert.That(shutdown,Is.Not.Null);
                    Assert.That(factory.IsProductionDisabled, Is.False,"Arms must continue until the final red server frame.");
                    Assert.That(session.State.HasItem(WorkshopUsbTerminal.UsbItemId), Is.False);
                    Assert.That(resident.gameObject.activeSelf, Is.True, "Already existing robots remain active.");
                    Assert.That(terminals[1].CanInteract, Is.False);
                    Assert.That(shutdown.usbVisual,Is.Not.Null);Assert.That(shutdown.usbVisual.enabled,Is.True);
                    var usbStart=shutdown.usbVisual.transform.position;
                    session.State.AdvanceWorldTime(WorkshopServerShutdown.InsertionSeconds*.5f);shutdown.Refresh();
                    Assert.That(shutdown.usbVisual.transform.position,Is.Not.EqualTo(usbStart));Assert.That(shutdown.CurrentFrame,Is.Zero);
                    session.State.AdvanceWorldTime(WorkshopServerShutdown.InsertionSeconds*.5f+.5f);shutdown.Refresh();Assert.That(shutdown.CurrentFrame,Is.EqualTo(3));
                    session.RestoreState(JsonUtility.FromJson<GameState>(JsonUtility.ToJson(session.State)));
                    foreach(var terminal in terminals)terminal.Initialize(context);
                    Assert.That(shutdown.CurrentFrame,Is.EqualTo(3),"Loading must continue the sequence, not restart it.");
                    session.State.AdvanceWorldTime(1.45f);shutdown.Refresh();Assert.That(shutdown.CurrentFrame,Is.EqualTo(11));
                    Assert.That(stations.All(s=>!s.IsProductionStopped),Is.True);
                    session.State.AdvanceWorldTime(.02f);shutdown.Refresh();Assert.That(shutdown.CurrentFrame,Is.EqualTo(12));
                    Assert.That(factory.IsProductionDisabled,Is.True);
                    Assert.That(session.State.HasItem(WorkshopUsbTerminal.UsbItemId),Is.True,"Recover the same USB for the final server on floor 3.");
                    foreach(var bank in shutdown.banks)Assert.That(bank.visual.sprite,Is.SameAs(bank.frames[12]));
                    foreach (var station in stations)
                    {
                        int frame = station.CurrentFrame; station.Advance(100);
                        Assert.That(station.CurrentFrame, Is.EqualTo(frame));
                        Assert.That(station.IsProductionStopped, Is.True);
                    }
                    factory.Advance(1000); Assert.That(factory.Produced, Is.Zero);
                    session.RestoreState(JsonUtility.FromJson<GameState>(JsonUtility.ToJson(session.State)));
                    foreach (var station in stations) station.Initialize(context);
                    factory.Initialize(context);
                    shutdown.Initialize(context);Assert.That(shutdown.CurrentFrame,Is.EqualTo(12));
                    Assert.That(factory.IsProductionDisabled, Is.True);
                    Assert.That(stations.All(s => s.IsProductionStopped), Is.True);
                    factory.Advance(1000); Assert.That(factory.Produced, Is.Zero);
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void BothAnimatedServersAreSolidAndStayIdleWithoutUsb()
        {
            var root=new GameObject("Solid server session");
            try
            {
                var session=root.AddComponent<GameSessionController>();session.StartNewGame();
                using(var inspected=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z09_Piso4Aulas.unity"))
                {
                    var zone=inspected.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
                    var context=new ZoneRuntimeContext(session,null,null,zone);var factory=zone.GetComponentInChildren<TimedCartFactory>();factory.Initialize(context);
                    var shutdown=zone.GetComponentInChildren<WorkshopServerShutdown>();shutdown.Initialize(context);Physics2D.SyncTransforms();
                    foreach(var terminal in zone.GetComponentsInChildren<WorkshopUsbTerminal>())
                    {
                        var body=terminal.GetComponentsInChildren<BoxCollider2D>().Single(c=>!c.isTrigger);
                        Assert.That(body.enabled,Is.True);
                        var from=(Vector2)body.bounds.center+Vector2.down*(body.bounds.extents.y+.7f);
                        Assert.That(Physics2D.BoxCastAll(from,new Vector2(.38f,.38f),0,Vector2.up,2).Any(h=>h.collider==body),Is.True,"The player cannot cross the server body.");
                        var stand=(Vector2)terminal.transform.position+Vector2.down*.55f;
                        Assert.That(Physics2D.OverlapBoxAll(stand+Vector2.up*.2f,new Vector2(.38f,.38f),0).Any(c=>!c.isTrigger),Is.False,"The E approach must remain accessible.");
                    }
                    session.State.AdvanceWorldTime(20);shutdown.Refresh();Assert.That(shutdown.CurrentFrame,Is.Zero);Assert.That(shutdown.usbVisual.enabled,Is.False);Assert.That(factory.IsProductionDisabled,Is.False);
                }
            }
            finally{Object.DestroyImmediate(root);}
        }

        [Test]
        public void RealInteractionSensorFindsServerFromInFrontOfTheRack()
        {
            var root = new GameObject("USB sensor session"); var player = new GameObject("USB player");
            var sensorOwner = new GameObject("USB E sensor");
            try
            {
                var session = root.AddComponent<GameSessionController>(); session.StartNewGame();
                sensorOwner.transform.SetParent(player.transform, false);
                sensorOwner.AddComponent<CircleCollider2D>().isTrigger = true;
                var sensor = sensorOwner.AddComponent<InteractionSensor>();
                using (var inspected = SceneInspection.Open("Assets/_Project/Scenes/Zones/Z09_Piso4Aulas.unity"))
                {
                    var zone = inspected.Scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<ZoneContext>()).Single();
                    var context = new ZoneRuntimeContext(session, null, null, zone);
                    foreach (var terminal in zone.GetComponentsInChildren<WorkshopUsbTerminal>())
                    {
                        terminal.Initialize(context);
                        player.transform.position = terminal.transform.position + Vector3.down * .55f;
                        Physics2D.SyncTransforms();
                        typeof(InteractionSensor).GetMethod("OnTriggerEnter2D", BindingFlags.Instance | BindingFlags.NonPublic)
                            .Invoke(sensor, new object[] { terminal.GetComponent<CircleCollider2D>() });
                        Assert.That(sensor.ResolveCurrent(player.transform.position), Is.SameAs(terminal), string.Join(", ", Physics2D.LinecastAll(player.transform.position, terminal.transform.position).Select(h => h.collider.name + " trigger=" + h.collider.isTrigger)));
                    }
                }
            }
            finally { Object.DestroyImmediate(sensorOwner); Object.DestroyImmediate(player); Object.DestroyImmediate(root); }
        }

        [Test]
        public void FifthFloorBombWaitsFiveSecondsAcrossSaveReloadAndDetonatesOnce()
        {
            var root = new GameObject("Five second session");
            try
            {
                var session = root.AddComponent<GameSessionController>(); session.StartNewGame();
                using (var inspected = SceneInspection.Open("Assets/_Project/Scenes/Zones/Z10_Piso5Aulas.unity"))
                {
                    var zone = inspected.Scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<ZoneContext>()).Single();
                    var barrier = zone.GetComponentInChildren<ScrapBombBarrier>();
                    var context = new ZoneRuntimeContext(session, null, null, zone); barrier.Initialize(context);
                    Assert.That(barrier.fuseSeconds, Is.EqualTo(5f));
                    Assert.That(barrier.TryPlant(), Is.False);
                    session.State.AddItem(GameState.BombItemId); Assert.That(barrier.TryPlant(), Is.True);
                    Assert.That(barrier.chargeLabel.text, Does.Contain("00:05"));
                    session.State.AdvanceWorldTime(2.5f); barrier.RefreshVisuals(); Assert.That(barrier.IsOpen, Is.False);
                    session.RestoreState(JsonUtility.FromJson<GameState>(JsonUtility.ToJson(session.State))); barrier.Initialize(context);
                    session.State.AdvanceWorldTime(2.49f); barrier.RefreshVisuals();
                    Assert.That(barrier.IsOpen, Is.False); Assert.That(barrier.chargeLabel.text, Does.Contain("00:01"));
                    session.State.AdvanceWorldTime(.02f); barrier.RefreshVisuals(); Assert.That(barrier.IsOpen, Is.True);
                    Assert.That(barrier.closedGeometry.activeSelf, Is.False);
                    Assert.That(session.State.TryResolveDemolitionBlast(barrier.barrierId), Is.False);
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase(5f, "00:05")]
        [TestCase(61f, "01:01")]
        [TestCase(.01f, "00:01")]
        [TestCase(0f, "00:00")]
        public void CountdownUsesMinutesAndSeconds(float seconds, string expected)
        { Assert.That(ScrapBombBarrier.FormatCountdown(seconds), Is.EqualTo(expected)); }
    }
}
