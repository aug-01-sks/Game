using System;

namespace Rpg.Models.Enemy
{
    public sealed class EnemyHealthModel
    {
        private readonly HealthModel health;

        public EnemyHealthModel(int maximum)
        {
            health = new HealthModel(maximum);
            health.Changed += (current, max) => Changed?.Invoke(current, max);
            health.Died += () => Died?.Invoke();
        }

        public event Action<int, int> Changed;
        public event Action Died;

        public int Current => health.Current;
        public int Maximum => health.Max;
        public bool IsDead => health.IsDead;
        public bool TakeDamage(int damage) => health.TakeDamage(damage);
        public void Restore(int current) => health.Restore(current);
    }
}
