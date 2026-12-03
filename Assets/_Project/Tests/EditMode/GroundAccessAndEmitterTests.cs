using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Player;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class GroundAccessAndEmitterTests
    {
        [TestCase("Z00_Entrada")][TestCase("Z01_Hall")][TestCase("Z02_ARCA")]
        public void CollectingTheCredentialAllowsThePhysicalPlayerThroughBothLanes(string name)
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/"+name+".unity"))
            {
                var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
                var gate=zone.GetComponentInChildren<KeyedPassage>();var root=new GameObject("CredentialSession");
                try
                {
                    var session=root.AddComponent<GameSessionController>();session.StartNewGame();gate.Initialize(new ZoneRuntimeContext(session,null,null,zone));
                    Assert.That(gate.GetComponent<BoxCollider2D>().enabled,Is.True);
                    session.State.TryCollectPickup("test_credential","key");Physics2D.SyncTransforms();
                    Assert.That(gate.GetComponent<BoxCollider2D>().enabled,Is.False);
                    foreach(float lane in new[]{-.25f,.75f})
                    {
                        Vector2 start=(Vector2)gate.transform.position+new Vector2(-.55f,lane);
                        var hits=Physics2D.BoxCastAll(start,new Vector2(.38f,.38f),0,Vector2.right,1.1f).Where(h=>!h.collider.isTrigger).ToArray();
                        Assert.That(hits,Is.Empty,name+" lane="+lane+" "+string.Join(",",hits.Select(h=>h.collider.name+" at "+h.point)));
                    }
                    session.RestoreState(JsonUtility.FromJson<GameState>(JsonUtility.ToJson(session.State)));
                    Assert.That(gate.GetComponent<BoxCollider2D>().enabled,Is.False);
                    var machine=zone.GetComponentInChildren<VendingMachineInteractable>();Assert.That(machine.transform.position.x,Is.InRange(21.9f,23.5f));Assert.That(machine.transform.position.y,Is.EqualTo(6.35f).Within(.01f));
                }
                finally{Object.DestroyImmediate(root);}
            }
        }
        [Test]public void EveryAnimatedFlashlightFrameEmitsFromItsLens()
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity"))
            {
                var visual=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<PlayerVisualController>(true)).Single();
                var renderer=(SpriteRenderer)typeof(PlayerVisualController).GetField("spriteRenderer",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(visual);
                var vision=visual.GetComponent<PlayerVisionController>();Assert.That(visual.flashlightSprites.Length,Is.EqualTo(12));Assert.That(visual.flashlightSprites.All(s=>s!=null),Is.True);
                for(int i=0;i<12;i++)
                {
                    renderer.sprite=visual.flashlightSprites[i];Assert.That(visual.TryGetFlashlightTip(out var tip),Is.True);
                    Vector2 local=(visual.flashlightLensPixels[i]-renderer.sprite.pivot)/renderer.sprite.pixelsPerUnit;
                    Assert.That(Vector3.Distance(tip,renderer.transform.TransformPoint(local)),Is.LessThan(.0001f));
                    vision.ApplyLightConfiguration();var light=(Light2D)typeof(PlayerVisionController).GetField("forwardLight",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(vision);
                    Assert.That(Vector2.Distance(light.transform.position,tip),Is.LessThan(.0001f));
                }
            }
        }
    }
}
