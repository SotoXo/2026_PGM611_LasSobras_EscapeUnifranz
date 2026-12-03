using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Encounters;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class HackerRoomTests
    {
        [Test] public void OnlyAnExplosiveOpensTheWallAndTheEyeWaitsThreeSecondsAcrossSave()
        {
            var root=new GameObject("HackerSession");
            try
            {
                var session=root.AddComponent<GameSessionController>();session.StartNewGame();var mode=root.AddComponent<GameplayModeController>();mode.SetMode(GameplayMode.Explore);
                using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z08_Piso3Aulas.unity"))
                {
                    var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var wall=zone.GetComponentInChildren<BombBreakableWall>();
                    var context=new ZoneRuntimeContext(session,null,mode,zone);wall.Initialize(context);
                    session.State.AddItem("empty_can");Assert.That(wall.TryPlant(),Is.False);Assert.That(wall.IsOpen,Is.False);
                    session.State.AddItem(GameState.MineItemId);Assert.That(wall.TryPlant(),Is.False);Assert.That(session.State.HasItem(GameState.MineItemId),Is.True);
                    session.State.AddItem(GameState.BombItemId);session.State.AddItem(GameState.BombItemId);Assert.That(wall.TryPlant(),Is.True);Assert.That(wall.TryPlant(),Is.False);Assert.That(session.State.CarriedItems.Count(x=>x==GameState.BombItemId),Is.EqualTo(1));
                    Assert.That(PassageBlocked(),Is.True);
                    session.State.AdvanceWorldTime(wall.BlastAge-.01f);wall.RefreshVisuals();Assert.That(wall.IsOpen,Is.False);
                    session.State.AdvanceWorldTime(.02f);wall.RefreshVisuals();Assert.That(wall.IsOpen,Is.True);Assert.That(PassageBlocked(),Is.False);Assert.That(wall.EyeVisible,Is.False);
                    session.State.AdvanceWorldTime(2.98f);wall.RefreshVisuals();Assert.That(wall.EyeVisible,Is.False);
                    session.RestoreState(JsonUtility.FromJson<GameState>(JsonUtility.ToJson(session.State)));wall.Initialize(context);Assert.That(wall.IsOpen,Is.True);Assert.That(wall.EyeVisible,Is.False);
                    session.State.AdvanceWorldTime(.02f);wall.RefreshVisuals();Assert.That(wall.EyeVisible,Is.True);Assert.That(wall.eyeVisual.sprite,Is.EqualTo(wall.eyeFrames[0]));
                    session.State.AdvanceWorldTime(30);wall.RefreshVisuals();Assert.That(wall.eyeVisual.sprite,Is.EqualTo(wall.eyeFrames.Last()));
                    bool PassageBlocked(){Physics2D.SyncTransforms();return Physics2D.BoxCastAll(new Vector2(33.625f,10.5f),new Vector2(.38f,.38f),0,Vector2.up,1.7f).Any(h=>!h.collider.isTrigger);}
                }
            }
            finally{Object.DestroyImmediate(root);}
        }
        [Test] public void CrabsRescueBombAndRefillBinAreInTheLowerRoomWithClearSpawns()
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z08_Piso3Aulas.unity"))
            {
                Physics2D.SyncTransforms();var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var crabs=zone.GetComponentsInChildren<MechanicalCrabController>();Assert.That(crabs.Length,Is.EqualTo(2));
                var wall=zone.GetComponentInChildren<BombBreakableWall>();Assert.That(wall.wallFrames.Length,Is.EqualTo(20));Assert.That(wall.eyeFrames.Length,Is.EqualTo(24));
                foreach(var crab in crabs){Assert.That(crab.room.Contains(crab.transform.position),Is.True);Assert.That(crab.transform.position.y,Is.LessThan(11));var body=crab.GetComponent<Rigidbody2D>();var c=crab.GetComponent<BoxCollider2D>();Assert.That(Physics2D.OverlapBoxAll(c.bounds.center,c.bounds.size,0).Where(h=>!h.isTrigger&&h.attachedRigidbody!=body),Is.Empty,crab.name);
                    foreach(var corner in new[]{new Vector2(crab.room.xMin+.8f,crab.room.yMin+.8f),new Vector2(crab.room.xMax-.8f,crab.room.yMin+.8f),new Vector2(crab.room.xMax-.8f,crab.room.yMax-.8f),new Vector2(crab.room.xMin+.8f,crab.room.yMax-.8f)})
                        Assert.That(Physics2D.OverlapBoxAll(corner+c.offset,c.size,0).Where(h=>!h.isTrigger&&h.GetComponentInParent<MechanicalCrabController>()==null),Is.Empty,"Crab patrol corner: "+corner);
                }
                var rescue=zone.GetComponentsInChildren<UpperFloorActor>().Single(a=>a.role==UpperActorRole.Rescue);Assert.That(rescue.rescueTargets,Is.EquivalentTo(crabs));Assert.That(rescue.transform.position.y,Is.LessThan(11));
                Assert.That(zone.GetComponentsInChildren<TrashBinInteractable>().Single(b=>b.refillCans).transform.position.y,Is.LessThan(11));
                var kit=zone.GetComponentsInChildren<CraftSupplyPickup>().Single(p=>p.pickupId=="piso3_hacker_wall_kit");Assert.That(kit.item.id,Is.EqualTo("electronics_box"));Assert.That(kit.transform.position.y,Is.LessThan(11));
            }
        }
        [Test] public void ARealMineExplosionDoesNotBreakTheWall()
        {
            var root=new GameObject("WallMineSession");GameObject mineObject=null;
            try
            {
                var session=root.AddComponent<GameSessionController>();session.StartNewGame();
                using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z08_Piso3Aulas.unity"))
                {
                    var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var wall=zone.GetComponentInChildren<BombBreakableWall>();wall.Initialize(new ZoneRuntimeContext(session,null,null,zone));
                    mineObject=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Shared/Generated/Misiones/CraftedMine.prefab"),wall.plantAnchor.position+Vector3.down*.35f,Quaternion.identity);
                    var mine=mineObject.GetComponent<CraftedMine>();typeof(CraftedMine).GetField("age",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(mine,2f);Physics2D.SyncTransforms();
                    var crab=zone.GetComponentsInChildren<MechanicalCrabController>().First();crab.transform.position=wall.plantAnchor.position+Vector3.down*.5f;Physics2D.SyncTransforms();Assert.That(mine.TryDetonate(crab.GetComponent<BoxCollider2D>()),Is.True);Assert.That(wall.IsOpen,Is.False);Assert.That(wall.EyeVisible,Is.False);
                    session.State.AdvanceWorldTime(10);wall.RefreshVisuals();Assert.That(wall.IsOpen,Is.False);Assert.That(session.State.HackerBombPlanted,Is.False);
                }
            }
            finally{if(mineObject!=null)Object.DestroyImmediate(mineObject);Object.DestroyImmediate(root);}
        }
    }
}
