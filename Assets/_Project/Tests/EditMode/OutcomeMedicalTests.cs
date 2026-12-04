using System.Linq;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.UI;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class OutcomeMedicalTests
    {
        [Test]public void OutcomeScreensUseAuthoredArtworkAndThreeStateButtonsWithNavigation()
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity"))
            {
                var view=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<GameFlowView>(true)).Single();var fields=new SerializedObject(view);
                foreach(var pair in new[]{new[]{"defeatRoot","retryButton","defeatMenuButton","perdiste"},new[]{"victoryRoot","victoryCreditsButton","victoryMenuButton","victoria"}})
                {
                    var screen=(GameObject)fields.FindProperty(pair[0]).objectReferenceValue;var layout=screen.GetComponent<OutcomeScreenArtwork>();Assert.That(layout,Is.Not.Null);
                    var image=layout.artwork.GetComponent<Image>();Assert.That(AssetDatabase.GetAssetPath(image.sprite),Is.EqualTo(OutcomeAndMedicalSetup.Art+pair[3]+".png"));Assert.That(image.sprite.texture.filterMode,Is.EqualTo(FilterMode.Point));Assert.That(screen.GetComponent<Image>().color,Is.EqualTo(Color.black));
                    var buttons=pair.Skip(1).Take(2).Select(p=>(Button)fields.FindProperty(p).objectReferenceValue).ToArray();
                    foreach(var button in buttons)
                    {Assert.That(button.transform.parent,Is.EqualTo(layout.artwork));Assert.That(((RectTransform)button.transform).sizeDelta,Is.EqualTo(new Vector2(208,38)));Assert.That(button.transition,Is.EqualTo(Selectable.Transition.SpriteSwap));Assert.That(button.image.sprite,Is.Not.Null);Assert.That(button.spriteState.highlightedSprite,Is.Not.Null);Assert.That(button.spriteState.pressedSprite,Is.Not.Null);Assert.That(button.targetGraphic,Is.SameAs(button.image));}
                    Assert.That(buttons[0].navigation.selectOnRight,Is.SameAs(buttons[1]));Assert.That(buttons[1].navigation.selectOnLeft,Is.SameAs(buttons[0]));
                }
            }
        }
        [TestCase("Z00_Entrada")][TestCase("Z01_Hall")][TestCase("Z02_ARCA")][TestCase("Z09_Piso4Aulas")][TestCase("Z10_Piso5Aulas")]
        public void CabinetIsReadableInFrontOfWallAndDoesNotBlockPlayer(string name)
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/"+name+".unity"))
            {
                var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var cabinet=zone.GetComponentsInChildren<MedicalCabinetInteractable>().Single();var visual=cabinet.visual;
                Assert.That(visual.transform.localScale.x,Is.EqualTo(.6f));Assert.That(visual.transform.localPosition.y,Is.EqualTo(.3f));
                Assert.That(OutcomeAndMedicalSetup.PaintedWallAt(zone,(Vector2)cabinet.transform.position+Vector2.up*.285f),Is.True,"A furniture collider is not a wall mounting surface");
                foreach(var wall in zone.transform.Find("GroupLevelArt").GetComponentsInChildren<SpriteRenderer>().Where(w=>(w.name.StartsWith("Muro")||w.name.StartsWith("Wall_"))&&w.sortingLayerID==visual.sortingLayerID&&w.bounds.Intersects(visual.bounds)))Assert.That(visual.sortingOrder,Is.GreaterThan(wall.sortingOrder));
                Physics2D.SyncTransforms();Assert.That(Physics2D.OverlapBoxAll(cabinet.transform.position+Vector3.down*.3f,new Vector2(.38f,.38f),0).Any(c=>!c.isTrigger),Is.False);
            }
        }
    }
}
