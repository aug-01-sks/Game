using System;
using Rpg.Contracts;
using Rpg.Models;
using Rpg.Models.Player;

namespace Rpg.Controllers.Player
{
    public sealed class PlayerController : IDisposable
    {
        private readonly PlayerMovementSettings movementSettings;
        private readonly PlayerCombatSettings combatSettings;
        private readonly IRuntimeGate runtimeGate;
        private readonly IPlayerMotorPort motor;
        private readonly ICharacterPresentation presentation;
        private readonly IHealthPresentation healthPresentation;
        private readonly IWeaponHitPort weapon;
        private readonly PlayerMovementModel movement;
        private readonly PlayerCombatModel combat;
        private readonly PlayerAnimationModel animation = new PlayerAnimationModel();
        private readonly HealthModel health;
        private bool disposed;

        public PlayerController(
            PlayerMovementSettings movementSettings,
            PlayerCombatSettings combatSettings,
            int maximumHealth,
            IRuntimeGate runtimeGate,
            IPlayerMotorPort motor,
            ICharacterPresentation presentation,
            IHealthPresentation healthPresentation,
            IWeaponHitPort weapon)
        {
            this.movementSettings = movementSettings ?? throw new ArgumentNullException(nameof(movementSettings));
            this.combatSettings = combatSettings ?? throw new ArgumentNullException(nameof(combatSettings));
            this.runtimeGate = runtimeGate ?? throw new ArgumentNullException(nameof(runtimeGate));
            this.motor = motor ?? throw new ArgumentNullException(nameof(motor));
            this.presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
            this.healthPresentation = healthPresentation ?? throw new ArgumentNullException(nameof(healthPresentation));
            this.weapon = weapon ?? throw new ArgumentNullException(nameof(weapon));
            movement = new PlayerMovementModel(movementSettings);
            combat = new PlayerCombatModel(combatSettings);
            health = new HealthModel(maximumHealth);
            health.Changed += HandleHealthChanged;
            health.Died += HandleDeath;
            weapon.TargetEntered += HandleTargetEntered;
            healthPresentation.Render(health.Current, health.Max);
            presentation.PresentLocomotion(false);
        }

        public event Action Died;

        public int CurrentHealth => health.Current;
        public int MaximumHealth => health.Max;
        public bool IsAttacking => combat.IsAttacking;
        public bool IsHitLocked => combat.IsHitLocked;
        public bool IsDead => health.IsDead;

        public void SampleInput(PlayerInputSnapshot input)
        {
            if (disposed || !runtimeGate.IsOpen || IsDead || IsHitLocked)
            {
                movement.ClearIntents(false);
                return;
            }

            movement.SetInput(input.MoveX, input.MoveZ);
            if (input.JumpPressed && movement.QueueJump() &&
                animation.TryPlay(CharacterPresentationState.Jump, movementSettings.JumpDuration))
            {
                presentation.PresentAction(CharacterPresentationState.Jump);
            }

            if (input.AttackPressed && combat.TryBeginAttack())
            {
                weapon.BeginSwing();
                if (combat.IsDamageWindowOpen)
                {
                    weapon.SetDamageWindow(true);
                }
                if (animation.TryPlay(CharacterPresentationState.Attack, combatSettings.AttackDuration))
                {
                    presentation.PresentAction(CharacterPresentationState.Attack);
                }
            }

            PresentLocomotion();
        }

        public void FixedTick(float deltaTime)
        {
            if (disposed || !runtimeGate.IsOpen || IsDead || IsHitLocked)
            {
                return;
            }

            motor.Apply(movement.Step(deltaTime));
        }

        public void Tick(float deltaTime)
        {
            if (disposed || !runtimeGate.IsOpen || IsDead)
            {
                return;
            }

            bool windowWasOpen = combat.IsDamageWindowOpen;
            combat.Advance(deltaTime);
            if (windowWasOpen != combat.IsDamageWindowOpen)
            {
                weapon.SetDamageWindow(combat.IsDamageWindowOpen);
            }

            if (animation.Tick(deltaTime))
            {
                PresentLocomotion();
            }
        }

        public void SetGrounded(bool grounded)
        {
            movement.SetGrounded(grounded);
        }

        public void TakeDamage(int damage)
        {
            if (disposed || !runtimeGate.IsOpen || IsDead || IsHitLocked || damage <= 0)
            {
                return;
            }

            CancelAttack();
            if (!health.TakeDamage(damage) || health.IsDead)
            {
                return;
            }

            combat.BeginHitRecovery();
            movement.ClearIntents(true);
            if (animation.TryPlay(CharacterPresentationState.Hit, combatSettings.HitRecoveryTime))
            {
                presentation.PresentAction(CharacterPresentationState.Hit);
            }
        }

        public void RestoreHealth(int current)
        {
            if (disposed)
            {
                return;
            }

            CancelAttack();
            combat.Reset();
            movement.ClearIntents(true);
            animation.Restore();
            health.Restore(current);
            presentation.PresentLocomotion(false);
        }

        public void CancelAttack()
        {
            bool windowWasOpen = combat.IsDamageWindowOpen;
            combat.CancelAttack();
            if (windowWasOpen)
            {
                weapon.SetDamageWindow(false);
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            CancelAttack();
            weapon.TargetEntered -= HandleTargetEntered;
            health.Changed -= HandleHealthChanged;
            health.Died -= HandleDeath;
        }

        private void HandleTargetEntered(IDamageReceiver target)
        {
            if (disposed || !runtimeGate.IsOpen || IsDead || !combat.IsDamageWindowOpen ||
                target == null || target.IsDead)
            {
                return;
            }

            target.TakeDamage(combatSettings.Damage);
        }

        private void HandleHealthChanged(int current, int maximum)
        {
            healthPresentation.Render(current, maximum);
        }

        private void HandleDeath()
        {
            CancelAttack();
            combat.Reset();
            movement.ClearIntents(true);
            animation.TryPlay(CharacterPresentationState.Death, float.PositiveInfinity);
            presentation.PresentAction(CharacterPresentationState.Death);
            Died?.Invoke();
        }

        private void PresentLocomotion()
        {
            if (animation.Current != CharacterPresentationState.Locomotion)
            {
                return;
            }

            presentation.PresentLocomotion(movement.IsMoving);
        }
    }
}
