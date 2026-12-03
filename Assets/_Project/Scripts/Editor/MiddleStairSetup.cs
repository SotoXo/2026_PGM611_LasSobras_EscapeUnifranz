using System;
using System.Collections.Generic;
using System.Linq;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class MiddleStairSetup
    {
        const string Art="Assets/_Project/Art/Levels/Escalera_U/Generado/";
        public const string DownSpawn="middle_stairs_from_above",UpSpawn="middle_stairs_from_below";
        static readonly Rect ClearPixels=new Rect(476,174,42,80);
        public static void Build()
        {
            string path=Art+"Logica/Central_Escalera.png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=32;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.BottomLeft;importer.SetTextureSettings(settings);
            importer.filterMode=FilterMode.Point;importer.isReadable=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            foreach(int floor in new[]{3,4})
            {
                var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z"+(floor+5).ToString("D2")+"_Piso"+floor+"Aulas.unity");
                var zone=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
                var corner=zone.GetComponentsInChildren<UStairway>().Single(s=>s.routeId=="original");corner.allowDeparture=false;corner.allowAscent=floor==4;
                var previous=zone.GetComponentsInChildren<UStairway>().FirstOrDefault(s=>s.routeId=="middle");if(previous!=null)Object.DestroyImmediate(previous.gameObject);
                var root=Object.Instantiate(corner.gameObject,zone.transform);root.name="Escalera_Central_Piso"+floor;root.transform.localPosition=new Vector2(405f/32,135f/32);
                var stairs=root.GetComponent<UStairway>();stairs.routeId="middle";stairs.allowDeparture=floor==4;stairs.allowAscent=floor==3;
                stairs.downArrivalSpawnId=DownSpawn;stairs.upArrivalSpawnId=UpSpawn;
                stairs.leftFlight=new Rect(0,47f/32,38f/32,68f/32);stairs.rightFlight=new Rect(73f/32,47f/32,38f/32,68f/32);
                stairs.firstFlight.sprite=sprite;stairs.lastFlight.sprite=sprite;stairs.incomingFlight.sprite=sprite;
                stairs.firstFlight.transform.localPosition=stairs.rightFlight.position;stairs.incomingFlight.transform.localPosition=stairs.rightFlight.position;stairs.lastFlight.transform.localPosition=stairs.leftFlight.position;
                foreach(var collider in root.GetComponentsInChildren<Collider2D>(true))Object.DestroyImmediate(collider.gameObject);
                Rail(root.transform,"Limite_Izquierdo",new Vector2(-.03125f,stairs.leftFlight.yMax*.5f),new Vector2(.0625f,stairs.leftFlight.yMax));
                Rail(root.transform,"Limite_Inferior",new Vector2(stairs.landingArea.width*.5f,-.03125f),new Vector2(stairs.landingArea.width+.0625f,.0625f));
                Rail(root.transform,"Limite_Derecho_Intermedio",new Vector2(stairs.landingArea.xMax+.03125f,.75f),new Vector2(.0625f,1.5f));
                float height=stairs.rightFlight.yMax-stairs.landingArea.yMax,y=(stairs.rightFlight.yMax+stairs.landingArea.yMax)*.5f;
                Rail(root.transform,"Baranda_Central",new Vector2((stairs.leftFlight.xMax+stairs.rightFlight.xMin)*.5f,y),new Vector2(stairs.rightFlight.xMin-stairs.leftFlight.xMax,height));
                Rail(root.transform,"Limite_Derecho_Primer_Tramo",new Vector2(stairs.rightFlight.xMax+.03125f,y),new Vector2(.0625f,height));
                Rail(root.transform,"Limite_Superior_Intermedio",new Vector2((stairs.rightFlight.xMax+stairs.landingArea.xMax)*.5f,y),new Vector2(stairs.landingArea.xMax-stairs.rightFlight.xMax,height));
                stairs.arrivalGate=Rail(root.transform,"Compuerta_Llegada",new Vector2(stairs.rightFlight.center.x,stairs.rightFlight.yMin-.12f),new Vector2(stairs.rightFlight.width,.0625f));
                foreach(var collider in root.GetComponentsInChildren<Collider2D>())collider.enabled=false;
                foreach(var spawn in root.GetComponentsInChildren<SpawnPoint>())
                {
                    bool down=spawn.SpawnId==UStairway.DownArrival;string id=down?DownSpawn:UpSpawn;
                    var data=new SerializedObject(spawn);data.FindProperty("spawnId").stringValue=id;data.ApplyModifiedPropertiesWithoutUndo();spawn.name="Spawn_"+id;spawn.transform.position=stairs.ArrivalPosition(down);
                }
                Mask(zone,floor);
                foreach(string name in new[]{"WorldCollision_Authored","WallShadows"})
                {var owner=zone.transform.Find(name);Carve(owner.GetComponentInChildren<PolygonCollider2D>());owner.GetComponent<CompositeCollider2D>().GenerateGeometry();}
                Physics2D.SyncTransforms();EditorUtility.SetDirty(corner);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();Debug.Log("MIDDLE_STAIRS_OK floor4->floor3; floor5->floor4 original route preserved");
        }
        static BoxCollider2D Rail(Transform parent,string name,Vector2 center,Vector2 size)
        {var obj=new GameObject(name);obj.transform.SetParent(parent,false);obj.transform.localPosition=center;var collider=obj.AddComponent<BoxCollider2D>();collider.size=size;return collider;}
        static void Mask(ZoneContext zone,int floor)
        {
            var textures=new Dictionary<Texture2D,Texture2D>();
            foreach(var sr in zone.transform.Find("GroupLevelArt").GetComponentsInChildren<SpriteRenderer>(true))
            {
                var source=sr.sprite;if(source==null||sr.name=="Piso"||source.texture.width!=1248||source.texture.height!=736||!source.rect.Overlaps(ClearPixels))continue;
                if(!textures.TryGetValue(source.texture,out var texture))
                {
                    var pixels=source.texture.GetPixels32();for(int y=(int)ClearPixels.y;y<ClearPixels.yMax;y++)for(int x=(int)ClearPixels.x;x<ClearPixels.xMax;x++)pixels[y*1248+x]=Color.clear;
                    texture=new Texture2D(1248,736,TextureFormat.RGBA32,false);texture.SetPixels32(pixels);texture.Apply();texture.filterMode=FilterMode.Point;
                    string file=AssetDatabase.GetAssetPath(source.texture);string name=file.StartsWith(Art+"Piso"+floor+"_Central_")?System.IO.Path.GetFileName(file):"Piso"+floor+"_Central_"+AssetDatabase.AssetPathToGUID(file)+".asset";
                    texture=Save(texture,name);textures.Add(source.texture,texture);
                }
                sr.sprite=Save(Sprite.Create(texture,source.rect,source.pivot/source.rect.size,source.pixelsPerUnit),"Piso"+floor+"_Central_"+sr.name+".asset");
            }
        }
        static void Carve(PolygonCollider2D polygon)
        {
            Rect cut=new Rect(ClearPixels.x/32,ClearPixels.y/32,ClearPixels.width/32,ClearPixels.height/32);var result=new List<Vector2[]>();
            for(int i=0;i<polygon.pathCount;i++)
            {
                var p=polygon.GetPath(i);var r=Rect.MinMaxRect(p.Min(a=>a.x),p.Min(a=>a.y),p.Max(a=>a.x),p.Max(a=>a.y));
                if(!r.Overlaps(cut)){result.Add(p);continue;}if(p.Length!=4)throw new InvalidOperationException("Expected rectangular map paths.");
                Add(result,Rect.MinMaxRect(r.xMin,r.yMin,Mathf.Min(r.xMax,cut.xMin),r.yMax));Add(result,Rect.MinMaxRect(Mathf.Max(r.xMin,cut.xMax),r.yMin,r.xMax,r.yMax));
                float left=Mathf.Max(r.xMin,cut.xMin),right=Mathf.Min(r.xMax,cut.xMax);
                Add(result,Rect.MinMaxRect(left,r.yMin,right,Mathf.Min(r.yMax,cut.yMin)));Add(result,Rect.MinMaxRect(left,Mathf.Max(r.yMin,cut.yMax),right,r.yMax));
            }
            polygon.enabled=false;polygon.pathCount=result.Count;for(int i=0;i<result.Count;i++)polygon.SetPath(i,result[i]);polygon.enabled=true;
        }
        static void Add(List<Vector2[]> paths,Rect r)
        {if(r.width>0&&r.height>0)paths.Add(new[]{new Vector2(r.xMin,r.yMin),new Vector2(r.xMax,r.yMin),new Vector2(r.xMax,r.yMax),new Vector2(r.xMin,r.yMax)});}
        static T Save<T>(T value,string name)where T:Object
        {var old=AssetDatabase.LoadAssetAtPath<T>(Art+name);if(old==null){AssetDatabase.CreateAsset(value,Art+name);return value;}EditorUtility.CopySerialized(value,old);Object.DestroyImmediate(value);EditorUtility.SetDirty(old);return old;}
    }
}
