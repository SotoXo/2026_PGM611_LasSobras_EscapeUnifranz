using System;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class BombArtSetup
    {
        public const string Source="Assets/_Project/Art/Levels/Piso_5_Aulas/Explosion/";
        const string Generated=Source+"Generado/";
        [Serializable]class Sheet{public Frame[] frames;}
        [Serializable]class Frame{public Cell frame;public int duration;}
        [Serializable]class Cell{public int x,y,w,h;}
        public static void Build()
        {
            Directory.CreateDirectory(Generated);AssetDatabase.Refresh();
            Import("bomba.png");Import("chatarra_con_bomba.png");Import("chatarra_destruida.png");Import("chatarra_original_32x28.png");
            var bombFrames=Load("bomba_sprites","Bomba",out var bombSeconds);
            var scrapFrames=Load("chatarra_explosion_sprites","Chatarra",out var scrapSeconds);
            var item=AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Data/Narrative/Items/crafted_bomb.asset");
            item.icon=AssetDatabase.LoadAssetAtPath<Sprite>(Source+"bomba.png");item.placeholderIcon=false;EditorUtility.SetDirty(item);
            var third=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z08_Piso3Aulas.unity");
            var wall=third.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<BombBreakableWall>()).Single();
            if(wall.chargeLabel!=null){Object.DestroyImmediate(wall.chargeLabel.gameObject);wall.chargeLabel=null;}
            if(wall.chargeVisual==null)wall.chargeVisual=Render(wall.transform,"Bomba_Real",wall.plantAnchor.position,bombFrames[0],"World",200);
            wall.chargeVisual.sprite=bombFrames[0];wall.chargeVisual.enabled=false;wall.chargeVisual.transform.position=wall.plantAnchor.position;
            wall.chargeFrames=bombFrames;wall.chargeSeconds=bombSeconds;
            EditorSceneManager.MarkSceneDirty(third);EditorSceneManager.SaveScene(third);
            var fifth=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z10_Piso5Aulas.unity");
            var barrier=fifth.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ScrapBombBarrier>()).Single();
            if(barrier.chargeLabel!=null){Object.DestroyImmediate(barrier.chargeLabel.gameObject);barrier.chargeLabel=null;}
            var scrap=barrier.scrapVisual;
            // The 64x64 frame contains the original 32x27 opaque scrap at (16,25),
            // leaving 12 pixels below it. Match its feet, not the canvas centre.
            var origin=scrap.transform.position-new Vector3(16f/32,12f/32,0);
            if(barrier.explosionVisual==null)barrier.explosionVisual=Render(barrier.transform,"Chatarra_Con_Bomba_Animada",origin,scrapFrames[0],"World",scrap.sortingOrder);
            var sequence=barrier.explosionVisual;sequence.name="Chatarra_Con_Bomba_Animada";sequence.transform.position=origin;sequence.transform.localScale=Vector3.one;
            sequence.sharedMaterial=scrap.sharedMaterial;sequence.sortingLayerID=scrap.sortingLayerID;sequence.sortingOrder=scrap.sortingOrder;sequence.sprite=scrapFrames[0];sequence.enabled=false;
            barrier.explosionFrames=scrapFrames;barrier.explosionSeconds=scrapSeconds;
            barrier.playsAttachedSequence=true;barrier.fuseSeconds=ScrapBombBarrier.DefaultFuseSeconds;barrier.blastRadius=2f;barrier.blastDamage=4;
            barrier.closedGeometry.transform.SetParent(barrier.transform,true);
            barrier.chargeLabel=BombMineSeparationSetup.ChargeLabel(barrier.transform,barrier.transform.position+Vector3.up*.45f);
            var interaction=new SerializedObject(barrier);interaction.FindProperty("priority").intValue=25;interaction.ApplyModifiedPropertiesWithoutUndo();
            if(barrier.destroyedVisual!=null)Object.DestroyImmediate(barrier.destroyedVisual.gameObject);
            barrier.destroyedVisual=Render(barrier.transform,"Chatarra_Destruida_Sin_Colision",scrap.transform.position,AssetDatabase.LoadAssetAtPath<Sprite>(Source+"chatarra_destruida.png"),"Decals",35);
            barrier.destroyedVisual.sharedMaterial=scrap.sharedMaterial;barrier.destroyedVisual.enabled=false;
            EditorSceneManager.MarkSceneDirty(fifth);EditorSceneManager.SaveScene(fifth);AssetDatabase.SaveAssets();
            Debug.Log("BOMB_ART_OK attachedFrames="+scrapFrames.Length+" blastAt="+barrier.fuseSeconds+" origin="+origin);
        }
        static Texture2D Import(string name)
        {
            string path=Source+name;var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=32;importer.spritePivot=Vector2.zero;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.BottomLeft;importer.SetTextureSettings(settings);
            importer.isReadable=true;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Point;importer.npotScale=TextureImporterNPOTScale.None;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Sprite[] Load(string name,string key,out float[] seconds)
        {
            var texture=Import(name+".png");var sheet=JsonUtility.FromJson<Sheet>(File.ReadAllText(Source+name+".json"));
            seconds=sheet.frames.Select(f=>Mathf.Max(.01f,f.duration/1000f)).ToArray();
            return sheet.frames.Select((f,i)=>Save(Sprite.Create(texture,new Rect(f.frame.x,texture.height-f.frame.y-f.frame.h,f.frame.w,f.frame.h),Vector2.zero,32),key+"_"+i+".asset")).ToArray();
        }
        static SpriteRenderer Render(Transform parent,string name,Vector3 position,Sprite sprite,string layer,int order)
        {
            var obj=new GameObject(name);obj.transform.SetParent(parent,false);obj.transform.position=position;
            var sr=obj.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sortingLayerName=layer;sr.sortingOrder=order;
            sr.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Levels/GroupWorldLit.mat");return sr;
        }
        static Sprite Save(Sprite sprite,string name)
        {
            var old=AssetDatabase.LoadAssetAtPath<Sprite>(Generated+name);
            if(old==null){AssetDatabase.CreateAsset(sprite,Generated+name);return sprite;}
            EditorUtility.CopySerialized(sprite,old);Object.DestroyImmediate(sprite);EditorUtility.SetDirty(old);return old;
        }
    }
}
