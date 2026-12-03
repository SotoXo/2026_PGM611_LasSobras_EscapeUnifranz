using System.Linq;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class Floor5FourthLayerTests
    {
        [Test]public void FourthLayerUsesTheAuthoredCanvasAndReplacesTheOldDecorationLayer()
        {
            var art=AssetDatabase.LoadAssetAtPath<FloorMapArt>("Assets/_Project/Art/Levels/Piso_5_Aulas/MapaDelPiso.asset");Assert.That(art.chatarraPuerta,Is.Not.Null);Assert.That(art.chatarraPuerta.width,Is.EqualTo(1248));Assert.That(art.chatarraPuerta.height,Is.EqualTo(736));Assert.That(art.decoration,Is.Null);
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z10_Piso5Aulas.unity"))
            {
                var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var layer=zone.transform.Find("GroupLevelArt/chatarra_puerta");Assert.That(layer,Is.Not.Null);Assert.That(layer.GetComponentsInChildren<SpriteRenderer>(),Is.Not.Empty);
                Assert.That(layer.GetComponentsInChildren<SpriteRenderer>().All(r=>r.sprite.texture==art.chatarraPuerta),Is.True);Assert.That(zone.transform.Find("Decoracion_Autor").gameObject.activeSelf,Is.False);
            }
        }
        [Test]public void ScrapDoesNotContainAnyCartSpawn()
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z10_Piso5Aulas.unity"))
            {
                Physics2D.SyncTransforms();var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
                foreach(var car in zone.GetComponentsInChildren<MiniAutoController>())
                {
                    var body=car.GetComponent<Rigidbody2D>();var collider=car.GetComponentsInChildren<Collider2D>().First(c=>!c.isTrigger&&c.attachedRigidbody==body);
                    Assert.That(Physics2D.OverlapBoxAll(collider.bounds.center,collider.bounds.size,0).Where(c=>!c.isTrigger&&!c.transform.IsChildOf(car.transform)),Is.Empty,car.name+" starts inside the new map geometry");
                }
            }
        }
    }
}
