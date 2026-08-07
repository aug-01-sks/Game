using System;
using Rpg.Contracts;

namespace Rpg.Adapters.Player
{
    public sealed class PlayerCombatAdapter : IWeaponHitPort, IDisposable
    {
        private readonly IWeaponHitPort source;
        private bool disposed;

        public PlayerCombatAdapter(IWeaponHitPort source)
        {
            this.source = source ?? throw new ArgumentNullException(nameof(source));
            source.TargetEntered += HandleTargetEntered;
        }

        public event Action<IDamageReceiver> TargetEntered;

        public void BeginSwing()
        {
            if (!disposed) source.BeginSwing();
        }

        public void SetDamageWindow(bool active)
        {
            if (!disposed) source.SetDamageWindow(active);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            source.TargetEntered -= HandleTargetEntered;
            source.SetDamageWindow(false);
        }

        private void HandleTargetEntered(IDamageReceiver target)
        {
            if (!disposed) TargetEntered?.Invoke(target);
        }
    }
}
