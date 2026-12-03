using System;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.Encounters;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.World;
using EscapeUNIFRANZ.Narrative;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace EscapeUNIFRANZ.EditorTools
{
    public static class HackerRoomSetup
    {
        const string Root = "Assets/_Project/Art/Levels/Piso_3_Aulas/";
        const string Source = Root + "Hacker_muro_y_ojo_animados/";
        const string Generated = Root + "Mapa/HackerGenerado/";
        [Serializable] class Sheet { public Frame[] frames; }
        [Serializable] class Frame { public Cell frame; public int duration; }
        [Serializable] class Cell { public int x,y,w,h; }

        public static void Build()
        {
            Directory.CreateDirectory(Generated); AssetDatabase.Refresh();
            var broken = Import(Root + "Mapa/muros_rotos.png");
            var pixels = broken.GetPixels32();
            for (int y = 736-398; y < 736-354; y++) for (int x = 984; x < 1168; x++) pixels[y*1248+x] = Color.clear;
            var runtimeWalls = new Texture2D(1248,736,TextureFormat.RGBA32,false);
            runtimeWalls.SetPixels32(pixels); runtimeWalls.Apply(); runtimeWalls.filterMode = FilterMode.Point;
            runtimeWalls = Save(runtimeWalls, "MurosSinTramo.asset");
            RefreshUpperMapsSetup.RefreshFloor(3, null, runtimeWalls, broken);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var zone = scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
            foreach (var rupture in zone.GetComponentsInChildren<CrabRoomRupture>(true))
            {
                foreach (var hole in (rupture.middleHoles??Array.Empty<BoxCollider2D>()).Concat(rupture.finalHoles??Array.Empty<BoxCollider2D>()).Distinct())
                    if (hole!=null && !hole.transform.IsChildOf(rupture.transform)) Object.DestroyImmediate(hole.gameObject);
                Object.DestroyImmediate(rupture.gameObject);
            }
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Levels/GroupWorldLit.mat");
            var decor = zone.transform.Find("Decoracion_Autor");
            if (decor==null) { decor=new GameObject("Decoracion_Autor").transform; decor.SetParent(zone.transform,false); decor.gameObject.AddComponent<SpriteRenderer>(); }
            var decorRenderer = decor.GetComponent<SpriteRenderer>(); decorRenderer.sprite=SpriteAsset(Import(Root+"Mapa/decoracion.png"),new Rect(0,0,1248,736),"Decoracion.asset");
            decorRenderer.sharedMaterial=material; decorRenderer.sortingLayerName="Decals"; decorRenderer.sortingOrder=30;
            var old = zone.transform.Find("Habitacion_Hacker"); if(old!=null)Object.DestroyImmediate(old.gameObject);
            var owner = new GameObject("Habitacion_Hacker"); owner.transform.SetParent(zone.transform,false);
            owner.transform.position=new Vector2(1076f/32,(736-367f)/32);
            var wall = owner.AddComponent<BombBreakableWall>();
            var trigger=owner.AddComponent<BoxCollider2D>();trigger.isTrigger=true;trigger.size=new Vector2(5.75f,1.25f);
            var settings=new SerializedObject(wall);settings.FindProperty("priority").intValue=25;settings.ApplyModifiedPropertiesWithoutUndo();
            wall.wallFrames=Load("muro_explosion_sprites.png","muro_explosion_sprites.json","Muro",out var wallTimes);wall.wallSeconds=wallTimes;
            wall.eyeFrames=Load("pantallas_ojo_rojo_sprites.png","pantallas_ojo_rojo_sprites.json","Ojo",out var eyeTimes);wall.eyeSeconds=eyeTimes;
            wall.wallVisual=Render(owner.transform,"Muro",new Vector2(964f/32,(736-284-128f)/32),wall.wallFrames[0],material,WorldYSort2D.Order((736-380f)/32));
            wall.eyeVisual=Render(owner.transform,"Ojo_Pantallas",new Vector2(984f/32,(736-226-50f)/32),wall.eyeFrames[0],material,WorldYSort2D.Order((736-276f)/32)+1);wall.eyeVisual.enabled=false;
            wall.plantAnchor=new GameObject("Colocar_Bomba").transform;wall.plantAnchor.SetParent(owner.transform,false);wall.plantAnchor.position=new Vector2(1076f/32,(736-384f)/32);
            wall.chargeLabel=BombMineSeparationSetup.ChargeLabel(owner.transform,wall.plantAnchor.position);
            var closedMask=new bool[1248,736];for(int y=736-380;y<736-354;y++)for(int x=984;x<1168;x++)closedMask[x,y]=true;
            var solid=new GameObject("Muro_Cerrado").transform;solid.SetParent(owner.transform,false);solid.position=Vector3.zero;Aula2MapBuilder.BuildColliders(solid,closedMask);
            var shadow=new GameObject("Sombra_Muro_Cerrado").transform;shadow.SetParent(solid,false);
            var outline=Aula2MapBuilder.BuildColliders(shadow,closedMask,true);outline.isTrigger=true;outline.excludeLayers=~0;
            var caster=shadow.gameObject.AddComponent<ShadowCaster2D>();caster.castingOption=ShadowCaster2D.ShadowCastingOptions.CastAndSelfShadow;
            var sd=new SerializedObject(caster);sd.FindProperty("m_ShadowShape2DProvider").managedReferenceValue=new StaticWallShadowProvider();sd.ApplyModifiedPropertiesWithoutUndo();wall.closedGeometry=solid.gameObject;
            var crabs=zone.GetComponentsInChildren<MechanicalCrabController>();
            Vector2[] positions={new Vector2(32.4f,9),new Vector2(34.8f,10)};
            for(int i=0;i<crabs.Length;i++){crabs[i].transform.position=positions[i];crabs[i].room=new Rect(31,7.8f,5.1f,3.1f);crabs[i].visual.sortingOrder=WorldYSort2D.Order(positions[i].y);}
            var rescue=zone.GetComponentsInChildren<UpperFloorActor>().Single(a=>a.role==UpperActorRole.Rescue);rescue.transform.position=new Vector2(31.7f,8.5f);rescue.rescueTargets=crabs;
            var bin=zone.GetComponentsInChildren<TrashBinInteractable>().Single(b=>b.refillCans);bin.transform.position=new Vector2(36.2f,10.2f);
            var supply=new GameObject("Kit_Para_Bomba");supply.transform.SetParent(owner.transform,false);supply.transform.position=new Vector2(31.7f,10.2f);
            var pickup=supply.AddComponent<CraftSupplyPickup>();pickup.item=AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Art/Shared/Generated/Misiones/electronics_box.asset");pickup.pickupId="piso3_hacker_wall_kit";
            var sr=supply.AddComponent<SpriteRenderer>();sr.sprite=pickup.item.icon;sr.sharedMaterial=material;sr.sortingLayerName="World";sr.sortingOrder=WorldYSort2D.Order(supply.transform.position.y);
            var pickupBox=supply.AddComponent<BoxCollider2D>();pickupBox.isTrigger=true;pickupBox.size=Vector2.one*.7f;
            foreach(var supplyBin in zone.GetComponentsInChildren<TrashBinInteractable>())ClearBinFront(supplyBin,crabs);
            Physics2D.SyncTransforms();EditorSceneManager.SaveScene(scene);FloorMapArtSetup.Build();AssetDatabase.SaveAssets();Debug.Log("HACKER_ROOM_OK crabs=2 eyeDelay=3 bombOnly=true rupture=false");
        }
        static void ClearBinFront(TrashBinInteractable bin,MechanicalCrabController[] crabs)
        {
            Vector2 start=bin.transform.position,best=start;float score=float.MaxValue;
            for(float y=-.75f;y<=.75f;y+=.125f)for(float x=-.75f;x<=.75f;x+=.125f)
            {
                float distance=x*x+y*y;if(distance>=score)continue;var p=start+new Vector2(x,y);
                if(bin.refillCans&&!(new Rect(31.2f,8.1f,5.2f,2.6f)).Contains(p))continue;
                bin.transform.position=p;Physics2D.SyncTransforms();
                if(Physics2D.OverlapBoxAll(p+Vector2.down*.27f,new Vector2(.38f,.22f),0).Concat(Physics2D.OverlapBoxAll(p+Vector2.up*.11f,new Vector2(.44f,.22f),0)).Any(c=>!c.isTrigger&&!c.transform.IsChildOf(bin.transform)))continue;
                bool blocked=false;
                if(bin.refillCans)foreach(var crab in crabs)
                    foreach(var corner in new[]{new Vector2(crab.room.xMin+.8f,crab.room.yMin+.8f),new Vector2(crab.room.xMax-.8f,crab.room.yMin+.8f),new Vector2(crab.room.xMax-.8f,crab.room.yMax-.8f),new Vector2(crab.room.xMin+.8f,crab.room.yMax-.8f)})
                        if(Physics2D.OverlapBoxAll(corner+Vector2.up*.18f,new Vector2(.85f,.45f),0).Any(c=>!c.isTrigger&&c.GetComponentInParent<MechanicalCrabController>()==null))blocked=true;
                if(!blocked){best=p;score=distance;}
            }
            if(score==float.MaxValue)throw new InvalidOperationException("Basurero sin acceso: "+bin.name);
            bin.transform.position=best;Physics2D.SyncTransforms();if(best!=start)Debug.Log("HACKER_BIN_REPOSITIONED "+start+" -> "+best);
        }
        static SpriteRenderer Render(Transform parent,string name,Vector2 position,Sprite sprite,Material material,int order)
        {var obj=new GameObject(name);obj.transform.SetParent(parent,false);obj.transform.position=position;var sr=obj.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=material;sr.sortingLayerName="World";sr.sortingOrder=order;return sr;}
        static Texture2D Import(string path)
        {var i=(TextureImporter)AssetImporter.GetAtPath(path);if(i==null)throw new InvalidOperationException(path);i.textureType=TextureImporterType.Sprite;i.spriteImportMode=SpriteImportMode.Single;i.spritePixelsPerUnit=32;i.isReadable=true;i.npotScale=TextureImporterNPOTScale.None;i.filterMode=FilterMode.Point;i.mipmapEnabled=false;i.textureCompression=TextureImporterCompression.Uncompressed;i.maxTextureSize=4096;i.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);}
        static Sprite[] Load(string png,string json,string key,out float[] seconds)
        {var texture=Import(Source+png);var sheet=JsonUtility.FromJson<Sheet>(File.ReadAllText(Source+json));seconds=sheet.frames.Select(f=>f.duration/1000f).ToArray();return sheet.frames.Select((f,i)=>SpriteAsset(texture,new Rect(f.frame.x,texture.height-f.frame.y-f.frame.h,f.frame.w,f.frame.h),key+"_"+i+".asset")).ToArray();}
        static Sprite SpriteAsset(Texture2D texture,Rect rect,string name)=>Save(Sprite.Create(texture,rect,Vector2.zero,32),name);
        static T Save<T>(T value,string name) where T:Object
        {value.name=Path.GetFileNameWithoutExtension(name);var old=AssetDatabase.LoadAssetAtPath<T>(Generated+name);if(old==null){AssetDatabase.CreateAsset(value,Generated+name);return value;}EditorUtility.CopySerialized(value,old);Object.DestroyImmediate(value);EditorUtility.SetDirty(old);return old;}
    }
}
