using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.World;
using EscapeUNIFRANZ.Narrative;
using NUnit.Framework;
using UnityEngine;
using EscapeUNIFRANZ.Encounters;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class CampaignRouteTests
    {
        [TestCase("Z08_Piso3Aulas")][TestCase("Z09_Piso4Aulas")][TestCase("Z10_Piso5Aulas")]
        public void LeavingStairRegistersCheckpointAndCombatCannotReplaceIt(string name)
        {
            var root=new GameObject("CampaignCheckpointTest");
            try
            {
                var session=root.AddComponent<GameSessionController>();session.StartNewGame();var mode=root.AddComponent<GameplayModeController>();mode.SetMode(GameplayMode.Explore);
                using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/"+name+".unity"))
                {
                    var zone=scene.Scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ZoneContext>()).Single();var context=new ZoneRuntimeContext(session,null,mode,zone);session.State.SetLocation(zone.ZoneId,"from_elevator");
                    foreach(var stairs in zone.GetComponentsInChildren<UStairway>().Where(s=>s.CanTravel(true)||s.CanTravel(false))){stairs.Initialize(context);stairs.BeginArrival(true);stairs.Step(stairs.exitCheckpoint.Position);Assert.That(session.State.CheckpointSpawnId,Is.EqualTo(stairs.exitCheckpoint.SpawnId));}
                    var checkpoint=session.State.CheckpointSpawnId;Assert.That(session.State.SetCheckpoint(zone.ZoneId,"from_elevator"),Is.False);var encounter=zone.GetComponentsInChildren<EncounterContext>().First();encounter.Initialize(context);encounter.BeginEncounter();Assert.That(session.State.CheckpointSpawnId,Is.EqualTo(checkpoint));
                    var restored=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(session.State));Assert.That(restored.CheckpointSpawnId,Is.EqualTo(checkpoint));
                }
            }
            finally{Object.DestroyImmediate(root);}
        }
        [TestCase("Z00_Entrada")][TestCase("Z07_Aula2")][TestCase("Z08_Piso3Aulas")][TestCase("Z09_Piso4Aulas")][TestCase("Z10_Piso5Aulas")]
        public void RelocatedQuestItemsAreReachableFromTheFloorEntrance(string name)
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/"+name+".unity"))
            {
                var zone=scene.Scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ZoneContext>()).Single();
                Vector2 origin=CampaignRouteSetup.Entrance(zone);
                foreach(var item in zone.GetComponentsInChildren<ItemPickupInteractable>())
                {
                    if(item.ItemId is "elevator_power_fuse" or "elevator_core_clearance")continue;
                    Assert.That(CampaignRouteSetup.CanReach(zone,origin,item.transform.position,item.ItemId=="workshop_usb"||item.ItemId==GameState.ThirdFloorKey||name=="Z00_Entrada"&&item.ItemId=="elevator_circuit_piece"),Is.True,item.ItemId+" at "+item.transform.position+" from "+origin);
                }
                foreach(var item in zone.GetComponentsInChildren<CraftSupplyPickup>().Where(p=>p.item!=null&&p.item.id=="electronics_box"))Assert.That(CampaignRouteSetup.CanReach(zone,origin,item.transform.position,true),Is.True,item.name+" at "+item.transform.position);
            }
        }
        [Test]public void CampaignCrabDefeatSurvivesRespawnAndReload()
        {
            var root=new GameObject("CampaignCrabTest");
            try
            {
                var session=root.AddComponent<GameSessionController>();session.StartNewGame();session.State.EnableCampaignProgression();
                using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z08_Piso3Aulas.unity"))
                {var zone=scene.Scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ZoneContext>()).Single();var crab=zone.GetComponentsInChildren<MechanicalCrabController>().First();var context=new ZoneRuntimeContext(session,null,null,zone);crab.Initialize(context);crab.ReceiveMineHit();crab.ResetEncounter();Assert.That(crab.HitsRemaining,Is.Zero);Assert.That(crab.gameObject.activeSelf,Is.False);session.RestoreState(JsonUtility.FromJson<GameState>(JsonUtility.ToJson(session.State)));crab.Initialize(context);Assert.That(crab.HitsRemaining,Is.Zero);}
            }
            finally{Object.DestroyImmediate(root);}
        }
        [Test]public void CampaignFollowsAllTwelveStepsAndNeverRegressesWhenIngredientsAreConsumed()
        {
            var s=new GameState();s.EnableCampaignProgression();s.AdvanceCampaign(false);Assert.That(s.CampaignStep,Is.Zero);
            s.AddItem("flashlight");s.AdvanceCampaign(false);Assert.That(s.CampaignStep,Is.EqualTo(1));s.AddItem("elevator_circuit_piece");s.AdvanceCampaign(false);Assert.That(s.CampaignStep,Is.EqualTo(2));s.TryUseItem("elevator_circuit_piece");s.SetFlag(GameFlagId.ElevatorFloor2Authorized);s.SetLocation("aula2","from_elevator");s.AdvanceCampaign(false);Assert.That(s.CampaignStep,Is.EqualTo(3));
            s.AddItem(ElevatorAccess.RepairKit);s.AdvanceCampaign(false);Assert.That(s.CampaignStep,Is.EqualTo(4));Assert.That(ElevatorAccess.TryRepairExpress(s),Is.True);s.AdvanceCampaign(false);Assert.That(s.CampaignStep,Is.EqualTo(5));s.SetLocation("piso5_aulas","from_elevator");s.AdvanceCampaign(false);Assert.That(s.CampaignStep,Is.EqualTo(6));
            s.AdvanceCampaign(true);Assert.That(s.CampaignStep,Is.EqualTo(7));s.DiscoverWorldItem("factory_disabled","floor_4");s.AdvanceCampaign(true);Assert.That(s.CampaignStep,Is.EqualTo(8));Assert.That(s.CanEnterCampaignThirdFloor,Is.False);s.AddItem(GameState.ThirdFloorKey);s.AdvanceCampaign(true);Assert.That(s.CampaignStep,Is.EqualTo(9));Assert.That(s.CanEnterCampaignThirdFloor,Is.True);
            s.MarkCampaignCrabsCleared();s.AdvanceCampaign(true);Assert.That(s.CampaignStep,Is.EqualTo(10));s.MarkFinalServersRed();s.AdvanceCampaign(true);Assert.That(s.CampaignStep,Is.EqualTo(11));s.AdvanceFinalEscape(1.2f);s.TryFinishFinalEscape("entrada");s.AdvanceCampaign(true);Assert.That(s.CampaignStep,Is.EqualTo(12));
            s=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(s));s.AdvanceCampaign(false);Assert.That(s.CampaignStep,Is.EqualTo(12));Assert.That(s.FinalEscapeCinematicPending,Is.True);
        }
        [TestCase("Z08_Piso3Aulas")][TestCase("Z09_Piso4Aulas")][TestCase("Z10_Piso5Aulas")]
        public void EveryStairRouteHasAnExteriorCheckpointAndDisabledElevatorsCannotBeUsed(string name)
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/"+name+".unity"))
            {
                var zone=scene.Scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ZoneContext>()).Single();Physics2D.SyncTransforms();
                foreach(var stairs in zone.GetComponentsInChildren<UStairway>().Where(s=>s.CanTravel(true)||s.CanTravel(false)))
                {Assert.That(stairs.exitCheckpoint,Is.Not.Null);Assert.That(stairs.exitCheckpoint.SpawnId,Does.StartWith("checkpoint_stairs_"));Assert.That(((Vector2)stairs.transform.InverseTransformPoint(stairs.exitCheckpoint.Position)).y,Is.GreaterThan(stairs.rightFlight.yMax+.19f));Assert.That(Physics2D.OverlapBoxAll(stairs.exitCheckpoint.Position+Vector2.up*.13f,new Vector2(.38f,.22f),0).Any(c=>!c.isTrigger),Is.False);stairs.BeginArrival(true);stairs.Step(stairs.exitCheckpoint.Position);Assert.That(stairs.CurrentPhase,Is.EqualTo(UStairway.Phase.Outside));stairs.ResetToMap();Assert.That(stairs.MapVisible,Is.True);}
                if(name!="Z10_Piso5Aulas")foreach(var exit in zone.GetComponentsInChildren<ZoneExitInteractable>().Where(e=>e.elevatorAnimation!=null)){Assert.That(exit.IsOutOfServiceElevator,Is.True);Assert.That(exit.CanInteract,Is.False);Assert.That(exit.IsUnlocked,Is.False);}
            }
        }
        [TestCase("Z00_Entrada")][TestCase("Z01_Hall")][TestCase("Z02_ARCA")][TestCase("Z07_Aula2")][TestCase("Z08_Piso3Aulas")][TestCase("Z09_Piso4Aulas")][TestCase("Z10_Piso5Aulas")]
        public void FloorsHaveGuideTargetsAndPickupsRemainOnWalkableFloor(string name)
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/"+name+".unity"))
            {
                var zone=scene.Scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ZoneContext>()).Single();var guides=zone.GetComponent<CampaignZoneGuides>();Assert.That(guides,Is.Not.Null);Assert.That(guides.points.Length,Is.GreaterThan(2));Assert.That(guides.points.All(p=>p.target!=null),Is.True);Physics2D.SyncTransforms();
                foreach(var p in zone.GetComponentsInChildren<ItemPickupInteractable>().Select(p=>p.transform).Concat(zone.GetComponentsInChildren<CraftSupplyPickup>().Select(p=>p.transform)))
                {Assert.That(CampaignRouteSetup.OnFloor(zone,p.position),Is.True,p.name);Assert.That(Physics2D.OverlapBoxAll(p.position+Vector3.up*.13f,new Vector2(.38f,.22f),0).Any(c=>!c.isTrigger),Is.False,p.name);}
            }
        }
    }
}
