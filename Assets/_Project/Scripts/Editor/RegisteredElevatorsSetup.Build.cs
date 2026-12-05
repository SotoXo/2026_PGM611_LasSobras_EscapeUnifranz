using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace EscapeUNIFRANZ.EditorTools
{
    public static partial class RegisteredElevatorsSetup
    {
        const string LiftRoot="Assets/_Project/Art/Levels/Ascensor/";
        const string Baseline="D:/Unity/EscapeGrupo/Builds/RegisteredElevatorsBefore/OriginalMaps/";
        [Serializable]sealed class Timing{public TimedFrame[] frames;}
        [Serializable]sealed class TimedFrame{public int duration;}
        static int Floor(string scene)=>scene=="Z07_Aula2"?2:scene=="Z08_Piso3Aulas"?3:scene=="Z09_Piso4Aulas"?4:scene=="Z10_Piso5Aulas"?5:1;
        public static string MapFolder(int floor)=>"Assets/_Project/Art/Levels/"+(floor==1?"Piso_1_PlantaBaja":"Piso_"+floor+"_Aulas")+"/Mapa/";
        public static string FrameFolder(int floor)=>LiftRoot+(floor==1?"Ascensor_plantabaja/Recortado_24x33/":floor==2?"Ascensor piso 2/Recortado_36x43/":"Ascensor piso 3_4_5/Recortado_50x69/");
        public static RectInt AuthoredRect(int floor)=>floor==1?new RectInt(281,78,24,33):floor==2?new RectInt(407,134,36,43):floor==4?new RectInt(530,179,50,69):new RectInt(530,180,50,69);
        static Texture2D Import(string path,float ppu)
        {
            var i=(TextureImporter)AssetImporter.GetAtPath(path);i.textureType=TextureImporterType.Sprite;i.spritePixelsPerUnit=ppu;i.isReadable=true;i.filterMode=FilterMode.Point;i.mipmapEnabled=false;i.npotScale=TextureImporterNPOTScale.None;i.textureCompression=TextureImporterCompression.Uncompressed;i.maxTextureSize=4096;i.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Texture2D ReadBaseline(int floor,string name)
        {var t=new Texture2D(2,2,TextureFormat.RGBA32,false);t.LoadImage(File.ReadAllBytes(Baseline+floor+"/"+name+".png"));return t;}
        static T Save<T>(T value,string path)where T:Object
        {var old=AssetDatabase.LoadAssetAtPath<T>(path);if(old==null)AssetDatabase.CreateAsset(value,path);else{EditorUtility.CopySerialized(value,old);Object.DestroyImmediate(value);value=old;}return value;}
        static Texture2D Texture(Color32[] pixels,int w,int h,string path)
        {var t=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};t.SetPixels32(pixels);t.Apply();return Save(t,path);}
        static Sprite Sprite(Texture2D t,Rect rect,float ppu,string path)=>Save(UnityEngine.Sprite.Create(t,rect,Vector2.zero,ppu,0,SpriteMeshType.FullRect),path);
        static bool IsMapRenderer(SpriteRenderer s,int w,int h)=>s.sprite!=null&&s.sprite.texture.width==w&&s.sprite.texture.height==h&&(s.name.StartsWith("Wall_")||s.name.StartsWith("Muros_")||s.name.StartsWith("Prop_")||s.name.StartsWith("Objeto_")||s.name.StartsWith("Mueble_")||s.name.StartsWith("Piso")||s.name.StartsWith("Suelo_"));
        static Color32[] Canvas(IEnumerable<SpriteRenderer> renderers,int w,int h,float ppu)
        {
            var canvas=new Color32[w*h];
            foreach(var s in renderers.Where(s=>s.enabled))
            {
                var sprite=s.sprite;var rect=sprite.rect;var t=sprite.texture;var pixels=t.GetPixels32();
                int ox=Mathf.RoundToInt(s.transform.position.x*ppu-sprite.pivot.x),oy=Mathf.RoundToInt(s.transform.position.y*ppu-sprite.pivot.y);
                for(int y=0;y<(int)rect.height;y++)for(int x=0;x<(int)rect.width;x++)
                {int dx=ox+x,dy=oy+y;if(dx<0||dy<0||dx>=w||dy>=h)continue;canvas[dy*w+dx]=pixels[((int)rect.y+y)*t.width+(int)rect.x+x];}
            }
            return canvas;
        }
        static bool Same(Color32 a,Color32 b)=>a.r==b.r&&a.g==b.g&&a.b==b.b&&a.a==b.a;
        static void PreserveErasedPixels(Color32[] next,Color32[] original,Color32[] live)
        {for(int i=0;i<next.Length;i++)if(original[i].a>128&&live[i].a<128)next[i]=Color.clear;}
        static bool[,] ExistingMask(ZoneContext zone,string name,int w,int h,float ppu)
        {
            var mask=new bool[w,h];var owner=zone.GetComponentsInChildren<CompositeCollider2D>().Single(c=>c.name==name);
            foreach(var polygon in owner.GetComponentsInChildren<PolygonCollider2D>())for(int n=0;n<polygon.pathCount;n++)
            {
                var points=polygon.GetPath(n).Select(p=>(Vector2)polygon.transform.TransformPoint(p+polygon.offset)*ppu).ToArray();
                int x0=Mathf.Clamp(Mathf.RoundToInt(points.Min(p=>p.x)),0,w),x1=Mathf.Clamp(Mathf.RoundToInt(points.Max(p=>p.x)),0,w),y0=Mathf.Clamp(Mathf.RoundToInt(points.Min(p=>p.y)),0,h),y1=Mathf.Clamp(Mathf.RoundToInt(points.Max(p=>p.y)),0,h);
                for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)mask[x,y]=true;
            }
            return mask;
        }
        static bool[,] FurnitureMask(Texture2D source)
        {
            var mask=new bool[source.width,source.height];var pixels=source.GetPixels32();
            foreach(var r in Aula2MapBuilder.Furniture(source))
            {
                bool bench=r.width>r.height*1.7f&&r.width>=20;int height=bench?2:Mathf.Max(2,Mathf.RoundToInt(r.height*.4f));int bottom=bench?(int)r.yMax-height:(int)r.y;
                for(int y=bottom;y<bottom+height;y++)for(int x=(int)r.x;x<r.xMax;x++)if(pixels[y*source.width+x].a>128)mask[x,y]=true;
            }
            return mask;
        }
        static void ClearRect(Color32[] pixels,int w,int h,RectInt r)
        {for(int y=Mathf.Max(0,r.yMin);y<Mathf.Min(h,r.yMax);y++)for(int x=Mathf.Max(0,r.xMin);x<Mathf.Min(w,r.xMax);x++)pixels[y*w+x]=Color.clear;}
        static void LiftClearance(bool[,] mask,RectInt r)
        {
            for(int y=r.yMin+2;y<Mathf.Min(mask.GetLength(1),r.yMax+10);y++)for(int x=r.xMin+3;x<r.xMax-3;x++)mask[x,y]=false;
            for(int y=r.yMin;y<r.yMax;y++)for(int x=r.xMin;x<r.xMax;x++)if(x<r.xMin+3||x>=r.xMax-3||y<r.yMin+2)mask[x,y]=true;
        }
        static SpriteRenderer Draw(Transform art,string name,Texture2D texture,Rect rect,float ppu,string folder,string layer="World")
        {
            var o=new GameObject(name);o.transform.SetParent(art,false);o.transform.localPosition=new Vector2(rect.x,rect.y)/ppu;
            var s=o.AddComponent<SpriteRenderer>();s.sprite=Sprite(texture,rect,ppu,folder+name+".asset");s.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Levels/GroupWorldLit.mat");s.sortingLayerName=layer;s.sortingOrder=layer=="Ground"?0:WorldYSort2D.Order(rect.y/ppu);
            if(name.StartsWith("Objeto_")||name.StartsWith("Mueble_")||name.StartsWith("Prop_"))o.AddComponent<WorldObjectOcclusion2D>();return s;
        }
        public static void Build()
        {
            foreach(var name in Scenes)
            {
                int floor=Floor(name);float ppu=floor==1?610f/30f:32f;string map=MapFolder(floor),generated=map+"AscensorIntegrado/";
                Directory.CreateDirectory(generated);AssetDatabase.Refresh();
                var ground=Import(map+"piso.png",ppu);var walls=Import(map+"muros.png",ppu);var objects=Import(map+"objetos.png",ppu);int w=ground.width,h=ground.height;
                var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/"+name+".unity");var zone=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ZoneContext>()).Single();var art=zone.transform.Find("GroupLevelArt");
                var oldWalls=ReadBaseline(floor,"muros");var oldObjects=ReadBaseline(floor,"objetos");
                var exit=zone.GetComponentsInChildren<ZoneExitInteractable>().Single(e=>e.elevatorAnimation!=null);var lift=exit.elevatorAnimation;
                var originalRenderers=art.GetComponentsInChildren<SpriteRenderer>().Where(s=>IsMapRenderer(s,w,h)).ToArray();
                bool Wall(SpriteRenderer s)=>s.name.StartsWith("Wall_")||s.name.StartsWith("Muros_");
                bool Furniture(SpriteRenderer s)=>s.name.StartsWith("Prop_")||s.name.StartsWith("Objeto_")||s.name.StartsWith("Mueble_");
                var wallPixels=walls.GetPixels32();var objectPixels=objects.GetPixels32();var oldWallPixels=oldWalls.GetPixels32();var oldObjectPixels=oldObjects.GetPixels32();
                PreserveErasedPixels(wallPixels,oldWallPixels,Canvas(originalRenderers.Where(Wall),w,h,ppu));
                PreserveErasedPixels(objectPixels,oldObjectPixels,Canvas(originalRenderers.Where(Furniture),w,h,ppu));
                var rect=AuthoredRect(floor);ClearRect(wallPixels,w,h,rect);ClearRect(objectPixels,w,h,rect);
                var liveWalls=Texture(wallPixels,w,h,generated+"MurosActualizados.asset");var liveObjects=Texture(objectPixels,w,h,generated+"ObjetosActualizados.asset");
                var physical=ExistingMask(zone,"WorldCollision_Authored",w,h,ppu);var shadow=ExistingMask(zone,"WallShadows",w,h,ppu);var oldBases=FurnitureMask(oldObjects);var newBases=FurnitureMask(objects);var groundPixels=ground.GetPixels32();var newWallPixels=walls.GetPixels32();
                var dirty=new bool[w,h];
                foreach(var source in new[]{oldObjects,objects})foreach(var r in Aula2MapBuilder.Furniture(source))
                {
                    bool changed=false;for(int y=(int)r.y;y<r.yMax&&!changed;y++)for(int x=(int)r.x;x<r.xMax;x++)if(!Same(oldObjectPixels[y*w+x],objects.GetPixel(x,y))){changed=true;break;}
                    if(changed)for(int y=(int)r.y;y<r.yMax;y++)for(int x=(int)r.x;x<r.xMax;x++)dirty[x,y]=true;
                }
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                {
                    int i=y*w+x;bool wallChanged=(oldWallPixels[i].a>128)!=(newWallPixels[i].a>128);
                    if(wallChanged){shadow[x,y]=wallPixels[i].a>128;physical[x,y]=shadow[x,y]||newBases[x,y]||groundPixels[i].a<128&&physical[x,y];}
                    else if(dirty[x,y]&&(oldBases[x,y]||newBases[x,y]))physical[x,y]=(wallPixels[i].a>128&&physical[x,y])||newBases[x,y]||groundPixels[i].a<128&&physical[x,y];
                }
                LiftClearance(physical,rect);LiftClearance(shadow,rect);
                if(floor==1){ClearGroundLaneMasks(zone,physical,ppu);ClearGroundLaneMasks(zone,shadow,ppu);}
                foreach(var factory in zone.GetComponentsInChildren<TimedCartFactory>())
                    foreach(var route in factory.routes)for(int i=1;i<route.points.Length;i++)
                    {
                        Vector2 from=route.points[i-1].position,to=route.points[i].position;int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(from,to)/.08f));
                        for(int step=0;step<=steps;step++)
                        {
                            Vector2 point=Vector2.Lerp(from,to,step/(float)steps);var clearance=new RectInt(Mathf.FloorToInt((point.x-.4f)*ppu),Mathf.FloorToInt((point.y-.15f)*ppu),Mathf.CeilToInt(.8f*ppu),Mathf.CeilToInt(.65f*ppu));
                            for(int y=Mathf.Max(0,clearance.yMin);y<Mathf.Min(h,clearance.yMax);y++)for(int x=Mathf.Max(0,clearance.xMin);x<Mathf.Min(w,clearance.xMax);x++)physical[x,y]=false;
                        }
                    }
                foreach(var renderer in originalRenderers)
                {
                    if(renderer.transform.childCount>0||renderer.GetComponents<Collider2D>().Length>0)
                    {renderer.enabled=false;renderer.name="Base_Dinamica_"+renderer.name;var occlusion=renderer.GetComponent<WorldObjectOcclusion2D>();if(occlusion!=null)occlusion.enabled=false;}
                    else Object.DestroyImmediate(renderer.gameObject);
                }
                Draw(art,floor==1?"Suelo_000":"Piso",ground,new Rect(0,0,w,h),ppu,generated,"Ground");
                for(int y=0;y<h;y+=8)Draw(art,floor==1?"Wall_"+y.ToString("D3"):"Muros_"+y,liveWalls,new Rect(0,y,w,Mathf.Min(8,h-y)),ppu,generated);
                var furniture=Aula2MapBuilder.Furniture(liveObjects);for(int i=0;i<furniture.Count;i++)Draw(art,(floor==1?"Prop_":floor==2?"Mueble_":"Objeto_")+i,liveObjects,furniture[i],ppu,generated);
                foreach(var group in new[]{"WorldCollision_Authored","WallShadows"})
                {
                    var old=zone.GetComponentsInChildren<CompositeCollider2D>().Single(c=>c.name==group);var parent=old.transform.parent;Object.DestroyImmediate(old.gameObject);
                    var target=new GameObject(group).transform;target.SetParent(parent,false);var composite=Aula2MapBuilder.BuildColliders(target,group=="WallShadows"?shadow:physical,group=="WallShadows");
                    // Convert source vertices before baking; scaling a baked composite
                    // can apply the ground-floor pixel scale twice in Unity physics.
                    if(floor==1)
                    {
                        foreach(var polygon in target.GetComponentsInChildren<PolygonCollider2D>())for(int path=0;path<polygon.pathCount;path++)polygon.SetPath(path,polygon.GetPath(path).Select(p=>p*(32f/ppu)).ToArray());
                        composite.GenerateGeometry();
                    }
                    if(group=="WallShadows"){composite.isTrigger=true;composite.excludeLayers=~0;var caster=target.gameObject.AddComponent<UnityEngine.Rendering.Universal.ShadowCaster2D>();caster.castingOption=UnityEngine.Rendering.Universal.ShadowCaster2D.ShadowCastingOptions.CastAndSelfShadow;caster.trimEdge=0;var d=new SerializedObject(caster);d.FindProperty("m_ShadowShape2DProvider").managedReferenceValue=new StaticWallShadowProvider();d.ApplyModifiedPropertiesWithoutUndo();}
                }
                Physics2D.SyncTransforms();
                foreach(var robot in zone.GetComponentsInChildren<EscapeUNIFRANZ.Hazards.MiniAutoController>())
                {
                    var mover=new SerializedObject(robot.GetComponent<EscapeUNIFRANZ.Hazards.PatrolMover2D>());var path=mover.FindProperty("path").objectReferenceValue as EscapeUNIFRANZ.Hazards.PatrolPath2D;if(path==null)continue;
                    for(int n=0;n<path.Count;n++)if(Physics2D.OverlapCircleAll(path.GetPoint(n),.16f).Any(c=>!c.isTrigger&&!c.transform.IsChildOf(robot.transform)))Debug.Log("MAP_PATROL_BLOCKED "+name+" "+robot.name+" point="+n+" at="+path.GetPoint(n));
                }
                ConfigureCabin(zone,art,exit,floor,ppu,rect,generated);
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Object.DestroyImmediate(oldWalls);Object.DestroyImmediate(oldObjects);
                Debug.Log("REGISTERED_LIFT "+name+" floor="+floor+" marker="+lift.cabinCenter+" rect="+rect+" objects="+furniture.Count);
            }
            Previews();AssetDatabase.SaveAssets();Debug.Log("REGISTERED_ELEVATORS_OK maps=5 scenes=7 opening=10 closing=10 markerBoarding=true");
        }
        static void ConfigureCabin(ZoneContext zone,Transform art,ZoneExitInteractable exit,int floor,float ppu,RectInt rect,string generated)
        {
            var lift=exit.elevatorAnimation;var old=lift.doorRenderer.gameObject;Object.DestroyImmediate(old);
            var floorName=floor==1?"piso":"capa_1";string frames=FrameFolder(floor);var plate=Import(frames+"capas/"+floorName+".png",ppu);
            var platePixels=plate.GetPixels32();if(floor==1)Over(platePixels,Import(frames+"capas/punto_central.png",ppu).GetPixels32());
            var open=Import(frames+"abierto.png",ppu);var marker=Marker(open);
            var plateTexture=Texture(platePixels,rect.width,rect.height,generated+"SueloCabina.asset");
            var plateRenderer=Draw(art,"Ascensor_Suelo",plateTexture,new Rect(0,0,rect.width,rect.height),ppu,generated,"Ground");plateRenderer.transform.localPosition=new Vector2(rect.x,rect.y)/ppu;plateRenderer.sortingOrder=5;
            Sprite[] Sequence(string action)
            {
                var doors=Import(frames+"capas/"+(floor==1?"puertas":"capa_2")+"_spritesheet.png",ppu);var front=Import(frames+"capas/"+(floor==1?"marco":"capa_3")+"_spritesheet.png",ppu);
                var opening=doors.GetPixels32();Over(opening,front.GetPixels32());
                // Layer sheets contain the opening sequence; closing uses its authored reverse.
                var pixels=new Color32[opening.Length];int width=doors.width;
                for(int index=0;index<10;index++)for(int y=0;y<rect.height;y++)for(int x=0;x<rect.width;x++)pixels[y*width+index*rect.width+x]=opening[y*width+(action=="abrir"?index:9-index)*rect.width+x];
                var texture=Texture(pixels,width,rect.height,generated+action+"_Puertas.asset");
                return Enumerable.Range(0,10).Select(i=>Sprite(texture,new Rect(i*rect.width,0,rect.width,rect.height),ppu,generated+action+"_"+i+".asset")).ToArray();
            }
            lift.frames=Sequence("abrir");lift.closingFrames=Sequence("cerrar");lift.frameSeconds=JsonUtility.FromJson<Timing>(File.ReadAllText(frames+"abrir_frames.json")).frames.Select(f=>f.duration/1000f).ToArray();lift.closingFrameSeconds=JsonUtility.FromJson<Timing>(File.ReadAllText(frames+"cerrar_frames.json")).frames.Select(f=>f.duration/1000f).ToArray();
            var owner=new GameObject("AnimatedElevatorDoor");owner.transform.SetParent(art,false);owner.transform.localPosition=new Vector2(rect.x,rect.y)/ppu;
            lift.doorRenderer=owner.AddComponent<SpriteRenderer>();lift.doorRenderer.sprite=lift.frames[0];lift.doorRenderer.sharedMaterial=plateRenderer.sharedMaterial;lift.doorRenderer.sortingLayerName="World";
            lift.cabinCenter=art.TransformPoint((new Vector2(rect.x,rect.y)+marker)/ppu);lift.cabinBounds=new Rect((rect.x+3)/ppu,(rect.y+2)/ppu,(rect.width-6)/ppu,(rect.height-4)/ppu);
            lift.doorRenderer.sortingOrder=WorldYSort2D.Order(lift.cabinCenter.y+.65f);lift.entranceAtTop=true;lift.boardingDepth=.1f;lift.requireBoardingMarker=true;lift.boardingMarkerRadius=.12f;
            exit.transform.position=new Vector2(lift.cabinCenter.x,lift.cabinBounds.yMax-.3f);
            var arrival=zone.GetComponentsInChildren<SpawnPoint>().Single(s=>s.SpawnId==(floor==1?"from_aula2_elevator":"from_elevator"));arrival.transform.position=lift.cabinCenter;
            Debug.Log("LIFT_MARKER_PIXEL "+floor+" "+marker+" world="+lift.cabinCenter);
        }
        static Vector2 Marker(Texture2D open)
        {
            var p=open.GetPixels32();int max=0;Vector2 sum=Vector2.zero;int count=0;
            for(int y=0;y<open.height/2;y++)for(int x=open.width/2-3;x<=open.width/2+3;x++){var c=p[y*open.width+x];if(c.a>128)max=Mathf.Max(max,c.r+c.g+c.b);}
            for(int y=0;y<open.height/2;y++)for(int x=open.width/2-3;x<=open.width/2+3;x++){var c=p[y*open.width+x];if(c.a>128&&c.r+c.g+c.b>=max-10){sum+=new Vector2(x+.5f,y+.5f);count++;}}
            if(count==0)throw new InvalidOperationException("No se encontró el punto del ascensor");return sum/count;
        }
        static void Over(Color32[] target,Color32[] layer){for(int i=0;i<target.Length;i++)if(layer[i].a>128)target[i]=layer[i];}
        static void Previews()
        {
            for(int floor=1;floor<=5;floor++)
            {
                var map=MapFolder(floor);float ppu=floor==1?610f/30:32;var ground=Import(map+"piso.png",ppu);var pixels=ground.GetPixels32();
                foreach(var name in new[]{"objetos.png","muros.png","decoracion.png","chatarra_puerta.png","ascensor.png"})if(File.Exists(map+name))Over(pixels,Import(map+name,ppu).GetPixels32());
                var t=new Texture2D(ground.width,ground.height,TextureFormat.RGBA32,false);t.SetPixels32(pixels);t.Apply();File.WriteAllBytes(map+"MapaCompleto.png",t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(map+"MapaCompleto.png");
            }
            FloorMapArtSetup.Build();
        }
    }
}
