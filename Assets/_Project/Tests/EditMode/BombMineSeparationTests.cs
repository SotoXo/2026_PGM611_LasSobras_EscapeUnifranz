using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class BombMineSeparationTests
    {
        [Test] public void TwoRecipesProduceDistinctItemsAndSurviveSaving()
        {
            var state=new GameState();for(int i=0;i<3;i++)state.AddItem("battery");for(int i=0;i<2;i++)state.AddItem("electronics_box");state.AddItem(GameState.BombButtonItemId);
            Assert.That(state.TryCraftMine(),Is.True);Assert.That(state.HasItem(GameState.BombItemId),Is.False);Assert.That(state.HasItem(GameState.BombButtonItemId),Is.True);
            Assert.That(state.TryCraftBomb(),Is.True);Assert.That(state.BombBatteryCount,Is.Zero);Assert.That(state.BombElectronicsCount,Is.Zero);
            state=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(state));Assert.That(state.CarriedItems,Is.EquivalentTo(new[]{GameState.MineItemId,GameState.BombItemId}));
            Assert.That(state.TryPlantDemolitionBomb("piso5_chatarra"),Is.True);Assert.That(state.HasItem(GameState.BombItemId),Is.False);Assert.That(state.HasItem(GameState.MineItemId),Is.True);Assert.That(state.TryPlantDemolitionBomb("piso5_chatarra"),Is.False);
        }
        [Test] public void MineCannotReplaceDemolitionBombOrLoseItselfOnAttempt()
        {
            var state=new GameState();state.AddItem(GameState.MineItemId);
            Assert.That(state.TryPlantDemolitionBomb("piso5_chatarra"),Is.False);Assert.That(state.TryPlantHackerBomb(),Is.False);Assert.That(state.CarriedItems,Is.EqualTo(new[]{GameState.MineItemId}));
        }
        [Test] public void FifthFloorBombClearsOnlyScrapAndRemainsOpenAfterReload()
        {
            var root=new GameObject("DemolitionSession");
            try
            {
                var session=root.AddComponent<GameSessionController>();session.StartNewGame();
                using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z10_Piso5Aulas.unity"))
                {
                    var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
                    var barrier=zone.GetComponentsInChildren<ScrapBombBarrier>().Single();var context=new ZoneRuntimeContext(session,null,null,zone);barrier.Initialize(context);
                    var door=zone.transform.Find("WorldCollision_ChatarraPuerta/Puerta");Assert.That(door,Is.Not.Null);
                    session.State.AddItem(GameState.MineItemId);Assert.That(barrier.TryPlant(),Is.False);Assert.That(barrier.closedGeometry.activeSelf,Is.True);
                    var source=barrier.closedGeometry.GetComponentInChildren<PolygonCollider2D>();var path=source.GetPath(0);Vector2 point=source.transform.TransformPoint(path.Aggregate(Vector2.zero,(a,b)=>a+b)/path.Length);
                    bool ScrapBlocks(){Physics2D.SyncTransforms();return Physics2D.OverlapPointAll(point).Any(c=>!c.isTrigger&&c.transform.IsChildOf(barrier.closedGeometry.transform));}
                    Assert.That(ScrapBlocks(),Is.True);session.State.AddItem(GameState.BombItemId);Assert.That(barrier.TryPlant(),Is.True);Assert.That(session.State.HasItem(GameState.MineItemId),Is.True);
                    session.State.AdvanceWorldTime(barrier.fuseSeconds-.01f);barrier.RefreshVisuals();Assert.That(barrier.IsOpen,Is.False);
                    session.RestoreState(JsonUtility.FromJson<GameState>(JsonUtility.ToJson(session.State)));barrier.Initialize(context);
                    session.State.AdvanceWorldTime(.02f);barrier.RefreshVisuals();Assert.That(barrier.IsOpen,Is.True);Assert.That(barrier.scrapVisual.enabled,Is.False);Assert.That(ScrapBlocks(),Is.False);Assert.That(door.gameObject.activeSelf,Is.True);
                    Assert.That(Physics2D.BoxCastAll(new Vector2(30.0625f,8.8f)+Vector2.up*.13f,new Vector2(.38f,.38f),0,Vector2.up,1.5f)
                        .Where(h=>!h.collider.isTrigger&&h.collider.GetComponentInParent<EscapeUNIFRANZ.Hazards.MiniAutoController>()==null),Is.Empty,"The player must pass through the cleared scrap.");
                    session.State.AdvanceWorldTime(20);session.RestoreState(JsonUtility.FromJson<GameState>(JsonUtility.ToJson(session.State)));barrier.Initialize(context);Assert.That(barrier.IsOpen,Is.True);Assert.That(barrier.explosionVisual.enabled,Is.False);Assert.That(barrier.TryPlant(),Is.False);
                }
            }
            finally{Object.DestroyImmediate(root);}
        }
        [Test] public void CatalogHasSeparateBombAndMineWithoutReusingTheMineIconForTheBomb()
        {
            var mine=AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Art/Shared/Generated/Misiones/crafted_mine.asset");
            var bomb=AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Data/Narrative/Items/crafted_bomb.asset");
            Assert.That(mine.displayName,Is.EqualTo("Mina"));Assert.That(bomb.id,Is.EqualTo(GameState.BombItemId));Assert.That(bomb.displayName,Is.EqualTo("Bomba"));Assert.That(bomb.icon==null||bomb.icon!=mine.icon,Is.True);
        }
        [Test] public void FourthFloorHasASpareButtonForTheSeparateThirdFloorBomb()
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z09_Piso4Aulas.unity"))
            {
                var bins=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<TrashBinInteractable>()).ToArray();
                Assert.That(bins.Count(b=>b.hiddenItem!=null&&b.hiddenItem.id==GameState.BombButtonItemId),Is.EqualTo(1));
            }
        }
    }
}
