using System;
using Rpg.Contracts;
using Rpg.Models.Enemy;

namespace Rpg.Controllers.Enemy
{
    public sealed class EnemyController : IDisposable
    {
        private readonly EnemyAiSettings settings;
        private readonly IRuntimeGate runtimeGate;
        private readonly IEnemyNavigationPort navigation;
        private readonly IEnemyPresentation presentation;
        private readonly IHealthPresentation healthPresentation;
        private readonly IEnemyAttackPort attack;
        private readonly IEnemyLifecyclePort lifecycle;
        private readonly EnemyAiModel ai;
        private readonly EnemyHealthModel health;
        private bool initialized;
        private bool disposed;

        public EnemyController(
            EnemyAiSettings settings,
            int maximumHealth,
            IRuntimeGate runtimeGate,
            IEnemyNavigationPort navigation,
            IEnemyPresentation presentation,
            IHealthPresentation healthPresentation,
            IEnemyAttackPort attack,
            IEnemyLifecyclePort lifecycle)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.runtimeGate = runtimeGate ?? throw new ArgumentNullException(nameof(runtimeGate));
            this.navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
            this.presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
            this.healthPresentation = healthPresentation ?? throw new ArgumentNullException(nameof(healthPresentation));
            this.attack = attack ?? throw new ArgumentNullException(nameof(attack));
            this.lifecycle = lifecycle ?? throw new ArgumentNullException(nameof(lifecycle));
            ai = new EnemyAiModel(settings);
            health = new EnemyHealthModel(maximumHealth);
            health.Changed += HandleHealthChanged;
            health.Died += HandleDeath;
            healthPresentation.Render(health.Current, health.Maximum);
            lifecycle.SetDead(false);
        }

        public event Action Died;

        public EnemyPosition Home { get; private set; }
        public int CurrentHealth => health.Current;
        public int MaximumHealth => health.Maximum;
        public bool IsDead => health.IsDead;

        public void Initialize(EnemyPosition home)
        {
            if (disposed || initialized)
            {
                return;
            }

            initialized = true;
            Home = home;
            ai.Initialize();
            navigation.TrySetStopped(false);
            presentation.PresentLocomotion(
                navigation.TrySetPatrolDestination(Home, settings.Movement.PatrolRadius));
        }

        public void Tick(EnemySensingSnapshot sensing, float deltaTime)
        {
            if (disposed || !initialized || IsDead || !runtimeGate.IsOpen)
            {
                return;
            }

            EnemyAiDecision decision = ai.Tick(sensing, deltaTime);
            ApplyNavigation(decision.Navigation, sensing.TargetPosition);

            if (decision.RotateTowardsTarget)
            {
                navigation.RotateTowards(sensing.TargetPosition, Math.Max(0f, deltaTime));
            }

            if (decision.BeginAttack && presentation.TryPresentAction(EnemyPresentationState.Attack))
            {
                ai.ConfirmAttackStarted();
            }

            if (decision.ApplyDamage)
            {
                attack.ApplyDamage(settings.Combat.AttackDamage);
            }

            if (decision.AttackPresentationFinished && ai.State == EnemyAiState.Attack)
            {
                PresentLocomotion(false);
            }

            if (decision.PresentIdle)
            {
                PresentLocomotion(false);
            }

            if (decision.HitRecovered)
            {
                PresentLocomotion(ShouldMoveAfterHitRecovery(sensing));
            }
        }

        public void TakeDamage(int damage)
        {
            if (disposed || IsDead || damage <= 0)
            {
                return;
            }

            CancelAttack();
            if (!health.TakeDamage(damage) || health.IsDead)
            {
                return;
            }

            ai.BeginHitRecovery();
            presentation.TryPresentAction(EnemyPresentationState.Hit);
        }

        public bool TryRestore(EnemyPosition position, EnemyRotation rotation, int currentHealth)
        {
            if (disposed)
            {
                return false;
            }

            CancelAttack();
            if (!navigation.TryWarp(position, rotation))
            {
                EnterNavigationSafeState();
                return false;
            }

            if (!navigation.TrySetStopped(false) ||
                !navigation.TrySetPatrolDestination(position, settings.Movement.PatrolRadius))
            {
                EnterNavigationSafeState();
                return false;
            }

            Home = position;
            initialized = true;
            ai.Initialize();
            health.Restore(currentHealth);
            lifecycle.SetDead(false);
            presentation.PresentLocomotion(true);
            return true;
        }

        public void RestoreHealth(int currentHealth)
        {
            if (disposed)
            {
                return;
            }

            CancelAttack();
            health.Restore(currentHealth);
            lifecycle.SetDead(false);
        }

        public void CancelAttack()
        {
            ai.CancelAttack();
        }

        public void Stop()
        {
            if (disposed)
            {
                return;
            }

            ai.Stop();
            EnterNavigationSafeState();
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            Stop();
            disposed = true;
            health.Changed -= HandleHealthChanged;
            health.Died -= HandleDeath;
        }

        private void ApplyNavigation(EnemyNavigationIntent intent, EnemyPosition target)
        {
            switch (intent)
            {
                case EnemyNavigationIntent.Patrol:
                    navigation.TrySetStopped(false);
                    PresentLocomotion(navigation.TrySetPatrolDestination(Home, settings.Movement.PatrolRadius));
                    break;
                case EnemyNavigationIntent.Chase:
                    MoveTo(target);
                    break;
                case EnemyNavigationIntent.Stop:
                    if (navigation.TrySetStopped(true))
                    {
                        PresentLocomotion(false);
                    }
                    else
                    {
                        EnterNavigationSafeState();
                    }
                    break;
                case EnemyNavigationIntent.Return:
                    MoveTo(Home);
                    break;
                case EnemyNavigationIntent.SafeStop:
                    EnterNavigationSafeState();
                    break;
            }
        }

        private void MoveTo(EnemyPosition destination)
        {
            if (navigation.TrySetDestination(destination))
            {
                PresentLocomotion(true);
            }
            else
            {
                EnterNavigationSafeState();
            }
        }

        private void EnterNavigationSafeState()
        {
            ai.CancelAttack();
            navigation.EnterSafeState();
            presentation.PresentLocomotion(false);
        }

        private void PresentLocomotion(bool moving)
        {
            if (!IsDead && !ai.IsHitLocked)
            {
                presentation.PresentLocomotion(moving);
            }
        }

        private bool ShouldMoveAfterHitRecovery(EnemySensingSnapshot sensing)
        {
            if (ai.State == EnemyAiState.Chase || ai.State == EnemyAiState.Return)
            {
                return true;
            }

            return ai.State == EnemyAiState.Patrol &&
                (sensing.PathPending || sensing.RemainingDistance > sensing.StoppingDistance + 0.1f);
        }

        private void HandleHealthChanged(int current, int maximum)
        {
            healthPresentation.Render(current, maximum);
        }

        private void HandleDeath()
        {
            ai.Stop();
            navigation.EnterSafeState();
            lifecycle.SetDead(true);
            presentation.TryPresentAction(EnemyPresentationState.Death);
            Died?.Invoke();
        }
    }
}
