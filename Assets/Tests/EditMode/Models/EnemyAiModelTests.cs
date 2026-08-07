using NUnit.Framework;
using Rpg.Contracts;
using Rpg.Models.Enemy;

namespace Rpg.Tests.EditMode.Models
{
    public sealed class EnemyAiModelTests
    {
        private static readonly EnemyAiSettings Settings =
            new EnemyAiSettings(
                new EnemyMovementSettings(8f, 10f, 2f, 15f, 20f, 2f),
                new EnemyCombatSettings(10, 1.2f, 0.3f, 0.8f, 0.6f));

        [Test]
        public void Tick_PreservesEveryLegacyDistanceBoundaryAndReturnDoesNotRechase()
        {
            var model = new EnemyAiModel(Settings);
            model.Initialize();

            EnemyAiDecision decision = model.Tick(Snapshot(50f, 0f, 10f), 0f);
            Assert.That(model.State, Is.EqualTo(EnemyAiState.Chase));
            Assert.That(decision.Navigation, Is.EqualTo(EnemyNavigationIntent.Chase));

            decision = model.Tick(Snapshot(2f, 0f, 0f), 0f);
            Assert.That(model.State, Is.EqualTo(EnemyAiState.Attack));
            Assert.That(decision.Navigation, Is.EqualTo(EnemyNavigationIntent.Stop));

            decision = model.Tick(Snapshot(2.5f, 0f, 0f), 0f);
            Assert.That(model.State, Is.EqualTo(EnemyAiState.Attack), "attackRange + 0.5 is inclusive");
            Assert.That(decision.BeginAttack, Is.True);

            decision = model.Tick(Snapshot(2.5001f, 0f, 0f), 0f);
            Assert.That(model.State, Is.EqualTo(EnemyAiState.Chase));

            decision = model.Tick(Snapshot(14.999f, 20f, 0f), 0f);
            Assert.That(model.State, Is.EqualTo(EnemyAiState.Return), "max chase distance is an inclusive return boundary");

            decision = model.Tick(Snapshot(0f, 0f, 0f, remaining: 1f), 0f);
            Assert.That(model.State, Is.EqualTo(EnemyAiState.Return), "Return never re-chases a nearby player");

            decision = model.Tick(Snapshot(0f, 0f, 0f, remaining: 0.6f, stopping: 0.5f), 0f);
            Assert.That(model.State, Is.EqualTo(EnemyAiState.Patrol));
            Assert.That(decision.Navigation, Is.EqualTo(EnemyNavigationIntent.Patrol));
        }

        [Test]
        public void Attack_UsesDelayRangeRecheckAndFullCooldown()
        {
            var model = EnterAttack();

            EnemyAiDecision decision = model.Tick(Snapshot(2f, 0f, 0f), 0f);
            Assert.That(decision.BeginAttack, Is.True);
            model.ConfirmAttackStarted();

            Assert.That(model.Tick(Snapshot(2f, 0f, 0f), 0.299f).ApplyDamage, Is.False);
            Assert.That(model.Tick(Snapshot(2.5f, 0f, 0f), 0.001f).ApplyDamage, Is.True);
            Assert.That(model.Tick(Snapshot(2f, 0f, 0f), 0.499f).AttackPresentationFinished, Is.False);
            Assert.That(model.Tick(Snapshot(2f, 0f, 0f), 0.001f).AttackPresentationFinished, Is.True);
            Assert.That(model.Tick(Snapshot(2f, 0f, 0f), 0.399f).BeginAttack, Is.False);
            model.Tick(Snapshot(2f, 0f, 0f), 0.001f);
            Assert.That(model.IsAttacking, Is.False);
            Assert.That(model.Tick(Snapshot(2f, 0f, 0f), 0f).BeginAttack, Is.True);

            model.ConfirmAttackStarted();
            Assert.That(model.Tick(Snapshot(2.5001f, 0f, 0f), 0.3f).ApplyDamage, Is.False,
                "range is rechecked when the delayed hit resolves");
        }

        [Test]
        public void HitAndInvalidNavigation_CancelPendingAttackAndFreezeHitRecoveryUntilTicked()
        {
            var model = EnterAttack();
            model.Tick(Snapshot(2f, 0f, 0f), 0f);
            model.ConfirmAttackStarted();

            model.BeginHitRecovery();
            Assert.That(model.IsAttacking, Is.False);
            Assert.That(model.IsHitLocked, Is.True);
            Assert.That(model.Tick(Snapshot(2f, 0f, 0f), 0.59f).BeginAttack, Is.False);
            Assert.That(model.IsHitLocked, Is.True);
            Assert.That(model.Tick(Snapshot(2f, 0f, 0f), 0.01f).HitRecovered, Is.True);

            model.Tick(Snapshot(2f, 0f, 0f), 0f);
            model.ConfirmAttackStarted();
            EnemyAiDecision invalid = model.Tick(Snapshot(2f, 0f, 0f, navigationReady: false), 1f);
            Assert.That(invalid.Navigation, Is.EqualTo(EnemyNavigationIntent.SafeStop));
            Assert.That(model.IsAttacking, Is.False);
            Assert.That(invalid.ApplyDamage, Is.False);
        }

        [Test]
        public void Patrol_PresentsIdleWhileWaitingThenStartsTheNextPatrolLeg()
        {
            var model = new EnemyAiModel(Settings);
            model.Initialize();

            EnemyAiDecision waiting = model.Tick(
                Snapshot(50f, 0f, 50f, remaining: 0.6f, stopping: 0.5f),
                1f);
            Assert.That(waiting.PresentIdle, Is.True);
            Assert.That(waiting.Navigation, Is.EqualTo(EnemyNavigationIntent.None));

            EnemyAiDecision nextLeg = model.Tick(
                Snapshot(50f, 0f, 50f, remaining: 0.6f, stopping: 0.5f),
                1f);
            Assert.That(nextLeg.Navigation, Is.EqualTo(EnemyNavigationIntent.Patrol));
            Assert.That(nextLeg.PresentIdle, Is.False);
        }

        private static EnemyAiModel EnterAttack()
        {
            var model = new EnemyAiModel(Settings);
            model.Initialize();
            model.Tick(Snapshot(0f, 0f, 10f), 0f);
            model.Tick(Snapshot(2f, 0f, 0f), 0f);
            return model;
        }

        private static EnemySensingSnapshot Snapshot(
            float playerDistance,
            float homeDistance,
            float playerHomeDistance,
            bool navigationReady = true,
            float remaining = 10f,
            float stopping = 0.5f)
        {
            return new EnemySensingSnapshot(
                true,
                navigationReady,
                playerDistance,
                homeDistance,
                playerHomeDistance,
                new EnemyPosition(3f, 0f, 4f),
                false,
                remaining,
                stopping);
        }
    }
}
