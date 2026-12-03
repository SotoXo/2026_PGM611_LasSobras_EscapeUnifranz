using UnityEngine;

namespace EscapeUNIFRANZ.Player
{
    /// <summary>
    /// Dibuja la linterna en la mano del protagonista y la mantiene sincronizada con la
    /// dirección (frente, espalda, izquierda, derecha) y con el fotograma de caminata del
    /// Animator. No toca el Animator ni la escena: el sprite se carga de Resources y el
    /// componente lo crea PlayerVisionController si no existe.
    /// Convención de las tablas: el origen es el pivote del sprite del jugador (centro-pie)
    /// y la unidad es el mundo (los sprites del jugador usan 32 píxeles por unidad).
    /// </summary>
    [DefaultExecutionOrder(-120)]
    [DisallowMultipleComponent]
    public sealed class PlayerFlashlightVisual : MonoBehaviour
    {
        public const string ResourcePath = "Flashlight/linterna_mano";
        public const int FramesPerDirection = 3;
        private const float PixelsPerUnit = 32f;
        // La linterna mide 9 px y su pivote está al 20 %, así que la punta queda a 7,2 px de la mano.
        private const float TipDistance = 7.2f / PixelsPerUnit;

        // Posición de la mano por dirección (orden del enum: Front, Back, Left, Right) y fotograma.
        // Medida sobre los sprites oficiales del personaje (Official/*.aseprite).
        private static readonly Vector2[][] HandOffsets =
        {
            new[] { new Vector2(-0.1875f, 0.2500f), new Vector2(-0.2188f, 0.2031f), new Vector2(-0.1719f, 0.2031f) },
            new[] { new Vector2( 0.1562f, 0.2031f), new Vector2( 0.1719f, 0.2031f), new Vector2( 0.1875f, 0.1719f) },
            new[] { new Vector2(-0.0300f, 0.1406f), new Vector2(-0.0312f, 0.1250f), new Vector2(-0.2500f, 0.1406f) },
            new[] { new Vector2(-0.1094f, 0.1406f), new Vector2( 0.0156f, 0.1250f), new Vector2( 0.0938f, 0.1406f) },
        };

        [SerializeField] private PlayerVisualController visualController;
        [SerializeField] private PlayerVisionController vision;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private Sprite flashlightSprite;
        [SerializeField] private Color litColor = Color.white;
        [SerializeField] private Color offColor = new Color(0.55f, 0.55f, 0.6f, 1f);

        private SpriteRenderer flashlightRenderer;
        private PlayerVisualController.FacingDirection direction;
        private bool shown;

        /// <summary>Punta de la linterna en coordenadas locales del jugador.</summary>
        public Vector3 TipLocalPosition { get; private set; }
        public bool IsShown => shown;

        public static Vector2 ResolveHandOffset(PlayerVisualController.FacingDirection facing, int frame)
        {
            Vector2[] frames = HandOffsets[(int)facing];
            return frames[Mathf.Clamp(frame, 0, frames.Length - 1)];
        }

        /// <summary>Rotación en Z para que el haz apunte hacia donde mira el personaje.</summary>
        public static float ResolveRotationDegrees(PlayerVisualController.FacingDirection facing)
        {
            switch (facing)
            {
                case PlayerVisualController.FacingDirection.Front: return -90f;
                case PlayerVisualController.FacingDirection.Back: return 90f;
                default: return 0f; // Left usa flipX, Right apunta a +X como el arte original.
            }
        }

        public static Vector2 ResolveAimVector(PlayerVisualController.FacingDirection facing)
        {
            switch (facing)
            {
                case PlayerVisualController.FacingDirection.Front: return Vector2.down;
                case PlayerVisualController.FacingDirection.Back: return Vector2.up;
                case PlayerVisualController.FacingDirection.Left: return Vector2.left;
                default: return Vector2.right;
            }
        }

        /// <summary>Lee el número final del nombre del sprite ("Frame_2" → 2).</summary>
        public static int ResolveFrameIndex(Sprite sprite)
        {
            if (sprite == null || string.IsNullOrEmpty(sprite.name)) return 0;
            string name = sprite.name;
            int end = name.Length, start = end;
            while (start > 0 && char.IsDigit(name[start - 1])) start--;
            return start < end && int.TryParse(name.Substring(start), out int value) ? value : 0;
        }

        private void Awake()
        {
            if (visualController == null) visualController = GetComponent<PlayerVisualController>();
            if (vision == null) vision = GetComponent<PlayerVisionController>();
            if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<SpriteRenderer>(true);
            if (flashlightSprite == null) flashlightSprite = Resources.Load<Sprite>(ResourcePath);
            BuildRenderer();
        }

        private void BuildRenderer()
        {
            if (flashlightRenderer != null) return;
            var child = new GameObject("FlashlightInHand");
            child.transform.SetParent(transform, false);
            flashlightRenderer = child.AddComponent<SpriteRenderer>();
            flashlightRenderer.sprite = flashlightSprite;
            flashlightRenderer.enabled = false;
            if (bodyRenderer != null)
            {
                flashlightRenderer.sharedMaterial = bodyRenderer.sharedMaterial;
                flashlightRenderer.sortingLayerID = bodyRenderer.sortingLayerID;
                flashlightRenderer.renderingLayerMask = bodyRenderer.renderingLayerMask;
            }
        }

        private void LateUpdate()
        {
            if (flashlightRenderer == null || flashlightSprite == null) return;
            bool owned = vision != null && vision.FlashlightOwned;
            if (owned != shown)
            {
                shown = owned;
                flashlightRenderer.enabled = owned;
            }

            if (!owned) return;

            direction = visualController != null ? visualController.CurrentDirection : PlayerVisualController.FacingDirection.Front;
            int frame = ResolveFrameIndex(bodyRenderer != null ? bodyRenderer.sprite : null);
            Vector2 hand = ResolveHandOffset(direction, frame);

            // Ajuste al píxel del personaje para que no "tiemble" entre fotogramas.
            hand.x = Mathf.Round(hand.x * PixelsPerUnit) / PixelsPerUnit;
            hand.y = Mathf.Round(hand.y * PixelsPerUnit) / PixelsPerUnit;

            Transform t = flashlightRenderer.transform;
            t.localPosition = new Vector3(hand.x, hand.y, 0f);
            t.localRotation = Quaternion.Euler(0f, 0f, ResolveRotationDegrees(direction));
            flashlightRenderer.flipX = direction == PlayerVisualController.FacingDirection.Left;

            // Detrás del cuerpo al mirar hacia arriba; delante en el resto de direcciones.
            int bodyOrder = bodyRenderer != null ? bodyRenderer.sortingOrder : 0;
            flashlightRenderer.sortingOrder = bodyOrder + (direction == PlayerVisualController.FacingDirection.Back ? -1 : 1);
            flashlightRenderer.color = vision.FlashlightSwitchedOn ? litColor : offColor;

            Vector2 aim = ResolveAimVector(direction);
            TipLocalPosition = new Vector3(hand.x + aim.x * TipDistance, hand.y + aim.y * TipDistance, 0f);
        }
    }
}
