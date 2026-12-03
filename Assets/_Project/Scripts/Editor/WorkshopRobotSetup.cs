using System;
using System.Linq;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.Interaction;
using EscapeUNIFRANZ.Map;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class WorkshopRobotSetup
    {
        public static void Build()
        {
            var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z09_Piso4Aulas.unity");
            var zone=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
            var previous=zone.transform.Find("Carritos_Recien_Construidos");if(previous!=null)Object.DestroyImmediate(previous.gameObject);
            var stations=zone.GetComponentsInChildren<WorkshopAssemblyAnimation>().OrderBy(s=>s.transform.position.x).ToArray();
            var donors=zone.GetComponentsInChildren<MiniAutoController>().Where(c=>c.directionalArt==null).ToArray();
            var group=new GameObject("Carritos_Recien_Construidos").transform;group.SetParent(zone.transform,false);
            for(int i=0;i<stations.Length;i++)
            {
                var root=new GameObject("Salida_Maquina_"+(i+1)).transform;root.SetParent(group,false);var release=root.gameObject.AddComponent<WorkshopRobotRelease>();release.station=stations[i];
                release.door=new GameObject("Puerta_De_Montaje").transform;release.door.SetParent(root,false);release.door.position=stations[i].transform.position+new Vector3(1.5f,.16f,0);
                var obj=Object.Instantiate(donors[i%donors.Length].gameObject,root);obj.name="Carrito_Recien_Construido_"+(i+1);obj.SetActive(false);
                var cart=obj.GetComponent<MiniAutoController>();release.cart=cart;var data=new SerializedObject(cart);data.FindProperty("maxHits").intValue=3;data.FindProperty("wear").enumValueIndex=0;data.ApplyModifiedPropertiesWithoutUndo();
                var body=obj.GetComponent<Rigidbody2D>();var collider=obj.GetComponentsInChildren<BoxCollider2D>(true).First(c=>!c.isTrigger&&c.attachedRigidbody==body);collider.size=new Vector2(.55f,.28f);collider.offset=Vector2.up*.2f;
                var marker=obj.GetComponent<MinimapTrackable2D>();if(marker!=null){var m=new SerializedObject(marker);m.FindProperty("markerId").stringValue="piso4_workshop_cart_"+i;m.ApplyModifiedPropertiesWithoutUndo();marker.displayName="Carrito recién construido";}
                var scanner=obj.GetComponent<Scannable2D>();if(scanner!=null){var s=new SerializedObject(scanner);s.FindProperty("shortLabel").stringValue="Carrito recién construido";s.ApplyModifiedPropertiesWithoutUndo();}
                Vector2 exit=FindExit((Vector2)release.door.position+Vector2.down*.9f,out Vector2 axis);
                release.exit=new GameObject("Salida_Despejada").transform;release.exit.SetParent(root,false);release.exit.position=exit;
                var pathObj=new GameObject("Patrulla_Taller_"+(i+1));pathObj.transform.SetParent(root,false);var path=pathObj.AddComponent<PatrolPath2D>();var pathData=new SerializedObject(path);var points=pathData.FindProperty("points");points.arraySize=2;
                for(int j=0;j<2;j++){var p=new GameObject("Punto_"+j).transform;p.SetParent(pathObj.transform,false);p.position=exit+axis*(j==0?-.55f:.55f);points.GetArrayElementAtIndex(j).objectReferenceValue=p;}pathData.ApplyModifiedPropertiesWithoutUndo();
                var mover=new SerializedObject(obj.GetComponent<PatrolMover2D>());mover.FindProperty("path").objectReferenceValue=path;mover.ApplyModifiedPropertiesWithoutUndo();obj.transform.position=release.door.position;
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("WORKSHOP_ROBOTS_OK one per assembly door, total="+stations.Length);
        }
        static Vector2 FindExit(Vector2 desired,out Vector2 axis)
        {
            Physics2D.SyncTransforms();
            Vector2 best=desired;axis=Vector2.right;float score=float.MaxValue;
            for(float dy=-.75f;dy<=.75f;dy+=.125f)for(float dx=-1.75f;dx<=1.75f;dx+=.125f)foreach(var direction in new[]{Vector2.right,Vector2.up})
            {
                float distance=dx*dx+dy*dy;if(distance>=score)continue;
                var p=desired+new Vector2(dx,dy);bool clear=true;
                for(float d=-.55f;d<=.551f;d+=.1f)
                    if(Physics2D.OverlapBoxAll(p+direction*d+Vector2.up*.2f,new Vector2(.57f,.3f),0).Any(c=>!c.isTrigger)){clear=false;break;}
                if(clear){best=p;axis=direction;score=distance;}
            }
            if(score<float.MaxValue)return best;
            throw new InvalidOperationException("No se encontró salida de montaje: "+desired);
        }
    }
}
