using System;
using System.Collections.Generic;
using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.Interaction;
using EscapeUNIFRANZ.Map;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace EscapeUNIFRANZ.EditorTools
{
    public static class ElevatorProgressionSetup
    {
        private const string ItemsPath = "Assets/_Project/Data/Narrative/Items/";
        private const string RootName = "ProgresionAscensor";

        [MenuItem("Escape UNIFRANZ/Campaña/Colocar credenciales del ascensor")]
        public static void Build()
        {
            BuildThreshold();
            var catalog = AssetDatabase.LoadAssetAtPath<ZoneCatalog>("Assets/_Project/Data/Zones/ZoneCatalog.asset");
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Levels/GroupWorldLit.mat");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                Install(catalog, material, 1, ElevatorAccess.Card, "tarjeta_mantenimiento", "Tarjeta del ascensor",
                    "Autoriza el piso 3 del ascensor.", new Vector2(24.2f, 10.7f),
                    "Explora las aulas y encuentra la tarjeta del ascensor.",
                    "Tarjeta recuperada. Regresa al ascensor para subir al piso 3.", GameFlagId.ElevatorFloor3Authorized);
                Install(catalog, material, 2, ElevatorAccess.Fuse, "fusible", "Fusible del ascensor",
                    "Restablece el acceso al piso 4.", new Vector2(27.2f, 15.8f),
                    "Explora el piso y recupera el fusible del ascensor.",
                    "Fusible recuperado. Regresa al ascensor para subir al piso 4.", GameFlagId.ElevatorFloor4Authorized);
                Install(catalog, material, 3, ElevatorAccess.Module, "modulo_red", "Módulo del ascensor",
                    "Restablece el control del ascensor hasta el piso 5.", new Vector2(12.2f, 16.4f),
                    "Busca el módulo de control del ascensor.",
                    "Módulo recuperado. Regresa al ascensor para subir al piso 5.", GameFlagId.ElevatorFloor5Authorized);
                Install(catalog, material, 4, ElevatorAccess.CoreClearance, "tarjeta_laboratorio", "Autorización del núcleo",
                    "Credencial requerida para entrar al núcleo de Francis desde el laboratorio.", new Vector2(32.2f, 15.7f),
                    "Explora el piso y recupera la autorización del núcleo.",
                    "Autorización recuperada. Regresa a planta baja y continúa hacia el laboratorio.",
                    GameFlagId.ElevatorCoreAuthorized);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (setup.Length > 0 && setup.All(scene => !string.IsNullOrEmpty(scene.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        public static void BuildThreshold()
        {
            const string path = "Assets/_Project/Resources/Presentation/ElevatorThreshold.prefab";
            var root = new GameObject("Umbral del ascensor");
            try
            {
                var collider = root.AddComponent<BoxCollider2D>();
                collider.size = new Vector2(1f, .1f);
                var caster = root.AddComponent<ShadowCaster2D>();
                using var serialized = new SerializedObject(caster);
                var shape = serialized.FindProperty("m_ShapePath");
                var points = new[] { new Vector3(-.5f, -.05f), new Vector3(-.5f, .05f),
                    new Vector3(.5f, .05f), new Vector3(.5f, -.05f) };
                shape.arraySize = points.Length;
                for (int index = 0; index < points.Length; index++)
                    shape.GetArrayElementAtIndex(index).vector3Value = points[index];
                serialized.FindProperty("m_ShadowCastingSource").enumValueIndex = 1;
                serialized.FindProperty("m_ShadowShape2DComponent").objectReferenceValue = null;
                serialized.FindProperty("m_ShadowShape2DProvider").managedReferenceValue = null;
                serialized.FindProperty("m_ShapePathHash").intValue = 1763;
                var layers = serialized.FindProperty("m_ApplyToSortingLayers");
                var sortingLayers = SortingLayer.layers;
                layers.arraySize = sortingLayers.Length;
                for (int index = 0; index < sortingLayers.Length; index++)
                    layers.GetArrayElementAtIndex(index).intValue = sortingLayers[index].id;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                if (PrefabUtility.SaveAsPrefabAsset(root, path) == null)
                    throw new InvalidOperationException("No se guardó el umbral del ascensor.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void Install(ZoneCatalog catalog, Material material, int index, string id, string sourceIcon,
            string label, string description, Vector2 desired, string search, string acquired, GameFlagId permission)
        {
            var floor = ElevatorAccess.Floors[index];
            if (!catalog.TryResolveScene(floor.Zone, out string path, out string error))
                throw new InvalidOperationException(error);
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var zone = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ZoneContext>(true)).Single();
            var spawn = zone.GetComponentsInChildren<SpawnPoint>(true).Single(point => point.SpawnId == floor.Spawn);
            var root = zone.transform.Find(RootName);
            if (root == null)
            {
                root = new GameObject(RootName).transform;
                root.SetParent(zone.transform, false);
            }

            var pickup = root.GetComponentInChildren<ItemPickupInteractable>(true);
            var occupied = zone.GetComponentsInChildren<InteractableBehaviour>().Where(actor => actor != pickup)
                .Select(actor => (Vector2)actor.transform.position).ToArray();
            if (!TryFindReachable(zone, spawn.Position, desired, occupied, out var position))
                throw new InvalidOperationException("Sin posición accesible para " + id + " en " + floor.Zone);

            string assetPath = ItemsPath + id + ".asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemData>(assetPath);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemData>();
                AssetDatabase.CreateAsset(item, assetPath);
            }
            item.id = id;
            item.displayName = label;
            item.description = description;
            item.examineText = description;
            item.icon = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Items/" + sourceIcon + ".aseprite")
                .OfType<Sprite>().FirstOrDefault();
            if (item.icon == null) throw new InvalidOperationException("El recurso de inventario no tiene icono: " + sourceIcon);
            item.category = ItemCategory.KeyItem;
            EditorUtility.SetDirty(item);

            if (pickup == null)
            {
                pickup = new GameObject(id).AddComponent<ItemPickupInteractable>();
                pickup.transform.SetParent(root, false);
                var collider = pickup.gameObject.AddComponent<CircleCollider2D>();
                collider.isTrigger = true;
                collider.radius = .31f;
                pickup.gameObject.AddComponent<SpriteRenderer>();
                pickup.gameObject.AddComponent<WorldYSort2D>();
                pickup.gameObject.AddComponent<InteractableFeedback2D>();
                pickup.gameObject.AddComponent<Scannable2D>();
                pickup.gameObject.AddComponent<MinimapTrackable2D>();
            }
            pickup.transform.position = position;
            pickup.pickupId = id;
            pickup.itemId = id;
            pickup.item = item;

            var sprite = pickup.GetComponent<SpriteRenderer>();
            sprite.sprite = item.icon;
            sprite.sharedMaterial = material;
            sprite.sortingLayerName = "World";
            sprite.sortingOrder = WorldYSort2D.Order(position.y);
            float largestSide = Mathf.Max(item.icon.bounds.size.x, item.icon.bounds.size.y);
            pickup.transform.localScale = Vector3.one * (.42f / largestSide);
            pickup.GetComponent<CircleCollider2D>().radius = .31f / pickup.transform.localScale.x;

            var marker = pickup.GetComponent<MinimapTrackable2D>();
            marker.displayName = label;
            marker.pointKind = KnownPointKind.Item;
            Aula2MapBuilder.Set(marker, "markerId", id);
            Aula2MapBuilder.Set(marker, "initiallyDiscovered", false);
            Aula2MapBuilder.Set(pickup.GetComponent<Scannable2D>(), "shortLabel", "CREDENCIAL");

            var objectives = root.GetComponent<NarrativeZoneObjectives>() ?? root.gameObject.AddComponent<NarrativeZoneObjectives>();
            objectives.steps = new[]
            {
                new NarrativeObjectiveStep { id = id + "_buscar", text = search, untilFlag = permission },
                new NarrativeObjectiveStep { id = id + "_recogido", text = acquired,
                    sectorId = index == 4 ? "lab_software" : floor.Zone }
            };
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("No se guardó " + path);
            Debug.Log(floor.Label + ": " + label + " en " + position.ToString("F2"));
        }

        public static bool TryFindReachable(ZoneContext zone, Vector2 origin, Vector2 desired,
            IReadOnlyList<Vector2> occupied, out Vector2 nearest)
        {
            const float step = .17f;
            var visited = new HashSet<Vector2Int>();
            var queue = new Queue<Vector2Int>();
            var hits = new List<Collider2D>();
            var filter = ContactFilter2D.noFilter;
            filter.useTriggers = false;
            float best = float.PositiveInfinity;
            nearest = default;
            Physics2D.SyncTransforms();

            queue.Enqueue(Vector2Int.zero);
            visited.Add(Vector2Int.zero);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                Vector2 point = origin + (Vector2)cell * step;
                if (!zone.MinimapBounds.Contains(point) || !IsClear(point)) continue;

                float score = (point - desired).sqrMagnitude;
                if (score < best && (point - origin).sqrMagnitude > 25f &&
                    occupied.All(other => (point - other).sqrMagnitude > 1f))
                {
                    best = score;
                    nearest = point;
                }
                Visit(cell + Vector2Int.right);
                Visit(cell + Vector2Int.left);
                Visit(cell + Vector2Int.up);
                Visit(cell + Vector2Int.down);
            }
            return !float.IsInfinity(best);

            void Visit(Vector2Int next)
            {
                if (visited.Add(next)) queue.Enqueue(next);
            }
            bool IsClear(Vector2 point)
            {
                Physics2D.OverlapBox(point + Vector2.up * .13f, new Vector2(.38f, .22f), 0, filter, hits);
                foreach (var collider in hits)
                    if (collider.gameObject.scene == zone.gameObject.scene &&
                        collider.GetComponentInParent<PatrolMover2D>() == null &&
                        collider.GetComponentInParent<EscapeUNIFRANZ.Encounters.MechanicalCrabController>() == null)
                        return false;
                return true;
            }
        }
    }
}
