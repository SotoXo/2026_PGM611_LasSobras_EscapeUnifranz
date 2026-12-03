using UnityEngine;
namespace EscapeUNIFRANZ.World
{
    [CreateAssetMenu(menuName="Escape UNIFRANZ/Arte de piso")]
    public sealed class FloorMapArt : ScriptableObject
    {
        public int floor;
        public Texture2D ground,walls,objects,decoration,chatarraPuerta,preview;
        public string editablePath,scenePath;
    }
}
