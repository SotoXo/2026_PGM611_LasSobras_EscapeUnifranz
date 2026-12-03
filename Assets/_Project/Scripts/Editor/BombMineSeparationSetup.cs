using System;
using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.UI;
using EscapeUNIFRANZ.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class BombMineSeparationSetup
    {
        public static void Build()
        {
            const string generated="Assets/_Project/Art/Shared/Generated/Misiones/";
            var mine=AssetDatabase.LoadAssetAtPath<ItemData>(generated+"crafted_mine.asset");
            mine.displayName="Mina";mine.description="Q: colocar en el suelo contra robots. Receta: "+GameState.MineRecipeText+". No destruye escombros.";mine.examineText=mine.description;EditorUtility.SetDirty(mine);
            const string bombPath="Assets/_Project/Data/Narrative/Items/crafted_bomb.asset";
            var bomb=AssetDatabase.LoadAssetAtPath<ItemData>(bombPath);
            if(bomb==null){bomb=ScriptableObject.CreateInstance<ItemData>();AssetDatabase.CreateAsset(bomb,bombPath);}
            bomb.id=GameState.BombItemId;bomb.displayName="Bomba";bomb.description="E junto a los escombros del piso 5: destruir el bloqueo. Receta: "+GameState.BombRecipeText+".";bomb.examineText=bomb.description;
            bomb.category=ItemCategory.Consumable;bomb.stackable=true;bomb.consumable=true;bomb.fallbackIcon="BOMBA";bomb.placeholderIcon=bomb.icon==null;EditorUtility.SetDirty(bomb);
            var kit=AssetDatabase.LoadAssetAtPath<ItemData>(generated+"electronics_box.asset");kit.description="Componente para fabricar minas o bombas. Cada objeto tiene su propia receta.";kit.examineText=kit.description;EditorUtility.SetDirty(kit);
            var bootstrap=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity");
            var narrative=bootstrap.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<NarrativeController>()).Single();
            var serialized=new SerializedObject(narrative);var catalog=serialized.FindProperty("itemCatalog");
            if(!Enumerable.Range(0,catalog.arraySize).Any(i=>catalog.GetArrayElementAtIndex(i).objectReferenceValue==bomb))
            {catalog.arraySize++;catalog.GetArrayElementAtIndex(catalog.arraySize-1).objectReferenceValue=bomb;serialized.ApplyModifiedPropertiesWithoutUndo();}
            EditorSceneManager.SaveScene(bootstrap);
            var third=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z08_Piso3Aulas.unity");
            var wall=third.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<BombBreakableWall>()).Single();
            if(wall.chargeVisual!=null){wall.chargeVisual.sprite=null;wall.chargeVisual.enabled=false;}
            wall.chargeLabel=ChargeLabel(wall.transform,wall.plantAnchor.position);EditorSceneManager.SaveScene(third);
            // The third-floor wall still needs a second demolition charge after the fifth-floor scrap.
            var fourth=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z09_Piso4Aulas.unity");
            var spareButtonBin=fourth.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<TrashBinInteractable>()).OrderByDescending(b=>b.transform.position.x).First();
            var prefab=PrefabUtility.GetOutermostPrefabInstanceRoot(spareButtonBin.gameObject);
            if(prefab!=null)PrefabUtility.UnpackPrefabInstance(prefab,PrefabUnpackMode.OutermostRoot,InteractionMode.AutomatedAction);
            spareButtonBin.hiddenItem=AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Data/Narrative/Items/bomb_button.asset");EditorUtility.SetDirty(spareButtonBin);EditorSceneManager.SaveScene(fourth);
            var fifth=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z10_Piso5Aulas.unity");
            var zone=fifth.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
            var layer=zone.transform.Find("GroupLevelArt/chatarra_puerta");
            var parts=layer.GetComponentsInChildren<SpriteRenderer>();
            var scrap=parts.Single(p=>p.sprite.rect.x==946&&p.sprite.rect.y==293);
            var geometry=zone.transform.Find("WorldCollision_ChatarraPuerta");if(geometry!=null)Object.DestroyImmediate(geometry.gameObject);
            geometry=new GameObject("WorldCollision_ChatarraPuerta").transform;geometry.SetParent(zone.transform,false);
            GameObject scrapGeometry=null;
            foreach(var part in parts)
            {
                var owner=new GameObject(part==scrap?"Escombros_Destructibles":"Puerta");owner.transform.SetParent(geometry,false);
                var rect=part.sprite.rect;var texture=part.sprite.texture;var pixels=texture.GetPixels32();var mask=new bool[1248,736];
                int height=rect.width>=30&&rect.height<=32?Mathf.CeilToInt(rect.height):Mathf.Max(2,Mathf.RoundToInt(rect.height*.4f));
                for(int y=(int)rect.y;y<rect.y+height;y++)for(int x=(int)rect.x;x<rect.xMax;x++)if(pixels[y*1248+x].a>128)mask[x,y]=true;
                Aula2MapBuilder.BuildColliders(owner.transform,mask);if(part==scrap)scrapGeometry=owner;
            }
            var previous=zone.GetComponentInChildren<ScrapBombBarrier>();if(previous!=null)Object.DestroyImmediate(previous.gameObject);
            var obj=new GameObject("Escombros_Piso5_Usar_Bomba");obj.transform.SetParent(zone.transform,false);obj.transform.position=scrap.bounds.center;
            var trigger=obj.AddComponent<BoxCollider2D>();trigger.isTrigger=true;trigger.size=(Vector2)scrap.bounds.size+Vector2.one*.35f;
            var barrier=obj.AddComponent<ScrapBombBarrier>();barrier.closedGeometry=scrapGeometry;barrier.scrapVisual=scrap;
            barrier.chargeLabel=ChargeLabel(obj.transform,obj.transform.position);
            var effect=new GameObject("Explosion_Bomba");effect.transform.SetParent(obj.transform,false);barrier.explosionVisual=effect.AddComponent<SpriteRenderer>();barrier.explosionVisual.sortingLayerName="Effects";barrier.explosionVisual.enabled=false;
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(generated+"CraftedMine.prefab").GetComponent<CraftedMine>();
            barrier.explosionFrames=source.frames.Skip(4).ToArray();barrier.explosionSeconds=source.durations.Skip(4).ToArray();
            Physics2D.SyncTransforms();EditorSceneManager.SaveScene(fifth);AssetDatabase.SaveAssets();Debug.Log("BOMB_MINE_SEPARATED bomb=crafted_bomb mine=crafted_mine floor5Scrap="+obj.transform.position);
            if(System.IO.File.Exists(BombArtSetup.Source+"chatarra_explosion_sprites.json"))BombArtSetup.Build();
        }
        internal static TMP_Text ChargeLabel(Transform parent,Vector3 position)
        {
            var old=parent.Find("Bomba_Colocada");if(old!=null)Object.DestroyImmediate(old.gameObject);
            var obj=new GameObject("Bomba_Colocada");obj.transform.SetParent(parent,false);obj.transform.position=position+Vector3.up*.35f;
            var text=obj.AddComponent<TextMeshPro>();text.text="BOMBA";text.font=PresentationTheme.PixelFont;text.fontSize=1.5f;text.alignment=TextAlignmentOptions.Center;text.color=new Color(1,.55f,.2f);text.rectTransform.sizeDelta=new Vector2(1.8f,.7f);text.GetComponent<MeshRenderer>().sortingLayerName="Effects";obj.SetActive(false);return text;
        }
    }
}
