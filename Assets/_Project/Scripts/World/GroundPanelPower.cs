using EscapeUNIFRANZ.Core;
using UnityEngine;
namespace EscapeUNIFRANZ.World
{
    public sealed class GroundPanelPower : MonoBehaviour,IZoneRuntimeInitializable
    {
        public void Initialize(ZoneRuntimeContext context)=>context.Session.State.SetFlag(GameFlagId.EntranceBatteryInstalled);
    }
}
