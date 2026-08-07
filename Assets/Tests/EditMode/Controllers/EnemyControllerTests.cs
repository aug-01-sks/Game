using System.Collections.Generic;
using NUnit.Framework;
using Rpg.Contracts;
using Rpg.Controllers.Enemy;
using Rpg.Models.Enemy;

namespace Rpg.Tests.EditMode.Controllers
{
    public sealed class EnemyControllerTests
    {
        [Test]
        public void Attack_RechecksRangeAndDoesNotLandAfterPauseHitOrNavigationFailure()
        {
            var fixture = new Fixture();
            fixture.EnterAttack();

            fixture.Controller.Tick(fixture.Snapshot(2f), 0f);
            fixture.Gate.IsOpen = false;
            fixture.Controller.Tick(fixture.Snapshot(2f), 10f);
            fixture.Gate.IsOpen = true;
            fixture.Controller.Tick(fixture.Snapshot(2.6f), 0.3f);
            Assert.That(fixture.Attack.Damage, Is.Empty);

            fixture.Controller.Tick(fixture.Snapshot(2f), 0f);
            fixture.Controller.TakeDamage(1);
            fixture.Controller.Tick(fixture.Snapshot(2f), 0.6f);
            Assert.That(fixture.Attack.Damage, Is.Empty);

            fixture.Controller.Tick(fixture.Snapshot(2f), 0f);
            fixture.Controller.Tick(fixture.Snapshot(2f, navigationReady: false), 1f);
            Assert.That(fixture.Attack.Damage, Is.Empty);
            Assert.That(fixture.Navigation.SafeStopCalls, Is.GreaterThan(0));
        }

        [Test]
        public void Death_IsPublishedOnceAndStopsAiPathAttackPhysicsAndPresentation()
        {
            var fixture = new Fixture();
            int deaths = 0;
            fixture.Controller.Died += () => deaths++;
            fixture.EnterAttack();
            fixture.Controller.Tick(fixture.Snapshot(2f), 0f);

            fixture.Controller.TakeDamage(200);
            fixture.Controller.TakeDamage(200);

            Assert.That(deaths, Is.EqualTo(1));
            Assert.That(fixture.Controller.IsDead, Is.True);
            Assert.That(fixture.Navigation.SafeStopCalls, Is.EqualTo(1));
            Assert.That(fixture.Lifecycle.DeadValues, Is.EqualTo(new[] { false, true }));
            Assert.That(fixture.Presentation.Actions[fixture.Presentation.Actions.Count - 1],
                Is.EqualTo(EnemyPresentationState.Death));
            Assert.That(fixture.Attack.Damage, Is.Empty);
        }

        [Test]
        public void Restore_RebuildsPatrolPathAfterSuccessfulWarpAndResetsHealthAndLifecycle()
        {
            var fixture = new Fixture();
            fixture.Controller.TakeDamage(30);
            var position = new EnemyPosition(9f, 1f, -3f);
            var rotation = new EnemyRotation(0f, 0.5f, 0f, 0.8660254f);
            int patrolCallsBeforeRestore = fixture.Navigation.PatrolCalls;

            fixture.Navigation.WarpResult = false;
            Assert.That(fixture.Controller.TryRestore(position, rotation, 70), Is.False);
            Assert.That(fixture.Controller.Home, Is.EqualTo(new EnemyPosition(0f, 0f, 0f)));
            Assert.That(fixture.Navigation.PatrolCalls, Is.EqualTo(patrolCallsBeforeRestore));

            fixture.Navigation.WarpResult = true;
            Assert.That(fixture.Controller.TryRestore(position, rotation, 70), Is.True);
            Assert.That(fixture.Controller.Home, Is.EqualTo(position));
            Assert.That(fixture.Navigation.PatrolCalls, Is.EqualTo(patrolCallsBeforeRestore + 1));
            Assert.That(fixture.Navigation.LastPatrolHome, Is.EqualTo(position));
            Assert.That(fixture.Controller.CurrentHealth, Is.EqualTo(70));
            Assert.That(fixture.Lifecycle.DeadValues[fixture.Lifecycle.DeadValues.Count - 1], Is.False);
            Assert.That(fixture.Presentation.Locomotion[fixture.Presentation.Locomotion.Count - 1], Is.True);

            fixture.Gate.IsOpen = false;
            int safeStopsBeforeClosedGateTick = fixture.Navigation.SafeStopCalls;
            fixture.Controller.Tick(fixture.Snapshot(20f, navigationReady: false), 10f);
            Assert.That(fixture.Navigation.SafeStopCalls, Is.EqualTo(safeStopsBeforeClosedGateTick));
            fixture.Gate.IsOpen = true;

            int safeStopsBeforeResumeFailure = fixture.Navigation.SafeStopCalls;
            int patrolCallsBeforeResumeFailure = fixture.Navigation.PatrolCalls;
            fixture.Navigation.ResumeResult = false;
            Assert.That(fixture.Controller.TryRestore(position, rotation, 60), Is.False);
            Assert.That(fixture.Navigation.SafeStopCalls, Is.EqualTo(safeStopsBeforeResumeFailure + 1));
            Assert.That(fixture.Navigation.PatrolCalls, Is.EqualTo(patrolCallsBeforeResumeFailure));

            fixture.Navigation.ResumeResult = true;
            fixture.Navigation.PatrolResult = false;
            var failedPosition = new EnemyPosition(12f, 1f, -6f);
            int safeStopsBeforePatrolFailure = fixture.Navigation.SafeStopCalls;
            Assert.That(fixture.Controller.TryRestore(failedPosition, rotation, 60), Is.False);
            Assert.That(fixture.Navigation.SafeStopCalls, Is.EqualTo(safeStopsBeforePatrolFailure + 1));
            Assert.That(fixture.Controller.Home, Is.EqualTo(position));
            Assert.That(fixture.Controller.CurrentHealth, Is.EqualTo(70));
        }

        [Test]
        public void HitRecovery_ResumesPatrolLocomotionWhenTheCurrentLegIsStillMoving()
        {
            var fixture = new Fixture();

            fixture.Controller.TakeDamage(1);
            fixture.Controller.Tick(fixture.Snapshot(20f), 0.6f);

            Assert.That(fixture.Presentation.Locomotion[fixture.Presentation.Locomotion.Count - 1], Is.True);
        }

        private sealed class Fixture
        {
            public Fixture()
            {
                Gate = new GateFake { IsOpen = true };
                Navigation = new NavigationFake();
                Presentation = new PresentationFake();
                Attack = new AttackFake();
                Lifecycle = new LifecycleFake();
                Controller = new EnemyController(
                    new EnemyAiSettings(
                        new EnemyMovementSettings(8f, 10f, 2f, 15f, 20f, 2f),
                        new EnemyCombatSettings(10, 1.2f, 0.3f, 0.8f, 0.6f)),
                    100,
                    Gate,
                    Navigation,
                    Presentation,
                    new HealthPresentationFake(),
                    Attack,
                    Lifecycle);
                Controller.Initialize(new EnemyPosition(0f, 0f, 0f));
            }

            public GateFake Gate { get; }
            public NavigationFake Navigation { get; }
            public PresentationFake Presentation { get; }
            public AttackFake Attack { get; }
            public LifecycleFake Lifecycle { get; }
            public EnemyController Controller { get; }

            public void EnterAttack()
            {
                Controller.Tick(new EnemySensingSnapshot(true, true, 20f, 0f, 10f,
                    new EnemyPosition(2f, 0f, 0f), false, 10f, 0.5f), 0f);
                Controller.Tick(Snapshot(2f), 0f);
            }

            public EnemySensingSnapshot Snapshot(float distance, bool navigationReady = true)
            {
                return new EnemySensingSnapshot(true, navigationReady, distance, 0f, 0f,
                    new EnemyPosition(distance, 0f, 0f), false, 10f, 0.5f);
            }
        }

        private sealed class GateFake : IRuntimeGate { public bool IsOpen { get; set; } }

        private sealed class NavigationFake : IEnemyNavigationPort
        {
            public int SafeStopCalls { get; private set; }
            public int PatrolCalls { get; private set; }
            public EnemyPosition LastPatrolHome { get; private set; }
            public bool WarpResult { get; set; } = true;
            public bool ResumeResult { get; set; } = true;
            public bool PatrolResult { get; set; } = true;
            public bool TrySetPatrolDestination(EnemyPosition home, float radius)
            {
                PatrolCalls++;
                LastPatrolHome = home;
                return PatrolResult;
            }
            public bool TrySetDestination(EnemyPosition destination) => true;
            public bool TrySetStopped(bool stopped) => stopped || ResumeResult;
            public bool TryPrepareWarp(EnemyPosition position, EnemyRotation rotation, out EnemyPosition preparedPosition)
            {
                preparedPosition = position;
                return WarpResult;
            }
            public bool TryWarp(EnemyPosition position, EnemyRotation rotation) => WarpResult;
            public void RotateTowards(EnemyPosition target, float deltaTime) { }
            public void EnterSafeState() => SafeStopCalls++;
        }

        private sealed class PresentationFake : IEnemyPresentation
        {
            public List<EnemyPresentationState> Actions { get; } = new List<EnemyPresentationState>();
            public List<bool> Locomotion { get; } = new List<bool>();
            public void PresentLocomotion(bool moving) => Locomotion.Add(moving);
            public bool TryPresentAction(EnemyPresentationState state) { Actions.Add(state); return true; }
        }

        private sealed class HealthPresentationFake : IHealthPresentation
        {
            public void Render(int current, int maximum) { }
        }

        private sealed class AttackFake : IEnemyAttackPort
        {
            public List<int> Damage { get; } = new List<int>();
            public void ApplyDamage(int damage) => Damage.Add(damage);
        }

        private sealed class LifecycleFake : IEnemyLifecyclePort
        {
            public List<bool> DeadValues { get; } = new List<bool>();
            public void SetDead(bool dead) => DeadValues.Add(dead);
        }
    }
}
