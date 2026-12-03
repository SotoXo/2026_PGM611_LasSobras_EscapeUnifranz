using System;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.Interaction;
using EscapeUNIFRANZ.Map;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EscapeUNIFRANZ.EditorTools
{
    public static class YellowAutoSetup
    {
        const string Art = "Assets/_Project/Art/Characters/Enemies/MiniAutos/Auto_robot_amarillo/";
        const string Generated = Art + "Generated/";

        public static void Build()
        {
            Directory.CreateDirectory(Generated); AssetDatabase.Refresh();
            var data = AssetDatabase.LoadAssetAtPath<DirectionalMiniAutoArt>(Generated + "AutoAmarillo.asset");
            if (data == null) { data = ScriptableObject.CreateInstance<DirectionalMiniAutoArt>(); AssetDatabase.CreateAsset(data, Generated + "AutoAmarillo.asset"); }
            data.directions = new DirectionalMiniAutoArt.Direction[4];
            string[] names = { "derecha", "izquierda", "abajo", "arriba" };
            for (int i = 0; i < names.Length; i++)
            {
                string name = names[i];
                data.directions[i] = new DirectionalMiniAutoArt.Direction {
                    movement = Frames("mover_" + name), alert = Frames("alerta_" + name), damaged = Frames("danado_" + name),
                    idle = Pose(name + "_reposo"), lightWear = Pose(name + "_desgaste_1"), heavyWear = Pose(name + "_desgaste_3") };
            }
            data.frameSeconds = .12f; EditorUtility.SetDirty(data);
            foreach (int floor in new[] { 3, 4 })
            {
                var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z" + (floor + 5).ToString("D2") + "_Piso" + floor + "Aulas.unity");
                var zone = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<ZoneContext>()).Single();
                var old = zone.transform.Find("Autos_Amarillos"); if (old != null) Object.DestroyImmediate(old.gameObject);
                var group = new GameObject("Autos_Amarillos").transform; group.SetParent(zone.transform, false);
                var donor = zone.GetComponentsInChildren<MiniAutoController>().First(r => r.directionalArt == null);
                Vector2[] positions = floor == 3 ? new[] { new Vector2(6.56f, 10.5f), new Vector2(24.5f, 13.2f) }
                    : new[] { new Vector2(22f, 13.2f) };
                for (int i = 0; i < positions.Length; i++)
                {
                    var owner = Object.Instantiate(donor.gameObject, group); owner.name = "Auto_Amarillo_" + (i + 1);
                    var robot = owner.GetComponent<MiniAutoController>(); robot.directionalArt = data;
                    var robotData = new SerializedObject(robot);
                    robotData.FindProperty("wear").enumValueIndex = 0;
                    robotData.FindProperty("maxHits").intValue = 3;
                    robotData.ApplyModifiedPropertiesWithoutUndo();
                    var renderer = (SpriteRenderer)robotData.FindProperty("carVisual").objectReferenceValue;
                    renderer.sprite = data.directions[2].idle; renderer.flipX = false;
                    var body = robot.GetComponent<Rigidbody2D>();
                    var collider = robot.GetComponentsInChildren<Collider2D>().First(c => !c.isTrigger && c.attachedRigidbody == body);
                    if (collider is BoxCollider2D box) { box.size = new Vector2(.55f, .28f); box.offset = new Vector2(0, .2f); }
                    var mover = (PatrolMover2D)robotData.FindProperty("mover").objectReferenceValue;
                    var routeObject = new GameObject("Patrulla_Amarillo_" + (i + 1)); routeObject.transform.SetParent(group, false);
                    var route = routeObject.AddComponent<PatrolPath2D>(); var routeData = new SerializedObject(route);
                    var points = routeData.FindProperty("points"); points.arraySize = 2;
                    for (int j = 0; j < 2; j++) { var point = new GameObject("Punto_" + j).transform; point.SetParent(routeObject.transform, false); points.GetArrayElementAtIndex(j).objectReferenceValue = point; }
                    routeData.ApplyModifiedPropertiesWithoutUndo();
                    var moverData = new SerializedObject(mover); moverData.FindProperty("path").objectReferenceValue = route; moverData.ApplyModifiedPropertiesWithoutUndo();
                    var marker = robot.GetComponent<MinimapTrackable2D>();
                    if (marker != null) { var markerData = new SerializedObject(marker); markerData.FindProperty("markerId").stringValue = "piso" + floor + "_auto_amarillo_" + i; markerData.ApplyModifiedPropertiesWithoutUndo(); marker.displayName = "Auto amarillo"; }
                    var scan = robot.GetComponent<Scannable2D>(); if (scan != null) { var scanData = new SerializedObject(scan); scanData.FindProperty("shortLabel").stringValue = "Auto robot amarillo"; scanData.ApplyModifiedPropertiesWithoutUndo(); }
                    Vector2 axis = floor == 3 && i == 0 ? Vector2.up : Vector2.right;
                    Vector2 position = FindPatrolPosition(robot, positions[i], axis, zone);
                    UpperFloorMissionSetup.SetPatrol(robot, position, axis);
                    Debug.Log("YELLOW_AUTO_PLACED floor=" + floor + " " + robot.name + " position=" + robot.transform.position);
                }
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets(); Debug.Log("YELLOW_AUTOS_OK floor3=2 floor4=1");
            YellowAutoExplosionSetup.Build();
        }

        static Vector2 FindPatrolPosition(MiniAutoController robot, Vector2 desired, Vector2 axis, ZoneContext zone)
        {
            Physics2D.SyncTransforms();
            var body = robot.GetComponent<Rigidbody2D>();
            var collider = robot.GetComponentsInChildren<Collider2D>().First(c => !c.isTrigger && c.attachedRigidbody == body);
            Vector2 offset = (Vector2)collider.bounds.center - (Vector2)robot.transform.position;
            Vector2 size = (Vector2)collider.bounds.size + Vector2.one * .025f;
            Vector2 best = desired; float score = float.MaxValue;
            var others = zone.GetComponentsInChildren<MiniAutoController>().Where(r => r != robot).ToArray();
            for (float y = -2; y <= 2; y += .125f) for (float x = -2; x <= 2; x += .125f)
            {
                float distance = x * x + y * y; if (distance >= score) continue;
                var p = desired + new Vector2(x, y);
                if (others.Any(r => Vector2.Distance(r.transform.position, p) < 3.3f)) continue;
                bool clear = true;
                for (float d = -1.5f; d <= 1.5f; d += .125f)
                    if (!Clear(p + axis * d)) { clear = false; break; }
                if (clear) { score = distance; best = p; }
            }
            if (score == float.MaxValue) throw new InvalidOperationException("No hay una patrulla libre para " + robot.name);
            return best;
            bool Clear(Vector2 p) => !Physics2D.OverlapBoxAll(p + offset, size, 0)
                .Concat(Physics2D.OverlapCircleAll(p, .18f))
                .Any(c => !c.isTrigger && !c.transform.IsChildOf(robot.transform));
        }

        static Texture2D Import(string name)
        {
            string path = Art + name + ".png"; var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new InvalidOperationException("No se encontró el sprite: " + path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 64; importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096; importer.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Sprite Pose(string name) { var texture = Import(name); return SaveSprite(texture, new Rect(0, 0, 64, 64), name); }
        static Sprite[] Frames(string name)
        {
            var texture = Import(name + "_sprites"); if (texture.width != 256 || texture.height != 64) throw new InvalidOperationException(name + ": se esperaban cuatro celdas de 64x64");
            return Enumerable.Range(0, 4).Select(i => SaveSprite(texture, new Rect(i * 64, 0, 64, 64), name + "_" + i)).ToArray();
        }
        static Sprite SaveSprite(Texture2D texture, Rect rect, string name)
        {
            string path = Generated + name + ".asset"; var sprite = Sprite.Create(texture, rect, new Vector2(.5f, 0), 64);
            sprite.name = name; var old = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (old == null) AssetDatabase.CreateAsset(sprite, path);
            else { EditorUtility.CopySerialized(sprite, old); Object.DestroyImmediate(sprite); EditorUtility.SetDirty(old); sprite = old; }
            return sprite;
        }
    }
}
