using System;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.Narrative;
using UnityEditor;
using UnityEngine;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class FrancisEncounterSetup
    {
        const string Source="Assets/_Project/Art/Items/Burbuja_dialogo_animada/320x64/";
        const string Generated="Assets/_Project/Art/Items/Burbuja_dialogo_animada/Integracion/";
        [Serializable] class Frames {public Frame[] frames;}
        [Serializable] class Frame {public Rectangle frame;public int duration;}
        [Serializable] class Rectangle {public int x,y,w,h;}
        public static void Build()
        {
            Directory.CreateDirectory(Generated);Directory.CreateDirectory("Assets/Resources/Presentation");AssetDatabase.Refresh();
            string path="Assets/Resources/Presentation/FrancisEncounter.asset";
            var data=AssetDatabase.LoadAssetAtPath<FrancisEncounterData>(path);
            if(data==null){data=ScriptableObject.CreateInstance<FrancisEncounterData>();AssetDatabase.CreateAsset(data,path);}
            data.appear=Load("aparicion",out data.appearSeconds);data.disappear=Load("desaparicion",out data.disappearSeconds);EditorUtility.SetDirty(data);
            var shader=Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");if(shader==null)throw new InvalidOperationException("Missing URP sprite unlit shader");
            string matPath="Assets/Resources/Presentation/FrancisScreensUnlit.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if(mat==null){mat=new Material(shader);AssetDatabase.CreateAsset(mat,matPath);}else mat.shader=shader;
            EditorUtility.SetDirty(mat);AssetDatabase.SaveAssets();Debug.Log("FRANCIS_ENCOUNTER_ASSETS_OK appear="+data.appear.Length+" disappear="+data.disappear.Length);
        }
        static Sprite[] Load(string key,out float[] times)
        {
            string path=Source+key+"_spritesheet.png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.isReadable=true;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=4096;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var frames=JsonUtility.FromJson<Frames>(File.ReadAllText(Source+key+"_frames.json")).frames;
            times=frames.Select(f=>f.duration/1000f).ToArray();
            return frames.Select((f,i)=>
            {
                string output=Generated+key+"_"+i.ToString("00")+".asset";var old=AssetDatabase.LoadAssetAtPath<Sprite>(output);if(old!=null)return old;
                var sprite=Sprite.Create(texture,new Rect(f.frame.x,texture.height-f.frame.y-f.frame.h,f.frame.w,f.frame.h),new Vector2(.5f,.5f),32);sprite.name=key+"_"+i;AssetDatabase.CreateAsset(sprite,output);return sprite;
            }).ToArray();
        }
    }
}
