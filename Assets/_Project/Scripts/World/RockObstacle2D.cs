using UnityEngine;

namespace EscapeUNIFRANZ.World
{
    /// <summary>
    /// Roca que bloquea el paso. Ajusta sola un BoxCollider2D a la base del sprite (la parte
    /// que toca el suelo) para que el jugador pueda pasar por detrás de la parte alta y no
    /// choque con el aire. Usa la capa de orden "World" ordenada por Y, igual que la decoración.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class RockObstacle2D : MonoBehaviour
    {
        [SerializeField, Range(0.4f, 1f)] private float colliderWidthRatio = 0.86f;
        [SerializeField, Range(0.2f, 0.8f)] private float colliderHeightRatio = 0.45f;
        [SerializeField] private string sortingLayerName = "World";

        private void Awake() { Apply(); }
        private void OnValidate() { if (isActiveAndEnabled) Apply(); }

        /// <summary>Tamaño y centro del collider para un sprite de bounds dados (puro, testeable).</summary>
        public static void ResolveCollider(Bounds spriteBounds, float widthRatio, float heightRatio, out Vector2 size, out Vector2 offset)
        {
            size = new Vector2(spriteBounds.size.x * widthRatio, spriteBounds.size.y * heightRatio);
            offset = new Vector2(spriteBounds.center.x, spriteBounds.min.y + size.y * 0.5f);
        }

        private void Apply()
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) return;
            if (SortingLayer.IsValid(SortingLayer.NameToID(sortingLayerName))) sr.sortingLayerName = sortingLayerName;
            sr.sortingOrder = Mathf.RoundToInt(-transform.position.y * 10f);

            var box = GetComponent<BoxCollider2D>();
            if (box == null) box = gameObject.AddComponent<BoxCollider2D>();
            box.isTrigger = false;
            ResolveCollider(sr.sprite.bounds, colliderWidthRatio, colliderHeightRatio, out Vector2 size, out Vector2 offset);
            box.size = size;
            box.offset = offset;
        }
    }
}
