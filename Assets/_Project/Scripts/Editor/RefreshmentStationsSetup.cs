using System;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Map;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class RefreshmentStationsSetup
    {
        const string Items="Assets/_Project/Art/Items/";
        [Serializable] class Sheet { public Frame[] frames; }
        [Serializable] class Frame { public Cell frame; public int duration; }
        [Serializable] class Cell { public int x,y,w,h; }
        sealed class Sequence { public Sprite[] frames; public float[] seconds; }
        public static void Build()
        {
            var coffee=Load("Cafetera","cafetera_sprites");var medicine=Load("Botiquin","botiquin_sprites");
            var iconTexture=Import(Items+"Cafetera/taza_cafe.png");
            var icon=SaveSprite(iconTexture,new Rect(0,0,10,10),Vector2.one*.5f,Items+"Cafetera/Generated/Taza.asset",16);
            const string itemPath="Assets/_Project/Data/Narrative/Items/coffee.asset";
            var item=AssetDatabase.LoadAssetAtPath<ItemData>(itemPath);
            if(item==null){item=ScriptableObject.CreateInstance<ItemData>();AssetDatabase.CreateAsset(item,itemPath);}
            item.id="coffee";item.displayName="Café";item.description="Recupera una vida al beberlo desde el inventario. No se consume si tienes la salud completa.";
            item.examineText="Una taza de café recién servido. En el inventario, pulsa BEBER (+1 VIDA).";
            item.icon=icon;item.category=ItemCategory.Consumable;item.consumable=true;item.stackable=true;EditorUtility.SetDirty(item);
            var bootstrap=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity");
            var narrative=bootstrap.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<NarrativeController>()).Single();
            var data=new SerializedObject(narrative);var catalog=data.FindProperty("itemCatalog");
            if(!Enumerable.Range(0,catalog.arraySize).Any(i=>catalog.GetArrayElementAtIndex(i).objectReferenceValue==item))
            {catalog.arraySize++;catalog.GetArrayElementAtIndex(catalog.arraySize-1).objectReferenceValue=item;data.ApplyModifiedPropertiesWithoutUndo();}
            EditorSceneManager.SaveScene(bootstrap);
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Levels/GroupWorldLit.mat");
            foreach(int floor in new[]{4,5})
            {
                var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z"+(floor+5).ToString("D2")+"_Piso"+floor+"Aulas.unity");
                var zone=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
                var previous=zone.transform.Find("Cafe_Y_Botiquin");if(previous!=null)Object.DestroyImmediate(previous.gameObject);
                var root=new GameObject("Cafe_Y_Botiquin").transform;root.SetParent(zone.transform,false);
                var coffeeSpot=FindWallSpot(19f,zone,null);
                var machine=new GameObject("Cafetera_Piso_"+floor);machine.transform.SetParent(root,false);machine.transform.position=coffeeSpot.position;
                var visual=Render(machine.transform,"Cafetera",coffee.frames[0],material,coffeeSpot.position.y);
                var baseObject=new GameObject("Base");baseObject.transform.SetParent(machine.transform,false);
                var box=baseObject.AddComponent<BoxCollider2D>();box.size=new Vector2(.5f,.22f);box.offset=new Vector2(0,.11f);
                var trigger=machine.AddComponent<BoxCollider2D>();trigger.isTrigger=true;trigger.size=new Vector2(1.2f,1);
                var component=machine.AddComponent<CoffeeMachineInteractable>();component.stationId="piso"+floor+"_coffee";component.coffee=item;component.visual=visual;component.frames=coffee.frames;component.durations=coffee.seconds;
                Marker(machine,component.stationId,"Cafetera");
                Physics2D.SyncTransforms();
                var medSpot=FindWallSpot(21f,zone,machine.transform);
                var cabinet=new GameObject("Botiquin_Piso_"+floor);cabinet.transform.SetParent(root,false);cabinet.transform.position=medSpot.position;
                var medVisual=Render(cabinet.transform,"Armario",medicine.frames[0],material,medSpot.wallY);medVisual.transform.localPosition=Vector2.up*(medSpot.wallY-medSpot.position.y);
                var medTrigger=cabinet.AddComponent<BoxCollider2D>();medTrigger.isTrigger=true;medTrigger.size=new Vector2(.9f,.8f);
                var med=cabinet.AddComponent<MedicalCabinetInteractable>();med.cabinetId="piso"+floor+"_medical";med.visual=medVisual;med.frames=medicine.frames;med.durations=medicine.seconds;
                Marker(cabinet,med.cabinetId,"Botiquín");
                EditorSceneManager.SaveScene(scene);
                Debug.Log("REFRESHMENT_PLACED floor="+floor+" coffee="+coffeeSpot.position+" medical="+medSpot.position+" wall="+medSpot.wallY);
            }
            AssetDatabase.SaveAssets();Debug.Log("REFRESHMENT_STATIONS_OK floor4=1+1 floor5=1+1 coffeeHeals=1 medkit=5");
        }
        static (Vector2 position,float wallY) FindWallSpot(float desiredX,ZoneContext zone,Transform other)
        {
            Physics2D.SyncTransforms();Vector2 best=Vector2.zero;float bestWall=0,score=float.MaxValue;
            for(float x=desiredX-2;x<=desiredX+2;x+=.125f)
            {
                float distance=Mathf.Abs(x-desiredX);if(distance>=score)continue;
                var wall=Physics2D.RaycastAll(new Vector2(x,13),Vector2.up,2,~0)
                    .Where(h=>h.collider.name=="WallShadows"&&h.normal.y<-.5f).OrderBy(h=>h.distance).FirstOrDefault();
                if(wall.collider==null)continue;
                var p=new Vector2(x,wall.point.y-.245f);
                if(other!=null&&Vector2.Distance(p,other.position)<1.5f)continue;
                var front=Physics2D.OverlapBoxAll(p+Vector2.down*.27f,new Vector2(.38f,.38f),0);
                var body=Physics2D.OverlapBoxAll(p+Vector2.up*.11f,new Vector2(.5f,.22f),0);
                if(front.Concat(body).Any(c=>!c.isTrigger))continue;
                best=p;bestWall=wall.point.y;score=distance;
            }
            if(score==float.MaxValue)throw new InvalidOperationException("No se encontró un tramo de muro accesible junto a "+desiredX);
            return(best,bestWall);
        }
        static void Marker(GameObject owner,string id,string label)
        {
            var marker=owner.AddComponent<MinimapTrackable2D>();marker.displayName=label;marker.pointKind=KnownPointKind.Item;
            var data=new SerializedObject(marker);data.FindProperty("markerId").stringValue=id;data.ApplyModifiedPropertiesWithoutUndo();
        }
        static SpriteRenderer Render(Transform parent,string name,Sprite sprite,Material material,float sortY)
        {var obj=new GameObject(name);obj.transform.SetParent(parent,false);var sr=obj.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=material;sr.sortingLayerName="World";sr.sortingOrder=WorldYSort2D.Order(sortY)+1;return sr;}
        static Sequence Load(string folder,string name)
        {
            string root=Items+folder+"/";Directory.CreateDirectory(root+"Generated");AssetDatabase.Refresh();
            var texture=Import(root+name+".png");var data=JsonUtility.FromJson<Sheet>(File.ReadAllText(root+name+".json"));
            var first=data.frames[0].frame;var pixels=texture.GetPixels32();int bottom=63;
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)if(pixels[(texture.height-first.y-64+y)*texture.width+first.x+x].a>128)bottom=Mathf.Min(bottom,y);
            Vector2 pivot=new Vector2(.5f,bottom/64f);
            return new Sequence{frames=data.frames.Select((f,i)=>SaveSprite(texture,new Rect(f.frame.x,texture.height-f.frame.y-f.frame.h,f.frame.w,f.frame.h),pivot,root+"Generated/Frame_"+i+".asset")).ToArray(),seconds=data.frames.Select(f=>f.duration/1000f).ToArray()};
        }
        static Texture2D Import(string path)
        {var importer=(TextureImporter)AssetImporter.GetAtPath(path);if(importer==null)throw new InvalidOperationException(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.isReadable=true;importer.spritePixelsPerUnit=64;importer.npotScale=TextureImporterNPOTScale.None;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);}
        static Sprite SaveSprite(Texture2D texture,Rect rect,Vector2 pivot,string path,float ppu=64)
        {var sprite=Sprite.Create(texture,rect,pivot,ppu);sprite.name=Path.GetFileNameWithoutExtension(path);var old=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(old==null)AssetDatabase.CreateAsset(sprite,path);else{EditorUtility.CopySerialized(sprite,old);Object.DestroyImmediate(sprite);sprite=old;EditorUtility.SetDirty(old);}return sprite;}
    }
}
