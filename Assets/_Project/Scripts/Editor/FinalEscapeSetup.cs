using System.IO;
using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.UI;
using EscapeUNIFRANZ.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class FinalEscapeSetup
    {
        public const string Generated="Assets/_Project/Art/Levels/Piso_3_Aulas/Mapa/FinalGenerado/";
        public static void Build()
        {
            Directory.CreateDirectory(Generated);AssetDatabase.Refresh();
            Computers();HackerServers();
            foreach(var name in new[]{"Z00_Entrada","Z01_Hall","Z02_ARCA"})GroundExit(name);
            var bootstrap=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity");
            var roots=bootstrap.GetRootGameObjects();var session=roots.SelectMany(o=>o.GetComponentsInChildren<GameSessionController>(true)).Single();
            var alarm=session.GetComponent<FinalEscapeController>();if(alarm==null)alarm=session.gameObject.AddComponent<FinalEscapeController>();alarm.session=session;
            alarm.flow=roots.SelectMany(o=>o.GetComponentsInChildren<GameFlowController>(true)).Single();alarm.mode=roots.SelectMany(o=>o.GetComponentsInChildren<GameplayModeController>(true)).Single();
            EditorSceneManager.MarkSceneDirty(bootstrap);EditorSceneManager.SaveScene(bootstrap);
            var usb=AssetDatabase.LoadAssetAtPath<ItemData>(MetalFactorySetup.Generated+"workshop_usb.asset");usb.description=usb.examineText="Apaga la fábrica del piso 4; después recupera este USB y úsalo en los servidores del piso 3 para iniciar la evacuación.";EditorUtility.SetDirty(usb);
            AssetDatabase.SaveAssets();Debug.Log("FINAL_ESCAPE_SETUP_OK computers=4 alarmSeconds=60");
        }
        static ZoneContext Zone(UnityEngine.SceneManagement.Scene scene)=>scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
        static void Computers()
        {
            var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z09_Piso4Aulas.unity");var zone=Zone(scene);
            var old=zone.transform.Find("Computadoras_Solidas_Taller");if(old!=null)Object.DestroyImmediate(old.gameObject);
            var group=new GameObject("Computadoras_Solidas_Taller").transform;group.SetParent(zone.transform,false);
            for(int i=0;i<4;i++)
            {var obj=new GameObject("Computadora_Solida_"+(i+1));obj.transform.SetParent(group,false);obj.transform.position=new Vector2(1010+i*43,(736-260))/32;var box=obj.AddComponent<BoxCollider2D>();box.size=new Vector2(34,44)/32;}
            Physics2D.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        static void HackerServers()
        {
            var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z08_Piso3Aulas.unity");var zone=Zone(scene);var wall=zone.GetComponentInChildren<BombBreakableWall>();
            var old=zone.transform.Find("Servidores_Finales_USB");if(old!=null)Object.DestroyImmediate(old.gameObject);
            MaskBanks(zone);
            var group=new GameObject("Servidores_Finales_USB").transform;group.SetParent(zone.transform,false);var shutdown=group.gameObject.AddComponent<WorkshopServerShutdown>();shutdown.startsFinalEscape=true;shutdown.banks=new WorkshopServerShutdown.Bank[2];
            var terminals=new WorkshopUsbTerminal[2];
            for(int i=0;i<2;i++)
            {
                var frames=Enumerable.Range(0,13).Select(f=>AssetDatabase.LoadAssetAtPath<Sprite>(WorkshopServerAnimationSetup.Generated+(i==0?"izquierdo":"derecho")+"_"+f+".asset")).ToArray();if(frames.Any(f=>f==null))throw new System.InvalidOperationException("Faltan fotogramas de los servidores.");
                var visualObject=new GameObject("Servidor_Final_"+i);visualObject.transform.SetParent(group,false);visualObject.transform.position=new Vector2(i==0?987:1125,736-295-45)/32;
                var visual=visualObject.AddComponent<SpriteRenderer>();visual.sprite=frames[0];visual.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Levels/GroupWorldLit.mat");visual.sortingLayerName="World";visual.sortingOrder=WorldYSort2D.Order(visualObject.transform.position.y);visualObject.AddComponent<WorldObjectOcclusion2D>();
                shutdown.banks[i]=new WorkshopServerShutdown.Bank{visual=visual,frames=frames};
                var terminal=new GameObject("USB_Final_"+i);terminal.transform.SetParent(group,false);terminals[i]=terminal.AddComponent<WorkshopUsbTerminal>();terminals[i].shutdown=shutdown;terminals[i].hackerWall=wall;
                var trigger=terminal.AddComponent<CircleCollider2D>();trigger.isTrigger=true;trigger.radius=.65f;
                var data=new SerializedObject(terminals[i]);data.FindProperty("priority").intValue=35;data.ApplyModifiedPropertiesWithoutUndo();
            }
            bool wallWasClosed=wall.closedGeometry.activeSelf;wall.closedGeometry.SetActive(false);Physics2D.SyncTransforms();
            try{WorkshopServerAnimationSetup.ApplySolidServers(zone,shutdown,terminals);}finally{wall.closedGeometry.SetActive(wallWasClosed);}
            Physics2D.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        static void MaskBanks(ZoneContext zone)
        {
            var masks=new[]{new Rect(987/32f,396/32f,40/32f,45/32f),new Rect(1125/32f,396/32f,40/32f,45/32f)};
            foreach(var sr in zone.transform.Find("GroupLevelArt").GetComponentsInChildren<SpriteRenderer>(true))
            {
                if(sr.sprite==null||!(sr.name.StartsWith("Objeto")||AssetDatabase.GetAssetPath(sr.sprite.texture).ToLowerInvariant().Contains("objeto")))continue;
                var b=sr.bounds;var area=Rect.MinMaxRect(b.min.x,b.min.y,b.max.x,b.max.y);var overlaps=masks.Where(m=>m.Overlaps(area)).ToArray();if(overlaps.Length==0)continue;
                if(overlaps.Any(m=>m.Contains(area.min)&&m.Contains(area.max))){sr.enabled=false;continue;}
                var sprite=sr.sprite;var source=sprite.texture;var pixels=source.GetPixels32();
                foreach(var mask in overlaps)
                {
                    Vector2 min=sr.transform.InverseTransformPoint(mask.min),max=sr.transform.InverseTransformPoint(mask.max);
                    int left=Mathf.Clamp(Mathf.FloorToInt(min.x*sprite.pixelsPerUnit+sprite.pivot.x+sprite.rect.x),0,source.width),right=Mathf.Clamp(Mathf.CeilToInt(max.x*sprite.pixelsPerUnit+sprite.pivot.x+sprite.rect.x),0,source.width);
                    int bottom=Mathf.Clamp(Mathf.FloorToInt(min.y*sprite.pixelsPerUnit+sprite.pivot.y+sprite.rect.y),0,source.height),top=Mathf.Clamp(Mathf.CeilToInt(max.y*sprite.pixelsPerUnit+sprite.pivot.y+sprite.rect.y),0,source.height);
                    for(int y=bottom;y<top;y++)for(int x=left;x<right;x++)pixels[y*source.width+x]=Color.clear;
                }
                string oldName=Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(sprite));string key=oldName.StartsWith("Final_Parte_")?oldName.Substring(12):AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(sprite));
                var texture=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false);texture.SetPixels32(pixels);texture.Apply();texture.filterMode=FilterMode.Point;texture=Save(texture,"Final_Texture_"+key+".asset");sr.sprite=Save(Sprite.Create(texture,sprite.rect,sprite.pivot/sprite.rect.size,sprite.pixelsPerUnit),"Final_Parte_"+key+".asset");
            }
        }
        static void GroundExit(string name)
        {
            var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/"+name+".unity");var zone=Zone(scene);var art=zone.transform.Find("GroupLevelArt");
            var floor=art.GetComponentsInChildren<SpriteRenderer>(true).Where(s=>s.sprite!=null&&(s.name.ToLowerInvariant().Contains("suelo")||s.sprite.name.ToLowerInvariant().Contains("suelo")||s.name=="Piso")).OrderByDescending(s=>s.sprite.rect.width*s.sprite.rect.height).FirstOrDefault();
            if(floor==null)throw new System.InvalidOperationException("No se encontró el suelo de planta baja.");
            Vector2 Pixel(float x,float y)=>floor.transform.TransformPoint(new Vector3((x/610f*floor.sprite.rect.width-floor.sprite.pivot.x)/floor.sprite.pixelsPerUnit,((285-y)/285f*floor.sprite.rect.height-floor.sprite.pivot.y)/floor.sprite.pixelsPerUnit,0));
            var p0=Pixel(40,62);var p1=Pixel(84,100);var min=Vector2.Min(p0,p1);var max=Vector2.Max(p0,p1);
            var old=zone.transform.Find("Salida_Victoria_Final");if(old!=null)Object.DestroyImmediate(old.gameObject);
            var obj=new GameObject("Salida_Victoria_Final");obj.transform.SetParent(zone.transform,false);obj.transform.position=(min+max)*.5f;var goal=obj.AddComponent<FinalEscapeExit>();goal.area=obj.AddComponent<BoxCollider2D>();goal.area.isTrigger=true;goal.area.size=max-min;
            var sign=new GameObject("Indicador_Salida");sign.transform.SetParent(obj.transform,false);sign.transform.localPosition=Vector3.up*.6f;goal.sign=sign.AddComponent<TextMeshPro>();goal.sign.font=PresentationTheme.PixelFont;goal.sign.text="SALIDA";goal.sign.fontSize=2.5f;goal.sign.alignment=TextAlignmentOptions.Center;goal.sign.color=new Color(.3f,1,.45f);goal.sign.rectTransform.sizeDelta=new Vector2(3,.5f);goal.sign.GetComponent<MeshRenderer>().sortingLayerName="Effects";sign.SetActive(false);
            Physics2D.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Debug.Log("FINAL_EXIT "+name+" center="+obj.transform.position+" size="+goal.area.size+" floor="+floor.name);
        }
        static T Save<T>(T obj,string name)where T:Object
        {var old=AssetDatabase.LoadAssetAtPath<T>(Generated+name);if(old==null){AssetDatabase.CreateAsset(obj,Generated+name);return obj;}EditorUtility.CopySerialized(obj,old);Object.DestroyImmediate(obj);EditorUtility.SetDirty(old);return old;}
    }
}
