using System;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.Hazards;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class YellowAutoExplosionSetup
    {
        const string Art="Assets/_Project/Art/Characters/Enemies/MiniAutos/Auto_robot_amarillo/";
        [Serializable]class Sheet{public Frame[] frames;}
        [Serializable]class Frame{public Cell frame;public int duration;}
        [Serializable]class Cell{public int x,y,w,h;}
        public static void Build()
        {
            var data=AssetDatabase.LoadAssetAtPath<DirectionalMiniAutoArt>(Art+"Generated/AutoAmarillo.asset");
            string[] names={"derecha","izquierda","abajo","arriba"};
            for(int i=0;i<4;i++)
            {
                string source=Art+"explotar_"+names[i]+"_sprites";
                var importer=(TextureImporter)AssetImporter.GetAtPath(source+".png");importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=64;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.SaveAndReimport();
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(source+".png");var sheet=JsonUtility.FromJson<Sheet>(File.ReadAllText(source+".json"));
                data.directions[i].explosionSeconds=sheet.frames.Select(f=>f.duration/1000f).ToArray();
                data.directions[i].explosion=sheet.frames.Select((f,index)=>Save(Sprite.Create(texture,new Rect(f.frame.x,texture.height-f.frame.y-f.frame.h,f.frame.w,f.frame.h),new Vector2(.5f,1f/6),64),"Explosion_"+names[i]+"_"+index+".asset")).ToArray();
            }
            EditorUtility.SetDirty(data);
            foreach(int floor in new[]{3,4})
            {
                var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z"+(floor+5).ToString("D2")+"_Piso"+floor+"Aulas.unity");
                foreach(var car in scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MiniAutoController>()).Where(c=>c.directionalArt==data))
                {
                    if(car.GetComponent<YellowAutoExplosion>()==null)car.gameObject.AddComponent<YellowAutoExplosion>();
                    ConfigureWarning(car);
                    foreach(var hazard in car.GetComponentsInChildren<HazardContact2D>(true))hazard.enabled=false;
                }
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();Debug.Log("YELLOW_AUTO_EXPLOSION_OK distance=.85 damage=4");
        }
        public static void ConfigureWarning(MiniAutoController car)
        {
            const string path=Art+"Generated/ExplosionVisible.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null)
            {
                var shader=Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if(shader==null)throw new InvalidOperationException("No se encontró el shader 2D para la explosión visible.");
                material=new Material(shader);AssetDatabase.CreateAsset(material,path);
            }
            var explosion=car.GetComponent<YellowAutoExplosion>()??car.gameObject.AddComponent<YellowAutoExplosion>();
            explosion.armingSeconds=1f;explosion.explosionMaterial=material;EditorUtility.SetDirty(explosion);
        }
        static Sprite Save(Sprite sprite,string name)
        {
            string path=Art+"Generated/"+name;var old=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(old==null){AssetDatabase.CreateAsset(sprite,path);return sprite;}
            EditorUtility.CopySerialized(sprite,old);Object.DestroyImmediate(sprite);EditorUtility.SetDirty(old);return old;
        }
    }
}
