using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Player;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class ElevatorArrivalRegressionTests
    {
        [Test] public void SecondFloorIsTheComputerClassroom()
        {
            Assert.That(ElevatorAccess.Floors[1].Zone,Is.EqualTo("aula2"));
            using(var inspection=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z07_Aula2.unity"))
            {Assert.That(inspection.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<OneShotVirusPc>()).Count(),Is.EqualTo(36));}
        }
        [Test] public void OversizedSpriteDoesNotRejectAValidArrivalInTheCompactSecondFloorCabin()
        {
            using(var inspection=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z07_Aula2.unity"))
            {
                var actor=new GameObject("LiftArrivalPassenger");Texture2D texture=null;Sprite sprite=null;
                try
                {
                    actor.transform.position=new Vector3(100,100);var body=actor.AddComponent<Rigidbody2D>();body.gravityScale=0;
                    var hull=actor.AddComponent<CapsuleCollider2D>();hull.size=new Vector2(.38f,.22f);hull.offset=Vector2.up*.13f;
                    var visual=actor.AddComponent<PlayerVisualController>();var art=new GameObject("OversizedFrame");art.transform.SetParent(actor.transform,false);var renderer=art.AddComponent<SpriteRenderer>();
                    texture=new Texture2D(32,32);sprite=Sprite.Create(texture,new Rect(0,0,32,32),Vector2.one*.5f,16);renderer.sprite=sprite;
                    typeof(PlayerVisualController).GetField("spriteRenderer",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(visual,renderer);
                    var door=inspection.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ElevatorDoorAnimation>()).Single();Physics2D.SyncTransforms();
                    Assert.That(visual.VisualBounds.size.y,Is.GreaterThan(door.cabinBounds.height));
                    var arrival=door.ArrivalPivot(body);
                    Assert.That(door.FitsAt(body,arrival),Is.True,"Sprite margins and capsule offsets must not send the passenger back to planta baja.");
                    Assert.That(Vector2.Distance(arrival,door.requireBoardingMarker?door.cabinCenter:door.cabinBounds.center),Is.LessThan(.1f));
                }
                finally{Object.DestroyImmediate(actor);if(sprite!=null)Object.DestroyImmediate(sprite);if(texture!=null)Object.DestroyImmediate(texture);}
            }
        }
    }
}
