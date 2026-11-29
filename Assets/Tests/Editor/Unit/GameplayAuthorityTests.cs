using NUnit.Framework;
using UnityEngine;

namespace FurryChaos.Tests
{
    [TestFixture, Category("Framework.Unit")]
    public class GameplayAuthorityTests
    {
        [TestCase(MatchPhase.Playing, PlayerMatchStatus.Free, false, true)]
        [TestCase(MatchPhase.Waiting, PlayerMatchStatus.Free, false, false)]
        [TestCase(MatchPhase.Ended, PlayerMatchStatus.Free, false, false)]
        [TestCase(MatchPhase.Playing, PlayerMatchStatus.Captured, false, false)]
        [TestCase(MatchPhase.Playing, PlayerMatchStatus.Aboard, false, false)]
        [TestCase(MatchPhase.Playing, PlayerMatchStatus.Left, false, false)]
        [TestCase(MatchPhase.Playing, PlayerMatchStatus.Free, true, false)]
        public void MovePermissionDependsOnServerState(MatchPhase phase, PlayerMatchStatus status, bool restrained, bool expected)
        {
            Assert.That(GameplayAuthority.CanMove(phase, status, restrained), Is.EqualTo(expected));
        }

        [TestCase(MatchPhase.Playing, PlayerMatchStatus.Free, false, true)]
        [TestCase(MatchPhase.Playing, PlayerMatchStatus.Aboard, false, false)]
        [TestCase(MatchPhase.Playing, PlayerMatchStatus.Aboard, true, true)]
        [TestCase(MatchPhase.Playing, PlayerMatchStatus.Captured, true, false)]
        [TestCase(MatchPhase.Waiting, PlayerMatchStatus.Free, true, false)]
        [TestCase(MatchPhase.Ended, PlayerMatchStatus.Free, true, false)]
        public void InteractPermissionOnlyAllowsExplicitAboardException(MatchPhase phase, PlayerMatchStatus status, bool allowAboard, bool expected)
        {
            Assert.That(GameplayAuthority.CanInteract(phase, status, allowAboard), Is.EqualTo(expected));
        }

        [TestCase(1.9f, true)]
        [TestCase(2f, true)]
        [TestCase(2.1f, false)]
        public void InteractionRangeIncludesBoundary(float x, bool expected)
        {
            Assert.That(GameplayAuthority.IsWithinRange(Vector3.zero, new Vector3(x, 0, 0), 2), Is.EqualTo(expected));
        }

        [Test]
        public void InputIsNormalizedAndUnknownActionsAreRemoved()
        {
            var command = new InputCmd
            {
                Direction = new Vector2(3, 4), CameraYaw = -30,
                PressedActions = (InputAction)255, HeldActions = (InputAction)255
            };
            Assert.That(GameplayAuthority.TrySanitizeInput(ref command), Is.True);
            Assert.That(command.Direction.magnitude, Is.EqualTo(1).Within(0.0001));
            Assert.That(command.CameraYaw, Is.EqualTo(330));
            Assert.That(command.PressedActions, Is.EqualTo(InputAction.Jump | InputAction.Sit | InputAction.Lie));
            Assert.That(command.HeldActions, Is.EqualTo(InputAction.Crouch | InputAction.Run));
        }

        [TestCase(2u, 1u, true)]
        [TestCase(1u, 1u, false)]
        [TestCase(1u, 2u, false)]
        [TestCase(0u, uint.MaxValue, true)]
        public void InputSequenceRejectsDuplicatesAndSupportsWrap(uint sequence, uint previous, bool expected)
        {
            Assert.That(GameplayAuthority.IsNewerSequence(sequence, previous), Is.EqualTo(expected));
        }

        [Test]
        public void NonFiniteInputAndRangeAreRejected()
        {
            var command = new InputCmd { Direction = new Vector2(float.NaN, 0) };
            Assert.That(GameplayAuthority.TrySanitizeInput(ref command), Is.False);
            command = new InputCmd { CameraYaw = float.PositiveInfinity };
            Assert.That(GameplayAuthority.TrySanitizeInput(ref command), Is.False);
            Assert.That(GameplayAuthority.IsWithinRange(Vector3.zero, Vector3.zero, float.NaN), Is.False);
        }
    }
}
