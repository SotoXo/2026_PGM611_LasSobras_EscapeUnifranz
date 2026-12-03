using System.Linq;
using System.Reflection;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class CrackCollisionTests
    {
        [Test] public void ThirdFloorNoLongerCreatesAnimatedCracksOrTheirBlockingHoles()
        {
            using(var inspection=SceneInspection.Open("Assets/_Project/Scenes/Zones/Z08_Piso3Aulas.unity"))
            {
                Assert.That(inspection.Scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<CrabRoomRupture>(true)),Is.Empty);
            }
        }
    }
}
