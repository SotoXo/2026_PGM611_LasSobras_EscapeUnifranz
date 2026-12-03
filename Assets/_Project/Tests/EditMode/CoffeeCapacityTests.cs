using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class CoffeeCapacityTests
    {
        [Test] public void EachMachineSuppliesAtMostTwoCupsAcrossSaveAndLoad()
        {
            var state=new GameState();
            foreach(string id in new[]{"piso4_coffee","piso5_coffee"})
            {
                for(int i=0;i<2;i++)
                {
                    Assert.That(state.CoffeeRemaining(id),Is.EqualTo(2-i));Assert.That(state.TryStartCoffee(id),Is.True);state.AdvanceWorldTime(2);
                    state=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(state));Assert.That(state.TryCollectCoffee(id,1),Is.True);Assert.That(state.TryCollectCoffee(id,1),Is.False);
                }
                state=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(state));Assert.That(state.CoffeeRemaining(id),Is.Zero);Assert.That(state.TryStartCoffee(id),Is.False);state.AdvanceWorldTime(200);Assert.That(state.TryCollectCoffee(id,1),Is.False);
            }
            Assert.That(state.CarriedItems.Count(x=>x=="coffee"),Is.EqualTo(4));
        }
        [TestCase(4)] [TestCase(5)] public void MachineStopsInteractingAfterItsSecondCup(int floor)
        {
            var root=new GameObject("CoffeeLimitSession");
            try
            {
                var session=root.AddComponent<GameSessionController>();session.StartNewGame();
                using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z"+(floor+5).ToString("D2")+"_Piso"+floor+"Aulas.unity"))
                {
                    var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var machine=zone.GetComponentInChildren<CoffeeMachineInteractable>();machine.Initialize(new ZoneRuntimeContext(session,null,null,zone));
                    for(int i=0;i<2;i++){machine.Interact();session.State.AdvanceWorldTime(machine.PreparationSeconds+.01f);machine.Interact();machine.AdvanceAnimation(10);}
                    Assert.That(machine.CanInteract,Is.False);Assert.That(machine.Prompt,Does.Contain("agotada"));Assert.That(machine.ScanStateText,Does.Contain("AGOTADA"));Assert.That(session.State.CarriedItems.Count(x=>x=="coffee"),Is.EqualTo(2));
                    session.RestoreState(JsonUtility.FromJson<GameState>(JsonUtility.ToJson(session.State)));machine.Initialize(new ZoneRuntimeContext(session,null,null,zone));machine.Interact();Assert.That(machine.Remaining,Is.Zero);Assert.That(session.State.CarriedItems.Count(x=>x=="coffee"),Is.EqualTo(2));
                }
            }
            finally{Object.DestroyImmediate(root);}
        }
    }
}
