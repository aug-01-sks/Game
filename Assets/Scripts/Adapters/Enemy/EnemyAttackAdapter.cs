using Rpg.Contracts;

namespace Rpg.Adapters.Enemy
{
    public sealed class EnemyAttackAdapter : IEnemyAttackPort
    {
        private IDamageReceiver target;

        public EnemyAttackAdapter(IDamageReceiver target)
        {
            this.target = target;
        }

        public void SetTarget(IDamageReceiver value)
        {
            target = value;
        }

        public void ApplyDamage(int damage)
        {
            if (damage > 0 && target != null && !target.IsDead)
            {
                target.TakeDamage(damage);
            }
        }
    }
}
