using System.Collections.Generic;
using System.Linq;
using EscapeUNIFRANZ.World;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace EscapeUNIFRANZ.EditorTools
{
    public static partial class RegisteredElevatorsSetup
    {
        static IEnumerable<Rect> GroundLanes(ZoneContext zone)
        {
            Vector2 center=zone.GetComponentInChildren<KeyedPassage>().transform.position;
            foreach(float lane in new[]{-.25f,.75f})yield return new Rect(center.x-.9f,center.y+lane-.32f,1.8f,.64f);
        }
        static void ClearGroundLaneMasks(ZoneContext zone,bool[,] mask,float ppu)
        {
            foreach(var rect in GroundLanes(zone))
                for(int y=Mathf.Max(0,Mathf.FloorToInt(rect.yMin*ppu));y<Mathf.Min(mask.GetLength(1),Mathf.CeilToInt(rect.yMax*ppu));y++)
                    for(int x=Mathf.Max(0,Mathf.FloorToInt(rect.xMin*ppu));x<Mathf.Min(mask.GetLength(0),Mathf.CeilToInt(rect.xMax*ppu));x++)mask[x,y]=false;
        }
        public static void FixGroundPassages()
        {
            foreach(var name in Scenes.Take(3))
            {
                var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/"+name+".unity");var zone=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ZoneContext>()).Single();
                foreach(var composite in zone.GetComponentsInChildren<CompositeCollider2D>().Where(c=>c.name=="WorldCollision_Authored"||c.name=="WallShadows"))
                {
                    foreach(var polygon in composite.GetComponentsInChildren<PolygonCollider2D>())
                    {
                        var paths=Enumerable.Range(0,polygon.pathCount).Select(polygon.GetPath).ToList();
                        foreach(var opening in GroundLanes(zone))
                        {
                            Vector2 low=polygon.transform.InverseTransformPoint(opening.min),high=polygon.transform.InverseTransformPoint(opening.max);var cut=Rect.MinMaxRect(low.x,low.y,high.x,high.y);var result=new List<Vector2[]>();
                            void Add(Rect r){if(r.width>.0001f&&r.height>.0001f)result.Add(new[]{r.min,new Vector2(r.xMax,r.yMin),r.max,new Vector2(r.xMin,r.yMax)});}
                            foreach(var points in paths)
                            {
                                var r=Rect.MinMaxRect(points.Min(p=>p.x),points.Min(p=>p.y),points.Max(p=>p.x),points.Max(p=>p.y));if(!r.Overlaps(cut)){result.Add(points);continue;}
                                float x0=Mathf.Max(r.xMin,cut.xMin),x1=Mathf.Min(r.xMax,cut.xMax),y0=Mathf.Max(r.yMin,cut.yMin),y1=Mathf.Min(r.yMax,cut.yMax);
                                Add(Rect.MinMaxRect(r.xMin,r.yMin,x0,r.yMax));Add(Rect.MinMaxRect(x1,r.yMin,r.xMax,r.yMax));Add(Rect.MinMaxRect(x0,r.yMin,x1,y0));Add(Rect.MinMaxRect(x0,y1,x1,r.yMax));
                            }
                            paths=result;
                        }
                        polygon.enabled=false;polygon.pathCount=paths.Count;for(int i=0;i<paths.Count;i++)polygon.SetPath(i,paths[i]);polygon.enabled=true;
                    }
                    composite.GenerateGeometry();
                }
                Physics2D.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Debug.Log("REGISTERED_GROUND_LANES_OK "+name);
            }
        }
    }
}
