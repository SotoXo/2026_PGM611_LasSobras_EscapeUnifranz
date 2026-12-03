using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class RefreshmentStationsTests
    {
        [Test] public void CoffeeHealsExactlyOneLifeAndDoesNotWasteItAtFullHealthOrReviveDefeat()
        {
            var state=new GameState();state.AddItem("coffee");state.AddItem("coffee");
            Assert.That(state.TryDrinkCoffee(),Is.False);Assert.That(state.CarriedItems.Count(x=>x=="coffee"),Is.EqualTo(2));
            state.LoseLife();state.LoseLife();int notifications=0;state.LivesChanged+=()=>notifications++;
            Assert.That(state.TryDrinkCoffee(),Is.True);Assert.That(state.Lives,Is.EqualTo(4));Assert.That(state.CarriedItems.Count(x=>x=="coffee"),Is.EqualTo(1));Assert.That(notifications,Is.EqualTo(1));
            Assert.That(state.TryDrinkCoffee(),Is.True);Assert.That(state.Lives,Is.EqualTo(5));
            state.AddItem("coffee");for(int i=0;i<5;i++)state.LoseLife();Assert.That(state.TryDrinkCoffee(),Is.False);Assert.That(state.HasItem("coffee"),Is.True);
        }
        [Test] public void CoffeePreparationAndCollectionSurviveSaveAndCannotDuplicateACup()
        {
            var state=new GameState();Assert.That(state.TryStartCoffee("test_station"),Is.True);Assert.That(state.TryStartCoffee("test_station"),Is.False);
            state.AdvanceWorldTime(.9f);Assert.That(state.TryCollectCoffee("test_station",1f),Is.False);
            state=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(state));state.AdvanceWorldTime(.11f);
            Assert.That(state.TryCollectCoffee("test_station",1f),Is.True);Assert.That(state.TryCollectCoffee("test_station",1f),Is.False);Assert.That(state.CarriedItems.Count(x=>x=="coffee"),Is.EqualTo(1));
            Assert.That(state.TryStartCoffee("test_station"),Is.True);state.AdvanceWorldTime(1.1f);Assert.That(state.TryCollectCoffee("test_station",1f),Is.True);Assert.That(state.CarriedItems.Count(x=>x=="coffee"),Is.EqualTo(2));
        }
        [TestCase(4)] [TestCase(5)] public void StationsHaveCompleteAnimationsClearApproachesAndWorkingInteractions(int floor)
        {
            var root=new GameObject("RefreshmentSession");
            try
            {
                var session=root.AddComponent<GameSessionController>();session.StartNewGame();var mode=root.AddComponent<GameplayModeController>();mode.SetMode(GameplayMode.Explore);
                using(var inspection=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z"+(floor+5).ToString("D2")+"_Piso"+floor+"Aulas.unity"))
                {
                    var zone=inspection.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var coffee=zone.GetComponentsInChildren<CoffeeMachineInteractable>().Single();var medical=zone.GetComponentsInChildren<MedicalCabinetInteractable>().Single();
                    Assert.That(coffee.stationId,Is.EqualTo("piso"+floor+"_coffee"));Assert.That(medical.cabinetId,Is.EqualTo("piso"+floor+"_medical"));
                    Assert.That(coffee.frames.Length,Is.EqualTo(14));Assert.That(medical.frames.Length,Is.EqualTo(15));
                    Physics2D.SyncTransforms();
                    foreach(var fixture in new[]{coffee.transform,medical.transform})
                    {Assert.That(Physics2D.OverlapBoxAll(fixture.position+Vector3.down*.27f,new Vector2(.38f,.38f),0).Where(c=>!c.isTrigger),Is.Empty,fixture.name);Assert.That(Physics2D.RaycastAll(fixture.position,Vector2.up,.5f,~0).Any(h=>h.collider.name=="WallShadows"),Is.True,fixture.name+" must touch a wall");}
                    var runtime=new ZoneRuntimeContext(session,null,mode,zone);coffee.Initialize(runtime);medical.Initialize(runtime);
                    coffee.Interact();Assert.That(coffee.CanInteract,Is.False);session.State.AdvanceWorldTime(coffee.PreparationSeconds+.01f);coffee.RefreshVisual();Assert.That(coffee.Ready,Is.True);Assert.That(coffee.visual.sprite,Is.EqualTo(coffee.frames[10]));
                    coffee.Interact();Assert.That(session.State.HasItem("coffee"),Is.True);Assert.That(coffee.Ready,Is.False);coffee.AdvanceAnimation(10);Assert.That(coffee.CanInteract,Is.True);Assert.That(coffee.visual.sprite,Is.EqualTo(coffee.frames[0]));
                    medical.Interact();Assert.That(medical.CanInteract,Is.False);medical.AdvanceAnimation(10);medical.Interact();Assert.That(medical.Used,Is.False,"Full health must preserve supplies");
                    session.State.LoseLife();session.State.LoseLife();medical.Interact();Assert.That(session.State.Lives,Is.EqualTo(5));Assert.That(medical.Used,Is.True);Assert.That(medical.visual.sprite,Is.EqualTo(medical.frames[14]));
                    session.RestoreState(JsonUtility.FromJson<GameState>(JsonUtility.ToJson(session.State)));medical.Initialize(runtime);Assert.That(medical.CanInteract,Is.False);Assert.That(medical.visual.sprite,Is.EqualTo(medical.frames[14]));
                }
            }
            finally{Object.DestroyImmediate(root);}
        }
        [Test] public void CoffeeIsRegisteredInThePersistentInventoryCatalog()
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity"))
            {
                var controller=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<NarrativeController>()).Single();
                var items=new UnityEditor.SerializedObject(controller).FindProperty("itemCatalog");
                Assert.That(Enumerable.Range(0,items.arraySize).Select(i=>items.GetArrayElementAtIndex(i).objectReferenceValue).OfType<ItemData>().Any(i=>i.id=="coffee"&&i.icon!=null&&i.consumable),Is.True);
            }
        }
    }
}
