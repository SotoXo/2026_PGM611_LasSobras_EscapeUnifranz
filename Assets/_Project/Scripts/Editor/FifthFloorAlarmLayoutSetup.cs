using System;
using System.Linq;
using EscapeUNIFRANZ.World;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.Narrative;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EscapeUNIFRANZ.EditorTools
{
    public static class FifthFloorAlarmLayoutSetup
    {
        // First two posts are in the main horizontal corridor and the central
        // vertical corridor. The other three cover separate rooms across the map.
        public static readonly Rect[] Areas = {
            new Rect(14.9f,12.5f,5,2), new Rect(14.9f,7.2f,3.1f,1.4f),
            new Rect(1.8f,4.5f,4,2.1f), new Rect(18.5f,16,3.5f,3),
            new Rect(32,16.5f,4,2.5f)
        };
        public static void Build()
        {
            foreach (var name in new[]{"Z00_Entrada","Z01_Hall","Z02_ARCA","Z10_Piso5Aulas"})
            {
                var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/"+name+".unity");
                var zone=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ZoneContext>()).Single();
                if(name!="Z10_Piso5Aulas")
                {
                    ClearDentalDoorway(zone);
                    var card=zone.GetComponentsInChildren<ItemPickupInteractable>().Single(p=>p.ItemId=="key");
                    CampaignRouteSetup.Move(zone,card.transform,new Vector2(8.8f,3));
                    if(!new Rect(3.5f,1.2f,8.2f,4.2f).Contains(card.transform.position))throw new InvalidOperationException("Carnet fuera de Odontología");
                }
                else
                {
                    var kit=zone.GetComponentsInChildren<CraftSupplyPickup>().Single(p=>p.item!=null&&p.item.id=="electronics_box");
                    CampaignRouteSetup.Move(zone,kit.transform,new Vector2(2.6f,5.2f));
                    if(!Areas[2].Contains(kit.transform.position))throw new InvalidOperationException("Kit fuera de esquina inferior izquierda");
                    var guards=zone.GetComponentInChildren<AlarmReinforcements>();
                    for(int i=0;i<guards.cars.Length;i++)
                    {
                        var point=Choose(zone,Areas[i],guards.posts.Take(i).ToArray());
                        guards.posts[i]=point;guards.cars[i].transform.position=point;
                        var mover=new SerializedObject(guards.cars[i].GetComponent<PatrolMover2D>());
                        var path=(PatrolPath2D)mover.FindProperty("path").objectReferenceValue;
                        var data=new SerializedObject(path);var points=data.FindProperty("points");
                        points.GetArrayElementAtIndex(0).objectReferenceValue.AsTransform().position=point;
                        points.GetArrayElementAtIndex(1).objectReferenceValue.AsTransform().position=PatrolEnd(zone,point);
                        Debug.Log("FIFTH_ALARM_POST "+i+" "+point+" corridor="+(i<2));
                    }
                }
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("FIFTH_ALARM_LAYOUT_OK cap=5 corridors=2");
        }
        static Transform AsTransform(this UnityEngine.Object value)=>(Transform)value;
        static void ClearDentalDoorway(ZoneContext zone)
        {
            // Remove only the protruding collision at the existing entrance.
            var opening=new Rect(6.78f,5.65f,.74f,1.65f);
            foreach(var composite in zone.GetComponentsInChildren<CompositeCollider2D>().Where(c=>c.name=="WorldCollision_Authored"))
            {
                foreach(var polygon in composite.GetComponentsInChildren<PolygonCollider2D>())
                {
                    Vector2 low=polygon.transform.InverseTransformPoint(opening.min),high=polygon.transform.InverseTransformPoint(opening.max);
                    var cut=Rect.MinMaxRect(low.x,low.y,high.x,high.y);var paths=new System.Collections.Generic.List<Vector2[]>();
                    void Add(Rect rect){if(rect.width>.0001f&&rect.height>.0001f)paths.Add(new[]{rect.min,new Vector2(rect.xMax,rect.yMin),rect.max,new Vector2(rect.xMin,rect.yMax)});}
                    for(int i=0;i<polygon.pathCount;i++)
                    {
                        var points=polygon.GetPath(i);var rect=Rect.MinMaxRect(points.Min(p=>p.x),points.Min(p=>p.y),points.Max(p=>p.x),points.Max(p=>p.y));
                        if(!rect.Overlaps(cut)){paths.Add(points);continue;}
                        if(points.Length!=4)throw new InvalidOperationException("Colisión dental no rectangular");
                        float x0=Mathf.Max(rect.xMin,cut.xMin),x1=Mathf.Min(rect.xMax,cut.xMax),y0=Mathf.Max(rect.yMin,cut.yMin),y1=Mathf.Min(rect.yMax,cut.yMax);
                        Add(Rect.MinMaxRect(rect.xMin,rect.yMin,x0,rect.yMax));Add(Rect.MinMaxRect(x1,rect.yMin,rect.xMax,rect.yMax));
                        Add(Rect.MinMaxRect(x0,rect.yMin,x1,y0));Add(Rect.MinMaxRect(x0,y1,x1,rect.yMax));
                    }
                    polygon.enabled=false;polygon.pathCount=paths.Count;for(int i=0;i<paths.Count;i++)polygon.SetPath(i,paths[i]);polygon.enabled=true;
                }
                composite.GenerateGeometry();
            }
            Physics2D.SyncTransforms();
        }
        static bool Free(ZoneContext zone,Vector2 point)=>CampaignRouteSetup.OnFloor(zone,point)&&AlarmReinforcements.PostIsFree(point)&&AlarmReinforcementsSetup.OutsideStairRoute(zone,point);
        static Vector2 Choose(ZoneContext zone,Rect area,Vector2[] previous)
        {
            Physics2D.SyncTransforms();
            for(float radius=0;radius<4;radius+=.125f)for(int a=0;a<24;a++)
            {
                var p=area.center+radius*new Vector2(Mathf.Cos(a*Mathf.PI/12),Mathf.Sin(a*Mathf.PI/12));
                if(!area.Contains(p)||previous.Any(q=>Vector2.Distance(q,p)<5)||!Free(zone,p))continue;
                if(Vector2.Distance(PatrolEnd(zone,p),p)<.45f)continue;
                if(CampaignRouteSetup.CanReach(zone,CampaignRouteSetup.Entrance(zone),p,true))return p;
            }
            throw new InvalidOperationException("No hay puesto accesible en "+area);
        }
        static Vector2 PatrolEnd(ZoneContext zone,Vector2 start)
        {
            foreach(var direction in new[]{Vector2.right,Vector2.left,Vector2.up,Vector2.down})
            {
                var end=start;
                for(float d=.15f;d<=1.2f;d+=.15f){var p=start+direction*d;if(!Free(zone,p))break;end=p;}
                if(Vector2.Distance(start,end)>.45f)return end;
            }
            return start;
        }
    }
}
