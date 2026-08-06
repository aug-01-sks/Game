using System;
using NUnit.Framework;
using Rpg.Contracts;
using Rpg.Controllers.Player;
using Rpg.Models.Player;

namespace Rpg.Tests.EditMode.Controllers
{
    public sealed class PlayerMovementControllerTests
    {
        [Test]
        public void FixedTick_NormalizesInputAndPreservesAccelerationTurnAndDeceleration()
        {
            var fixture = new Fixture();

            fixture.Controller.SampleInput(new PlayerInputSnapshot(1f, 1f, false, false));
            fixture.Controller.FixedTick(0.1f);

            PlayerMotionCommand accelerated = fixture.Motor.Last;
            Assert.That(Math.Sqrt(
                accelerated.VelocityX * accelerated.VelocityX +
                accelerated.VelocityZ * accelerated.VelocityZ), Is.EqualTo(2.5d).Within(0.0001d));
            Assert.That(accelerated.FacingX, Is.EqualTo(0.7071067f).Within(0.0001f));
            Assert.That(accelerated.FacingZ, Is.EqualTo(0.7071067f).Within(0.0001f));
            Assert.That(accelerated.TurnDegrees, Is.EqualTo(72f).Within(0.0001f));

            fixture.Controller.SampleInput(new PlayerInputSnapshot(0f, 0f, false, false));
            fixture.Controller.FixedTick(0.1f);

            Assert.That(fixture.Motor.Last.VelocityX, Is.Zero.Within(0.0001f));
            Assert.That(fixture.Motor.Last.VelocityZ, Is.Zero.Within(0.0001f));
        }

        [Test]
        public void Jump_IsQueuedOnceOnlyWhileGrounded()
        {
            var fixture = new Fixture();
            fixture.Controller.SetGrounded(true);

            fixture.Controller.SampleInput(new PlayerInputSnapshot(0f, 0f, true, false));
            fixture.Controller.FixedTick(0.02f);
            fixture.Controller.FixedTick(0.02f);

            Assert.That(fixture.Motor.Commands.Count, Is.EqualTo(2));
            Assert.That(fixture.Motor.Commands[0].JumpImpulse, Is.EqualTo(10f));
            Assert.That(fixture.Motor.Commands[1].JumpImpulse, Is.Zero);
        }

        [Test]
        public void ClosedRuntimeGate_DropsMovementAndJumpInsteadOfAccumulatingThem()
        {
            var fixture = new Fixture();
            fixture.Controller.SetGrounded(true);
            fixture.Gate.IsOpen = false;

            fixture.Controller.SampleInput(new PlayerInputSnapshot(1f, 0f, true, false));
            fixture.Controller.FixedTick(0.1f);
            fixture.Gate.IsOpen = true;
            fixture.Controller.FixedTick(0.1f);

            Assert.That(fixture.Motor.Commands.Count, Is.EqualTo(1));
            Assert.That(fixture.Motor.Last.VelocityX, Is.Zero);
            Assert.That(fixture.Motor.Last.JumpImpulse, Is.Zero);
        }

        private sealed class Fixture
        {
            public Fixture()
            {
                Gate = new GateFake { IsOpen = true };
                Motor = new MotorFake();
                Controller = new PlayerController(
                    new PlayerMovementSettings(10f, 10f, 720f, 25f, 30f, 0.1f),
                    new PlayerCombatSettings(20, 0.8f, 0.1f, 0.3f, 0.6f),
                    100,
                    Gate,
                    Motor,
                    new PresentationFake(),
                    new HealthPresentationFake(),
                    new WeaponFake());
            }

            public GateFake Gate { get; }
            public MotorFake Motor { get; }
            public PlayerController Controller { get; }
        }

        private sealed class GateFake : IRuntimeGate
        {
            public bool IsOpen { get; set; }
        }

        private sealed class MotorFake : IPlayerMotorPort
        {
            public System.Collections.Generic.List<PlayerMotionCommand> Commands { get; } =
                new System.Collections.Generic.List<PlayerMotionCommand>();
            public PlayerMotionCommand Last => Commands[Commands.Count - 1];
            public void Apply(PlayerMotionCommand command) => Commands.Add(command);
        }

        private sealed class PresentationFake : ICharacterPresentation
        {
            public void PresentLocomotion(bool moving) { }
            public void PresentAction(CharacterPresentationState state) { }
        }

        private sealed class HealthPresentationFake : IHealthPresentation
        {
            public void Render(int current, int maximum) { }
        }

        private sealed class WeaponFake : IWeaponHitPort
        {
            public event Action<IDamageReceiver> TargetEntered;
            public void BeginSwing() { }
            public void SetDamageWindow(bool active) { }
        }
    }
}
