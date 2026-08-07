using System;

namespace Rpg.Models
{
    /// <summary>
    /// 与 Unity 场景无关的生命值模型。
    /// </summary>
    public sealed class HealthModel
    {
        public event Action<int, int> Changed;
        public event Action Died;

        public int Current { get; private set; }
        public int Max { get; }
        public bool IsDead => Current <= 0;

        public HealthModel(int maxHealth)
        {
            Max = Math.Max(1, maxHealth);
            Current = Max;
        }

        public bool TakeDamage(int damage)
        {
            if (IsDead || damage <= 0)
            {
                return false;
            }

            Current = Math.Max(0, Current - damage);
            Changed?.Invoke(Current, Max);

            if (IsDead)
            {
                Died?.Invoke();
            }

            return true;
        }

        public void Restore(int health)
        {
            Current = Math.Max(1, Math.Min(health, Max));
            Changed?.Invoke(Current, Max);
        }
    }
}
