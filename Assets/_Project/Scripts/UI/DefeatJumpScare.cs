using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeUNIFRANZ.UI
{
    /// <summary>
    /// Susto breve al perder: pantalla negra, cara de FRANCIS que crece con temblor y grito.
    /// Dura ~1 s, usa tiempo real (el juego puede estar pausado) y respeta "reducir destellos".
    /// Los recursos se cargan de Resources/JumpScare. Si faltan, no hace nada.
    /// </summary>
    public sealed class DefeatJumpScare : MonoBehaviour
    {
        private const string FaceResource = "JumpScare/francis_jumpscare";
        private const float Duration = 1.0f;

        public static bool IsPlaying { get; private set; }

        /// <summary>Clave del villano que causó la derrota ("dron", "limpiador", "altavoz", "profe").
        /// Los encuentros la asignan antes de perder; vacía = cara de FRANCIS.</summary>
        public static string NextFace { get; set; }

        public static void Play()
        {
            if (IsPlaying) return;
            string key = string.IsNullOrEmpty(NextFace) ? null : "JumpScare/jumpscare_" + NextFace;
            NextFace = null;
            string path = key != null && Resources.Load<Sprite>(key) != null ? key : FaceResource;
            var face = Resources.Load<Sprite>(path);
            if (face == null) return;
            var go = new GameObject("DefeatJumpScare");
            go.AddComponent<DefeatJumpScare>().Begin(face, Resources.Load<AudioClip>(path));
        }

        private void Begin(Sprite face, AudioClip scream) { StartCoroutine(Run(face, scream)); }

        private IEnumerator Run(Sprite face, AudioClip scream)
        {
            IsPlaying = true;
            bool calm = EscapeUNIFRANZ.Core.GameOptions.ReduceFlashes;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var black = NewImage("Black", transform, Color.black, null);
            Stretch(black.rectTransform);
            var faceImage = NewImage("Face", transform, Color.white, face);
            faceImage.preserveAspect = true;
            faceImage.rectTransform.sizeDelta = new Vector2(Screen.height * 0.9f, Screen.height * 0.9f);
            var flash = NewImage("Flash", transform, Color.white, null);
            Stretch(flash.rectTransform);
            flash.color = new Color(1f, 1f, 1f, 0f);

            if (scream != null)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.clip = scream; src.ignoreListenerPause = true; src.spatialBlend = 0f;
                src.volume = Mathf.Clamp01(EscapeUNIFRANZ.Core.GameOptions.MasterVolume);
                src.PlayDelayed(0.05f);
            }

            float t = 0f;
            while (t < Duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / Duration);
                float scale = Mathf.Lerp(0.7f, 1.35f, 1f - (1f - k) * (1f - k));
                faceImage.rectTransform.localScale = Vector3.one * scale;
                float shake = calm ? 0f : (1f - k) * 18f;
                faceImage.rectTransform.anchoredPosition = new Vector2(Random.Range(-shake, shake), Random.Range(-shake, shake));
                faceImage.enabled = t > 0.08f;                       // 80 ms de negro antes del susto
                if (!calm) flash.color = new Color(1f, 1f, 1f, t > 0.08f && t < 0.14f ? 0.8f : 0f);
                float fade = Mathf.Clamp01((Duration - t) / 0.25f);   // salida suave
                faceImage.color = new Color(1f, 1f, 1f, fade);
                black.color = new Color(0f, 0f, 0f, fade);
                yield return null;
            }

            IsPlaying = false;
            Destroy(gameObject);
        }

        private void OnDestroy() { IsPlaying = false; }

        private static Image NewImage(string name, Transform parent, Color color, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color; image.sprite = sprite; image.raycastTarget = false;
            return image;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }
    }
}
