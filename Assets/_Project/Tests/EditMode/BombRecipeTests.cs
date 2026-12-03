using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class BombRecipeTests
    {
        [TestCase(1,1,1)] [TestCase(2,0,1)] [TestCase(2,1,0)]
        public void IncompleteRecipeConsumesNothing(int batteries,int kits,int buttons)
        {
            var state=Ingredients(batteries,kits,buttons);var before=state.CarriedItems.ToArray();
            Assert.That(state.CanCraftBomb,Is.False);Assert.That(state.TryCraftBomb(),Is.False);Assert.That(state.CarriedItems,Is.EqualTo(before));
        }
        [Test] public void CompleteRecipeIsAtomicPreservesSurplusAndClearsConsumedSelection()
        {
            var state=Ingredients(3,2,1);state.SelectItem(GameState.BombButtonItemId);int changes=0;
            state.InventoryChanged+=()=>{changes++;Assert.That(state.BombBatteryCount,Is.EqualTo(1));Assert.That(state.BombElectronicsCount,Is.EqualTo(1));Assert.That(state.BombButtonCount,Is.Zero);Assert.That(state.HasItem(GameState.BombItemId),Is.True);};
            Assert.That(state.TryCraftBomb(),Is.True);Assert.That(changes,Is.EqualTo(1));Assert.That(state.SelectedItemId,Is.Empty);
            Assert.That(state.CarriedItems.Count(x=>x==GameState.BombItemId),Is.EqualTo(1));Assert.That(state.TryCraftBomb(),Is.False);
        }
        [Test] public void ElevatorRepairKitCannotBeConsumedAsAnExplosiveIngredient()
        {
            var state=Ingredients(2,0,1);state.AddItem(ElevatorAccess.RepairKit);Assert.That(state.TryCraftBomb(),Is.False);Assert.That(state.HasItem(ElevatorAccess.RepairKit),Is.True);Assert.That(state.BombBatteryCount,Is.EqualTo(2));
        }
        [Test] public void IngredientsRemainCraftableAfterSavingAndLoading()
        {
            var state=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(Ingredients(2,1,1)));Assert.That(state.CanCraftBomb,Is.True);Assert.That(state.TryCraftBomb(),Is.True);
            Assert.That(state.CarriedItems,Is.EqualTo(new[]{GameState.BombItemId}));
        }
        static GameState Ingredients(int batteries,int kits,int buttons)
        {
            var state=new GameState();for(int i=0;i<batteries;i++)state.AddItem("battery");for(int i=0;i<kits;i++)state.AddItem("electronics_box");for(int i=0;i<buttons;i++)state.AddItem(GameState.BombButtonItemId);return state;
        }
    }
}
