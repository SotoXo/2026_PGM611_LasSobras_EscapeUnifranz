using System.IO;
using System.Linq;
using EscapeUNIFRANZ.World;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.Narrative;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class WorkshopServerAnimationSetup
    {
        public const string Source="Assets/_Project/Art/Levels/Piso_3_Aulas/Mapa/Servidores_animados/";
        public const string Generated=Source+"Integracion/";
        public static void Build()
        {
            Directory.CreateDirectory(Generated);AssetDatabase.Refresh();
            var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z09_Piso4Aulas.unity");
            var zone=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
            var factory=zone.GetComponentInChildren<TimedCartFactory>();
            var old=zone.transform.Find("Servidores_USB_Animados");if(old!=null)Object.DestroyImmediate(old.gameObject);
            var masks=new[]{new Rect(985/32f,416/32f,58/32f,36/32f),new Rect(1108/32f,416/32f,60/32f,36/32f)};int hidden=0;
            foreach(var sr in zone.transform.Find("GroupLevelArt").GetComponentsInChildren<SpriteRenderer>(true))
            {
                if(sr.sprite==null||!(sr.name.StartsWith("Objeto")||AssetDatabase.GetAssetPath(sr.sprite.texture).ToLowerInvariant().Contains("objeto")))continue;
                var bounds=sr.bounds;var rectangle=Rect.MinMaxRect(bounds.min.x,bounds.min.y,bounds.max.x,bounds.max.y);
                var overlap=masks.Where(m=>m.Overlaps(rectangle)).ToArray();if(overlap.Length==0)continue;
                if(overlap.Any(m=>m.Contains(rectangle.min)&&m.Contains(rectangle.max))){sr.enabled=false;hidden++;continue;}
                var sprite=sr.sprite;var source=sprite.texture;var pixels=source.GetPixels32();
                foreach(var mask in overlap)
                {
                    Vector2 min=sr.transform.InverseTransformPoint(mask.min),max=sr.transform.InverseTransformPoint(mask.max);
                    int left=Mathf.Clamp(Mathf.FloorToInt(min.x*sprite.pixelsPerUnit+sprite.pivot.x+sprite.rect.x),0,source.width),right=Mathf.Clamp(Mathf.CeilToInt(max.x*sprite.pixelsPerUnit+sprite.pivot.x+sprite.rect.x),0,source.width);
                    int bottom=Mathf.Clamp(Mathf.FloorToInt(min.y*sprite.pixelsPerUnit+sprite.pivot.y+sprite.rect.y),0,source.height),top=Mathf.Clamp(Mathf.CeilToInt(max.y*sprite.pixelsPerUnit+sprite.pivot.y+sprite.rect.y),0,source.height);
                    for(int y=bottom;y<top;y++)for(int x=left;x<right;x++)pixels[y*source.width+x]=Color.clear;
                }
                var texture=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false);texture.SetPixels32(pixels);texture.Apply();texture.filterMode=FilterMode.Point;
                string key=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(sprite));texture=Save(texture,"BaseSinServidor_"+key+".asset");
                sr.sprite=Save(Sprite.Create(texture,sprite.rect,sprite.pivot/sprite.rect.size,sprite.pixelsPerUnit),"ParteSinServidor_"+key+".asset");hidden++;
            }
            if(hidden==0)throw new System.InvalidOperationException("No se encontraron los servidores estáticos del taller.");
            var group=new GameObject("Servidores_USB_Animados").transform;group.SetParent(zone.transform,false);
            var shutdown=group.gameObject.AddComponent<WorkshopServerShutdown>();shutdown.factory=factory;shutdown.banks=new WorkshopServerShutdown.Bank[2];
            var terminals=zone.GetComponentsInChildren<WorkshopUsbTerminal>().OrderBy(t=>t.transform.position.x).ToArray();
            if(terminals.Length!=2)throw new System.InvalidOperationException("Se esperaban dos terminales USB del taller.");
            for(int bank=0;bank<2;bank++)
            {
                string side=bank==0?"izquierdo":"derecho";string path=Source+"servidor_"+side+"_spritesheet.png";
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.isReadable=true;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;importer.SaveAndReimport();
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if(texture.width!=520||texture.height!=45)throw new System.InvalidOperationException("Spritesheet de servidores inesperado: "+path);
                var frames=Enumerable.Range(0,13).Select(i=>Save(Sprite.Create(texture,new Rect(i*40,0,40,45),Vector2.zero,32),side+"_"+i+".asset")).ToArray();
                var obj=new GameObject("Servidor_"+side);obj.transform.SetParent(group,false);obj.transform.position=new Vector2(bank==0?987:1125,736-295-45)/32;
                var visual=obj.AddComponent<SpriteRenderer>();visual.sprite=frames[0];visual.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Levels/GroupWorldLit.mat");visual.sortingLayerName="World";visual.sortingOrder=WorldYSort2D.Order(obj.transform.position.y);obj.AddComponent<WorldObjectOcclusion2D>();
                shutdown.banks[bank]=new WorkshopServerShutdown.Bank{visual=visual,frames=frames};
                terminals[bank].shutdown=shutdown;terminals[bank].factory=factory;
                terminals[bank].transform.position=new Vector2(bank==0?1014:1136,736-(bank==0?326:350))/32;
            }
            factory.stations=zone.GetComponentsInChildren<WorkshopAssemblyAnimation>();
            ApplySolidServers(zone,shutdown,terminals);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("WORKSHOP_SERVER_ANIMATION_OK banks=2 frames=13 shutdownAt=1.96 staticBanksHidden="+hidden);
        }
        public static void ConfigureSolidServers()
        {
            var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z09_Piso4Aulas.unity");
            var zone=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
            ApplySolidServers(zone,zone.GetComponentInChildren<WorkshopServerShutdown>(),zone.GetComponentsInChildren<WorkshopUsbTerminal>().OrderBy(t=>t.transform.position.x).ToArray());
            Physics2D.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("SOLID_USB_SERVERS_OK");
        }
        internal static void ApplySolidServers(ZoneContext zone,WorkshopServerShutdown shutdown,WorkshopUsbTerminal[] terminals)
        {
            var bodies=new BoxCollider2D[shutdown.banks.Length];
            for(int i=0;i<bodies.Length;i++)
            {
                var visual=shutdown.banks[i].visual;var bounds=visual.bounds;var terminal=terminals[i];
                var child=terminal.transform.Find("Servidor_Solido");if(child==null){child=new GameObject("Servidor_Solido").transform;child.SetParent(terminal.transform,false);}
                child.position=bounds.center;var collider=child.GetComponent<BoxCollider2D>();if(collider==null)collider=child.gameObject.AddComponent<BoxCollider2D>();
                collider.isTrigger=false;collider.size=(Vector2)bounds.size-Vector2.one*.08f;bodies[i]=collider;
                Physics2D.SyncTransforms();terminal.transform.position=FindServerApproach(terminal,bounds);child.position=bounds.center;
            }
            Physics2D.SyncTransforms();
            // Keep authored residents and their patrol points out of the newly solid racks.
            foreach(var cart in zone.GetComponentsInChildren<MiniAutoController>())
            {
                if(cart.GetComponentsInChildren<Collider2D>().Any(c=>!c.isTrigger&&bodies.Any(b=>b.bounds.Intersects(c.bounds))))
                {var position=FreeBody(cart.transform.position,cart.transform);cart.transform.position=position;cart.GetComponent<Rigidbody2D>().position=position;Physics2D.SyncTransforms();}
            }
            foreach(var mover in zone.GetComponentsInChildren<PatrolMover2D>(true))
            {
                var path=new SerializedObject(mover).FindProperty("path").objectReferenceValue as PatrolPath2D;if(path==null)continue;
                var points=new SerializedObject(path).FindProperty("points");
                for(int i=0;i<points.arraySize;i++)
                {
                    var point=points.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
                    if(point!=null&&Physics2D.OverlapCircleAll(point.position,.18f).Any(c=>bodies.Contains(c)))point.position=FreeBody(point.position,mover.transform);
                }
            }
            if(shutdown.usbVisual==null)
            {var obj=new GameObject("USB_Insertandose");obj.transform.SetParent(shutdown.transform,false);shutdown.usbVisual=obj.AddComponent<SpriteRenderer>();}
            shutdown.usbVisual.sprite=AssetDatabase.LoadAssetAtPath<ItemData>(MetalFactorySetup.Generated+"workshop_usb.asset").icon;
            shutdown.usbVisual.sharedMaterial=shutdown.banks[0].visual.sharedMaterial;shutdown.usbVisual.enabled=false;
        }
        static Vector2 FindServerApproach(WorkshopUsbTerminal terminal,Bounds bounds)
        {
            for(float down=-.15f;down<=.9f;down+=.125f)for(int n=0;n<=8;n++)
            {
                float dx=n==0?0:((n+1)/2)*.125f*(n%2==1?1:-1);
                var point=new Vector2(Mathf.Clamp(bounds.center.x+dx,bounds.min.x+.1f,bounds.max.x-.1f),bounds.min.y-down);
                var stand=point+Vector2.down*.55f;
                if(Physics2D.OverlapBoxAll(stand+Vector2.up*.2f,new Vector2(.38f,.38f),0).Any(c=>!c.isTrigger))continue;
                if(Physics2D.LinecastAll(stand,point).Any(h=>!h.collider.isTrigger&&!h.transform.IsChildOf(terminal.transform)))continue;
                return point;
            }
            throw new System.InvalidOperationException("No hay acceso frontal libre al servidor "+terminal.name);
        }
        static Vector2 FreeBody(Vector2 desired,Transform owner)
        {
            for(float radius=0;radius<=2.5f;radius+=.125f)for(int i=0;i<16;i++)
            {
                var point=desired+new Vector2(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8))*radius;
                bool Blocks(Collider2D c)=>!c.isTrigger&&!c.transform.IsChildOf(owner);
                if(!Physics2D.OverlapBoxAll(point+Vector2.up*.2f,new Vector2(.62f,.4f),0).Any(Blocks)&&!Physics2D.OverlapCircleAll(point,.18f).Any(Blocks))return point;
            }
            throw new System.InvalidOperationException("No hay patrulla libre junto al servidor.");
        }
        static T Save<T>(T obj,string name)where T:Object
        {string path=Generated+name;var old=AssetDatabase.LoadAssetAtPath<T>(path);if(old==null){AssetDatabase.CreateAsset(obj,path);return obj;}EditorUtility.CopySerialized(obj,old);Object.DestroyImmediate(obj);EditorUtility.SetDirty(old);return old;}
    }
}
