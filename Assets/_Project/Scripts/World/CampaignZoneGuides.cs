using UnityEngine;
namespace EscapeUNIFRANZ.World
{
    public sealed class CampaignZoneGuides:MonoBehaviour
    {
        [System.Serializable]public sealed class Point{public string kind;public Transform target;}
        public Point[] points;
        public int floor;
    }
}
