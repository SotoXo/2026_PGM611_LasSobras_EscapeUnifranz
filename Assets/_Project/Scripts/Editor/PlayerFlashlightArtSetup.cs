using System.IO;
using System.Linq;
using System.Collections.Generic;
using EscapeUNIFRANZ.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class PlayerFlashlightArtSetup
    {
        public static void Build()
        {
            const string root="Assets/_Project/Art/Characters/Player/Con_Linterna/";
            string generated=root+"Generated/";Directory.CreateDirectory(generated);AssetDatabase.Refresh();
            var original=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Project/Art/Characters/Player/Official/Generated/PlayerOfficial.controller");
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(generated+"PlayerFlashlight.overrideController");
            if(controller==null){controller=new AnimatorOverrideController(original);AssetDatabase.CreateAsset(controller,generated+"PlayerFlashlight.overrideController");}else controller.runtimeAnimatorController=original;
            var overrides=new List<KeyValuePair<AnimationClip,AnimationClip>>();controller.GetOverrides(overrides);
            foreach(var direction in new[]{("Front","abajo"),("Back","arriba"),("Left","izquierda"),("Right","derecha")})
            {
                var frames=new Sprite[3];
                var idle=original.animationClips.Single(c=>c.name=="Idle"+direction.Item1);var binding=AnimationUtility.GetObjectReferenceCurveBindings(idle).Single();var source=(Sprite)AnimationUtility.GetObjectReferenceCurve(idle,binding)[0].value;
                var pivot=(source.pivot+new Vector2(Mathf.Floor((32-source.rect.width)*.5f),32-source.rect.height))/32f;
                for(int i=0;i<3;i++)
                {
                    string png=root+direction.Item2+"_"+i.ToString("D2")+".png";var importer=(TextureImporter)AssetImporter.GetAtPath(png);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=32;var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=pivot;importer.SetTextureSettings(settings);importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();frames[i]=AssetDatabase.LoadAssetAtPath<Sprite>(png);
                }
                foreach(string mode in new[]{"Idle","Walk"})
                {
                    string name=mode+direction.Item1;string path=generated+name+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}clip.name=name;clip.ClearCurves();clip.frameRate=1f/.14f;
                    var keys=new List<ObjectReferenceKeyframe>();int count=mode=="Walk"?3:1;for(int i=0;i<count;i++)keys.Add(new ObjectReferenceKeyframe{time=i*.14f,value=frames[i]});keys.Add(new ObjectReferenceKeyframe{time=count*.14f,value=frames[0]});
                    AnimationUtility.SetObjectReferenceCurve(clip,new EditorCurveBinding{type=typeof(SpriteRenderer),path="",propertyName="m_Sprite"},keys.ToArray());var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,settings);EditorUtility.SetDirty(clip);
                    int index=overrides.FindIndex(p=>p.Key.name==name);if(index<0)throw new System.InvalidOperationException("Falta animación "+name);overrides[index]=new KeyValuePair<AnimationClip,AnimationClip>(overrides[index].Key,clip);
                }
            }
            controller.ApplyOverrides(overrides);EditorUtility.SetDirty(controller);
            var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity");var visual=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<PlayerVisualController>(true)).Single();visual.flashlightController=controller;EditorUtility.SetDirty(visual);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("PLAYER_FLASHLIGHT_ART_OK");
        }
    }
}
