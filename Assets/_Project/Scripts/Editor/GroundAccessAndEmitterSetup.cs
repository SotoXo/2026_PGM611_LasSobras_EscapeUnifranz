using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.Player;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class GroundAccessAndEmitterSetup
    {
        [Serializable]class Tips{public Pose[] poses;}
        [Serializable]class Pose{public string sprite;public float x,y;}
        public static void Build()
        {
            const string art="Assets/_Project/Art/Characters/Player/Con_Linterna/";
            var poses=JsonUtility.FromJson<Tips>(File.ReadAllText(art+"Generated/FlashlightTips.json")).poses;
            var bootstrap=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity");var player=bootstrap.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<PlayerVisualController>(true)).Single();
            player.flashlightSprites=poses.Select(p=>AssetDatabase.LoadAssetAtPath<Sprite>(art+p.sprite)).ToArray();player.flashlightLensPixels=poses.Select(p=>new Vector2(p.x,p.y)).ToArray();EditorUtility.SetDirty(player);EditorSceneManager.SaveScene(bootstrap);
            foreach(string name in new[]{"Z00_Entrada","Z01_Hall","Z02_ARCA"})
            {
                var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/"+name+".unity");var zone=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var gate=zone.GetComponentInChildren<KeyedPassage>();Vector2 center=gate.transform.position;
                Rect[] passages={new Rect(center.x-.75f,center.y-.25f-.23f,1.5f,.46f),new Rect(center.x-.75f,center.y+.75f-.23f,1.5f,.46f)};
                foreach(var composite in zone.GetComponentsInChildren<CompositeCollider2D>().Where(c=>!c.isTrigger))
                {
                    foreach(var polygon in composite.GetComponentsInChildren<PolygonCollider2D>())
                    {
                        var rectangles=new List<Rect>();for(int i=0;i<polygon.pathCount;i++){var path=polygon.GetPath(i);if(path.Length!=4)throw new InvalidOperationException("La geometría fuente debe conservar sus rectángulos de píxeles.");rectangles.Add(Rect.MinMaxRect(path.Min(p=>p.x),path.Min(p=>p.y),path.Max(p=>p.x),path.Max(p=>p.y)));}
                        foreach(var passage in passages)
                        {Vector2 min=polygon.transform.InverseTransformPoint(passage.min);Vector2 max=polygon.transform.InverseTransformPoint(passage.max);var cut=Rect.MinMaxRect(min.x,min.y,max.x,max.y);rectangles=rectangles.SelectMany(r=>Subtract(r,cut)).ToList();}
                        polygon.enabled=false;polygon.pathCount=rectangles.Count;for(int i=0;i<rectangles.Count;i++){var r=rectangles[i];polygon.SetPath(i,new[]{new Vector2(r.xMin,r.yMin),new Vector2(r.xMax,r.yMin),new Vector2(r.xMax,r.yMax),new Vector2(r.xMin,r.yMax)});}polygon.enabled=true;
                    }
                    composite.GenerateGeometry();
                }
                var machine=zone.GetComponentsInChildren<VendingMachineInteractable>().Single();Physics2D.SyncTransforms();
                Debug.Log("PHYSICS_GEOMETRY "+string.Join(";",zone.GetComponentsInChildren<CompositeCollider2D>().Select(c=>c.name+" paths="+c.pathCount+" bounds="+c.bounds+" layer="+c.gameObject.layer+" trigger="+c.isTrigger))); Vector2 probe=new Vector2(21.9f,6.35f);var wall=Physics2D.RaycastAll(probe,Vector2.right,3,~0).Where(h=>!h.collider.isTrigger&&!h.transform.IsChildOf(machine.transform)&&(h.rigidbody==null||h.rigidbody.bodyType==RigidbodyType2D.Static)).OrderBy(h=>h.distance).FirstOrDefault();if(wall.collider==null)throw new InvalidOperationException("No se encontró el muro derecho del pasillo central.");
                var body=(SpriteRenderer)new SerializedObject(machine).FindProperty("body").objectReferenceValue;float halfWidth=body.bounds.max.x-machine.transform.position.x;machine.transform.position=new Vector2(wall.point.x-halfWidth-.025f,probe.y);Physics2D.SyncTransforms();
                Debug.Log("CENTRAL_HALL_MACHINE "+name+" "+machine.transform.position+" wall="+wall.point);EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();Debug.Log("GROUND_ACCESS_EMITTER_OK");
        }
        static IEnumerable<Rect> Subtract(Rect r,Rect cut)
        {
            if(!r.Overlaps(cut)){yield return r;yield break;}
            float x0=Mathf.Max(r.xMin,cut.xMin),x1=Mathf.Min(r.xMax,cut.xMax),y0=Mathf.Max(r.yMin,cut.yMin),y1=Mathf.Min(r.yMax,cut.yMax);
            foreach(var p in new[]{Rect.MinMaxRect(r.xMin,r.yMin,x0,r.yMax),Rect.MinMaxRect(x1,r.yMin,r.xMax,r.yMax),Rect.MinMaxRect(x0,r.yMin,x1,y0),Rect.MinMaxRect(x0,y1,x1,r.yMax)})if(p.width>.0001f&&p.height>.0001f)yield return p;
        }
    }
}
