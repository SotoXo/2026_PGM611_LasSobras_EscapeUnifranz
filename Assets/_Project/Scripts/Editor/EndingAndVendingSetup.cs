using System;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.UI;
using EscapeUNIFRANZ.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class EndingAndVendingSetup
    {
        public const string Art="Assets/_Project/Art/UI/Final_universidad/";
        public const string Generated=Art+"Generated/";
        public const string Machine="Assets/_Project/Art/Items/Generados/Express/GroundMachine.prefab";
        [Serializable]class Sheet{public Frame[] frames;}
        [Serializable]class Frame{public Cell frame;public int duration;}
        [Serializable]class Cell{public int x,y,w,h;}
        public static void Build()
        {
            Directory.CreateDirectory(Generated);AssetDatabase.Refresh();
            var importer=(TextureImporter)AssetImporter.GetAtPath(Art+"final_spritesheet.png");
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.npotScale=TextureImporterNPOTScale.None;
            importer.maxTextureSize=4096;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"final_spritesheet.png");var sheet=JsonUtility.FromJson<Sheet>(File.ReadAllText(Art+"final_frames.json"));
            var frames=sheet.frames.Select((f,i)=>Save(Sprite.Create(texture,new Rect(f.frame.x,texture.height-f.frame.y-f.frame.h,f.frame.w,f.frame.h),Vector2.one*.5f,100),"Frame_"+i+".asset")).ToArray();
            var bootstrap=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity");
            var session=bootstrap.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<GameSessionController>()).Single();
            var ending=session.GetComponent<EndingCinematic>()??session.gameObject.AddComponent<EndingCinematic>();ending.frames=frames;ending.durations=sheet.frames.Select(f=>f.duration/1000f).ToArray();
            var flow=bootstrap.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<GameFlowController>()).Single();var data=new SerializedObject(flow);data.FindProperty("endingCinematic").objectReferenceValue=ending;data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(bootstrap);EditorSceneManager.SaveScene(bootstrap);
            var prefab=PrefabUtility.LoadPrefabContents(Machine);
            try{foreach(var label in prefab.GetComponentsInChildren<TMP_Text>(true))Object.DestroyImmediate(label.gameObject);PrefabUtility.SaveAsPrefabAsset(prefab,Machine);}
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
            foreach(var name in new[]{"Z00_Entrada","Z01_Hall","Z02_ARCA"})
            {
                var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/"+name+".unity");var zone=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
                var machine=zone.GetComponentsInChildren<VendingMachineInteractable>().Single();data=new SerializedObject(machine);var body=(SpriteRenderer)data.FindProperty("body").objectReferenceValue;
                var bounds=VisibleBounds(body);Physics2D.SyncTransforms();
                var wall=Physics2D.RaycastAll(bounds.center,Vector2.right,3).Where(h=>!h.collider.isTrigger&&h.collider.name.Contains("WorldCollision")&&h.normal.x<-.5f).OrderBy(h=>h.distance).FirstOrDefault();
                if(wall.collider==null)throw new InvalidOperationException("No se encontró el muro de la expendedora en "+name);
                float delta=wall.point.x-.04f-bounds.max.x;if(delta<-.05f||delta>1.5f)throw new InvalidOperationException("Ajuste de expendedora inesperado: "+delta);
                machine.transform.position+=Vector3.right*delta;PrefabUtility.RecordPrefabInstancePropertyModifications(machine.transform);
                var goal=zone.GetComponentInChildren<FinalEscapeExit>();
                var floor=zone.transform.Find("GroupLevelArt").GetComponentsInChildren<SpriteRenderer>(true).Where(s=>s.sprite!=null&&(s.name.ToLowerInvariant().Contains("suelo")||s.name=="Piso")).OrderByDescending(s=>s.sprite.rect.width*s.sprite.rect.height).First();
                goal.transform.position=floor.transform.TransformPoint(new Vector3((62/610f*floor.sprite.rect.width-floor.sprite.pivot.x)/floor.sprite.pixelsPerUnit,((285-69.6f)/285f*floor.sprite.rect.height-floor.sprite.pivot.y)/floor.sprite.pixelsPerUnit,0));
                goal.area.size=new Vector2(1.3f,.8f);data=new SerializedObject(goal);data.FindProperty("priority").intValue=100;data.ApplyModifiedPropertiesWithoutUndo();
                Physics2D.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
                Debug.Log("ENDING_EXIT_READY "+name+" exit="+goal.transform.position+" vending="+machine.transform.position+" movedRight="+delta);
            }
            AssetDatabase.SaveAssets();Debug.Log("ENDING_AND_VENDING_OK frames="+frames.Length+" seconds="+ending.Duration);
        }
        public static Bounds VisibleBounds(SpriteRenderer visual)
        {
            var s=visual.sprite;var texture=s.texture;Texture2D temporary=null;
            if(!texture.isReadable)
            {
                string path=AssetDatabase.GetAssetPath(texture);if(!path.EndsWith(".png",StringComparison.OrdinalIgnoreCase))return visual.bounds;
                temporary=new Texture2D(2,2);temporary.LoadImage(File.ReadAllBytes(path));texture=temporary;
            }
            try
            {
            int minX=(int)s.rect.width,minY=(int)s.rect.height,maxX=-1,maxY=-1;
            for(int y=0;y<s.rect.height;y++)for(int x=0;x<s.rect.width;x++)if(texture.GetPixel((int)s.rect.x+x,(int)s.rect.y+y).a>.1f){minX=Math.Min(minX,x);minY=Math.Min(minY,y);maxX=Math.Max(maxX,x);maxY=Math.Max(maxY,y);}
            if(maxX<0)return visual.bounds;
            var min=visual.transform.TransformPoint((new Vector2(minX,minY)-s.pivot)/s.pixelsPerUnit);var max=visual.transform.TransformPoint((new Vector2(maxX+1,maxY+1)-s.pivot)/s.pixelsPerUnit);
            return new Bounds((min+max)*.5f,max-min);
            }
            finally{if(temporary!=null)Object.DestroyImmediate(temporary);}
        }
        static Sprite Save(Sprite sprite,string name)
        {var old=AssetDatabase.LoadAssetAtPath<Sprite>(Generated+name);if(old==null){AssetDatabase.CreateAsset(sprite,Generated+name);return sprite;}EditorUtility.CopySerialized(sprite,old);Object.DestroyImmediate(sprite);EditorUtility.SetDirty(old);return old;}
    }
}
