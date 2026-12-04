using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Encounters;
using EscapeUNIFRANZ.Map;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class CampaignRouteSetup
    {
        public const string KeyPath="Assets/_Project/Data/Narrative/Items/floor3_access_key.asset";
        public static readonly string[] Scenes={"Z00_Entrada","Z01_Hall","Z02_ARCA","Z07_Aula2","Z08_Piso3Aulas","Z09_Piso4Aulas","Z10_Piso5Aulas"};
        static ZoneContext Zone(UnityEngine.SceneManagement.Scene scene)=>scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ZoneContext>()).Single();
        public static void Build()
        {
            var key=AssetDatabase.LoadAssetAtPath<ItemData>(KeyPath);if(key==null){key=ScriptableObject.CreateInstance<ItemData>();AssetDatabase.CreateAsset(key,KeyPath);}
            key.id=GameState.ThirdFloorKey;key.displayName="Llave del piso 3";key.description=key.examineText="Abre el acceso al piso 3 desde la escalera central del piso 4. Se recoge después de apagar la fábrica.";key.category=ItemCategory.KeyItem;key.consumable=false;
            var keyPng=Directory.GetFiles("Assets/_Project/Art/Items/Llave_Anterior","*.png").First().Replace('\\','/');key.icon=AssetDatabase.LoadAllAssetsAtPath(keyPng).OfType<Sprite>().FirstOrDefault();if(key.icon==null)key.icon=AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Data/Narrative/Items/key.asset").icon;EditorUtility.SetDirty(key);
            var boot=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity");var session=boot.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<GameSessionController>()).Single();
            var director=session.GetComponent<CampaignDirector>()??session.gameObject.AddComponent<CampaignDirector>();director.session=session;
            var narrative=session.GetComponent<NarrativeController>();var catalog=new SerializedObject(narrative);var list=catalog.FindProperty("itemCatalog");
            if(!Enumerable.Range(0,list.arraySize).Any(i=>list.GetArrayElementAtIndex(i).objectReferenceValue==key)){list.arraySize++;list.GetArrayElementAtIndex(list.arraySize-1).objectReferenceValue=key;catalog.ApplyModifiedPropertiesWithoutUndo();}
            EditorSceneManager.MarkSceneDirty(boot);EditorSceneManager.SaveScene(boot);
            foreach(var name in Scenes)
            {
                var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/"+name+".unity");var zone=Zone(scene);int floor=name=="Z07_Aula2"?2:name=="Z08_Piso3Aulas"?3:name=="Z09_Piso4Aulas"?4:name=="Z10_Piso5Aulas"?5:1;
                var guides=zone.GetComponent<CampaignZoneGuides>()??zone.gameObject.AddComponent<CampaignZoneGuides>();guides.floor=floor;var points=new List<CampaignZoneGuides.Point>();
                void Add(string kind,Transform target){if(target!=null)points.Add(new CampaignZoneGuides.Point{kind=kind,target=target});}
                foreach(var stairs in zone.GetComponentsInChildren<UStairway>())
                {
                    if(!stairs.CanTravel(true)&&!stairs.CanTravel(false)){var unused=stairs.transform.Find("Checkpoint_Salida");if(unused!=null)Object.DestroyImmediate(unused.gameObject);stairs.exitCheckpoint=null;continue;}
                    var checkpoint=stairs.transform.Find("Checkpoint_Salida");if(checkpoint==null){checkpoint=new GameObject("Checkpoint_Salida").transform;checkpoint.SetParent(stairs.transform,false);}
                    checkpoint.position=Free(zone,stairs.transform.TransformPoint(new Vector2(stairs.rightFlight.center.x,stairs.rightFlight.yMax+.6f)),1.5f);
                    var spawn=checkpoint.GetComponent<SpawnPoint>()??checkpoint.gameObject.AddComponent<SpawnPoint>();var s=new SerializedObject(spawn);s.FindProperty("spawnId").stringValue="checkpoint_stairs_"+stairs.routeId;s.ApplyModifiedPropertiesWithoutUndo();stairs.exitCheckpoint=spawn;
                    if(stairs.CanTravel(true))Add("stairs_down",checkpoint);if(stairs.CanTravel(false))Add("stairs_up",checkpoint);
                    var marker=checkpoint.GetComponent<MinimapTrackable2D>()??checkpoint.gameObject.AddComponent<MinimapTrackable2D>();marker.displayName="Salida de escaleras · checkpoint";var m=new SerializedObject(marker);m.FindProperty("markerId").stringValue="campaign_checkpoint_"+stairs.routeId;m.FindProperty("checkpointId").stringValue=spawn.SpawnId;m.ApplyModifiedPropertiesWithoutUndo();
                }
                foreach(var elevator in zone.GetComponentsInChildren<ZoneExitInteractable>().Where(e=>e.elevatorAnimation!=null))Add("elevator",elevator.transform);
                bool flashlightAssigned=false;
                foreach(var pickup in zone.GetComponentsInChildren<ItemPickupInteractable>(true))
                {
                    if(pickup.ItemId=="flashlight"){if(flashlightAssigned){pickup.gameObject.SetActive(false);continue;}flashlightAssigned=true;}
                    if(pickup.ItemId=="elevator_power_fuse"||pickup.ItemId=="elevator_core_clearance"){pickup.gameObject.SetActive(false);continue;}
                    Vector2? desired=pickup.ItemId switch{"flashlight"=>new Vector2(2.2f,10.4f),"key"=>new Vector2(8.8f,3.0f),"elevator_circuit_piece"=>new Vector2(20.5f,10.5f),"elevator_repair_kit"=>new Vector2(25.8f,15.4f),"workshop_security_card"=>new Vector2(8.2f,16.7f),"workshop_usb"=>new Vector2(36.6f,18.4f),_=>null};
                    if(desired.HasValue)Move(zone,pickup.transform,desired.Value);
                    string kind=pickup.ItemId switch{"flashlight"=>"flashlight","key"=>"credential","elevator_circuit_piece"=>"piece","elevator_repair_kit"=>"kit","workshop_security_card"=>"factory_card","workshop_usb"=>"usb",_=>null};if(kind!=null)Add(kind,pickup.transform);
                }
                if(floor==4)
                {
                    var old=zone.transform.Find("Llave_Acceso_Piso3");if(old!=null)Object.DestroyImmediate(old.gameObject);
                    var obj=new GameObject("Llave_Acceso_Piso3");obj.transform.SetParent(zone.transform,false);var sr=obj.AddComponent<SpriteRenderer>();sr.sprite=key.icon;sr.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Levels/GroupWorldLit.mat");sr.sortingLayerName="World";obj.transform.localScale=Vector3.one*.7f;
                    var pickup=obj.AddComponent<ItemPickupInteractable>();pickup.item=key;pickup.itemId=key.id;pickup.pickupId="campaign_floor3_key";obj.AddComponent<CircleCollider2D>().isTrigger=true;obj.GetComponent<CircleCollider2D>().radius=.5f;
                    var marker=obj.AddComponent<MinimapTrackable2D>();marker.displayName=key.displayName;marker.pointKind=KnownPointKind.Item;var m=new SerializedObject(marker);m.FindProperty("markerId").stringValue=key.id;m.FindProperty("initiallyDiscovered").boolValue=false;m.ApplyModifiedPropertiesWithoutUndo();
                    Move(zone,obj.transform,new Vector2(22.2f,13.1f));Add("key3",obj.transform);
                }
                int supply=0;
                foreach(var pickup in zone.GetComponentsInChildren<CraftSupplyPickup>())
                {
                    if(pickup.item==null||pickup.item.id!="electronics_box")continue;
                    var desired=floor==3?new Vector2(10.8f,8):floor==4?(supply++==0?new Vector2(12.5f,17.8f):new Vector2(25.5f,16.5f)):new Vector2(2.6f,5.2f);Move(zone,pickup.transform,desired);Add("electronics",pickup.transform);
                }
                foreach(var bin in zone.GetComponentsInChildren<TrashBinInteractable>()){Add("battery",bin.transform);if(bin.hiddenItem!=null&&bin.hiddenItem.id==GameState.BombButtonItemId)Add("button",bin.transform);}
                foreach(var barrier in zone.GetComponentsInChildren<ScrapBombBarrier>())Add("scrap",barrier.transform);
                foreach(var server in zone.GetComponentsInChildren<WorkshopUsbTerminal>())Add(server.shutdown!=null&&server.shutdown.startsFinalEscape?"francis":"factory",server.transform);
                var wall=zone.GetComponentInChildren<BombBreakableWall>();if(wall!=null)Add("hacker_wall",wall.transform);
                int crabId=0;foreach(var crab in zone.GetComponentsInChildren<MechanicalCrabController>(true)){crab.campaignEnemyId="floor3_crab_"+crabId++;Add("crab",crab.transform);}
                var exit=zone.GetComponentInChildren<FinalEscapeExit>();if(exit!=null)Add("exit",exit.transform);
                guides.points=points.ToArray();Physics2D.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Debug.Log("CAMPAIGN_ROUTE_ZONE "+name+" guides="+points.Count);
            }
            AssetDatabase.SaveAssets();Debug.Log("CAMPAIGN_ROUTE_SETUP_OK stages=12 floors=5 elevators3and4=disabled");
        }
        public static bool OnFloor(ZoneContext zone,Vector2 point)
        {
            foreach(var sr in zone.transform.Find("GroupLevelArt").GetComponentsInChildren<SpriteRenderer>())
            {
                if(sr.sprite==null||!(sr.name.StartsWith("Piso")||sr.name.StartsWith("Suelo")))continue;var s=sr.sprite;Vector2 local=sr.transform.InverseTransformPoint(point);var px=local*s.pixelsPerUnit+s.pivot;
                if(px.x<0||px.y<0||px.x>=s.rect.width||px.y>=s.rect.height)continue;if(!s.texture.isReadable||s.texture.GetPixel((int)(s.rect.x+px.x),(int)(s.rect.y+px.y)).a>.5f)return true;
            }
            return false;
        }
        public static Vector2 Free(ZoneContext zone,Vector2 desired,float radius=2)
        {
            Physics2D.SyncTransforms();for(float r=0;r<=radius;r+=.125f)for(int i=0;i<24;i++)
            {var p=desired+new Vector2(Mathf.Cos(i*Mathf.PI/12),Mathf.Sin(i*Mathf.PI/12))*r;if(!OnFloor(zone,p))continue;if(Physics2D.OverlapBoxAll(p+Vector2.up*.13f,new Vector2(.4f,.26f),0).Any(c=>!c.isTrigger))continue;if(!Physics2D.OverlapCircleAll(p,.15f).Any(c=>!c.isTrigger))return p;}
            throw new InvalidOperationException("Sin punto libre cerca de "+desired+" en "+zone.ZoneId);
        }
        public static void Move(ZoneContext zone,Transform item,Vector2 desired)
        {
            var old=item.position;var pickup=item.GetComponent<ItemPickupInteractable>();
            bool doors=pickup==null||pickup.ItemId=="workshop_usb"||pickup.ItemId==GameState.ThirdFloorKey||pickup.ItemId=="elevator_circuit_piece";
            var grid=Grid(zone,Entrance(zone),doors);Vector2 point=Free(zone,desired);bool acceptable=grid.IsReachable(point,.18f);
            if(!acceptable)
            {
                bool found=false;
                for(float r=.125f;r<=4&&!found;r+=.125f)for(int a=0;a<24&&!found;a++)
                {
                    var candidate=desired+new Vector2(Mathf.Cos(a*Mathf.PI/12),Mathf.Sin(a*Mathf.PI/12))*r;
                    if(pickup!=null&&pickup.ItemId=="key"&&!new Rect(3.5f,1.2f,8.2f,4.2f).Contains(candidate))continue;
                    if(!grid.IsReachable(candidate,.18f)||!OnFloor(zone,candidate))continue;
                    try{point=Free(zone,candidate,0);found=true;}catch(InvalidOperationException){}
                }
                if(!found)throw new InvalidOperationException("No hay posición accesible para "+item.name+" cerca de "+desired);
            }
            item.position=point;PrefabUtility.RecordPrefabInstancePropertyModifications(item);var sr=item.GetComponent<SpriteRenderer>();if(sr!=null)sr.sortingOrder=WorldYSort2D.Order(item.position.y);Debug.Log("CAMPAIGN_ITEM "+zone.ZoneId+" "+item.name+" from="+old+" to="+item.position);
        }
        public static Vector2 Entrance(ZoneContext zone)
        {
            var stairs=zone.GetComponentsInChildren<UStairway>().FirstOrDefault(s=>s.exitCheckpoint!=null);if(stairs!=null)return stairs.exitCheckpoint.Position;
            var spawns=zone.GetComponentsInChildren<SpawnPoint>();return spawns.FirstOrDefault(s=>s.SpawnId=="entrada_inicio")?.Position??spawns.First(s=>s.SpawnId==zone.DefaultCheckpointSpawnId).Position;
        }
        public static bool CanReach(ZoneContext zone,Vector2 origin,Vector2 target,bool allowFactory=false)
        {return Grid(zone,origin,allowFactory).IsReachable(target,.18f);}
        static CampaignReleaseAudit.WalkableGrid Grid(ZoneContext zone,Vector2 origin,bool allowFactory)
        {
            Physics2D.SyncTransforms();var obstacles=zone.GetComponentsInChildren<Collider2D>().Where(c=>c.enabled&&!c.isTrigger&&c.GetComponentInParent<CompositeCollider2D>()?.isTrigger!=true&&(c is PolygonCollider2D||c is BoxCollider2D)&&c.name!="WallShadows"&&c.GetComponentInParent<UStairway>()==null&&c.GetComponentInParent<ElevatorDoorAnimation>()==null&&c.GetComponentInParent<EscapeUNIFRANZ.Hazards.MiniAutoController>()==null&&c.GetComponentInParent<MechanicalCrabController>()==null&&(!allowFactory||c.GetComponentInParent<MetalFactoryDoor>()==null&&c.GetComponentInParent<KeyedPassage>()==null)).ToArray();
            var grid=new CampaignReleaseAudit.WalkableGrid(zone.MinimapBounds,obstacles,new Vector2(.38f,.22f),Vector2.up*.13f);
            grid.Fill(origin);return grid;
        }
    }
}
