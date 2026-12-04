using System;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Encounters;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.Map;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EscapeUNIFRANZ.EditorTools
{
    public static class AlarmReinforcementsSetup
    {
        public const string Generated = "Assets/_Project/Art/Shared/Generated/Alarma/";
        public static readonly string[] Scenes = {"Z00_Entrada", "Z01_Hall", "Z02_ARCA", "Z07_Aula2", "Z08_Piso3Aulas", "Z09_Piso4Aulas", "Z10_Piso5Aulas"};
        static ZoneContext Zone(UnityEngine.SceneManagement.Scene scene) => scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ZoneContext>()).Single();
        public static void Build()
        {
            Directory.CreateDirectory(Generated); AssetDatabase.Refresh();
            var donorScene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z07_Aula2.unity");
            var donor = Zone(donorScene).GetComponentsInChildren<MiniAutoController>().First(c => c.directionalArt == null);
            var copy = Object.Instantiate(donor.gameObject); copy.name = "Carrito_Refuerzo_Alarma";
            foreach (var contact in copy.GetComponentsInChildren<HazardContact2D>(true)) Set(contact, "encounter", null);
            Set(copy.GetComponent<PatrolMover2D>(), "path", null);
            copy.SetActive(false);
            var prefab = PrefabUtility.SaveAsPrefabAsset(copy, Generated + "Carrito.prefab"); Object.DestroyImmediate(copy);
            foreach (var name in Scenes)
            {
                var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/" + name + ".unity"); var zone = Zone(scene);
                int floor = name.StartsWith("Z0") && (name == "Z00_Entrada" || name == "Z01_Hall" || name == "Z02_ARCA") ? 1 : name == "Z07_Aula2" ? 2 : name == "Z08_Piso3Aulas" ? 3 : name == "Z09_Piso4Aulas" ? 4 : 5;
                var old = zone.transform.Find("Refuerzos_Alarma"); if (old != null) Object.DestroyImmediate(old.gameObject);
                var root = new GameObject("Refuerzos_Alarma"); root.transform.SetParent(zone.transform, false);
                var controller = root.AddComponent<AlarmReinforcements>(); controller.floor = floor;
                var encounter = root.AddComponent<EncounterContext>();
                var spawn = zone.GetComponentsInChildren<SpawnPoint>(true).First();
                var data = new SerializedObject(encounter); data.FindProperty("checkpointSpawnId").stringValue = spawn.SpawnId; data.ApplyModifiedPropertiesWithoutUndo();
                var anchors = zone.GetComponentsInChildren<UStairway>().Select(s => (Vector2)s.transform.TransformPoint(new Vector2(s.rightFlight.center.x, s.rightFlight.yMax + .6f)))
                    .Concat(zone.GetComponentsInChildren<ZoneExitInteractable>().Where(e => e.elevatorAnimation != null).Select(e => (Vector2)e.elevatorAnimation.transform.position)).Distinct().ToArray();
                if (anchors.Length == 0) throw new InvalidOperationException("Sin accesos en " + name);
                controller.cars = new MiniAutoController[AlarmReinforcements.Capacity]; controller.posts = new Vector2[AlarmReinforcements.Capacity];
                for (int i = 0; i < controller.cars.Length; i++)
                {
                    var point = FindPost(zone, anchors[i % anchors.Length], controller.posts.Take(i).ToArray(), i);
                    var obj = Object.Instantiate(prefab, root.transform); obj.name = "Refuerzo_" + (i + 1); obj.transform.position = point;
                    controller.posts[i] = point; var car = controller.cars[i] = obj.GetComponent<MiniAutoController>();
                    data = new SerializedObject(car); data.FindProperty("maxHits").intValue = 3; data.FindProperty("wear").enumValueIndex = 0; data.ApplyModifiedPropertiesWithoutUndo();
                    foreach (var contact in obj.GetComponentsInChildren<HazardContact2D>(true)) Set(contact, "encounter", encounter);
                    var marker = obj.GetComponent<MinimapTrackable2D>(); if (marker != null)
                    { data = new SerializedObject(marker); data.FindProperty("markerId").stringValue = "alarm_floor_" + floor + "_" + i; data.ApplyModifiedPropertiesWithoutUndo(); marker.displayName = "Refuerzo de alarma"; }
                    var path = new GameObject("Patrulla_" + (i + 1)).AddComponent<PatrolPath2D>(); path.transform.SetParent(root.transform, false);
                    data = new SerializedObject(path); var points = data.FindProperty("points"); points.arraySize = 2;
                    var end = PatrolEnd(zone, point);
                    for (int j = 0; j < 2; j++)
                    { var p = new GameObject("Punto_" + j).transform; p.SetParent(path.transform, false); p.position = j == 0 ? point : end; points.GetArrayElementAtIndex(j).objectReferenceValue = p; }
                    data.ApplyModifiedPropertiesWithoutUndo(); Set(car.GetComponent<PatrolMover2D>(), "path", path);
                    Debug.Log("ALARM_POST " + name + " #" + i + " position=" + point + " access=" + anchors[i % anchors.Length]);
                }
                if (floor == 1) GroundMedical(zone);
                if (floor == 4 && zone.GetComponentsInChildren<MedicalCabinetInteractable>().Length != 1) throw new InvalidOperationException("Se esperaba el botiquín mural del piso 4.");
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets(); Debug.Log("ALARM_REINFORCEMENTS_OK floors=5 carsPerFloor=5 medkits=1,4");
        }
        static void Set(Object target, string field, Object value)
        { var data = new SerializedObject(target); data.FindProperty(field).objectReferenceValue = value; data.ApplyModifiedPropertiesWithoutUndo(); }
        static bool OnFloor(ZoneContext zone, Vector2 point)
        {
            foreach (var sr in zone.transform.Find("GroupLevelArt").GetComponentsInChildren<SpriteRenderer>())
            {
                if (sr.sprite == null || !(sr.name.ToLowerInvariant().Contains("suelo") || sr.name.StartsWith("Piso"))) continue;
                var s = sr.sprite; Vector2 local = sr.transform.InverseTransformPoint(point);
                var pixel = local * s.pixelsPerUnit + s.pivot;
                if (pixel.x < 0 || pixel.y < 0 || pixel.x >= s.rect.width || pixel.y >= s.rect.height) continue;
                if (!s.texture.isReadable || s.texture.GetPixel((int)(s.rect.x + pixel.x), (int)(s.rect.y + pixel.y)).a > .5f) return true;
            }
            return false;
        }
        public static bool OutsideStairRoute(ZoneContext zone, Vector2 point)
        {
            foreach (var stairs in zone.GetComponentsInChildren<UStairway>())
            {
                Vector2 local = stairs.transform.InverseTransformPoint(point);
                foreach (var area in new[]{stairs.rightFlight, stairs.leftFlight, stairs.landingArea})
                    if (Rect.MinMaxRect(area.xMin - .35f, area.yMin - .35f, area.xMax + .35f, area.yMax + .35f).Contains(local)) return false;
            }
            return true;
        }
        static bool Free(ZoneContext zone, Vector2 point) => OnFloor(zone, point) && OutsideStairRoute(zone, point) && AlarmReinforcements.PostIsFree(point);
        static Vector2 FindPost(ZoneContext zone, Vector2 anchor, Vector2[] others, int index)
        {
            Physics2D.SyncTransforms();
            for (float radius = 1.65f; radius <= 5; radius += .2f) for (int a = 0; a < 32; a++)
            {
                float angle = (a + index * 7) * Mathf.PI / 16;
                var p = anchor + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                if (others.Any(o => Vector2.Distance(o, p) < 1.6f) || !Free(zone, p)) continue;
                if (Vector2.Distance(PatrolEnd(zone, p), p) < .4f) continue;
                return p;
            }
            throw new InvalidOperationException("Sin puesto de alarma cerca de " + anchor);
        }
        static Vector2 PatrolEnd(ZoneContext zone, Vector2 start)
        {
            foreach (var direction in new[]{Vector2.up, Vector2.down, Vector2.right, Vector2.left})
            {
                Vector2 end = start;
                for (float d = .15f; d <= 1.05f; d += .15f) { var p = start + direction * d; if (!Free(zone, p)) break; end = p; }
                if (Vector2.Distance(start, end) >= .4f) return end;
            }
            return start;
        }
        static void GroundMedical(ZoneContext zone)
        {
            var old = zone.transform.Find("Botiquin_Mural_PlantaBaja"); if (old != null) Object.DestroyImmediate(old.gameObject);
            Physics2D.SyncTransforms(); Vector2 spot = default; float wallY = 0; bool found = false;
            for (float y = 10; y >= 5 && !found; y -= .25f) for (float x = 4; x <= 12 && !found; x += .25f)
            {
                var wall = Physics2D.RaycastAll(new Vector2(x, y), Vector2.up, 1.5f).FirstOrDefault(h => !h.collider.isTrigger && h.collider.name.Contains("WorldCollision") && h.normal.y < -.5f);
                if (wall.collider == null) continue;
                var p = new Vector2(x, wall.point.y - .245f);
                if (!Free(zone, p + Vector2.down * .3f)) continue;
                spot = p; wallY = wall.point.y; found = true;
            }
            if (!found) throw new InvalidOperationException("Sin muro accesible para botiquín de planta baja.");
            var obj = new GameObject("Botiquin_Mural_PlantaBaja"); obj.transform.SetParent(zone.transform, false); obj.transform.position = spot;
            var med = obj.AddComponent<MedicalCabinetInteractable>(); med.cabinetId = "piso1_medical";
            med.frames = Enumerable.Range(0, 15).Select(i => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Items/Botiquin/Generated/Frame_" + i + ".asset")).ToArray();
            if (med.frames.Any(f => f == null)) throw new InvalidOperationException("Faltan sprites de botiquín.");
            // Same durations as the existing animated wall cabinet.
            string json = File.ReadAllText("Assets/_Project/Art/Items/Botiquin/botiquin_sprites.json");
            med.durations = System.Text.RegularExpressions.Regex.Matches(json, "\"duration\"\\s*:\\s*(\\d+)").Cast<System.Text.RegularExpressions.Match>().Select(m => float.Parse(m.Groups[1].Value) / 1000).ToArray();
            var visual = new GameObject("Armario").AddComponent<SpriteRenderer>(); visual.transform.SetParent(obj.transform, false); visual.transform.position = new Vector2(spot.x, wallY); visual.sprite = med.frames[0];
            visual.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Levels/GroupWorldLit.mat"); visual.sortingLayerName = "World"; visual.sortingOrder = WorldYSort2D.Order(wallY); med.visual = visual;
            var trigger = obj.AddComponent<BoxCollider2D>(); trigger.isTrigger = true; trigger.size = new Vector2(.9f, .8f);
            var marker = obj.AddComponent<MinimapTrackable2D>(); marker.displayName = "Botiquín"; marker.pointKind = KnownPointKind.Item;
            var data = new SerializedObject(marker); data.FindProperty("markerId").stringValue = med.cabinetId; data.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("ALARM_MEDICAL " + zone.ZoneId + " position=" + spot);
        }
    }
}
