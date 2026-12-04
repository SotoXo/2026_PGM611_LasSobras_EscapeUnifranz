using System;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.Map;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace EscapeUNIFRANZ.EditorTools
{
    public static class MetalFactorySetup
    {
        const string Source="Assets/_Project/Art/Levels/Piso_4_Aulas/Taller_Mecanica_Electronica/Puerta_metalica/";
        public const string Generated=Source+"Integracion/";
        [Serializable]class Sheet{public CellFrame[] frames;}
        [Serializable]class CellFrame{public Cell frame;}
        [Serializable]class Cell{public int x,y,w,h;}
        public static void RefreshDoorArt()
        {
            const string path="Assets/_Project/Art/Levels/Piso_5_Aulas/Puerta_robots_y_chatarra/";
            var source=Import(path+"puerta_sprites.png");var data=JsonUtility.FromJson<Sheet>(File.ReadAllText(path+"puerta_sprites.json"));var pixels=source.GetPixels32();
            for(int i=6;i<data.frames.Length;i++)
            {
                var cell=data.frames[i].frame;
                for(int y=4;y<cell.h-4;y++)for(int x=4;x<cell.w-4;x++)
                {int index=(source.height-cell.y-y-1)*source.width+cell.x+x;var color=pixels[index];if(color.r==38&&color.g==55&&color.b==71)pixels[index]=Color.clear;}
            }
            var cutout=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false);cutout.SetPixels32(pixels);cutout.Apply();cutout.filterMode=FilterMode.Point;
            cutout=Save(cutout,"Puerta5_SinFondo.asset");
            for(int i=0;i<data.frames.Length;i++){var f=data.frames[i].frame;Save(Sprite.Create(cutout,new Rect(f.x,source.height-f.y-f.h,f.w,f.h),Vector2.one*.5f,32),"Puerta5_"+i+".asset");}
            var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z10_Piso5Aulas.unity");
            var zone=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
            var gate=zone.GetComponentInChildren<MetalFactoryDoor>();var p=gate.transform.position;
            var carve=typeof(UStairwaySetup).GetMethod("Carve",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic,null,new[]{typeof(PolygonCollider2D),typeof(Rect)},null);
            foreach(var name in new[]{"WorldCollision_Authored","WallShadows"})
            {
                var owner=zone.transform.Find(name);
                carve.Invoke(null,new object[]{owner.GetComponentInChildren<PolygonCollider2D>(),new Rect((p.x-.55f)*32,(p.y-.65f)*32,1.1f*32,1.3f*32)});
                owner.GetComponent<CompositeCollider2D>().GenerateGeometry();
            }
            Physics2D.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();Debug.Log("FACTORY_DOOR_CUTOUT_OK");
        }
        public static void Build()
        {
            Directory.CreateDirectory(Generated);AssetDatabase.Refresh();
            var texture=Import(Source+"puerta_sprites.png");var sheet=JsonUtility.FromJson<Sheet>(File.ReadAllText(Source+"puerta_sprites.json"));
            var frames=sheet.frames.Select((f,i)=>Save(Sprite.Create(texture,new Rect(f.frame.x,texture.height-f.frame.y-f.frame.h,f.frame.w,f.frame.h),Vector2.one*.5f,32),"Puerta_"+i+".asset")).ToArray();
            var card=Item(MetalFactoryDoor.SecurityCardId,"Tarjeta de seguridad del taller","Autoriza el acceso al taller del piso 4 y mantiene abierta su puerta.",Icon("Assets/_Project/Art/Items/Carnet_Acceso/carnet_simple.png","TarjetaSprite.asset"));
            var usb=Item("workshop_usb","Memoria USB","Inserta esta memoria USB en los servidores del piso 4 para desactivar las máquinas que fabrican robots.",Icon("Assets/_Project/Art/Items/USB_flash/usb_flash.png","UsbSprite.asset"));
            const string source5="Assets/_Project/Art/Levels/Piso_5_Aulas/Puerta_robots_y_chatarra/";
            var texture5=Import(source5+"puerta_sprites.png");var sheet5=JsonUtility.FromJson<Sheet>(File.ReadAllText(source5+"puerta_sprites.json"));
            var frames5=sheet5.frames.Select((f,i)=>Save(Sprite.Create(texture5,new Rect(f.frame.x,texture5.height-f.frame.y-f.frame.h,f.frame.w,f.frame.h),Vector2.one*.5f,32),"Puerta5_"+i+".asset")).ToArray();
            BuildFloor(4,frames,card,usb);BuildFloor(5,frames5,card,usb);
            var bootstrap=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity");
            var narrative=bootstrap.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<NarrativeController>(true)).Single();
            var data=new SerializedObject(narrative);var catalog=data.FindProperty("itemCatalog");
            foreach(var item in new[]{card,usb})if(!Enumerable.Range(0,catalog.arraySize).Any(i=>catalog.GetArrayElementAtIndex(i).objectReferenceValue==item))
            {catalog.arraySize++;catalog.GetArrayElementAtIndex(catalog.arraySize-1).objectReferenceValue=item;}
            data.ApplyModifiedPropertiesWithoutUndo();EditorSceneManager.SaveScene(bootstrap);
            UpperFloorUsbBombSetup.Build();
            AssetDatabase.SaveAssets();Debug.Log("METAL_FACTORY_OK floors=4,5 interval=40 max=6");
        }
        static void BuildFloor(int floor,Sprite[] frames,ItemData card,ItemData usb)
        {
            var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z"+(floor==4?"09_Piso4Aulas":"10_Piso5Aulas")+".unity");
            var zone=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
            foreach(string name in new[]{"Fabrica_Carritos","Carritos_Recien_Construidos"}){var old=zone.transform.Find(name);if(old!=null)Object.DestroyImmediate(old.gameObject);}
            var originals=zone.GetComponentsInChildren<MiniAutoController>();
            var donor=originals.First(c=>c.directionalArt==null);
            var root=new GameObject("Fabrica_Carritos").transform;root.SetParent(zone.transform,false);
            var gate=new GameObject("Puerta_Metalica_"+floor);gate.transform.SetParent(root,false);
            gate.transform.position=floor==4?new Vector2(980/32f,260/32f):new Vector2(27.89f,5.3f);
            if(floor==5)
            {
                // Use the painted robot doorway above the stairs, preserving the walking stair route.
                var painted=zone.transform.Find("GroupLevelArt/chatarra_puerta").GetComponentsInChildren<SpriteRenderer>(true).Single(s=>s.sprite.rect.center.x<940);
                gate.transform.position=painted.bounds.center;painted.enabled=false;
                var oldDoor=zone.transform.Find("WorldCollision_ChatarraPuerta/Puerta");
                foreach(var collider in oldDoor.GetComponentsInChildren<Collider2D>(true))collider.enabled=false;
            }
            var door=gate.AddComponent<MetalFactoryDoor>();door.doorId="metal_floor_"+floor;door.acceptsCard=floor==4;
            door.openFrame=floor==4?8:12;
            var visual=gate.AddComponent<SpriteRenderer>();visual.sprite=frames[0];visual.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Levels/GroupWorldLit.mat");visual.sortingLayerName="World";visual.sortingOrder=WorldYSort2D.Order(gate.transform.position.y);door.visual=visual;door.frames=frames;
            door.barrier=gate.AddComponent<BoxCollider2D>();door.barrier.size=floor==4?new Vector2(.32f,.9f):new Vector2(.9f,.32f);
            var interaction=gate.AddComponent<CircleCollider2D>();interaction.isTrigger=true;interaction.radius=.9f;
            var factory=root.gameObject.AddComponent<TimedCartFactory>();factory.factoryId="floor_"+floor;factory.originalCars=originals.Length;factory.door=door;
            factory.origin=new GameObject("Interior_Salida_Robots").transform;factory.origin.SetParent(root,false);
            factory.exit=new GameObject("Exterior_Salida_Robots").transform;factory.exit.SetParent(root,false);
            factory.emergenceSeconds=6f;
            factory.origin.position=floor==4?gate.transform.position+Vector3.right*.85f:new Vector3(27.89f,4.1f,0);
            factory.exit.position=Free(gate.transform.position+(floor==4?Vector3.left*.95f:Vector3.up*.85f));
            factory.cars=new MiniAutoController[Mathf.Max(0,TimedCartFactory.MapCapacity-originals.Length)];
            factory.routes=new TimedCartFactory.DeliveryRoute[factory.cars.Length];
            var stations=zone.GetComponentsInChildren<WorkshopAssemblyAnimation>().OrderBy(s=>s.transform.position.x).ToArray();
            factory.stations=stations;
            foreach(var station in stations)station.productionControlled=true;
            for(int i=0;i<factory.cars.Length;i++)
            {
                var obj=Object.Instantiate(donor.gameObject,root);obj.name="Carrito_Fabrica_"+(i+1);obj.SetActive(false);obj.transform.position=factory.origin.position;factory.cars[i]=obj.GetComponent<MiniAutoController>();
                var data=new SerializedObject(factory.cars[i]);data.FindProperty("maxHits").intValue=3;data.FindProperty("wear").enumValueIndex=0;data.ApplyModifiedPropertiesWithoutUndo();
                var marker=obj.GetComponent<MinimapTrackable2D>();if(marker!=null){var m=new SerializedObject(marker);m.FindProperty("markerId").stringValue="factory_"+floor+"_"+i;m.ApplyModifiedPropertiesWithoutUndo();marker.displayName="Carrito del taller";}
                // Give each production slot its own route along the open corridor outside the door.
                var pathObj=new GameObject("Patrulla_Salida_"+i);pathObj.transform.SetParent(root,false);var path=pathObj.AddComponent<PatrolPath2D>();var pathData=new SerializedObject(path);var points=pathData.FindProperty("points");points.arraySize=2;
                for(int j=0;j<2;j++){var p=new GameObject("Punto_"+j).transform;p.SetParent(pathObj.transform,false);p.position=Free(factory.exit.position+Vector3.up*(j==0?-.65f:1.5f));points.GetArrayElementAtIndex(j).objectReferenceValue=p;}pathData.ApplyModifiedPropertiesWithoutUndo();
                var mover=new SerializedObject(obj.GetComponent<PatrolMover2D>());mover.FindProperty("path").objectReferenceValue=path;mover.ApplyModifiedPropertiesWithoutUndo();
                var route=new TimedCartFactory.DeliveryRoute();factory.routes[i]=route;
                Vector2[] positions;
                if(floor==4)
                {
                    route.station=stations[i%stations.Length];Vector2 mouth=route.station.transform.position+new Vector3(1.5f,.16f,0);
                    var outsideMachine=Free(mouth+Vector2.down*.8f);
                    positions=new[]{mouth,outsideMachine,Free(new Vector2(31.25f,outsideMachine.y)),new Vector2(31.25f,gate.transform.position.y),(Vector2)gate.transform.position,(Vector2)factory.exit.position};
                }
                else positions=new[]{(Vector2)factory.origin.position,new Vector2(factory.origin.position.x,gate.transform.position.y-.75f),(Vector2)gate.transform.position,(Vector2)factory.exit.position};
                route.points=positions.Select((p,j)=>{var point=new GameObject("Recorrido_"+i+"_"+j).transform;point.SetParent(root,false);point.position=p;return point;}).ToArray();
            }
            if(floor==4)
            {
                var residents=originals.Where(c=>c.directionalArt==null).ToArray();
                for(int i=0;i<residents.Length;i++)
                {
                    var resident=residents[i];resident.name=i<2?"Carrito_Taller_"+(i+1):"Carrito_Pasillo_4";
                    var position=Free(i==0?new Vector2(31.8f,10):i==1?new Vector2(35.4f,12.1f):new Vector2(15.6f,13.4f));resident.transform.position=position;
                    var pathObject=new GameObject("Patrulla_Interior_Taller_"+i);pathObject.transform.SetParent(resident.transform.parent,false);var path=pathObject.AddComponent<PatrolPath2D>();var data=new SerializedObject(path);var points=data.FindProperty("points");points.arraySize=2;
                    for(int j=0;j<2;j++){var point=new GameObject("Interior_"+j).transform;point.SetParent(pathObject.transform,false);point.position=Free(position+Vector2.up*(j==0?-.4f:.4f));points.GetArrayElementAtIndex(j).objectReferenceValue=point;}data.ApplyModifiedPropertiesWithoutUndo();var mover=new SerializedObject(resident.GetComponent<PatrolMover2D>());mover.FindProperty("path").objectReferenceValue=path;mover.ApplyModifiedPropertiesWithoutUndo();
                }
                Pickup(root,card,"factory_security_card",Free(new Vector2(29.8f,11.5f)));Pickup(root,usb,"factory_usb",Free(new Vector2(32,8.6f)));
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Debug.Log("FACTORY_FLOOR_"+floor+" originals="+originals.Length+" productionSlots="+factory.cars.Length+" exit="+factory.exit.position);
        }
        static Vector2 Free(Vector2 desired)
        {
            Physics2D.SyncTransforms();
            for(float r=0;r<=1.5f;r+=.125f)for(int d=0;d<16;d++)
            {var p=desired+new Vector2(Mathf.Cos(d*Mathf.PI/8),Mathf.Sin(d*Mathf.PI/8))*r;if(!Physics2D.OverlapBoxAll(p+Vector2.up*.2f,new Vector2(.65f,.4f),0).Any(c=>!c.isTrigger)&&!Physics2D.OverlapCircleAll(p,.18f).Any(c=>!c.isTrigger))return p;}
            throw new InvalidOperationException("Factory position blocked: "+desired);
        }
        static void Pickup(Transform root,ItemData item,string id,Vector2 position)
        {
            var obj=new GameObject(item.displayName);obj.transform.SetParent(root,false);obj.transform.position=position;
            var sr=obj.AddComponent<SpriteRenderer>();sr.sprite=item.icon;sr.sortingLayerName="World";sr.sortingOrder=WorldYSort2D.Order(position.y);sr.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Levels/GroupWorldLit.mat");
            var pickup=obj.AddComponent<ItemPickupInteractable>();pickup.item=item;pickup.pickupId=id;pickup.itemId=item.id;var collider=obj.AddComponent<CircleCollider2D>();collider.isTrigger=true;collider.radius=.65f;
        }
        static ItemData Item(string id,string title,string description,Sprite icon)
        {var item=ScriptableObject.CreateInstance<ItemData>();item.id=id;item.displayName=title;item.description=item.examineText=description;item.category=ItemCategory.KeyItem;item.icon=icon;return Save(item,id+".asset");}
        static Sprite Icon(string path,string name){var tex=Import(path);return Save(Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,Mathf.Max(tex.width,tex.height)/.45f),name);}
        static Texture2D Import(string path)
        {var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.isReadable=true;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=4096;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);}
        static T Save<T>(T obj,string name)where T:Object
        {var old=AssetDatabase.LoadAssetAtPath<T>(Generated+name);if(old==null){AssetDatabase.CreateAsset(obj,Generated+name);return obj;}EditorUtility.CopySerialized(obj,old);Object.DestroyImmediate(obj);EditorUtility.SetDirty(old);return old;}
    }
}
