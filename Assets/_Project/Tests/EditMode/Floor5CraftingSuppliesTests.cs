using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Player;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class Floor5CraftingSuppliesTests
    {
        [Test] public void FifthFloorHasOneKitAndOneButtonInTheRightHandBin()
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z10_Piso5Aulas.unity"))
            {
                var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
                Assert.That(zone.GetComponentsInChildren<CraftSupplyPickup>().Count(p=>p.item.id=="electronics_box"),Is.EqualTo(1));
                var bins=zone.GetComponentsInChildren<TrashBinInteractable>();var special=bins.Single(b=>b.hiddenItem!=null);
                Assert.That(special.transform.position.x,Is.EqualTo(bins.Max(b=>b.transform.position.x)));
                Assert.That(special.hiddenItem.id,Is.EqualTo(GameState.BombButtonItemId));Assert.That(special.hiddenItem.icon,Is.Not.Null);Assert.That(special.hiddenItem.placeholderIcon,Is.False);
            }
        }
        [Test] public void ButtonIsCollectedOnceAcrossSaveWithoutUsingCansOrBatteries()
        {
            var root=new GameObject("FifthFloorSearchSession");
            try
            {
                var session=root.AddComponent<GameSessionController>();session.StartNewGame();session.State.SetLocation("piso5_aulas","from_elevator");
                using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z10_Piso5Aulas.unity"))
                {
                    var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var bins=zone.GetComponentsInChildren<TrashBinInteractable>();
                    foreach(var bin in bins)bin.BindSession(session);
                    var special=bins.Single(b=>b.hiddenItem!=null);Assert.That(special.HasHiddenItem,Is.True);special.Interact();
                    Assert.That(session.State.CarriedItems.Count(id=>id==GameState.BombButtonItemId),Is.EqualTo(1));Assert.That(special.Remaining,Is.EqualTo(6));Assert.That(special.HasBattery,Is.True);
                    session.RestoreState(JsonUtility.FromJson<GameState>(JsonUtility.ToJson(session.State)));Assert.That(special.HasHiddenItem,Is.False);
                    foreach(var bin in bins){if(bin.HasBattery)bin.Interact();for(int i=0;i<7;i++)bin.Interact();}
                    Assert.That(session.State.CarriedItems.Count(id=>id==GameState.BombButtonItemId),Is.EqualTo(1));
                    Assert.That(session.State.CarriedItems.Count(id=>id=="battery"),Is.EqualTo(2));Assert.That(session.State.CarriedItems.Count(id=>id==ThrowableCanController.EmptyCanItemId),Is.EqualTo(12));
                    var kit=zone.GetComponentsInChildren<CraftSupplyPickup>().Single(p=>p.item.id=="electronics_box");kit.BindSession(session);kit.Initialize(new ZoneRuntimeContext(session,null,null,zone));kit.Interact();
                    Assert.That(session.State.TryCraftBomb(),Is.True);Assert.That(session.State.HasItem(GameState.BombItemId),Is.True);Assert.That(session.State.BombBatteryCount,Is.Zero);Assert.That(session.State.BombButtonCount,Is.Zero);
                    session.RestoreState(JsonUtility.FromJson<GameState>(JsonUtility.ToJson(session.State)));special.Interact();Assert.That(session.State.BombButtonCount,Is.Zero,"Crafting must not reset the basurero's button.");
                }
            }
            finally{Object.DestroyImmediate(root);}
        }
    }
}
