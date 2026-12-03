using System;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class ItemRevisionSetup
    {
        [Serializable] private class Sheet {public Frame[] frames;}
        [Serializable] private class Frame {public Area frame;public int duration;}
        [Serializable] private class Area {public int x,y,w,h;}
        private const string Generated="Assets/_Project/Art/Items/Generados/";
        static Sprite Import(string path)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=32;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        static Sprite Save(Sprite sprite,string name){string p=Generated+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Sprite>(p);if(old!=null){EditorUtility.CopySerialized(sprite,old);UnityEngine.Object.DestroyImmediate(sprite);return old;}AssetDatabase.CreateAsset(sprite,p);return sprite;}
        public static void Build()
        {
            Directory.CreateDirectory(Generated);AssetDatabase.Refresh();
            var battery=AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Data/Narrative/Items/battery.asset");battery.icon=Import("Assets/_Project/Art/Items/Baterias/Actual/bateria_AA.png");battery.examineText="Repuesto para la linterna: 3 minutos por carga. Se encuentra en basureros: una por basurero y dos por piso. También sirve para el panel y para fabricar minas.";EditorUtility.SetDirty(battery);
            var torch=AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Data/Narrative/Items/flashlight.asset");torch.examineText="La batería dura 3 minutos con la linterna encendida. Abre el inventario y pulsa RECARGAR para usar otro repuesto. Apagarla ahorra carga.";EditorUtility.SetDirty(torch);
            var key=AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Data/Narrative/Items/key.asset");key.icon=Import("Assets/_Project/Art/Items/Carnet_Acceso/carnet_simple.png");key.displayName="Carnet de acceso";key.description="Permite pasar por el torniquete de planta baja.";key.examineText="Carnet universitario. Llévalo contigo para habilitar el torniquete; no se consume.";EditorUtility.SetDirty(key);
            var first=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z07_Aula2.unity");var template=first.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<TrashBinInteractable>()).First();var prefab=PrefabUtility.SaveAsPrefabAsset(template.gameObject,Generated+"SupplyBin.prefab");
            string sheetPath="Assets/_Project/Art/Items/Computadoras/PC_Virus/monitor/sprites.png";Import(sheetPath);var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(sheetPath);var data=JsonUtility.FromJson<Sheet>(File.ReadAllText(Path.ChangeExtension(sheetPath,"json")));var frames=data.frames.Select((f,i)=>Save(Sprite.Create(texture,new Rect(f.frame.x,texture.height-f.frame.y-f.frame.h,f.frame.w,f.frame.h),Vector2.zero,32),"VirusPc_"+i)).ToArray();
            foreach(string path in Directory.GetFiles("Assets/_Project/Scenes/Zones","*.unity"))
            {
                var scene=EditorSceneManager.OpenScene(path);var zone=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).FirstOrDefault();if(zone==null)continue;
                foreach(var p in zone.GetComponentsInChildren<CraftSupplyPickup>(true))if(p.item!=null&&p.item.id=="battery")UnityEngine.Object.DestroyImmediate(p.gameObject);
                foreach(var p in zone.GetComponentsInChildren<ItemPickupInteractable>(true))
                {if(p.ItemId=="battery"){UnityEngine.Object.DestroyImmediate(p.gameObject);continue;}if(p.ItemId=="key"){p.item=key;foreach(var sr in p.GetComponentsInChildren<SpriteRenderer>())sr.sprite=key.icon;}}
                if(new[]{"entrada","hall","arca"}.Contains(zone.ZoneId)&&zone.GetComponentsInChildren<TrashBinInteractable>().Length==0)
                {
                    Vector2[] points={new Vector2(7.5f,5.43f),new Vector2(4.725f,5.18f)};
                    for(int i=0;i<2;i++){var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,zone.transform);obj.transform.position=points[i];obj.name="Basurero_Bateria_"+i;var so=new SerializedObject(obj.GetComponent<TrashBinInteractable>());so.FindProperty("binId").stringValue="ground_supply_bin_"+i;so.ApplyModifiedPropertiesWithoutUndo();}
                }
                if(zone.ZoneId=="aula2")
                {
                    var rooms=zone.GetComponentsInChildren<RoomLightingController>(true);
                    foreach(var sr in zone.GetComponentsInChildren<SpriteRenderer>().ToArray())
                    {
                        var sprite=sr.sprite;if(sprite==null||!AssetDatabase.GetAssetPath(sprite).Contains("NuevoMapa/Mueble_")||sprite.rect.width!=23||sprite.rect.height!=33)continue;
                        var rect=sprite.rect;sr.sprite=Save(Sprite.Create(sprite.texture,new Rect(rect.x,rect.y,23,12),Vector2.zero,32),"Chair_"+sr.GetInstanceID());
                        var obj=new GameObject("MonitorVirus_"+sr.name);obj.transform.SetParent(sr.transform,false);obj.transform.localPosition=new Vector3(0,12f/32,0);
                        var v=obj.AddComponent<SpriteRenderer>();v.sprite=frames[0];v.sharedMaterial=sr.sharedMaterial;v.sortingLayerID=sr.sortingLayerID;v.sortingOrder=sr.sortingOrder+1;
                        var pc=obj.AddComponent<OneShotVirusPc>();pc.visual=v;pc.frames=frames;pc.durations=data.frames.Select(f=>f.duration/1000f).ToArray();pc.eventId=zone.ZoneId+"/"+sr.name;
                        var point=(Vector2)obj.transform.position;var room=rooms.OrderBy(r=>(new Vector2(Mathf.Clamp(point.x,r.roomBounds.xMin,r.roomBounds.xMax),Mathf.Clamp(point.y,r.roomBounds.yMin,r.roomBounds.yMax))-point).sqrMagnitude).FirstOrDefault();pc.room=room!=null?room.roomBounds:new Rect(point-Vector2.one*2,Vector2.one*4);
                    }
                }
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();Debug.Log("ITEM_REVISION_OK");
        }
    }
}
