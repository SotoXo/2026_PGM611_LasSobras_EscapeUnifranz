using System;
using System.Linq;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace EscapeUNIFRANZ.EditorTools
{
    public static partial class RegisteredElevatorsSetup
    {
        public static readonly string[] Scenes={"Z00_Entrada","Z01_Hall","Z02_ARCA","Z07_Aula2","Z08_Piso3Aulas","Z09_Piso4Aulas","Z10_Piso5Aulas"};
        public static void Inspect()
        {
            foreach(var name in Scenes.Where(n=>n!="Z01_Hall"&&n!="Z02_ARCA"))
            {
                var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/"+name+".unity");
                var zone=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ZoneContext>()).Single();
                var art=zone.transform.Find("GroupLevelArt");
                Debug.Log("LIFT_INSPECT "+name+" art="+art.position+" scale="+art.lossyScale);
                foreach(var g in art.GetComponentsInChildren<SpriteRenderer>().Where(s=>s.sprite!=null).GroupBy(s=>AssetDatabase.GetAssetPath(s.sprite.texture)))
                    Debug.Log("LIFT_TEXTURE "+name+" "+g.Key+" count="+g.Count()+" example="+g.First().name+" position="+g.First().transform.position+" sprite="+g.First().sprite.rect+" pivot="+g.First().sprite.pivot+" ppu="+g.First().sprite.pixelsPerUnit);
                foreach(var lift in zone.GetComponentsInChildren<ElevatorDoorAnimation>())Debug.Log("LIFT_OLD "+name+" cabin="+lift.cabinBounds+" center="+lift.cabinCenter+" entranceTop="+lift.entranceAtTop+" visual="+lift.doorRenderer.transform.position);
                foreach(var composite in zone.GetComponentsInChildren<CompositeCollider2D>())Debug.Log("LIFT_GEOMETRY "+name+" "+composite.name+" paths="+composite.GetComponentsInChildren<PolygonCollider2D>().Sum(p=>p.pathCount));
            }
        }
    }
}
