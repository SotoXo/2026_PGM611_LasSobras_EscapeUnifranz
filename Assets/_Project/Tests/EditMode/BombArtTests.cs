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
    public sealed class BombArtTests
    {
        [Test] public void InventoryUsesTheProvidedEightPixelBombAndTheWallUsesItsAnimation()
        {
            var item=AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Data/Narrative/Items/crafted_bomb.asset");
            Assert.That(AssetDatabase.GetAssetPath(item.icon),Is.EqualTo(BombArtSetup.Source+"bomba.png"));Assert.That(item.placeholderIcon,Is.False);Assert.That(item.icon.rect.size,Is.EqualTo(new Vector2(8,8)));
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z08_Piso3Aulas.unity"))
            {
                var wall=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<BombBreakableWall>()).Single();
                Assert.That(wall.chargeFrames.Length,Is.EqualTo(4));Assert.That(wall.chargeSeconds,Is.EqualTo(new[]{.35f,.18f,.35f,.18f}));Assert.That(wall.chargeVisual,Is.Not.Null);Assert.That(wall.chargeLabel,Is.Null);
            }
        }
        [Test] public void AttachedBombSequenceKeepsTheScrapPositionAndTheAuthoredTiming()
        {
            var root=new GameObject("AuthoredBombSession");
            try
            {
                var session=root.AddComponent<GameSessionController>();session.StartNewGame();
                using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z10_Piso5Aulas.unity"))
                {
                    var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var barrier=zone.GetComponentInChildren<ScrapBombBarrier>();
                    var context=new ZoneRuntimeContext(session,null,null,zone);barrier.Initialize(context);
                    Assert.That(barrier.playsAttachedSequence,Is.True);Assert.That(barrier.explosionFrames.Length,Is.EqualTo(20));Assert.That(barrier.fuseSeconds,Is.EqualTo(5f));Assert.That(barrier.chargeLabel,Is.Not.Null);
                    Assert.That(barrier.explosionVisual.transform.position+new Vector3(.5f,.375f,0),Is.EqualTo(barrier.scrapVisual.transform.position));
                    Assert.That(barrier.scrapVisual.enabled,Is.True);Assert.That(barrier.explosionVisual.enabled,Is.False);
                    session.State.AddItem(GameState.BombItemId);Assert.That(barrier.TryPlant(),Is.True);Assert.That(barrier.scrapVisual.enabled,Is.False);Assert.That(barrier.explosionVisual.enabled,Is.True);Assert.That(barrier.explosionVisual.sprite,Is.EqualTo(barrier.explosionFrames[0]));
                    session.State.AdvanceWorldTime(.61f);barrier.RefreshVisuals();Assert.That(barrier.explosionVisual.sprite,Is.EqualTo(barrier.explosionFrames[1]));Assert.That(barrier.closedGeometry.activeSelf,Is.True);
                    session.RestoreState(JsonUtility.FromJson<GameState>(JsonUtility.ToJson(session.State)));barrier.Initialize(context);Assert.That(barrier.explosionVisual.sprite,Is.EqualTo(barrier.explosionFrames[1]));
                    session.State.AdvanceWorldTime(.54f);barrier.RefreshVisuals();Assert.That(barrier.IsOpen,Is.False);Assert.That(barrier.closedGeometry.activeSelf,Is.True);
                    session.State.AdvanceWorldTime(barrier.fuseSeconds-1.14f);barrier.RefreshVisuals();Assert.That(barrier.IsOpen,Is.True);Assert.That(barrier.explosionVisual.sprite,Is.EqualTo(barrier.explosionFrames[4]));Assert.That(barrier.closedGeometry.activeSelf,Is.False);
                    session.State.AdvanceWorldTime(barrier.explosionSeconds.Sum());barrier.RefreshVisuals();Assert.That(barrier.explosionVisual.enabled,Is.False);Assert.That(barrier.destroyedVisual.enabled,Is.True);Assert.That(barrier.destroyedVisual.GetComponents<Collider2D>(),Is.Empty);
                    session.RestoreState(JsonUtility.FromJson<GameState>(JsonUtility.ToJson(session.State)));barrier.Initialize(context);Assert.That(barrier.destroyedVisual.enabled,Is.True);Assert.That(barrier.scrapVisual.enabled,Is.False);Assert.That(barrier.explosionVisual.enabled,Is.False);
                }
            }
            finally{Object.DestroyImmediate(root);}
        }
    }
}
