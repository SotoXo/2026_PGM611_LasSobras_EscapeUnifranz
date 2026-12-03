using System.Linq;
using UnityEngine;
namespace EscapeUNIFRANZ.Core
{
    public sealed partial class GameState
    {
        public const float FlashlightCapacitySeconds = 180f;
        [SerializeField] private bool flashlightChargeInitialized;
        [SerializeField] private float flashlightChargeSeconds;
        public float FlashlightChargeSeconds => flashlightChargeInitialized ? Mathf.Clamp(flashlightChargeSeconds,0f,FlashlightCapacitySeconds) : FlashlightCapacitySeconds;
        public int FlashlightBatteryPercent => Mathf.CeilToInt(FlashlightChargeSeconds / FlashlightCapacitySeconds * 100f);
        // The last battery required for reception cannot be spent on the flashlight.
        public bool CanRechargeFlashlight => HasItem("flashlight") && FlashlightChargeSeconds < FlashlightCapacitySeconds && HasItem("battery") &&
            (HasFlag(GameFlagId.EntranceBatteryInstalled) || carriedItems.Count(id=>id=="battery")>1);
        public bool DrainFlashlight(float seconds)
        {
            if(!HasActiveFlashlight || seconds<=0f || float.IsNaN(seconds) || float.IsInfinity(seconds))return false;
            int previousPercent=FlashlightBatteryPercent;
            flashlightChargeSeconds=Mathf.Max(0f,FlashlightChargeSeconds-seconds);flashlightChargeInitialized=true;
            bool depleted=flashlightChargeSeconds<=0f;
            if(depleted)flashlightOn=false;
            if(depleted || previousPercent!=FlashlightBatteryPercent)InventoryChanged?.Invoke();
            return depleted;
        }
        public bool RechargeFlashlight()
        {
            if(!CanRechargeFlashlight)return false;
            flashlightChargeSeconds=FlashlightCapacitySeconds;flashlightChargeInitialized=true;
            TryUseItem("battery");return true;
        }
    }
}
