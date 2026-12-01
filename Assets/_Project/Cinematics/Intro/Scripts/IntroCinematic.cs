using System;
using EscapeUNIFRANZ.Narrative;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeUNIFRANZ.Cinematics
{
    /// <summary>Plays illustrated shots while the presentation flow keeps game time frozen.</summary>
    [DisallowMultipleComponent]
    public sealed class IntroCinematic : MonoBehaviour
    {
        [Serializable]
        private sealed class Shot
        {
            public string location;
            [TextArea(2, 4)] public string caption;
            [Min(1f)] public float duration = 6f;
            public Sprite background;
            public Sprite alternateBackground;
            [Tooltip("0 uses Background, 1 uses Alternate Background. Time is normalized per shot.")]
            public AnimationCurve alternateOpacity;
            public Sprite light;
            public AnimationCurve lightOpacity;
            public Sprite subject;
            public Vector2 subjectSize;
            public Vector2 subjectFrom;
            public Vector2 subjectTo;
            [Min(1f)] public float zoomFrom = 1f;
            [Min(1f)] public float zoomTo = 1.06f;
            public Vector2 panFrom;
            public Vector2 panTo;
            [Tooltip("Opacity of the interference strips over normalized shot time.")]
            public AnimationCurve interference;
        }

        [SerializeField] private Shot[] shots = Array.Empty<Shot>();
        [SerializeField, Min(.01f)] private float fadeSeconds = .42f;
        [SerializeField, Min(.01f)] private float skipFadeSeconds = .22f;
        [SerializeField, Min(1f)] private float charactersPerSecond = 37f;
        [SerializeField] private RectTransform artwork;
        [SerializeField] private Image background;
        [SerializeField] private Image alternateBackground;
        [SerializeField] private Image lightLayer;
        [SerializeField] private Image subject;
        [SerializeField] private RectTransform interferenceArea;
        [SerializeField] private Image[] interferenceStrips;
        [SerializeField] private Image fade;
        [SerializeField] private TMP_Text locationLabel;
        [SerializeField] private TMP_Text captionLabel;
        [SerializeField] private Button skipButton;

        private Action onFinished;
        private int shotIndex;
        private double shotStartedAt;
        private double skipStartedAt;
        private float skipStartOpacity;
        private bool skipping;

        public bool Play(Action finished)
        {
            if (shots == null || shots.Length == 0)
                return false;

            onFinished = finished;
            shotIndex = 0;
            skipping = false;
            shotStartedAt = Time.unscaledTimeAsDouble;
            skipButton.interactable = true;
            skipButton.Select();
            IntroAudioTrack.Begin();
            ShowShot();
            Render(0f);
            return true;
        }

        private void Awake() => skipButton.onClick.AddListener(RequestSkip);

        private void OnDestroy() => skipButton.onClick.RemoveListener(RequestSkip);

        private void OnDisable()
        {
            if (onFinished != null) IntroAudioTrack.End();
        }

        public void RequestSkip()
        {
            if (onFinished == null || skipping)
                return;

            skipStartedAt = Time.unscaledTimeAsDouble;
            skipStartOpacity = fade.color.a;
            skipping = true;
            IntroAudioTrack.End();
            skipButton.interactable = false;
        }

        private void Update()
        {
            if (onFinished == null)
                return;

            double now = Time.unscaledTimeAsDouble;
            if (skipping)
            {
                float progress = (float)(now - skipStartedAt) / skipFadeSeconds;
                SetOpacity(fade, Mathf.Lerp(skipStartOpacity, 1f, progress));
                if (progress >= 1f) Finish();
                return;
            }

            float elapsed = (float)(now - shotStartedAt);
            // Preserve the authored schedule when one frame straddles a shot boundary.
            while (elapsed >= shots[shotIndex].duration)
            {
                shotStartedAt += shots[shotIndex].duration;
                if (++shotIndex == shots.Length)
                {
                    Finish();
                    return;
                }
                elapsed = (float)(now - shotStartedAt);
                ShowShot();
            }
            Render(elapsed);
        }

        private void ShowShot()
        {
            Shot shot = shots[shotIndex];
            SetBackdrop(background, shot.background);
            SetBackdrop(alternateBackground, shot.alternateBackground);
            SetBackdrop(lightLayer, shot.light);
            SetSprite(subject, shot.subject);
            subject.rectTransform.sizeDelta = shot.subjectSize;
            locationLabel.text = shot.location;
            captionLabel.maxVisibleCharacters = int.MaxValue;
            captionLabel.text = shot.caption;
            captionLabel.ForceMeshUpdate();
            captionLabel.maxVisibleCharacters = 0;
        }

        private void Render(float elapsed)
        {
            Shot shot = shots[shotIndex];
            float time = elapsed / shot.duration;
            IntroAudioTrack.Render(shotIndex, time);
            float motion = Mathf.SmoothStep(0f, 1f, time);
            artwork.localScale = Vector3.one * Mathf.Lerp(shot.zoomFrom, shot.zoomTo, motion);
            artwork.anchoredPosition = SnapToPixel(Vector2.Lerp(shot.panFrom, shot.panTo, motion));
            subject.rectTransform.anchoredPosition = SnapToPixel(Vector2.Lerp(shot.subjectFrom, shot.subjectTo, motion));
            SetOpacity(alternateBackground, Evaluate(shot.alternateOpacity, time));
            SetOpacity(lightLayer, Evaluate(shot.lightOpacity, time));
            RenderInterference(elapsed, Evaluate(shot.interference, time, 0f));

            captionLabel.maxVisibleCharacters = Mathf.Max(0, Mathf.FloorToInt((elapsed - .28f) * charactersPerSecond));
            float edge = Mathf.Min(fadeSeconds, shot.duration * .5f);
            SetOpacity(fade, 1f - Mathf.Clamp01(Mathf.Min(elapsed, shot.duration - elapsed) / edge));
        }

        private void RenderInterference(float elapsed, float intensity)
        {
            interferenceArea.gameObject.SetActive(intensity > .01f);
            if (intensity <= .01f) return;

            int tick = Mathf.FloorToInt(elapsed * 9f);
            Vector2 size = interferenceArea.rect.size;
            for (int i = 0; i < interferenceStrips.Length; i++)
            {
                Image strip = interferenceStrips[i];
                float x = Mathf.Repeat(tick * 13 + i * 37, 91f) / 91f;
                float y = Mathf.Repeat(tick * 23 + i * 53, 101f) / 101f;
                strip.rectTransform.anchoredPosition = SnapToPixel(new Vector2(x * size.x, -y * size.y));
                SetOpacity(strip, intensity * (.32f + i * .1f));
            }
        }

        private void Finish()
        {
            IntroAudioTrack.End();
            SetOpacity(fade, 1f);
            Action finished = onFinished;
            onFinished = null;
            finished?.Invoke();
        }

        private static Vector2 SnapToPixel(Vector2 p) =>
            new Vector2(Mathf.Round(p.x / 3f) * 3f, Mathf.Round(p.y / 3f) * 3f);

        private static float Evaluate(AnimationCurve curve, float time, float defaultValue = 1f) =>
            curve != null && curve.length > 0 ? Mathf.Clamp01(curve.Evaluate(time)) : defaultValue;

        private void SetBackdrop(Image image, Sprite sprite)
        {
            SetSprite(image, sprite);
            if (sprite == null) return;
            Vector2 frame = artwork.rect.size;
            Vector2 size = sprite.rect.size;
            image.rectTransform.sizeDelta = size * Mathf.Max(frame.x / size.x, frame.y / size.y);
        }

        private static void SetSprite(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.enabled = sprite != null;
        }

        private static void SetOpacity(Image image, float opacity)
        {
            Color color = image.color;
            color.a = opacity;
            image.color = color;
        }
    }
}
