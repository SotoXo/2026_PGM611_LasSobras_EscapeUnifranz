using System;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.UI;
using EscapeUNIFRANZ.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class OutcomeAndMedicalSetup
    {
        public const string Art="Assets/_Project/Art/UI/Perdiste_Victoria/Pantallas_victoria_derrota/";
        public static void BuildAndPreview(){Build();Preview();}
        public static void Build()
        {
            var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity");
            var view=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<GameFlowView>(true)).Single();var data=new SerializedObject(view);
            Screen(data,"defeatRoot","retryButton","defeatMenuButton","perdiste","reintentar","salir_menu","DefeatCard");
            Screen(data,"victoryRoot","victoryCreditsButton","victoryMenuButton","victoria","creditos","volver_menu","VictoryCard");
            foreach(string field in new[]{"defeatSelectionCursor","victorySelectionCursor"})
            {var marker=(Image)data.FindProperty(field).objectReferenceValue;if(marker!=null)marker.gameObject.SetActive(false);data.FindProperty(field).objectReferenceValue=null;}
            data.ApplyModifiedPropertiesWithoutUndo();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            foreach(string name in new[]{"Z00_Entrada","Z01_Hall","Z02_ARCA","Z09_Piso4Aulas","Z10_Piso5Aulas"})
            {
                scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/"+name+".unity");var zone=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
                foreach(var medical in zone.GetComponentsInChildren<MedicalCabinetInteractable>())MountCabinet(zone,medical);
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();Debug.Log("OUTCOME_AND_MEDICAL_OK nativeUI=640x360 buttons=4 cabinets=1,4,5");
        }
        static Sprite Import(string relative)
        {
            string path=Art+relative+".png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=100;
            importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        static void Screen(SerializedObject view,string rootField,string leftField,string rightField,string art,string leftArt,string rightArt,string oldCard)
        {
            var root=(GameObject)view.FindProperty(rootField).objectReferenceValue;var left=(Button)view.FindProperty(leftField).objectReferenceValue;var right=(Button)view.FindProperty(rightField).objectReferenceValue;
            var old=root.transform.Find("Arte_Resultado");if(old!=null)
            {left.transform.SetParent(root.transform,false);right.transform.SetParent(root.transform,false);Object.DestroyImmediate(old.gameObject);}
            var panel=new GameObject("Arte_Resultado",typeof(RectTransform),typeof(Image));panel.transform.SetParent(root.transform,false);
            var image=panel.GetComponent<Image>();image.sprite=Import(art);image.color=Color.white;image.raycastTarget=false;image.preserveAspect=true;
            var fit=root.GetComponent<OutcomeScreenArtwork>()??root.AddComponent<OutcomeScreenArtwork>();fit.artwork=(RectTransform)panel.transform;
            var background=root.GetComponent<Image>();if(background==null)background=root.AddComponent<Image>();background.sprite=null;background.type=Image.Type.Simple;background.color=Color.black;background.material=null;background.raycastTarget=true;
            foreach(var effect in root.GetComponents<BaseMeshEffect>())effect.enabled=false;
            ConfigureButton(left,panel.transform,leftArt,-120);ConfigureButton(right,panel.transform,rightArt,120);
            left.navigation=new Navigation{mode=Navigation.Mode.Explicit,selectOnRight=right,selectOnDown=right,selectOnLeft=right,selectOnUp=right};
            right.navigation=new Navigation{mode=Navigation.Mode.Explicit,selectOnRight=left,selectOnDown=left,selectOnLeft=left,selectOnUp=left};
            foreach(Transform child in root.transform)if(child!=panel.transform)child.gameObject.SetActive(false);
            panel.SetActive(true);fit.Fit();
        }
        static void ConfigureButton(Button button,Transform parent,string art,float x)
        {
            button.transform.SetParent(parent,false);var rect=(RectTransform)button.transform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=new Vector2(x,-119);rect.sizeDelta=new Vector2(208,38);rect.localScale=Vector3.one;
            foreach(Transform child in button.transform)child.gameObject.SetActive(false);
            foreach(var effect in button.GetComponents<BaseMeshEffect>())effect.enabled=false;
            foreach(var fitter in button.GetComponents<SafeAreaPanel>())fitter.enabled=false;
            var animator=button.GetComponent<Animator>();if(animator!=null)animator.enabled=false;
            var image=button.GetComponent<Image>()??button.gameObject.AddComponent<Image>();image.color=Color.white;image.material=null;image.type=Image.Type.Simple;image.sprite=Import("Botones/"+art+"_normal");image.raycastTarget=true;
            button.targetGraphic=image;button.transition=Selectable.Transition.SpriteSwap;button.spriteState=new SpriteState{highlightedSprite=Import("Botones/"+art+"_resaltado"),selectedSprite=Import("Botones/"+art+"_resaltado"),pressedSprite=Import("Botones/"+art+"_presionado"),disabledSprite=image.sprite};button.interactable=true;button.gameObject.SetActive(true);
            var group=button.GetComponent<CanvasGroup>();if(group!=null){group.alpha=1;group.interactable=true;group.blocksRaycasts=true;}
        }
        static bool Clear(ZoneContext zone,Vector2 point,MedicalCabinetInteractable cabinet)
        {
            if(Physics2D.OverlapBoxAll(point+Vector2.down*.3f,new Vector2(.38f,.38f),0).Any(c=>!c.isTrigger&&!c.transform.IsChildOf(cabinet.transform)))return false;
            var face=new Bounds(point+Vector2.up*.45f,new Vector3(.65f,.65f,1));
            return !zone.GetComponentsInChildren<SpriteRenderer>().Any(s=>s.enabled&&!s.transform.IsChildOf(cabinet.transform)&&
                (s.name.StartsWith("Objeto_")||s.name.StartsWith("Prop_")||s.name.Contains("Camara")||s.GetComponentInParent<CoffeeMachineInteractable>()!=null)&&s.bounds.Intersects(face));
        }
        public static bool PaintedWallAt(ZoneContext zone,Vector2 point)
        {
            foreach(var wall in zone.transform.Find("GroupLevelArt").GetComponentsInChildren<SpriteRenderer>())
            {
                if(!wall.name.StartsWith("Muro")&&!wall.name.StartsWith("Wall_"))continue;
                var sprite=wall.sprite;if(sprite==null)continue;Vector2 local=wall.transform.InverseTransformPoint(point);var pixel=local*sprite.pixelsPerUnit+sprite.pivot;
                if(pixel.x<0||pixel.y<0||pixel.x>=sprite.rect.width||pixel.y>=sprite.rect.height)continue;
                if(!sprite.texture.isReadable||sprite.texture.GetPixel((int)(sprite.rect.x+pixel.x),(int)(sprite.rect.y+pixel.y)).a>.5f)return true;
            }
            return false;
        }
        static void MountCabinet(ZoneContext zone,MedicalCabinetInteractable cabinet)
        {
            Physics2D.SyncTransforms();Vector2 original=cabinet.transform.position;
            if(cabinet.cabinetId=="piso1_medical")original=new Vector2(15.8f,5.45f);
            Vector2 spot=original;bool found=false;
            for(int n=0;n<=40&&!found;n++)
            {
                float dx=n==0?0:((n+1)/2)*.125f*(n%2==1?1:-1);float x=original.x+dx;
                var wall=Physics2D.RaycastAll(new Vector2(x,original.y-.4f),Vector2.up,1.5f).Where(h=>!h.collider.isTrigger&&(h.collider.name.Contains("WorldCollision")||h.collider.name=="WallShadows")&&h.normal.y<-.5f).OrderBy(h=>h.distance).FirstOrDefault();
                if(wall.collider==null||!PaintedWallAt(zone,wall.point+Vector2.up*.04f))continue;var p=new Vector2(x,wall.point.y-.245f);if(!Clear(zone,p,cabinet))continue;spot=p;found=true;
            }
            if(!found)throw new InvalidOperationException("Sin tramo visible para "+cabinet.name);
            cabinet.transform.position=spot;cabinet.visual.transform.localPosition=new Vector3(0,.3f,0);cabinet.visual.transform.localScale=Vector3.one*.6f;
            cabinet.visual.sortingLayerName="World";cabinet.visual.sortingOrder=WorldYSort2D.Order(spot.y);
            var bounds=cabinet.visual.bounds;
            foreach(var wall in zone.transform.Find("GroupLevelArt").GetComponentsInChildren<SpriteRenderer>())
                if(wall!=cabinet.visual&&(wall.name.StartsWith("Muro")||wall.name.StartsWith("Wall_"))&&wall.bounds.Intersects(bounds)&&wall.sortingLayerID==cabinet.visual.sortingLayerID)cabinet.visual.sortingOrder=Mathf.Max(cabinet.visual.sortingOrder,wall.sortingOrder+1);
            Physics2D.SyncTransforms();Debug.Log("MEDICAL_VISIBLE "+zone.ZoneId+" position="+spot+" order="+cabinet.visual.sortingOrder+" size="+cabinet.visual.bounds.size);
        }
        public static void Preview()
        {
            Directory.CreateDirectory("Logs/OutcomePreview");var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity");
            var view=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<GameFlowView>(true)).Single();var fields=new SerializedObject(view);
            var defeat=(GameObject)fields.FindProperty("defeatRoot").objectReferenceValue;var victory=(GameObject)fields.FindProperty("victoryRoot").objectReferenceValue;
            for(var keep=defeat.transform;keep.parent!=null;keep=keep.parent)foreach(Transform sibling in keep.parent)if(sibling!=keep)sibling.gameObject.SetActive(false);
            var canvas=defeat.GetComponentInParent<Canvas>();foreach(Transform child in defeat.transform.parent)child.gameObject.SetActive(false);
            foreach(var other in scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Canvas>(true)))if(other!=canvas&&!canvas.transform.IsChildOf(other.transform))other.gameObject.SetActive(false);
            var camera=new GameObject("OutcomePreviewCamera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.orthographic=true;camera.orthographicSize=540;camera.transform.position=new Vector3(0,0,-10);camera.GetUniversalAdditionalCameraData().SetRenderer(0);
            canvas.gameObject.SetActive(true);canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
            foreach(var screen in new[]{defeat,victory})
            {
                defeat.SetActive(screen==defeat);victory.SetActive(screen==victory);
                Capture(camera,1280,720,screen.GetComponent<OutcomeScreenArtwork>(),screen==defeat?"perdiste":"victoria");
                Capture(camera,1280,960,screen.GetComponent<OutcomeScreenArtwork>(),screen==defeat?"perdiste":"victoria");
            }
            foreach(var name in new[]{"Z00_Entrada","Z09_Piso4Aulas"})
            {
                scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/"+name+".unity");var cabinet=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MedicalCabinetInteractable>()).Single();
                var zone=cabinet.GetComponentInParent<ZoneContext>();
                var authored=zone.transform.Find("GroupLevelArt");
                foreach(var sprite in scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<SpriteRenderer>()))if(!sprite.transform.IsChildOf(authored)&&!sprite.transform.IsChildOf(cabinet.transform))sprite.enabled=false;
                foreach(var covering in scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<SpriteRenderer>()).Where(s=>s.enabled&&s.sprite!=null&&s.bounds.Contains(cabinet.visual.transform.position)))Debug.Log("MEDICAL_COVERING "+name+" "+covering.name+" layer="+covering.sortingLayerName+" order="+covering.sortingOrder+" off="+covering.forceRenderingOff+" bounds="+covering.bounds+" texture="+AssetDatabase.GetAssetPath(covering.sprite.texture));
                foreach(var sprite in zone.transform.Find("GroupLevelArt").GetComponentsInChildren<SpriteRenderer>(true).Where(s=>s.sprite!=null&&Vector2.Distance(s.bounds.center,cabinet.transform.position)<3).Take(12))Debug.Log("MEDICAL_PREVIEW_ART "+name+" "+sprite.name+" enabled="+sprite.enabled+" active="+sprite.gameObject.activeInHierarchy+" layer="+sprite.sortingLayerName+" order="+sprite.sortingOrder+" position="+sprite.bounds.center+" color="+sprite.color);
                var material=new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
                foreach(var sprite in scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<SpriteRenderer>()))sprite.sharedMaterial=material;
                camera=new GameObject("CabinetPreviewCamera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.orthographic=true;camera.orthographicSize=1.8f;camera.transform.position=cabinet.visual.transform.position+new Vector3(0,0,-10);camera.GetUniversalAdditionalCameraData().SetRenderer(0);
                Capture(camera,768,512,null,"botiquin_"+name);Object.DestroyImmediate(material);
            }
            Debug.Log("OUTCOME_PREVIEWS_OK");
        }
        static void Capture(Camera camera,int width,int height,OutcomeScreenArtwork layout,string name)
        {
            var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);var previous=RenderTexture.active;var texture=new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=target;camera.aspect=(float)width/height;Canvas.ForceUpdateCanvases();layout?.Fit();Canvas.ForceUpdateCanvases();
                var request=new UniversalRenderPipeline.SingleCameraRequest{destination=target};RenderPipeline.SubmitRenderRequest(camera,request);
                RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();File.WriteAllBytes("Logs/OutcomePreview/"+name+"_"+width+"x"+height+".png",texture.EncodeToPNG());
            }
            finally{RenderTexture.active=previous;camera.targetTexture=null;RenderTexture.ReleaseTemporary(target);Object.DestroyImmediate(texture);}
        }
    }
}
