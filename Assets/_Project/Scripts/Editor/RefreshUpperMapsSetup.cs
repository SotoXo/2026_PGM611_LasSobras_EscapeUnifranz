using System;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class RefreshUpperMapsSetup
    {
        [Serializable]class Sheet{public Frame[] frames;}
        [Serializable]class Frame{public Cell frame;public int duration;}
        [Serializable]class Cell{public int x,y,w,h;}
        static Texture2D Import(string path,float ppu=32)
        {var i=(TextureImporter)AssetImporter.GetAtPath(path);i.textureType=TextureImporterType.Sprite;i.spriteImportMode=SpriteImportMode.Single;i.spritePixelsPerUnit=ppu;i.isReadable=true;i.filterMode=FilterMode.Point;i.mipmapEnabled=false;i.textureCompression=TextureImporterCompression.Uncompressed;i.maxTextureSize=4096;i.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);}
        static Sprite SpriteAsset(Texture2D texture,Rect rect,string path,float ppu=32,Vector2? pivot=null)
        {var sprite=Sprite.Create(texture,rect,pivot??Vector2.zero,ppu);var old=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(old==null)AssetDatabase.CreateAsset(sprite,path);else{EditorUtility.CopySerialized(sprite,old);Object.DestroyImmediate(sprite);sprite=old;}return sprite;}
        static void Clear(bool[,] blocked,bool[,] walls,int x,int top,int width,int height)
        {for(int py=top;py<top+height;py++)for(int px=x;px<x+width;px++){blocked[px,735-py]=false;walls[px,735-py]=false;}}
        public static void Build()
        {
            foreach(int floor in new[]{4,5})RefreshFloor(floor);
            Turnstiles();AssetDatabase.SaveAssets();Debug.Log("UPPER_MAPS_AND_TURNSTILES_OK");
        }
        internal static void RefreshFloor(int floor, Texture2D visualObjects = null, Texture2D wallOverride = null, Texture2D collisionWallOverride = null)
        {
            string folder="Assets/_Project/Art/Levels/Piso_"+floor+"_Aulas/Mapa/";string generated=folder+"RefreshGenerated/";Directory.CreateDirectory(generated);AssetDatabase.Refresh();
            var ground=Import(folder+"piso.png");var walls=Import(folder+"muros.png");var objects=Import(folder+"objetos.png");
            if(floor==4 && visualObjects==null && File.Exists(folder+"TallerGenerado/ObjetosSinMaquinas.asset"))
                visualObjects=Floor4WorkshopSetup.RuntimeObjects(objects);
            if(ground.width!=1248||ground.height!=736||walls.width!=1248||walls.height!=736||objects.width!=1248||objects.height!=736)throw new InvalidOperationException("Dimensiones distintas en piso "+floor);
            // Keep the edited source intact; remove the painted cabin door only in the runtime copy.
            var wallPixels=(wallOverride!=null?wallOverride:walls).GetPixels32();for(int y=210;y<258;y++)for(int x=532;x<576;x++)wallPixels[y*1248+x]=Color.clear;
            var live=new Texture2D(1248,736,TextureFormat.RGBA32,false);live.SetPixels32(wallPixels);live.Apply();live.filterMode=FilterMode.Point;
            string livePath=generated+"MurosSinPuerta.asset";var existing=AssetDatabase.LoadAssetAtPath<Texture2D>(livePath);if(existing==null)AssetDatabase.CreateAsset(live,livePath);else{EditorUtility.CopySerialized(live,existing);Object.DestroyImmediate(live);live=existing;}
            var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z"+(floor+5).ToString("D2")+"_Piso"+floor+"Aulas.unity");var zone=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var art=zone.transform.Find("GroupLevelArt");
            foreach(Transform child in art.Cast<Transform>().ToArray())if(child.name=="Piso"||child.name.StartsWith("Muros_")||child.name.StartsWith("Objeto_"))Object.DestroyImmediate(child.gameObject);
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Levels/GroupWorldLit.mat");
            Action<string,Texture2D,Rect,string> draw=(name,texture,rect,layer)=>{var obj=new GameObject(name);obj.transform.SetParent(art,false);obj.transform.localPosition=new Vector2(rect.x,rect.y)/32;var sr=obj.AddComponent<SpriteRenderer>();sr.sprite=SpriteAsset(texture,rect,generated+name+".asset");sr.sharedMaterial=material;sr.sortingLayerName=layer;sr.sortingOrder=layer=="Ground"?0:WorldYSort2D.Order(rect.y/32);if(name.StartsWith("Objeto_")&&rect.height>=10)obj.AddComponent<WorldObjectOcclusion2D>();};
            draw("Piso",ground,new Rect(0,0,1248,736),"Ground");for(int y=0;y<736;y+=8)draw("Muros_"+y,live,new Rect(0,y,1248,8),"World");
            var furniture=Aula2MapBuilder.Furniture(objects);for(int i=0;i<furniture.Count;i++)draw("Objeto_"+i,visualObjects != null ? visualObjects : objects,furniture[i],"World");
            var f=ground.GetPixels32();var w=(collisionWallOverride!=null?collisionWallOverride:live).GetPixels32();var o=objects.GetPixels32();var blocked=new bool[1248,736];var wallMask=new bool[1248,736];
            for(int y=0;y<736;y++)for(int x=0;x<1248;x++){int i=y*1248+x;wallMask[x,y]=w[i].a>128;blocked[x,y]=wallMask[x,y]||f[i].a<128||(f[i].r==255&&f[i].g==255&&f[i].b==255);}
            foreach(var r in furniture){if(floor==4 && r.center.x>=980 && r.center.x<1172 && r.center.y>234 && r.center.y<508 && r.width<=20 && r.height<=16)continue;bool bench=r.width>r.height*1.7f&&r.width>=20;int h=bench?2:Mathf.Max(2,Mathf.RoundToInt(r.height*.4f));int bottom=bench?(int)r.yMax-h:(int)r.y;for(int y=bottom;y<bottom+h;y++)for(int x=(int)r.x;x<r.xMax;x++)if(o[y*1248+x].a>128)blocked[x,y]=true;}
            foreach(var p in new[]{new Vector2(298,286),new Vector2(442,286),new Vector2(566,286),new Vector2(706,286),new Vector2(309,328),new Vector2(916,501)})Clear(blocked,wallMask,(int)p.x-10,(int)p.y-5,20,12);
            foreach(var p in new[]{new Vector2(192,333),new Vector2(192,530),new Vector2(977,478),new Vector2(939,548),new Vector2(939,651)})Clear(blocked,wallMask,(int)p.x-5,(int)p.y-10,12,20);
            for(int y=210;y<258;y++)for(int x=532;x<576;x++){blocked[x,y]=false;wallMask[x,y]=false;}
            foreach(string name in new[]{"WorldCollision_Authored","WallShadows"}){var old=zone.transform.Find(name);if(old!=null)Object.DestroyImmediate(old.gameObject);}
            var collision=new GameObject("WorldCollision_Authored").transform;collision.SetParent(zone.transform,false);Aula2MapBuilder.BuildColliders(collision,blocked);
            var shadow=new GameObject("WallShadows").transform;shadow.SetParent(zone.transform,false);var outline=Aula2MapBuilder.BuildColliders(shadow,wallMask,true);outline.isTrigger=true;outline.excludeLayers=~0;
            var caster=shadow.gameObject.AddComponent<ShadowCaster2D>();caster.castingOption=ShadowCaster2D.ShadowCastingOptions.CastAndSelfShadow;caster.trimEdge=0;var data=new SerializedObject(caster);data.FindProperty("m_ShadowShape2DProvider").managedReferenceValue=new StaticWallShadowProvider();data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene);Debug.Log("REFRESHED_FLOOR_"+floor+" objects="+furniture.Count);
        }
        static void Turnstiles()
        {
            const string folder="Assets/_Project/Art/Levels/Piso_1_PlantaBaja/Torniquete/";const float ppu=610f/30f;
            var blocked=Import(folder+"bloqueado.png",ppu);var opened=Import(folder+"paso_libre.png",ppu);var sheet=Import(folder+"sprites.png",ppu);var data=JsonUtility.FromJson<Sheet>(File.ReadAllText(folder+"sprites.json"));var frames=data.frames.Select((f,i)=>SpriteAsset(sheet,new Rect(f.frame.x,sheet.height-f.frame.y-f.frame.h,f.frame.w,f.frame.h),folder+"Frame_"+i+".asset",ppu,Vector2.one*.5f)).ToArray();
            foreach(var name in new[]{"Z00_Entrada","Z01_Hall","Z02_ARCA"})
            {
                var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/"+name+".unity");var zone=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var gate=zone.GetComponentInChildren<KeyedPassage>(true);
                var point=gate.transform.position;
                foreach(var sr in zone.GetComponentsInChildren<SpriteRenderer>())if(sr.sprite!=null&&AssetDatabase.GetAssetPath(sr.sprite).Contains("Piso_1_PlantaBaja")&&sr.sprite.rect.width<40&&sr.sprite.rect.height<60&&Mathf.Abs(sr.bounds.center.x-point.x)<.5f&&Mathf.Abs(sr.bounds.center.y-point.y)<1.2f)sr.enabled=false;
                var child=gate.transform.Find("Torniquete_Visual");if(child==null){child=new GameObject("Torniquete_Visual").transform;child.SetParent(gate.transform,false);}var visual=child.GetComponent<SpriteRenderer>();if(visual==null)visual=child.gameObject.AddComponent<SpriteRenderer>();
                visual.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Levels/GroupWorldLit.mat");visual.sortingLayerName="World";visual.sortingOrder=WorldYSort2D.Order(point.y);
                gate.visual=visual;gate.lockedSprite=AssetDatabase.LoadAssetAtPath<Sprite>(folder+"bloqueado.png");gate.openSprite=AssetDatabase.LoadAssetAtPath<Sprite>(folder+"paso_libre.png");gate.openingFrames=frames;gate.frameSeconds=data.frames.Select(f=>Mathf.Max(.02f,f.duration/1000f)).ToArray();visual.sprite=gate.lockedSprite;EditorSceneManager.SaveScene(scene);
            }
        }
    }
}
