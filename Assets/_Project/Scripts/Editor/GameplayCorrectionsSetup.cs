using System;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class GameplayCorrectionsSetup
    {
        [Serializable]class Sheet{public Frame[] frames;}
        [Serializable]class Frame{public Cell frame;public int duration;}
        [Serializable]class Cell{public int x,y,w,h;}
        public static void Build()
        {
            const string cardPath="Assets/_Project/Art/Items/Carnet_Acceso/carnet_simple.png";
            var cardTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(cardPath);var importer=(TextureImporter)AssetImporter.GetAtPath(cardPath);importer.spritePixelsPerUnit=Mathf.Max(cardTexture.width,cardTexture.height)/.45f;importer.SaveAndReimport();
            var key=AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Data/Narrative/Items/key.asset");key.icon=AssetDatabase.LoadAssetAtPath<Sprite>(cardPath);EditorUtility.SetDirty(key);
            const string sheetPath="Assets/_Project/Art/Items/Computadoras/PC_Virus/monitor/sprites.png";var ti=(TextureImporter)AssetImporter.GetAtPath(sheetPath);ti.spritePixelsPerUnit=32;ti.filterMode=FilterMode.Point;ti.textureCompression=TextureImporterCompression.Uncompressed;ti.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(sheetPath);var data=JsonUtility.FromJson<Sheet>(File.ReadAllText(Path.ChangeExtension(sheetPath,"json")));var frames=new Sprite[data.frames.Length];
            for(int i=0;i<frames.Length;i++){var f=data.frames[i].frame;var sprite=Sprite.Create(texture,new Rect(f.x,texture.height-f.y-f.h,f.w,f.h),Vector2.zero,32);string path="Assets/_Project/Art/Items/Generados/VirusPc_"+i+".asset";var old=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(old!=null){EditorUtility.CopySerialized(sprite,old);UnityEngine.Object.DestroyImmediate(sprite);sprite=old;}else AssetDatabase.CreateAsset(sprite,path);frames[i]=sprite;}
            foreach(var path in Directory.GetFiles("Assets/_Project/Scenes/Zones","*.unity"))
            {
                var scene=EditorSceneManager.OpenScene(path);var zone=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).FirstOrDefault();if(zone==null)continue;
                foreach(var pc in zone.GetComponentsInChildren<OneShotVirusPc>(true))
                {
                    pc.frames=frames;pc.durations=data.frames.Select(f=>f.duration/1000f).ToArray();pc.visual.sprite=frames[0];pc.transform.localPosition=Vector3.zero;
                    var chair=pc.transform.parent.GetComponent<SpriteRenderer>();if(chair!=null)chair.enabled=false;
                }
                foreach(var pickup in zone.GetComponentsInChildren<ItemPickupInteractable>(true).Where(p=>p.ItemId=="key"))
                {
                    pickup.transform.position=new Vector2(6.3f,6.18f);pickup.transform.localScale=Vector3.one;
                    foreach(var sr in pickup.GetComponentsInChildren<SpriteRenderer>(true)){sr.sprite=key.icon;sr.transform.localScale=Vector3.one;}
                }
                foreach(var text in zone.GetComponentsInChildren<TMPro.TMP_Text>(true))if(text.text.Contains("Expendedora de prueba"))text.text="Expendedora de bebidas";
                foreach(var door in zone.GetComponentsInChildren<ElevatorDoorAnimation>(true))
                {
                    door.boardingDepth=.04f;door.cabinCenter=door.cabinBounds.center;
                    
                    // Spawn fields are authored transforms; move only elevator arrivals.
                    foreach(var spawn in zone.GetComponentsInChildren<SpawnPoint>(true))if(spawn.SpawnId=="from_elevator"||spawn.SpawnId=="from_aula2_elevator")spawn.transform.position=door.cabinCenter;
                }
                Physics2D.SyncTransforms();
                foreach(var camera in zone.GetComponentsInChildren<SecurityCamera2D>(true).Where(c=>c.notifyNearestRobot))
                {
                    int index=int.Parse(camera.name.Substring(camera.name.LastIndexOf('_')+1));Vector2[] mounts={new Vector2(10.2f,13.5f),new Vector2(20.1f,13.5f),new Vector2(27.5f,13.5f)};var from=mounts[index];var hits=Physics2D.RaycastAll(from,Vector2.up,3f).Where(h=>!h.collider.isTrigger&&!h.transform.IsChildOf(camera.transform)&&(h.collider.attachedRigidbody==null||h.collider.attachedRigidbody.bodyType==RigidbodyType2D.Static)).OrderBy(h=>h.distance).ToArray();
                    if(hits.Length==0)throw new InvalidOperationException("No hay muro para anclar "+camera.name);
                    camera.transform.position=hits[0].point+Vector2.down*.12f;
                    camera.sensor.transform.localPosition=Vector3.down*.3f;camera.fieldLight.transform.localPosition=Vector3.down*.3f;
                    camera.SetAnimationPose(0);
                }
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();Debug.Log("GAMEPLAY_CORRECTIONS_OK");
        }
    }
}
