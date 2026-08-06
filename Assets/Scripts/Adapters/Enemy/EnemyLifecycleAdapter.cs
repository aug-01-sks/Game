using System;
using Rpg.Contracts;
using UnityEngine;

namespace Rpg.Adapters.Enemy
{
    [DisallowMultipleComponent]
    public sealed class EnemyLifecycleAdapter : MonoBehaviour, IEnemyLifecyclePort
    {
        private Collider enemyCollider;
        private Rigidbody enemyRigidbody;
        private bool disableColliderOnDeath;
        private bool running = true;

        public event Action<float> TickRequested;

        public void Configure(
            Collider collider,
            Rigidbody body,
            bool disableCollider)
        {
            enemyCollider = collider;
            enemyRigidbody = body;
            disableColliderOnDeath = disableCollider;
        }

        public void SetDead(bool dead)
        {
            running = !dead;
            if (disableColliderOnDeath && enemyCollider != null)
            {
                enemyCollider.enabled = !dead;
            }

            if (enemyRigidbody != null)
            {
                enemyRigidbody.useGravity = !dead;
            }

        }

        public void SetRunning(bool value)
        {
            running = value;
        }

        private void Update()
        {
            if (running)
            {
                TickRequested?.Invoke(Time.deltaTime);
            }
        }
    }
}
