using System;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class Floor5FourthLayerSetup
    {
        public static void Build()
        {
            const string folder="Assets/_Project/Art/Levels/Piso_5_Aulas/Mapa/";
            string generated=folder+"ChatarraPuertaGenerada/";Directory.CreateDirectory(generated);AssetDatabase.Refresh();
            var importer=(TextureImporter)AssetImporter.GetAtPath(folder+"chatarra_puerta.png");importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=32;importer.isReadable=true;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"chatarra_puerta.png");if(texture.width!=1248||texture.height!=736)throw new InvalidOperationException("La cuarta capa debe coincidir con el lienzo del mapa.");
            RefreshUpperMapsSetup.RefreshFloor(5);
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();var zone=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var art=zone.transform.Find("GroupLevelArt");
            var previous=art.Find("chatarra_puerta");if(previous!=null)Object.DestroyImmediate(previous.gameObject);var oldCollision=zone.transform.Find("WorldCollision_ChatarraPuerta");if(oldCollision!=null)Object.DestroyImmediate(oldCollision.gameObject);
            var oldDecoration=zone.transform.Find("Decoracion_Autor");if(oldDecoration!=null)oldDecoration.gameObject.SetActive(false);
            var layer=new GameObject("chatarra_puerta").transform;layer.SetParent(art,false);var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Levels/GroupWorldLit.mat");var pixels=texture.GetPixels32();var mask=new bool[1248,736];
            var parts=Aula2MapBuilder.Furniture(texture);
            for(int i=0;i<parts.Count;i++)
            {
                Rect rect=parts[i];var sprite=Sprite.Create(texture,rect,Vector2.zero,32);string path=generated+"Parte_"+i+".asset";var old=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(old==null)AssetDatabase.CreateAsset(sprite,path);else{EditorUtility.CopySerialized(sprite,old);Object.DestroyImmediate(sprite);sprite=old;}
                var obj=new GameObject("Parte_"+i);obj.transform.SetParent(layer,false);obj.transform.localPosition=new Vector2(rect.x,rect.y)/32;var sr=obj.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=material;sr.sortingLayerName="World";sr.sortingOrder=WorldYSort2D.Order(rect.y/32);obj.AddComponent<WorldObjectOcclusion2D>();
                int height=rect.width>=30&&rect.height<=32?Mathf.CeilToInt(rect.height):Mathf.Max(2,Mathf.RoundToInt(rect.height*.4f));for(int y=(int)rect.y;y<rect.y+height;y++)for(int x=(int)rect.x;x<rect.xMax;x++)if(pixels[y*1248+x].a>128)mask[x,y]=true;
            }
            var geometry=new GameObject("WorldCollision_ChatarraPuerta").transform;geometry.SetParent(zone.transform,false);Aula2MapBuilder.BuildColliders(geometry,mask);Physics2D.SyncTransforms();
            foreach(var robot in zone.GetComponentsInChildren<MiniAutoController>())
            {
                var mover=(PatrolMover2D)new SerializedObject(robot).FindProperty("mover").objectReferenceValue;var route=(PatrolPath2D)new SerializedObject(mover).FindProperty("path").objectReferenceValue;Vector2 axis=route.Count>1?(route.GetPoint(1)-route.GetPoint(0)).normalized:Vector2.up;if(axis.sqrMagnitude<.01f)axis=Vector2.up;
                Vector2 initial=robot.transform.position;Vector2 desired=SafePivot(robot,axis);UpperFloorMissionSetup.SetPatrol(robot,desired,axis);
                if(Vector2.Distance(initial,robot.transform.position)>.01f)Debug.Log("CHATARRA_ROBOT_RELOCATED "+robot.name+" "+initial+" -> "+robot.transform.position);
            }
            EditorSceneManager.SaveScene(scene);FloorMapArtSetup.Build();AssetDatabase.SaveAssets();Debug.Log("FLOOR5_FOURTH_LAYER_OK parts="+parts.Count);
        }
        static Vector2 SafePivot(MiniAutoController robot,Vector2 axis)
        {
            Physics2D.SyncTransforms();var body=robot.GetComponent<Rigidbody2D>();var collider=robot.GetComponentsInChildren<Collider2D>().First(c=>!c.isTrigger&&c.attachedRigidbody==body);Vector2 offset=(Vector2)collider.bounds.center-(Vector2)robot.transform.position;Vector2 size=(Vector2)collider.bounds.size+Vector2.one*.02f;Vector2 start=robot.transform.position,best=start;float score=float.MaxValue;
            for(float y=-2;y<=2;y+=.125f)for(float x=-2;x<=2;x+=.125f)
            {float distance=x*x+y*y;if(distance>=score)continue;var p=start+new Vector2(x,y);if(!Clear(p))continue;bool patrol=true;for(float d=.125f;d<=.5f;d+=.125f)if(!Clear(p+axis*d)||!Clear(p-axis*d)){patrol=false;break;}if(!patrol)continue;best=p;score=distance;}
            if(score==float.MaxValue)throw new InvalidOperationException("No se encontró una posición libre para "+robot.name);return best;
            bool Clear(Vector2 p)=>!Physics2D.OverlapBoxAll(p+offset,size,0).Concat(Physics2D.OverlapBoxAll(p+Vector2.up*.12f,new Vector2(.4f,.28f),0)).Concat(Physics2D.OverlapCircleAll(p,.18f)).Any(c=>!c.isTrigger&&!c.transform.IsChildOf(robot.transform));
        }
    }
}
