using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class DeathDelayWorkshopRobotTests
    {
        [Test]public void DefeatKeepsTheMapForTwoSecondsAndBlocksDuplicateDeathAndPause()
        {
            var root=new GameObject("DeathDelay");
            try
            {
                var mode=root.AddComponent<GameplayModeController>();var controller=root.AddComponent<GameFlowController>();var settings=new SerializedObject(controller);settings.FindProperty("gameplayMode").objectReferenceValue=mode;settings.ApplyModifiedPropertiesWithoutUndo();
                var flow=(PresentationFlowState)typeof(GameFlowController).GetField("flow",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(controller);flow.LoadSavedGame();flow.CompleteLoading();
                Assert.That(controller.ShowDefeat("Explosión",null),Is.True);Assert.That(controller.IsDefeatPending,Is.True);Assert.That(controller.CurrentScreen,Is.EqualTo(PresentationScreen.Gameplay));Assert.That(controller.ShowsGameplayHud,Is.True);Assert.That(mode.AllowsMovement,Is.False);
                controller.PauseGame();Assert.That(controller.ShowDefeat("Segundo golpe",null),Is.False);controller.AdvanceDefeatDelay(1.99f);Assert.That(controller.CurrentScreen,Is.EqualTo(PresentationScreen.Gameplay));
                controller.AdvanceDefeatDelay(.02f);Assert.That(controller.CurrentScreen,Is.EqualTo(PresentationScreen.Defeat));Assert.That(controller.IsDefeatPending,Is.False);Assert.That(controller.DefeatReason,Is.EqualTo("Explosión"));Assert.That(Time.timeScale,Is.Zero);
            }
            finally{Object.DestroyImmediate(root);Time.timeScale=1;}
        }
    }
}
