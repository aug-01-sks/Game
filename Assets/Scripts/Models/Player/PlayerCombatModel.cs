using System;

namespace Rpg.Models.Player
{
    public sealed class PlayerCombatSettings
    {
        public PlayerCombatSettings(
            int damage,
            float attackDuration,
            float damageTime,
            float damageActiveTime,
            float hitRecoveryTime)
        {
            Damage = Math.Max(0, damage);
            AttackDuration = Math.Max(0f, attackDuration);
            DamageTime = Math.Max(0f, damageTime);
            DamageActiveTime = Math.Max(0f, damageActiveTime);
            HitRecoveryTime = Math.Max(0f, hitRecoveryTime);
        }

        public int Damage { get; }
        public float AttackDuration { get; }
        public float DamageTime { get; }
        public float DamageActiveTime { get; }
        public float HitRecoveryTime { get; }
    }

    public sealed class PlayerCombatModel
    {
        private readonly PlayerCombatSettings settings;
        private float attackElapsed;
        private float recoveryRemaining;

        public PlayerCombatModel(PlayerCombatSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public bool IsAttacking { get; private set; }
        public bool IsDamageWindowOpen { get; private set; }
        public bool IsHitLocked => recoveryRemaining > 0.000001f;

        public bool TryBeginAttack()
        {
            if (IsAttacking || IsHitLocked)
            {
                return false;
            }

            attackElapsed = 0f;
            IsAttacking = true;
            IsDamageWindowOpen = settings.DamageTime <= 0f && settings.DamageActiveTime > 0f;
            return true;
        }

        public void Advance(float deltaTime)
        {
            deltaTime = Math.Max(0f, deltaTime);
            if (recoveryRemaining > 0f)
            {
                recoveryRemaining = Math.Max(0f, recoveryRemaining - deltaTime);
                if (recoveryRemaining <= 0.000001f)
                {
                    recoveryRemaining = 0f;
                }
            }

            if (!IsAttacking)
            {
                return;
            }

            attackElapsed += deltaTime;
            float windowEnd = settings.DamageTime + settings.DamageActiveTime;
            IsDamageWindowOpen =
                attackElapsed >= settings.DamageTime &&
                attackElapsed < windowEnd &&
                attackElapsed < settings.AttackDuration;
            if (attackElapsed >= settings.AttackDuration)
            {
                IsAttacking = false;
                IsDamageWindowOpen = false;
            }
        }

        public void CancelAttack()
        {
            IsAttacking = false;
            IsDamageWindowOpen = false;
            attackElapsed = 0f;
        }

        public void BeginHitRecovery()
        {
            CancelAttack();
            recoveryRemaining = settings.HitRecoveryTime;
        }

        public void Reset()
        {
            CancelAttack();
            recoveryRemaining = 0f;
        }
    }
}
