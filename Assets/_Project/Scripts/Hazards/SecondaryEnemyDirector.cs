using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EscapeUNIFRANZ.Hazards
{
    /// <summary>
    /// Coloca los villanos secundarios al cargarse cada zona, sin tocar las escenas.
    /// Cada enemigo nace sobre el punto de un MiniAuto o de una cámara ya existente de esa
    /// zona (suelo transitable). Para moverlos, edita la tabla Plans.
    /// </summary>
    public static class SecondaryEnemyDirector
    {
        private sealed class Plan
        {
            public string Scene;
            public SecondaryEnemyKind[] Kinds;
            public Plan(string scene, params SecondaryEnemyKind[] kinds) { Scene = scene; Kinds = kinds; }
        }

        // Dificultad progresiva: dron/limpiador -> profesor -> altavoz + resto.
        private static readonly Plan[] Plans =
        {
            new Plan("Z01_Hall", SecondaryEnemyKind.Dron),
            new Plan("Z03_Piso2", SecondaryEnemyKind.Limpiador, SecondaryEnemyKind.Dron),
            new Plan("Z04_Piso3", SecondaryEnemyKind.Profe, SecondaryEnemyKind.Altavoz),
            new Plan("Z05_LabSoftware", SecondaryEnemyKind.Altavoz, SecondaryEnemyKind.Dron),
            new Plan("Z07_Aula2", SecondaryEnemyKind.Profe, SecondaryEnemyKind.Limpiador),
        };

        private const string TexturePath = "SecondaryEnemies/enemigos_secundarios";
        private static Sprite[][] cache;
        private static bool registered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            if (registered) return;
            registered = true;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Plan plan = null;
            for (int i = 0; i < Plans.Length; i++) if (Plans[i].Scene == scene.name) plan = Plans[i];
            if (plan == null) return;

            List<Vector2> anchors = FindAnchors(scene);
            if (anchors.Count == 0) return;
            Sprite[][] sprites = LoadSprites();
            if (sprites == null) return;

            for (int i = 0; i < plan.Kinds.Length; i++)
            {
                SecondaryEnemyKind kind = plan.Kinds[i];
                Vector2 position = anchors[Mathf.Min(i, anchors.Count - 1)];
                var go = new GameObject("Enemigo_" + kind);
                go.AddComponent<SecondaryEnemy2D>().Setup(kind, sprites[(int)kind], position);
                SceneManager.MoveGameObjectToScene(go, scene);
            }
        }

        private static List<Vector2> FindAnchors(Scene scene)
        {
            var result = new List<Vector2>();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                foreach (var auto in roots[i].GetComponentsInChildren<MiniAutoController>(true))
                    result.Add(auto.transform.position);
            }

            if (result.Count == 0)
            {
                for (int i = 0; i < roots.Length; i++)
                {
                    foreach (var camera in roots[i].GetComponentsInChildren<SecurityCamera2D>(true))
                        result.Add(camera.transform.position);
                }
            }

            return result;
        }

        private static Sprite[][] LoadSprites()
        {
            if (cache != null && cache[0][0] != null) return cache;
            Texture2D texture = Resources.Load<Texture2D>(TexturePath);
            if (texture == null) return null;
            texture.filterMode = FilterMode.Point;
            cache = new Sprite[4][];
            for (int row = 0; row < 4; row++)
            {
                cache[row] = new Sprite[2];
                for (int frame = 0; frame < 2; frame++)
                {
                    var rect = new Rect(frame * 32, texture.height - (row + 1) * 32, 32, 32);
                    cache[row][frame] = Sprite.Create(texture, rect, new Vector2(0.5f, 0f), 32f);
                }
            }

            return cache;
        }
    }
}
