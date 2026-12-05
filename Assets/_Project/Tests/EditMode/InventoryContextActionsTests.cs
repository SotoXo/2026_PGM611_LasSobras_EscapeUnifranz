using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.Puzzles;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class InventoryContextActionsTests
    {
        [Test]public void RepairConsumesOnlyItsOwnKitOnceAndSurvivesReload()
        {
            var state=new GameState();state.AddItem(ElevatorAccess.RepairKit);state.AddItem("electronics_box");state.SelectItem(ElevatorAccess.RepairKit);
            Assert.That(ElevatorAccess.TryRepairExpress(state),Is.False);Assert.That(state.HasItem(ElevatorAccess.RepairKit),Is.True);
            state.DiscoverWorldItem("puzzle",ElevatorCircuit.PuzzleId);Assert.That(ElevatorAccess.TryRepairExpress(state),Is.True);
            Assert.That(state.HasItem(ElevatorAccess.RepairKit),Is.False);Assert.That(state.SelectedItemId,Is.Empty);Assert.That(state.HasItem("electronics_box"),Is.True);
            state=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(state));Assert.That(ElevatorAccess.IsAuthorized(state,4),Is.True);Assert.That(ElevatorAccess.TryRepairExpress(state),Is.False);Assert.That(state.HasItem("electronics_box"),Is.True);
        }
        [Test]public void AlreadyRepairedSavesRemoveTheLegacyKitDuringRefresh()
        {
            var state=new GameState();state.DiscoverWorldItem("puzzle",ElevatorCircuit.PuzzleId);state.DiscoverWorldItem("elevator","express_repaired");state.AddItem(ElevatorAccess.RepairKit);state.SelectItem(ElevatorAccess.RepairKit);state.AddItem("electronics_box");
            typeof(ElevatorAccess).GetMethod("Refresh",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{state});
            Assert.That(state.HasItem(ElevatorAccess.RepairKit),Is.False);Assert.That(state.SelectedItemId,Is.Empty);Assert.That(state.HasItem("electronics_box"),Is.True);Assert.That(ElevatorAccess.IsAuthorized(state,4),Is.True);
        }
        [TestCase("flashlight",true,false,false)]
        [TestCase("battery",false,false,false)]
        [TestCase("bomb_button",false,true,false)]
        [TestCase("electronics_box",false,true,true)]
        [TestCase("elevator_repair_kit",false,false,false)]
        [TestCase("key",false,false,false)]
        public void OnlyTheHighlightedObjectShowsItsOwnActions(string inspected,bool recharge,bool bomb,bool mine)
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity"))
            {
                var view=scene.Scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<NarrativePanelView>(true)).Single();
                var ids=new[]{"flashlight","battery","bomb_button","electronics_box","elevator_repair_kit","key"};
                var catalog=AssetDatabase.FindAssets("t:ItemData").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<ItemData>).ToArray();
                var items=ids.Select(id=>catalog.First(item=>item.id==id)).ToArray();
                var state=new GameState();foreach(var id in ids)state.AddItem(id);state.AddItem("battery");state.SetFlag(GameFlagId.EntranceBatteryInstalled);state.DrainFlashlight(1);
                view.ShowInventory(items,state,inspected,_=>{},()=>{},()=>{},()=>{});
                using var serialized=new SerializedObject(view);var overlay=(GameObject)serialized.FindProperty("overlay").objectReferenceValue;
                var panel=overlay.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Inventory"&&t.gameObject.activeSelf);
                Assert.That(panel.Find("RechargeFlashlight")!=null,Is.EqualTo(recharge));Assert.That(panel.Find("CraftBomb")!=null,Is.EqualTo(bomb));Assert.That(panel.Find("CraftMine")!=null,Is.EqualTo(mine));
                if(recharge)Assert.That(panel.Find("RechargeFlashlight").GetComponent<Button>().interactable,Is.True);
                if(bomb)Assert.That(panel.Find("CraftBomb").GetComponentInChildren<TMP_Text>().text,Is.EqualTo("HACER BOMBA"));
                if(mine)Assert.That(panel.Find("CraftMine").GetComponentInChildren<TMP_Text>().text,Is.EqualTo("HACER MINA"));
            }
        }
    }
}
