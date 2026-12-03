using System;
using System.Collections.Generic;
using System.Linq;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EscapeUNIFRANZ.EditorTools
{
    public static class UStairwaySetup
    {
        const string Art = "Assets/_Project/Art/Levels/Escalera_U/Generado/";
        static readonly Rect ClearPixels = new Rect(859, 94, 68, 70);
        public static void Build()
        {
            AssetDatabase.Refresh();
            foreach (string name in new[] { "Logica/Escalera1", "Logica/Intermedio", "Logica/Escalera2" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(Art + name + ".png");
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32; importer.spritePivot = Vector2.zero;
                var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.BottomLeft; importer.SetTextureSettings(settings);
                importer.isReadable = true; importer.mipmapEnabled = false; importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed; importer.npotScale = TextureImporterNPOTScale.None;
                importer.SaveAndReimport();
            }
            var black = new Texture2D(1, 1, TextureFormat.RGBA32, false); black.SetPixel(0, 0, Color.black); black.Apply();
            black = Save(black, "Negro.asset");
            var blackSprite = Save(Sprite.Create(black, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1), "NegroSprite.asset");
            for (int floor = 3; floor <= 5; floor++) BuildFloor(floor, blackSprite);
            AssetDatabase.SaveAssets(); Debug.Log("U_STAIRS_OK floors=5<->4<->3");
            if(System.IO.File.Exists(Art+"Logica/Central_Escalera.png"))MiddleStairSetup.Build();
        }
        static void BuildFloor(int floor, Sprite black)
        {
            string scenePath="Assets/_Project/Scenes/Zones/Z" + (floor + 5).ToString("D2") + "_Piso" + floor + "Aulas.unity";
            StairOriginalMapRestore.Restore(floor,scenePath);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var zone = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<ZoneContext>()).Single();
            var previous = zone.GetComponentsInChildren<UStairway>().FirstOrDefault(s=>s.routeId=="original"); if (previous != null) Object.DestroyImmediate(previous.gameObject);
            MaskPaintedStairs(zone, floor);
            foreach (string name in new[] { "WorldCollision_Authored", "WallShadows" })
            {
                var owner = zone.transform.Find(name);
                if (owner == null) throw new InvalidOperationException("Missing " + name);
                Carve(owner.GetComponentInChildren<PolygonCollider2D>());
                owner.GetComponent<CompositeCollider2D>().GenerateGeometry();
            }
            var root = new GameObject("Escalera_U_Piso" + floor); root.transform.SetParent(zone.transform, false);
            root.transform.localPosition = new Vector2(789f / 32, 53f / 32);
            var stairs = root.AddComponent<UStairway>(); stairs.floor = floor;
            stairs.firstFlight = Render(root.transform, "Escalera1", Art + "Logica/Escalera1.png", 20);
            stairs.landing = Render(root.transform, "Intermedio", Art + "Logica/Intermedio.png", 21);
            stairs.lastFlight = Render(root.transform, "Escalera2", Art + "Logica/Escalera2.png", 22);
            stairs.firstFlight.transform.localPosition=stairs.rightFlight.position;
            stairs.lastFlight.transform.localPosition=stairs.leftFlight.position;
            stairs.incomingFlight=Render(root.transform,"Escalera2_Llegada",Art+"Logica/Escalera2.png",23);stairs.incomingFlight.transform.localPosition=stairs.rightFlight.position;
            stairs.landing.enabled=stairs.lastFlight.enabled=stairs.incomingFlight.enabled=false;
            stairs.darkness = Render(root.transform, "Mapa_Anterior_Negro", null, -100);
            stairs.darkness.sprite = black; stairs.darkness.transform.localScale = Vector3.one * 150;
            stairs.darkness.enabled = false;
            Rail(root.transform, "Baranda_Central", new Vector2(2.09375f, 2.4375f), new Vector2(.375f, 1.875f));
            Rail(root.transform, "Borde_Izquierdo", new Vector2(-.03125f, 1.6875f), new Vector2(.0625f, 3.375f));
            Rail(root.transform, "Borde_Derecho", new Vector2(4.21875f, 1.703125f), new Vector2(.0625f, 3.40625f));
            Rail(root.transform, "Borde_Intermedio", new Vector2(2.09375f,-.03125f),new Vector2(4.25f,.0625f));
            Rail(root.transform,"Compuerta_Llegada",new Vector2(stairs.rightFlight.center.x,stairs.rightFlight.yMin-.12f),new Vector2(stairs.rightFlight.width,.0625f));
            stairs.arrivalGate=root.transform.Find("Compuerta_Llegada").GetComponent<BoxCollider2D>();
            foreach(var collider in root.GetComponentsInChildren<Collider2D>())collider.enabled=false;
            Spawn(root.transform, UStairway.DownArrival, stairs.ArrivalPosition(true));
            Spawn(root.transform, UStairway.UpArrival, stairs.ArrivalPosition(false));
            Physics2D.SyncTransforms(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            Debug.Log("U_STAIRS_FLOOR_" + floor + " origin=" + root.transform.position);
        }
        static void Spawn(Transform parent, string id, Vector2 position)
        {
            var obj = new GameObject("Spawn_" + id); obj.transform.SetParent(parent, false); obj.transform.position = position;
            var data = new SerializedObject(obj.AddComponent<SpawnPoint>()); data.FindProperty("spawnId").stringValue = id; data.ApplyModifiedPropertiesWithoutUndo();
        }
        static void Rail(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var obj = new GameObject(name); obj.transform.SetParent(parent, false); obj.transform.localPosition = position;
            obj.AddComponent<BoxCollider2D>().size = size;
        }
        static SpriteRenderer Render(Transform parent, string name, string path, int order)
        {
            var obj = new GameObject(name); obj.transform.SetParent(parent, false); var sr = obj.AddComponent<SpriteRenderer>();
            if (path != null) sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            sr.sortingLayerName = "Ground"; sr.sortingOrder = order;
            if (path != null) sr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Levels/GroupWorldLit.mat");
            return sr;
        }
        static void MaskPaintedStairs(ZoneContext zone, int floor)
        {
            var textures = new Dictionary<Texture2D, Texture2D>(); int count = 0;
            var authoredFourthLayer=zone.transform.Find("GroupLevelArt/chatarra_puerta");
            foreach (var sr in zone.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if(authoredFourthLayer!=null&&sr.transform.IsChildOf(authoredFourthLayer))continue;
                var sprite = sr.sprite;
                if (!sr.gameObject.activeInHierarchy || sprite == null || sprite.texture.width != 1248 || sprite.texture.height != 736 || sr.name == "Piso") continue;
                if (!sprite.rect.Overlaps(ClearPixels)) continue;
                if (!textures.TryGetValue(sprite.texture, out var texture))
                {
                    var pixels = sprite.texture.GetPixels32();
                    foreach(var clear in new[]{ClearPixels})
                        for (int y = (int)clear.yMin; y < clear.yMax; y++)
                            for (int x = (int)clear.xMin; x < clear.xMax; x++) pixels[y * 1248 + x] = Color.clear;
                    texture = new Texture2D(1248, 736, TextureFormat.RGBA32, false); texture.SetPixels32(pixels); texture.Apply(); texture.filterMode = FilterMode.Point;
                    string sourcePath=AssetDatabase.GetAssetPath(sprite.texture);
                    string maskName=sourcePath.StartsWith(Art+"Piso"+floor+"_Mascara_")?System.IO.Path.GetFileName(sourcePath):"Piso"+floor+"_Mascara_"+AssetDatabase.AssetPathToGUID(sourcePath)+".asset";
                    texture = Save(texture, maskName); textures.Add(sprite.texture, texture); count++;
                }
                sr.sprite = Save(Sprite.Create(texture, sprite.rect, sprite.pivot / sprite.rect.size, sprite.pixelsPerUnit), "Piso" + floor + "_" + sr.name + ".asset");
            }
        }
        static void Carve(PolygonCollider2D polygon)
        {
            Carve(polygon, ClearPixels);
        }
        static void Carve(PolygonCollider2D polygon, Rect clear)
        {
            if (polygon == null) throw new InvalidOperationException("Missing source collision runs.");
            Rect cut = new Rect(clear.x / 32, clear.y / 32, clear.width / 32, clear.height / 32);
            var paths = new List<Vector2[]>();
            for (int i = 0; i < polygon.pathCount; i++)
            {
                var points = polygon.GetPath(i);
                Rect r = Rect.MinMaxRect(points.Min(p => p.x), points.Min(p => p.y), points.Max(p => p.x), points.Max(p => p.y));
                if (!r.Overlaps(cut)) { paths.Add(points); continue; }
                if (points.Length != 4) throw new InvalidOperationException("Expected rectangular source paths.");
                Add(paths, Rect.MinMaxRect(r.xMin, r.yMin, Mathf.Min(r.xMax, cut.xMin), r.yMax));
                Add(paths, Rect.MinMaxRect(Mathf.Max(r.xMin, cut.xMax), r.yMin, r.xMax, r.yMax));
                float left = Mathf.Max(r.xMin, cut.xMin), right = Mathf.Min(r.xMax, cut.xMax);
                Add(paths, Rect.MinMaxRect(left, r.yMin, right, Mathf.Min(r.yMax, cut.yMin)));
                Add(paths, Rect.MinMaxRect(left, Mathf.Max(r.yMin, cut.yMax), right, r.yMax));
            }
            polygon.enabled = false; polygon.pathCount = paths.Count;
            for (int i = 0; i < paths.Count; i++) polygon.SetPath(i, paths[i]); polygon.enabled = true;
        }
        static void Add(List<Vector2[]> paths, Rect r)
        {
            if (r.width <= .0001f || r.height <= .0001f) return;
            paths.Add(new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) });
        }
        static T Save<T>(T value, string name) where T : Object
        {
            string path = Art + name; var old = AssetDatabase.LoadAssetAtPath<T>(path);
            if (old == null) { AssetDatabase.CreateAsset(value, path); return value; }
            EditorUtility.CopySerialized(value, old); Object.DestroyImmediate(value); EditorUtility.SetDirty(old); return old;
        }
    }
}
