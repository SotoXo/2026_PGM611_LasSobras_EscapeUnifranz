using EscapeUNIFRANZ.Player;
using NUnit.Framework;
using UnityEngine;

namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class PlayerFlashlightVisualTests
    {
        private static readonly PlayerVisualController.FacingDirection[] Directions =
        {
            PlayerVisualController.FacingDirection.Front,
            PlayerVisualController.FacingDirection.Back,
            PlayerVisualController.FacingDirection.Left,
            PlayerVisualController.FacingDirection.Right
        };

        [Test]
        public void HandOffsets_EveryDirectionAndFrame_StayNearTheBody()
        {
            foreach (var direction in Directions)
            {
                for (int frame = 0; frame < PlayerFlashlightVisual.FramesPerDirection; frame++)
                {
                    Vector2 hand = PlayerFlashlightVisual.ResolveHandOffset(direction, frame);
                    Assert.That(Mathf.Abs(hand.x), Is.LessThan(0.35f), $"{direction} {frame}");
                    Assert.That(hand.y, Is.InRange(0.05f, 0.4f), $"{direction} {frame}");
                }
            }
        }

        [Test]
        public void ResolveHandOffset_FrameOutOfRange_IsClamped()
        {
            Assert.That(PlayerFlashlightVisual.ResolveHandOffset(PlayerVisualController.FacingDirection.Right, 9),
                Is.EqualTo(PlayerFlashlightVisual.ResolveHandOffset(PlayerVisualController.FacingDirection.Right, 2)));
        }

        [TestCase(PlayerVisualController.FacingDirection.Front, -90f)]
        [TestCase(PlayerVisualController.FacingDirection.Back, 90f)]
        [TestCase(PlayerVisualController.FacingDirection.Right, 0f)]
        [TestCase(PlayerVisualController.FacingDirection.Left, 0f)]
        public void ResolveRotation_MatchesFacing(PlayerVisualController.FacingDirection direction, float expected)
        {
            Assert.That(PlayerFlashlightVisual.ResolveRotationDegrees(direction), Is.EqualTo(expected));
        }

        [Test]
        public void AimVector_MatchesTheForwardLightDirection()
        {
            foreach (var direction in Directions)
            {
                Vector2 aim = PlayerFlashlightVisual.ResolveAimVector(direction);
                float lightAngle = PlayerVisionController.ResolveRotationDegrees(direction);
                Assert.That(Vector2.SignedAngle(Vector2.up, aim), Is.EqualTo(lightAngle).Within(0.01f), direction.ToString());
            }
        }

        [Test]
        public void ResolveFrameIndex_ReadsTrailingNumber()
        {
            Assert.That(PlayerFlashlightVisual.ResolveFrameIndex(null), Is.EqualTo(0));
        }
    }
}
