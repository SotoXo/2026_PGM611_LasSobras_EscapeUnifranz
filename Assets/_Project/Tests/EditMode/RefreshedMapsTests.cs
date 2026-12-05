using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class RefreshedMapsTests
    {
        [TestCase(4)][TestCase(5)]public void NewObjectsAreDrawnFromTheirOwnEditedTexture(int floor)
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z"+(floor+5).ToString("D2")+"_Piso"+floor+"Aulas.unity"))
            {
                string folder="Assets/_Project/Art/Levels/Piso_"+floor+"_Aulas/Mapa/";var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"objetos.png");var runtime=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"AscensorIntegrado/ObjetosActualizados.asset");var furniture=(System.Collections.ICollection)typeof(Aula2MapBuilder).GetMethod("Furniture",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,new object[]{runtime});
                var art=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single().transform.Find("GroupLevelArt");var renderers=art.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.name.StartsWith("Objeto_")).ToArray();Assert.That(renderers.Length,Is.EqualTo(furniture.Count));
                var renderedTexture=runtime;
                foreach(var sr in renderers)Assert.That(sr.sprite.texture,Is.EqualTo(renderedTexture));
                var source=texture.GetPixels32();var live=runtime.GetPixels32();int visible=0;
                for(int i=0;i<live.Length;i++)if(live[i].a>128){visible++;Assert.That(live[i],Is.EqualTo(source[i]),"Static artwork must match the edited PNG");}
                Assert.That(visible,Is.GreaterThan(10000));
            }
        }
        [TestCase("Z00_Entrada")][TestCase("Z01_Hall")][TestCase("Z02_ARCA")]
        public void NewTurnstileChangesStateWithTheAccessCard(string sceneName)
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/"+sceneName+".unity"))
            {
                var root=new GameObject("TurnstileTestSession");
                try
                {
                    var session=root.AddComponent<GameSessionController>();session.StartNewGame();var zone=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var gate=zone.GetComponentInChildren<KeyedPassage>();gate.Initialize(new ZoneRuntimeContext(session,null,null,zone));
                    Assert.That(gate.visual,Is.Not.Null);Assert.That(gate.openingFrames.Length,Is.EqualTo(24));Assert.That(gate.GetComponent<BoxCollider2D>().enabled,Is.True);Assert.That(gate.visual.sprite,Is.EqualTo(gate.lockedSprite));
                    session.State.AddItem("key");Assert.That(gate.GetComponent<BoxCollider2D>().enabled,Is.False);
                    gate.Initialize(new ZoneRuntimeContext(session,null,null,zone));Assert.That(gate.visual.sprite,Is.EqualTo(gate.openSprite));
                }
                finally{Object.DestroyImmediate(root);}
            }
        }
    }
}
