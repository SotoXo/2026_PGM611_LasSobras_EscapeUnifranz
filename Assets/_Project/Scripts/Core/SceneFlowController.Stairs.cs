using EscapeUNIFRANZ.World;
using UnityEngine;
namespace EscapeUNIFRANZ.Core
{
    public sealed partial class SceneFlowController
    {
        private string stairDepartureZone, stairDepartureScene, stairDepartureSpawn;
        private bool recoveringStairs;
        // Physical stairs do not enable the disabled elevator buttons.
        public bool GoThroughStairs(UStairway stairs, bool descending)
        {
            if (IsTransitioning || stairs == null || playerBody == null || session?.State == null ||
                !stairs.IsDark || stairs.Descending != descending || !stairs.CanTravel(descending)) return false;
            string source = "piso" + stairs.floor + "_aulas";
            if (session.State.CurrentZoneId != source ||
                ((Vector2)stairs.transform.position - playerBody.position).sqrMagnitude > 9f) return false;
            string target = "piso" + (stairs.floor + (descending ? -1 : 1)) + "_aulas";
            if(target=="piso3_aulas"&&!session.State.CanEnterCampaignThirdFloor)
            {session.ShowMessage("Apaga la fábrica del piso 4 y encuentra la llave del piso 3 antes de bajar.");return false;}
            if (zoneCatalog == null || !zoneCatalog.TryResolveScene(target, out string path, out _)) return false;
            if (!zoneCatalog.TryResolveScene(source, out stairDepartureScene, out _)) return false;
            stairDepartureZone = source;
            stairDepartureSpawn = descending ? stairs.downArrivalSpawnId : stairs.upArrivalSpawnId;
            StartCoroutine(TransitionRoutine(target, descending ? stairs.downArrivalSpawnId : stairs.upArrivalSpawnId, path, false, true));
            return true;
        }
    }
}
