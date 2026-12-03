using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class PlayerFlashlightArtTests
    {
        [Test]public void PlayerUsesTheFourFlashlightDirectionsOnlyWhenTheLampIsOn()
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity"))
            {
                var visual=scene.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<PlayerVisualController>(true)).Single();
                var animator=visual.GetComponentInChildren<Animator>(true);typeof(PlayerVisualController).GetField("animator",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(visual,animator);
                var normal=animator.runtimeAnimatorController;var controller=visual.flashlightController as AnimatorOverrideController;Assert.That(controller,Is.Not.Null);Assert.That(controller.overridesCount,Is.EqualTo(8));
                foreach(var name in new[]{"IdleFront","IdleBack","IdleLeft","IdleRight","WalkFront","WalkBack","WalkLeft","WalkRight"})
                {var clip=controller[name];Assert.That(AssetDatabase.GetAssetPath(clip),Does.Contain("Con_Linterna/Generated/"));var keys=AnimationUtility.GetObjectReferenceCurve(clip,AnimationUtility.GetObjectReferenceCurveBindings(clip).Single());Assert.That(keys.All(k=>((Sprite)k.value).rect.size==new Vector2(32,32)),Is.True);}
                visual.SetFlashlightArt(true);Assert.That(animator.runtimeAnimatorController,Is.EqualTo(controller));
                visual.SetFlashlightArt(false);Assert.That(animator.runtimeAnimatorController,Is.EqualTo(normal));
            }
        }
    }
}
