using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class FifthFloorAlarmLayoutTests
    {
        [TestCase("Z00_Entrada")][TestCase("Z01_Hall")][TestCase("Z02_ARCA")]
        public void CredentialIsInsideDentistryAndAccessibleBeforeTurnstile(string name)
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/"+name+".unity"))
            {
                var zone=scene.Scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ZoneContext>()).Single();
                var card=zone.GetComponentsInChildren<ItemPickupInteractable>().Single(p=>p.ItemId=="key");
                Assert.That(new Rect(3.5f,1.2f,8.2f,4.2f).Contains(card.transform.position),Is.True);
                Assert.That(CampaignRouteSetup.CanReach(zone,CampaignRouteSetup.Entrance(zone),card.transform.position),Is.True);
            }
        }
        [Test] public void FifthFloorKitIsInTheLowerLeftRoomAndReachable()
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z10_Piso5Aulas.unity"))
            {
                var zone=scene.Scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ZoneContext>()).Single();
                var kit=zone.GetComponentsInChildren<CraftSupplyPickup>().Single(p=>p.item!=null&&p.item.id=="electronics_box");
                Assert.That(FifthFloorAlarmLayoutSetup.Areas[2].Contains(kit.transform.position),Is.True);
                Assert.That(CampaignRouteSetup.CanReach(zone,CampaignRouteSetup.Entrance(zone),kit.transform.position,true),Is.True);
            }
        }
        [Test] public void AlarmUsesFiveTotalGuardsAcrossMapIncludingTwoCorridorsAndPausesFactory()
        {
            var root=new GameObject("FifthFloorAlarmSession");
            try
            {
                var session=root.AddComponent<GameSessionController>();session.StartNewGame();
                using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z10_Piso5Aulas.unity"))
                {
                    var zone=scene.Scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ZoneContext>()).Single();
                    var guards=zone.GetComponentInChildren<AlarmReinforcements>();var factory=zone.GetComponentInChildren<TimedCartFactory>();
                    var context=new ZoneRuntimeContext(session,null,null,zone);
                    factory.Initialize(context);factory.door.Initialize(context);
                    foreach(var init in guards.GetComponentsInChildren<MonoBehaviour>(true).OfType<IZoneRuntimeInitializable>())init.Initialize(context);
                    // Include previously manufactured robots, not just the original residents.
                    session.State.DiscoverWorldItem("factory_made","floor_5_delivery2_0");
                    factory.Initialize(context);Assert.That(factory.cars[0].gameObject.activeSelf,Is.True);
                    session.State.MarkFinalServersRed();session.State.AdvanceFinalEscape(1.2f);guards.Refresh();
                    Assert.That(zone.GetComponentsInChildren<MiniAutoController>().Length,Is.EqualTo(5));
                    for(int i=0;i<5;i++)
                    {
                        Assert.That(FifthFloorAlarmLayoutSetup.Areas[i].Contains(guards.cars[i].transform.position),Is.True,"Post "+i);
                        for(int j=0;j<i;j++)Assert.That(Vector2.Distance(guards.posts[i],guards.posts[j]),Is.GreaterThanOrEqualTo(5));
                    }
                    var made=factory.Produced;factory.Advance(120);guards.Refresh();
                    Assert.That(factory.Produced,Is.EqualTo(made));Assert.That(zone.GetComponentsInChildren<MiniAutoController>().Length,Is.EqualTo(5));
                    guards.cars[0].ReceiveMineHit();guards.Refresh();Assert.That(zone.GetComponentsInChildren<MiniAutoController>().Length,Is.EqualTo(4));
                    // Re-entering after the alarm must not revive residents or defeated guards.
                    factory.Initialize(context);guards.Initialize(context);guards.Refresh();
                    Assert.That(zone.GetComponentsInChildren<MiniAutoController>().Length,Is.EqualTo(4));
                }
            }
            finally{Object.DestroyImmediate(root);}
        }
    }
}
