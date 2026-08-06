using System;
using Rpg.Contracts;

namespace Rpg.Models.Enemy
{
    public enum EnemyAiState { Patrol, Chase, Attack, Return }

    public enum EnemyNavigationIntent { None, Patrol, Chase, Stop, Return, SafeStop }

    public sealed class EnemyMovementSettings
    {
        public EnemyMovementSettings(
            float patrolRadius,
            float detectionRange,
            float attackRange,
            float loseTargetRange,
            float maxChaseDistance,
            float patrolWaitTime)
        {
            PatrolRadius = Math.Max(0f, patrolRadius);
            DetectionRange = Math.Max(0f, detectionRange);
            AttackRange = Math.Max(0f, attackRange);
            LoseTargetRange = Math.Max(0f, loseTargetRange);
            MaxChaseDistance = Math.Max(0f, maxChaseDistance);
            PatrolWaitTime = Math.Max(0f, patrolWaitTime);
        }

        public float PatrolRadius { get; }
        public float DetectionRange { get; }
        public float AttackRange { get; }
        public float LoseTargetRange { get; }
        public float MaxChaseDistance { get; }
        public float PatrolWaitTime { get; }
        public float AttackExitRange => AttackRange + 0.5f;
    }

    public sealed class EnemyCombatSettings
    {
        public EnemyCombatSettings(
            int attackDamage,
            float attackInterval,
            float damageDelay,
            float attackPresentationDuration,
            float hitRecoveryTime)
        {
            AttackDamage = Math.Max(0, attackDamage);
            AttackInterval = Math.Max(0f, attackInterval);
            DamageDelay = Math.Max(0f, damageDelay);
            AttackPresentationDuration = Math.Max(0f, attackPresentationDuration);
            HitRecoveryTime = Math.Max(0f, hitRecoveryTime);
        }

        public int AttackDamage { get; }
        public float AttackInterval { get; }
        public float DamageDelay { get; }
        public float AttackPresentationDuration { get; }
        public float HitRecoveryTime { get; }
    }

    public sealed class EnemyAiSettings
    {
        public EnemyAiSettings(EnemyMovementSettings movement, EnemyCombatSettings combat)
        {
            Movement = movement ?? throw new ArgumentNullException(nameof(movement));
            Combat = combat ?? throw new ArgumentNullException(nameof(combat));
        }

        public EnemyMovementSettings Movement { get; }
        public EnemyCombatSettings Combat { get; }
    }

    public struct EnemySensingSnapshot
    {
        public EnemySensingSnapshot(
            bool targetAvailable,
            bool navigationReady,
            float playerDistance,
            float homeDistance,
            float playerHomeDistance,
            EnemyPosition targetPosition,
            bool pathPending,
            float remainingDistance,
            float stoppingDistance)
        {
            TargetAvailable = targetAvailable;
            NavigationReady = navigationReady;
            PlayerDistance = playerDistance;
            HomeDistance = homeDistance;
            PlayerHomeDistance = playerHomeDistance;
            TargetPosition = targetPosition;
            PathPending = pathPending;
            RemainingDistance = remainingDistance;
            StoppingDistance = stoppingDistance;
        }

        public bool TargetAvailable { get; }
        public bool NavigationReady { get; }
        public float PlayerDistance { get; }
        public float HomeDistance { get; }
        public float PlayerHomeDistance { get; }
        public EnemyPosition TargetPosition { get; }
        public bool PathPending { get; }
        public float RemainingDistance { get; }
        public float StoppingDistance { get; }
    }

    public struct EnemyAiDecision
    {
        public EnemyAiDecision(
            EnemyNavigationIntent navigation,
            bool rotateTowardsTarget = false,
            bool beginAttack = false,
            bool applyDamage = false,
            bool attackPresentationFinished = false,
            bool hitRecovered = false,
            bool presentIdle = false)
        {
            Navigation = navigation;
            RotateTowardsTarget = rotateTowardsTarget;
            BeginAttack = beginAttack;
            ApplyDamage = applyDamage;
            AttackPresentationFinished = attackPresentationFinished;
            HitRecovered = hitRecovered;
            PresentIdle = presentIdle;
        }

        public EnemyNavigationIntent Navigation { get; }
        public bool RotateTowardsTarget { get; }
        public bool BeginAttack { get; }
        public bool ApplyDamage { get; }
        public bool AttackPresentationFinished { get; }
        public bool HitRecovered { get; }
        public bool PresentIdle { get; }
    }

    public sealed class EnemyAiModel
    {
        private readonly EnemyAiSettings settings;
        private float patrolTimer;
        private float attackElapsed;
        private float hitRecoveryRemaining;
        private bool damageResolved;
        private bool attackPresentationResolved;
        private bool initialized;
        private bool stopped;

        public EnemyAiModel(EnemyAiSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public EnemyAiState State { get; private set; }
        public bool IsAttacking { get; private set; }
        public bool IsHitLocked => hitRecoveryRemaining > 0.000001f;

        public void Initialize()
        {
            State = EnemyAiState.Patrol;
            patrolTimer = 0f;
            hitRecoveryRemaining = 0f;
            stopped = false;
            initialized = true;
            CancelAttack();
        }

        public EnemyAiDecision Tick(EnemySensingSnapshot sensing, float deltaTime)
        {
            if (!initialized || stopped)
            {
                return default;
            }

            if (!sensing.TargetAvailable || !sensing.NavigationReady)
            {
                CancelAttack();
                return new EnemyAiDecision(EnemyNavigationIntent.SafeStop);
            }

            if (AdvanceHitRecovery(Math.Max(0f, deltaTime)))
            {
                return new EnemyAiDecision(EnemyNavigationIntent.None, hitRecovered: true);
            }

            switch (State)
            {
                case EnemyAiState.Patrol:
                    return TickPatrol(sensing, deltaTime);
                case EnemyAiState.Chase:
                    return TickChase(sensing);
                case EnemyAiState.Attack:
                    return TickAttack(sensing, deltaTime);
                case EnemyAiState.Return:
                    return TickReturn(sensing);
                default:
                    return new EnemyAiDecision(EnemyNavigationIntent.SafeStop);
            }
        }

        public void ConfirmAttackStarted()
        {
            if (State != EnemyAiState.Attack || IsHitLocked || stopped)
            {
                return;
            }

            IsAttacking = true;
            damageResolved = false;
            attackPresentationResolved = false;
            attackElapsed = 0f;
        }

        public void BeginHitRecovery()
        {
            CancelAttack();
            hitRecoveryRemaining = settings.Combat.HitRecoveryTime;
        }

        public void CancelAttack()
        {
            IsAttacking = false;
            damageResolved = false;
            attackPresentationResolved = false;
            attackElapsed = 0f;
        }

        public void Stop()
        {
            stopped = true;
            CancelAttack();
        }

        private EnemyAiDecision TickPatrol(EnemySensingSnapshot sensing, float deltaTime)
        {
            if (sensing.PlayerHomeDistance <= settings.Movement.DetectionRange)
            {
                return ChangeState(EnemyAiState.Chase);
            }

            if (sensing.PathPending)
            {
                return default;
            }

            if (AtOrBelow(sensing.RemainingDistance, sensing.StoppingDistance + 0.1f))
            {
                patrolTimer += Math.Max(0f, deltaTime);
                if (patrolTimer >= settings.Movement.PatrolWaitTime)
                {
                    patrolTimer = 0f;
                    return new EnemyAiDecision(EnemyNavigationIntent.Patrol);
                }

                return new EnemyAiDecision(EnemyNavigationIntent.None, presentIdle: true);
            }

            return default;
        }

        private EnemyAiDecision TickChase(EnemySensingSnapshot sensing)
        {
            if (sensing.HomeDistance >= settings.Movement.MaxChaseDistance ||
                sensing.PlayerDistance >= settings.Movement.LoseTargetRange)
            {
                return ChangeState(EnemyAiState.Return);
            }

            if (sensing.PlayerDistance <= settings.Movement.AttackRange)
            {
                return ChangeState(EnemyAiState.Attack);
            }

            return new EnemyAiDecision(EnemyNavigationIntent.Chase);
        }

        private EnemyAiDecision TickAttack(EnemySensingSnapshot sensing, float deltaTime)
        {
            if (sensing.HomeDistance >= settings.Movement.MaxChaseDistance ||
                sensing.PlayerDistance >= settings.Movement.LoseTargetRange)
            {
                return ChangeState(EnemyAiState.Return);
            }

            if (sensing.PlayerDistance > settings.Movement.AttackExitRange)
            {
                return ChangeState(EnemyAiState.Chase);
            }

            if (IsHitLocked)
            {
                return new EnemyAiDecision(EnemyNavigationIntent.None, rotateTowardsTarget: true);
            }

            if (!IsAttacking)
            {
                return new EnemyAiDecision(
                    EnemyNavigationIntent.None,
                    rotateTowardsTarget: true,
                    beginAttack: true);
            }

            attackElapsed += Math.Max(0f, deltaTime);
            bool applyDamage = false;
            if (!damageResolved && AtOrAbove(attackElapsed, settings.Combat.DamageDelay))
            {
                damageResolved = true;
                applyDamage = sensing.PlayerDistance <= settings.Movement.AttackExitRange;
            }

            bool attackPresentationFinished = false;
            if (!attackPresentationResolved &&
                AtOrAbove(attackElapsed, settings.Combat.AttackPresentationDuration))
            {
                attackPresentationResolved = true;
                attackPresentationFinished = true;
            }

            bool attackFinished = AtOrAbove(
                attackElapsed,
                Math.Max(settings.Combat.DamageDelay, settings.Combat.AttackInterval));
            if (attackFinished)
            {
                CancelAttack();
            }

            return new EnemyAiDecision(
                EnemyNavigationIntent.None,
                rotateTowardsTarget: true,
                applyDamage: applyDamage,
                attackPresentationFinished: attackPresentationFinished);
        }

        private EnemyAiDecision TickReturn(EnemySensingSnapshot sensing)
        {
            if (sensing.PathPending)
            {
                return default;
            }

            return AtOrBelow(sensing.RemainingDistance, sensing.StoppingDistance + 0.1f)
                ? ChangeState(EnemyAiState.Patrol)
                : default;
        }

        private EnemyAiDecision ChangeState(EnemyAiState state)
        {
            if (State == EnemyAiState.Attack && state != EnemyAiState.Attack)
            {
                CancelAttack();
            }

            State = state;
            switch (state)
            {
                case EnemyAiState.Patrol:
                    return new EnemyAiDecision(EnemyNavigationIntent.Patrol);
                case EnemyAiState.Chase:
                    return new EnemyAiDecision(EnemyNavigationIntent.Chase);
                case EnemyAiState.Attack:
                    return new EnemyAiDecision(EnemyNavigationIntent.Stop);
                case EnemyAiState.Return:
                    return new EnemyAiDecision(EnemyNavigationIntent.Return);
                default:
                    return default;
            }
        }

        private bool AdvanceHitRecovery(float deltaTime)
        {
            if (hitRecoveryRemaining <= 0f)
            {
                return false;
            }

            hitRecoveryRemaining = Math.Max(0f, hitRecoveryRemaining - deltaTime);
            if (hitRecoveryRemaining > 0.000001f)
            {
                return false;
            }

            hitRecoveryRemaining = 0f;
            return true;
        }

        private static bool AtOrBelow(float value, float boundary)
        {
            return value <= boundary || Math.Abs(value - boundary) <= 0.000001f;
        }

        private static bool AtOrAbove(float value, float boundary)
        {
            return value >= boundary || Math.Abs(value - boundary) <= 0.000001f;
        }
    }
}
