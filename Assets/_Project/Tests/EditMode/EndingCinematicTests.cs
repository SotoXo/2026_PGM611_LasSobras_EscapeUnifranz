using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.UI;
using EscapeUNIFRANZ.World;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class EndingCinematicTests
    {
        [Test]public void AllAuthoredFramesPlayBeforeVictoryAndCanResumeAfterSavingAtExit()
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity"))
            {
                var ending=scene.Scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<EndingCinematic>()).Single();
                var flow=scene.Scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<GameFlowController>()).Single();
                Assert.That(new SerializedObject(flow).FindProperty("endingCinematic").objectReferenceValue,Is.SameAs(ending));
                Assert.That(ending.frames.Length,Is.EqualTo(64));Assert.That(ending.Duration,Is.EqualTo(8.73f).Within(.001f));
                Assert.That(ending.frames.All(f=>f.rect.size==new Vector2(320,240)&&f.texture.filterMode==FilterMode.Point),Is.True);
                var state=new GameState();state.MarkFinalServersRed();state.AdvanceFinalEscape(1.2f);Assert.That(state.TryFinishFinalEscape("entrada"),Is.True);
                state=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(state));Assert.That(state.FinalEscapeCinematicPending,Is.True);Assert.That(state.HasFlag(GameFlagId.GameCompleted),Is.False);
                state.AdvanceFinalEscape(100);Assert.That(state.FinalEscapeExpired,Is.False);
                int completed=0;Assert.That(ending.Play(()=>{completed++;state.CompleteFinalEscapeCinematic();}),Is.True);Assert.That(ending.Play(()=>completed++),Is.False);
                ending.Advance(ending.Duration-.02f);Assert.That(completed,Is.Zero);Assert.That(ending.CurrentFrame,Is.EqualTo(63));Assert.That(state.HasFlag(GameFlagId.GameCompleted),Is.False);
                ending.Advance(.03f);Assert.That(completed,Is.EqualTo(1));Assert.That(ending.IsPlaying,Is.False);Assert.That(state.HasFlag(GameFlagId.GameCompleted),Is.True);
                ending.Advance(100);Assert.That(completed,Is.EqualTo(1));ending.Cancel();Assert.That(ending.transform.Find("Cinematica_Final").gameObject.activeSelf,Is.False,"Hidden cinematic must not leave a full-screen overlay over outcomes");
                Assert.That(ending.Play(()=>{}),Is.True);Assert.That(ending.transform.Find("Cinematica_Final").gameObject.activeSelf,Is.True);ending.Cancel();
            }
        }
        [TestCase("Z00_Entrada")][TestCase("Z01_Hall")][TestCase("Z02_ARCA")]
        public void GroundVendingHasNoFloatingLabelAndIsMountedBesideWall(string name)
        {
            using(var scene=SceneInspection.Open("Assets/_Project/Scenes/Zones/"+name+".unity"))
            {
                var machine=scene.Scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<VendingMachineInteractable>()).Single();
                Assert.That(machine.GetComponentsInChildren<TMP_Text>(true),Is.Empty);
                var body=(SpriteRenderer)new SerializedObject(machine).FindProperty("body").objectReferenceValue;var bounds=EndingAndVendingSetup.VisibleBounds(body);Physics2D.SyncTransforms();
                var wall=Physics2D.RaycastAll(bounds.center,Vector2.right,3).Where(h=>!h.collider.isTrigger&&h.collider.name.Contains("WorldCollision")&&h.normal.x<-.5f).OrderBy(h=>h.distance).First();
                Assert.That(wall.point.x-bounds.max.x,Is.EqualTo(.04f).Within(.025f));
                var stand=new Vector2(bounds.min.x-.35f,bounds.min.y+.12f);
                Assert.That(Physics2D.OverlapBoxAll(stand,new Vector2(.3f,.22f),0).Any(c=>!c.isTrigger),Is.False,"The machine must remain accessible from the hall");
            }
        }
    }
}
