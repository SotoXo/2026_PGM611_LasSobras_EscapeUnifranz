using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class Floor5CraftingSuppliesSetup
    {
        public static void Build()
        {
            const string art="Assets/_Project/Art/Items/Boton_electronico/boton_electronico.png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(art);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.spritePixelsPerUnit=32;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.isReadable=true;importer.npotScale=TextureImporterNPOTScale.None;importer.SaveAndReimport();
            var button=AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Data/Narrative/Items/bomb_button.asset");
            button.icon=AssetDatabase.LoadAssetAtPath<Sprite>(art);button.placeholderIcon=false;EditorUtility.SetDirty(button);
            var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z10_Piso5Aulas.unity");
            var zone=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
            var kits=zone.GetComponentsInChildren<CraftSupplyPickup>().Where(p=>p.item.id=="electronics_box").OrderByDescending(p=>p.transform.position.x).ToArray();
            if(kits.Length==0)throw new System.InvalidOperationException("No hay kits de electrónica en el piso 5.");
            for(int i=1;i<kits.Length;i++)Object.DestroyImmediate(kits[i].gameObject);
            kits[0].name="Kit_Electronica_Piso5";
            var bins=zone.GetComponentsInChildren<TrashBinInteractable>().OrderByDescending(b=>b.transform.position.x).ToArray();
            for(int i=0;i<bins.Length;i++)
            {
                var prefab=PrefabUtility.GetOutermostPrefabInstanceRoot(bins[i].gameObject);
                if(prefab!=null)PrefabUtility.UnpackPrefabInstance(prefab,PrefabUnpackMode.OutermostRoot,InteractionMode.AutomatedAction);
                bins[i].hiddenItem=i==0?button:null;EditorUtility.SetDirty(bins[i]);
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("FLOOR5_CRAFT_SUPPLIES_OK kit="+kits[0].transform.position+" buttonBin="+bins[0].transform.position);
        }
    }
}
