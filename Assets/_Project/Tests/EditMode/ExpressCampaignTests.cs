using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.Player;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class ExpressCampaignTests
    {
        [TestCase("Z00_Entrada")][TestCase("Z01_Hall")][TestCase("Z02_ARCA")]
        public void GroundFloorHasOneSharedMachineNoBinsAndAnAlreadyPoweredPanel(string name)
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/"+name+".unity"))
            {
                var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();Assert.That(zone.GetComponentsInChildren<TrashBinInteractable>(),Is.Empty);Assert.That(zone.GetComponentsInChildren<VendingMachineInteractable>().Length,Is.EqualTo(1));
                var root=new GameObject("PanelPowerSession");try{var session=root.AddComponent<GameSessionController>();session.StartNewGame();zone.GetComponent<GroundPanelPower>().Initialize(new ZoneRuntimeContext(session,null,null,zone));Assert.That(session.State.HasFlag(GameFlagId.EntranceBatteryInstalled),Is.True);}finally{Object.DestroyImmediate(root);}
            }
        }
        [Test]public void SecondFloorContainsAnElevatorKitInsteadOfAnAccessCard()
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z07_Aula2.unity"))
            {var pickups=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ItemPickupInteractable>()).ToArray();Assert.That(pickups.Any(p=>p.ItemId==ElevatorAccess.Card),Is.False);var kit=pickups.Single(p=>p.ItemId==ElevatorAccess.RepairKit);Assert.That(kit.item.category,Is.EqualTo(ItemCategory.KeyItem));Assert.That(kit.item.consumable,Is.False);}
        }
        [Test]public void SecurityFloorMovedToFiveAndThirdFloorHasItsOwnSupplies()
        {
            foreach(int floor in new[]{3,4,5})using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z"+(floor+5).ToString("D2")+"_Piso"+floor+"Aulas.unity"))
            {
                var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();Assert.That(zone.GetComponentsInChildren<SecurityCamera2D>().Length,Is.EqualTo(floor==4?0:3));
                if(floor==3){var bins=zone.GetComponentsInChildren<TrashBinInteractable>();Assert.That(bins.Length,Is.EqualTo(3));Assert.That(bins.Count(b=>new Rect(31,7.8f,5.4f,7.2f).Contains(b.transform.position)),Is.EqualTo(1));var refill=bins.Single(b=>b.refillCans);Assert.That(refill.refillSeconds,Is.EqualTo(120));Assert.That(new Rect(31,7.8f,5.4f,7.2f).Contains(refill.transform.position),Is.True);Assert.That(zone.GetComponentsInChildren<VendingMachineInteractable>().Length,Is.EqualTo(1));}
                if(floor==5)Assert.That(zone.GetComponentsInChildren<MiniAutoController>().Length,Is.EqualTo(3));
            }
        }
        [Test]public void RefillRestoresCansAfterTwoMinutesAcrossSaveWithoutCreatingAnotherBattery()
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z08_Piso3Aulas.unity"))
            {
                var bin=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<TrashBinInteractable>()).Single(b=>b.refillCans);var root=new GameObject("RefillSession");
                try
                {
                    var session=root.AddComponent<GameSessionController>();session.StartNewGame();session.State.SetLocation("piso3_aulas","from_elevator");bin.BindSession(session);bin.Interact();Assert.That(bin.HasBattery,Is.False);
                    for(int i=0;i<6;i++)bin.Interact();Assert.That(bin.Remaining,Is.Zero);session.State.AdvanceWorldTime(119);Assert.That(bin.Remaining,Is.Zero);
                    session.RestoreState(JsonUtility.FromJson<GameState>(JsonUtility.ToJson(session.State)));session.State.AdvanceWorldTime(1);Assert.That(bin.Remaining,Is.EqualTo(6));Assert.That(bin.HasBattery,Is.False);
                    bin.Interact();Assert.That(bin.Remaining,Is.EqualTo(5));session.State.AdvanceWorldTime(120);Assert.That(bin.Remaining,Is.EqualTo(6));Assert.That(session.State.CarriedItems.Count(id=>id=="battery"),Is.EqualTo(1));Assert.That(session.State.CarriedItems.Count(id=>id==ThrowableCanController.EmptyCanItemId),Is.EqualTo(7));
                }
                finally{Object.DestroyImmediate(root);}
            }
        }
    }
}
