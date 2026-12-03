using System;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EscapeUNIFRANZ.EditorTools
{
    public static class Floor4WorkshopSetup
    {
        const string Root = "Assets/_Project/Art/Levels/Piso_4_Aulas/";
        const string Source = Root + "Taller_Mecanica_Electronica/";
        const string Generated = Root + "Mapa/TallerGenerado/";
        static readonly Vector2Int[] Stations = { new Vector2Int(988, 299), new Vector2Int(1068, 377) };
        [Serializable] class Sheet { public Frame[] frames; }
        [Serializable] class Frame { public Cell frame; public int duration; }
        [Serializable] class Cell { public int x, y, w, h; }

        public static void Build()
        {
            Directory.CreateDirectory(Generated);
            AssetDatabase.Refresh();
            var objects = Import(Root + "Mapa/objetos.png");
            var live = RuntimeObjects(objects);
            RefreshUpperMapsSetup.RefreshFloor(4, live);
            var sheet = Import(Source + "montaje_sprites.png");
            var data = JsonUtility.FromJson<Sheet>(File.ReadAllText(Source + "montaje_sprites.json"));
            var frames = data.frames.Select((f, i) => Save(Sprite.Create(sheet,
                new Rect(f.frame.x, sheet.height - f.frame.y - f.frame.h, f.frame.w, f.frame.h),
                Vector2.zero, 32), Generated + "Montaje_" + i + ".asset")).ToArray();
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var zone = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<ZoneContext>()).Single();
            var art = zone.transform.Find("GroupLevelArt");
            var old = art.Find("Taller_Mecanica_Electronica");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var workshop = new GameObject("Taller_Mecanica_Electronica").transform;
            workshop.SetParent(art, false);
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Levels/GroupWorldLit.mat");
            for (int i = 0; i < Stations.Length; i++)
            {
                var p = Stations[i]; var owner = new GameObject("Estacion_Montaje_" + (i + 1));
                owner.transform.SetParent(workshop, false);
                owner.transform.localPosition = new Vector2(p.x, 736 - p.y - 72) / 32;
                var visual = owner.AddComponent<SpriteRenderer>();
                visual.sharedMaterial = material; visual.sprite = frames[0];
                visual.sortingLayerName = "World";
                visual.sortingOrder = WorldYSort2D.Order(owner.transform.position.y);
                owner.AddComponent<WorldObjectOcclusion2D>();
                var animation = owner.AddComponent<WorkshopAssemblyAnimation>();
                animation.visual = visual; animation.frames = frames;
                animation.durations = data.frames.Select(f => Mathf.Max(.01f, f.duration / 1000f)).ToArray();
                animation.startDelay = i * .6f;
            }
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("FLOOR4_WORKSHOP_OK stations=" + Stations.Length + " frames=" + frames.Length);
        }

        internal static Texture2D RuntimeObjects(Texture2D objects)
        {
            var pixels = objects.GetPixels32();
            foreach (var p in Stations)
                for (int y = 736 - p.y - 72; y < 736 - p.y; y++)
                    for (int x = p.x; x < p.x + 96; x++) pixels[y * 1248 + x] = Color.clear;
            var runtime = new Texture2D(1248, 736, TextureFormat.RGBA32, false);
            runtime.SetPixels32(pixels); runtime.Apply(); runtime.filterMode = FilterMode.Point;
            return Save(runtime, Generated + "ObjetosSinMaquinas.asset");
        }

        static Texture2D Import(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32; importer.isReadable = true;
            importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static T Save<T>(T source, string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) { AssetDatabase.CreateAsset(source, path); return source; }
            EditorUtility.CopySerialized(source, asset); Object.DestroyImmediate(source);
            EditorUtility.SetDirty(asset); return asset;
        }
    }
}
