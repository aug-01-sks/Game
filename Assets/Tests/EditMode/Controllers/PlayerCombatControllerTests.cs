using System;
using System.Collections.Generic;
using NUnit.Framework;
using Rpg.Contracts;
using Rpg.Controllers.Player;
using Rpg.Models.Player;

namespace Rpg.Tests.EditMode.Controllers
{
    public sealed class PlayerCombatControllerTests
    {
        [Test]
        public void Attack_UsesMigratedDamageAndExactDamageWindow()
        {
            var fixture = new Fixture();
            var target = new DamageReceiverFake();

            fixture.Controller.SampleInput(new PlayerInputSnapshot(0f, 0f, false, true));
            Assert.That(fixture.Weapon.WindowChanges, Is.EqualTo(new[] { false }));

            fixture.Controller.Tick(0.099f);
            fixture.Weapon.Raise(target);
            Assert.That(target.ReceivedDamage, Is.Empty);

            fixture.Controller.Tick(0.001f);
            fixture.Weapon.Raise(target);
            fixture.Weapon.Raise(target);
            Assert.That(target.ReceivedDamage, Is.EqualTo(new[] { 20 }));

            fixture.Controller.Tick(0.3f);
            fixture.Weapon.Raise(new DamageReceiverFake());
            Assert.That(fixture.Weapon.WindowChanges, Is.EqualTo(new[] { false, true, false }));
            Assert.That(fixture.Settings.Damage, Is.EqualTo(20), "Scene-migrated weapon damage must be explicit.");
        }

        [Test]
        public void Hit_CancelsAttackImmediatelyAndRecoveryFreezesWhileRuntimeGateIsClosed()
        {
            var fixture = new Fixture();
            fixture.Controller.SampleInput(new PlayerInputSnapshot(0f, 0f, false, true));
            fixture.Controller.Tick(0.3f);

            fixture.Controller.TakeDamage(10);
            fixture.Controller.SampleInput(new PlayerInputSnapshot(1f, 0f, true, true));
            fixture.Gate.IsOpen = false;
            fixture.Controller.Tick(10f);
            fixture.Gate.IsOpen = true;
            fixture.Controller.Tick(0.59f);

            Assert.That(fixture.Controller.IsHitLocked, Is.True);
            Assert.That(fixture.Controller.IsAttacking, Is.False);
            Assert.That(fixture.Weapon.IsWindowOpen, Is.False);

            fixture.Controller.Tick(0.01f);
            Assert.That(fixture.Controller.IsHitLocked, Is.False);
        }

        [Test]
        public void Death_CancelsAttackAndOutranksEveryPresentationState()
        {
            var fixture = new Fixture();
            fixture.Controller.SetGrounded(true);
            fixture.Controller.SampleInput(new PlayerInputSnapshot(0f, 0f, true, false));
            fixture.Controller.SampleInput(new PlayerInputSnapshot(0f, 0f, false, true));
            fixture.Controller.TakeDamage(10);
            fixture.Controller.Tick(0.6f);
            fixture.Controller.TakeDamage(1000);
            fixture.Controller.SampleInput(new PlayerInputSnapshot(1f, 0f, true, true));

            Assert.That(fixture.Controller.IsDead, Is.True);
            Assert.That(fixture.Controller.IsAttacking, Is.False);
            Assert.That(fixture.Weapon.IsWindowOpen, Is.False);
            Assert.That(fixture.Presentation.States, Does.Contain(CharacterPresentationState.Jump));
            Assert.That(fixture.Presentation.States, Does.Contain(CharacterPresentationState.Attack));
            Assert.That(fixture.Presentation.States, Does.Contain(CharacterPresentationState.Hit));
            Assert.That(fixture.Presentation.States[fixture.Presentation.States.Count - 1],
                Is.EqualTo(CharacterPresentationState.Death));
        }

        [Test]
        public void ClosedRuntimeGate_DropsAttackIntent()
        {
            var fixture = new Fixture();
            fixture.Gate.IsOpen = false;

            fixture.Controller.SampleInput(new PlayerInputSnapshot(0f, 0f, false, true));
            fixture.Gate.IsOpen = true;
            fixture.Controller.Tick(1f);

            Assert.That(fixture.Controller.IsAttacking, Is.False);
            Assert.That(fixture.Weapon.BeginSwingCalls, Is.Zero);
        }

        [Test]
        public void ClosedRuntimeGate_BlocksHitsWhileAttackWindowIsFrozen()
        {
            var fixture = new Fixture();
            var target = new DamageReceiverFake();
            fixture.Controller.SampleInput(new PlayerInputSnapshot(0f, 0f, false, true));
            fixture.Controller.Tick(0.3f);

            fixture.Gate.IsOpen = false;
            fixture.Weapon.Raise(target);
            Assert.That(target.ReceivedDamage, Is.Empty);

            fixture.Gate.IsOpen = true;
            var resumedTarget = new DamageReceiverFake();
            fixture.Weapon.Raise(resumedTarget);
            Assert.That(resumedTarget.ReceivedDamage, Is.EqualTo(new[] { 20 }));
        }

        private sealed class Fixture
        {
            public Fixture()
            {
                Gate = new GateFake { IsOpen = true };
                Weapon = new WeaponFake();
                Presentation = new PresentationFake();
                Settings = new PlayerCombatSettings(20, 0.8f, 0.1f, 0.3f, 0.6f);
                Controller = new PlayerController(
                    new PlayerMovementSettings(10f, 10f, 720f, 25f, 30f, 0.1f),
                    Settings,
                    100,
                    Gate,
                    new MotorFake(),
                    Presentation,
                    new HealthPresentationFake(),
                    Weapon);
            }

            public GateFake Gate { get; }
            public WeaponFake Weapon { get; }
            public PresentationFake Presentation { get; }
            public PlayerCombatSettings Settings { get; }
            public PlayerController Controller { get; }
        }

        private sealed class GateFake : IRuntimeGate
        {
            public bool IsOpen { get; set; }
        }

        private sealed class MotorFake : IPlayerMotorPort
        {
            public void Apply(PlayerMotionCommand command) { }
        }

        private sealed class PresentationFake : ICharacterPresentation
        {
            public List<CharacterPresentationState> States { get; } = new List<CharacterPresentationState>();
            public void PresentLocomotion(bool moving) => States.Add(CharacterPresentationState.Locomotion);
            public void PresentAction(CharacterPresentationState state) => States.Add(state);
        }

        private sealed class HealthPresentationFake : IHealthPresentation
        {
            public void Render(int current, int maximum) { }
        }

        private sealed class WeaponFake : IWeaponHitPort
        {
            private readonly HashSet<IDamageReceiver> targets = new HashSet<IDamageReceiver>();
            public event Action<IDamageReceiver> TargetEntered;
            public int BeginSwingCalls { get; private set; }
            public bool IsWindowOpen { get; private set; }
            public List<bool> WindowChanges { get; } = new List<bool>();
            public void BeginSwing() { BeginSwingCalls++; targets.Clear(); WindowChanges.Add(false); IsWindowOpen = false; }
            public void SetDamageWindow(bool active) { WindowChanges.Add(active); IsWindowOpen = active; }
            public void Raise(IDamageReceiver target)
            {
                if (IsWindowOpen && targets.Add(target)) TargetEntered?.Invoke(target);
            }
        }

        private sealed class DamageReceiverFake : IDamageReceiver
        {
            public List<int> ReceivedDamage { get; } = new List<int>();
            public bool IsDead { get; private set; }
            public void TakeDamage(int damage) => ReceivedDamage.Add(damage);
        }
    }
}
