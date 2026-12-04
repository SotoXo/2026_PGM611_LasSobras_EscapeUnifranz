using System.Reflection;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Hazards;
using NUnit.Framework;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class FlashlightBatteryTests
    {
        [Test] public void ChargeOnlyDrainsWhenOwnedAndOnAndCannotRestartEmpty()
        {
            var s=new GameState();s.DrainFlashlight(10);Assert.That(s.FlashlightChargeSeconds,Is.EqualTo(180));
            s.AddItem("flashlight");s.DrainFlashlight(40);Assert.That(s.FlashlightChargeSeconds,Is.EqualTo(140));
            s.ToggleFlashlight();s.DrainFlashlight(20);Assert.That(s.FlashlightChargeSeconds,Is.EqualTo(140));
            s.ToggleFlashlight();Assert.That(s.DrainFlashlight(300),Is.True);Assert.That(s.HasActiveFlashlight,Is.False);Assert.That(s.FlashlightBatteryPercent,Is.Zero);Assert.That(s.ToggleFlashlight(),Is.False);
        }
        [Test] public void ChargingConsumesOneSpareButReservesTheReceptionBattery()
        {
            var s=new GameState();s.AddItem("flashlight");s.DrainFlashlight(30);s.AddItem("battery");Assert.That(s.RechargeFlashlight(),Is.False);
            s.AddItem("battery");Assert.That(s.RechargeFlashlight(),Is.True);Assert.That(s.FlashlightBatteryPercent,Is.EqualTo(100));Assert.That(s.HasItem("battery"),Is.True);
            Assert.That(s.RechargeFlashlight(),Is.False);s.DrainFlashlight(180);s.SetFlag(GameFlagId.EntranceBatteryInstalled);Assert.That(s.RechargeFlashlight(),Is.True);Assert.That(s.HasItem("battery"),Is.False);Assert.That(s.FlashlightOn,Is.False);Assert.That(s.ToggleFlashlight(),Is.True);
        }
        [Test] public void ChargeSurvivesSaveAndOldStatesStartCharged()
        {
            var s=new GameState();s.AddItem("flashlight");s.DrainFlashlight(60);
            var loaded=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(s));Assert.That(loaded.FlashlightChargeSeconds,Is.EqualTo(120));
            var legacy=JsonUtility.FromJson<GameState>("{}");Assert.That(legacy.FlashlightChargeSeconds,Is.EqualTo(180));
        }
        [Test] public void CartRemainsVisibleForOneAndAHalfSecondsAndReilluminationResetsTheDelay()
        {
            var obj=new GameObject("FlashlightMemoryCart");
            try
            {
                var sr=obj.AddComponent<SpriteRenderer>();var unit=obj.AddComponent<MiniAutoController>();
                typeof(MiniAutoController).GetMethod("Awake",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(unit,null);
                var tick=typeof(MiniAutoController).GetMethod("UpdateBeamMemory",BindingFlags.Instance|BindingFlags.NonPublic);
                Assert.That(sr.color.a,Is.EqualTo(MiniAutoController.DarkBodyOpacity));
                tick.Invoke(unit,new object[]{true,10f});Assert.That(sr.color.a,Is.EqualTo(1f));
                tick.Invoke(unit,new object[]{false,11.49f});Assert.That(sr.color.a,Is.EqualTo(1f));
                tick.Invoke(unit,new object[]{true,11.49f});tick.Invoke(unit,new object[]{false,12f});Assert.That(sr.color.a,Is.EqualTo(1f));
                tick.Invoke(unit,new object[]{false,12.99f});Assert.That(sr.forceRenderingOff,Is.False);Assert.That(sr.color.a,Is.EqualTo(MiniAutoController.DarkBodyOpacity));Assert.That(unit.enabled,Is.True);
            }
            finally{Object.DestroyImmediate(obj);}
        }
        [Test] public void DimBodyPreservesTintOriginalAlphaAndExternalStairHiding()
        {
            var obj=new GameObject("DimCartTint");
            try
            {
                var sr=obj.AddComponent<SpriteRenderer>();sr.color=new Color(.8f,.6f,.4f,.75f);
                var unit=obj.AddComponent<MiniAutoController>();
                typeof(MiniAutoController).GetMethod("Awake",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(unit,null);
                var tick=typeof(MiniAutoController).GetMethod("UpdateBeamMemory",BindingFlags.Instance|BindingFlags.NonPublic);
                tick.Invoke(unit,new object[]{false,0f});Assert.That(sr.color.a,Is.EqualTo(.75f*MiniAutoController.DarkBodyOpacity).Within(.001f));
                Assert.That(sr.color.r,Is.EqualTo(.8f));sr.forceRenderingOff=true;
                tick.Invoke(unit,new object[]{true,1f});Assert.That(sr.color.a,Is.EqualTo(.75f));Assert.That(sr.forceRenderingOff,Is.True,"Flashlight must not reveal a floor hidden by the stair transition.");
                tick.Invoke(unit,new object[]{false,3f});Assert.That(sr.color.a,Is.EqualTo(.75f*MiniAutoController.DarkBodyOpacity).Within(.001f));
            }
            finally{Object.DestroyImmediate(obj);}
        }
    }
}
