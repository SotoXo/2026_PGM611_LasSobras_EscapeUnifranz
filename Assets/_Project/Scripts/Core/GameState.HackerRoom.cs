using UnityEngine;
namespace EscapeUNIFRANZ.Core
{
    public sealed partial class GameState
    {
        [SerializeField] private bool hackerBombPlanted;
        [SerializeField] private float hackerBombStartedAt;
        public bool HackerBombPlanted => hackerBombPlanted;
        public float HackerBombAge => hackerBombPlanted ? Mathf.Max(0, worldPlaySeconds - hackerBombStartedAt) : 0;
        public bool TryPlantHackerBomb()
        {
            if (hackerBombPlanted || !TryUseItem(BombItemId)) return false;
            hackerBombPlanted = true; hackerBombStartedAt = worldPlaySeconds; return true;
        }
        public void DetonateHackerBomb(float blastAge)
        {
            if (hackerBombPlanted && HackerBombAge >= blastAge) return;
            hackerBombPlanted = true; hackerBombStartedAt = worldPlaySeconds - blastAge;
        }
    }
}
