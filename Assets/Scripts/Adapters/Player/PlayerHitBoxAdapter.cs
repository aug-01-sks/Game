using System;
using System.Collections.Generic;
using Rpg.Contracts;
using UnityEngine;

namespace Rpg.Adapters.Player
{
    [DisallowMultipleComponent]
    public class PlayerHitBoxAdapter : MonoBehaviour, IWeaponHitPort
    {
        public event Action<IDamageReceiver> TargetEntered;

        // BattleScene serializes this exact existing field name and value (damage: 20).
        [SerializeField] private int damage = 20;
        [SerializeField] private LayerMask enemyLayer;

        private readonly HashSet<IDamageReceiver> hitTargets = new HashSet<IDamageReceiver>();
        private Collider hitCollider;

        public int Damage => damage;

        protected virtual void Awake()
        {
            hitCollider ??= GetComponent<Collider>();
            SetDamageWindow(false);
        }

        public void ConfigureCollider(Collider value)
        {
            hitCollider = value != null ? value : GetComponent<Collider>();
            SetDamageWindow(false);
        }

        public void ConfigureTargetLayers(LayerMask value)
        {
            enemyLayer = value;
        }

        public void BeginSwing()
        {
            hitTargets.Clear();
            SetDamageWindow(false);
        }

        public void SetDamageWindow(bool active)
        {
            hitCollider ??= GetComponent<Collider>();
            if (hitCollider != null)
            {
                hitCollider.enabled = active;
            }
        }

        protected virtual void OnTriggerEnter(Collider other)
        {
            bool isEnemyLayer = (enemyLayer.value & (1 << other.gameObject.layer)) != 0;
            if (!isEnemyLayer)
            {
                return;
            }

            IDamageReceiver target = FindDamageReceiver(other);
            if (target == null || target.IsDead || !hitTargets.Add(target))
            {
                return;
            }

            TargetEntered?.Invoke(target);
        }

        private static IDamageReceiver FindDamageReceiver(Collider other)
        {
            return other.GetComponentInParent<IDamageReceiver>(true);
        }
    }
}
