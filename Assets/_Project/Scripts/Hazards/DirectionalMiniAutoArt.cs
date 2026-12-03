using System;
using UnityEngine;

namespace EscapeUNIFRANZ.Hazards
{
    [CreateAssetMenu(menuName = "Escape UNIFRANZ/Arte direccional de mini auto")]
    public sealed class DirectionalMiniAutoArt : ScriptableObject
    {
        [Serializable] public sealed class Direction
        {
            public Sprite idle, lightWear, heavyWear;
            public Sprite[] movement, alert, damaged;
            public Sprite[] explosion;
            public float[] explosionSeconds;
        }
        // Authored direction order: right, left, down, up.
        public Direction[] directions;
        public float frameSeconds = .12f;

        internal Sprite Frame(Vector2 facing, MiniAutoWear wear, bool moving, MobileThreatState state,
            float time, bool impact)
        {
            if (directions == null || directions.Length != 4) return null;
            int index = Mathf.Abs(facing.x) > Mathf.Abs(facing.y)
                ? (facing.x > 0 ? 0 : 1) : (facing.y > 0 ? 3 : 2);
            var direction = directions[index];
            Sprite[] frames = impact ? direction.damaged
                : state == MobileThreatState.Alert || state == MobileThreatState.Suspicious ? direction.alert
                : moving ? (wear == MiniAutoWear.Healthy ? direction.movement : direction.damaged) : null;
            if (frames != null && frames.Length > 0)
                return frames[Mathf.FloorToInt(Mathf.Max(0, time) / Mathf.Max(.01f, frameSeconds)) % frames.Length];
            return wear == MiniAutoWear.Heavy ? direction.heavyWear
                : wear == MiniAutoWear.Light ? direction.lightWear : direction.idle;
        }
    }
}
