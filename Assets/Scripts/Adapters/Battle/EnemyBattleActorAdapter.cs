using System;
using Rpg.Contracts;
using Rpg.Models;
using UnityEngine;

namespace Rpg.Adapters.Battle
{
    public sealed class EnemyBattleActorAdapter : IBattleActorPort<ActorSnapshot>
    {
        private readonly global::Enemy enemy;
        private readonly global::EnemyStateMachine stateMachine;

        public EnemyBattleActorAdapter(
            global::Enemy enemy,
            global::EnemyStateMachine stateMachine)
        {
            this.enemy = enemy != null ? enemy : throw new ArgumentNullException(nameof(enemy));
            this.stateMachine = stateMachine != null
                ? stateMachine
                : throw new ArgumentNullException(nameof(stateMachine));
        }

        public event Action Died
        {
            add => enemy.Died += value;
            remove => enemy.Died -= value;
        }

        public bool IsDead => enemy.IsDead;
        public int MaximumHealth => enemy.MaxHealth;

        public ActorSnapshot CaptureSnapshot()
        {
            return BattleActorAdapterUtility.Capture(enemy.transform, enemy.CurrentHealth);
        }

        public bool TryPrepareRestore(
            ActorSnapshot snapshot,
            out IPreparedBattleActorRestore preparedRestore)
        {
            preparedRestore = null;
            if (stateMachine == null ||
                !BattleActorAdapterUtility.TryPrepareSnapshot(
                    snapshot,
                    MaximumHealth,
                    out Vector3 unityPosition,
                    out Quaternion unityRotation))
            {
                return false;
            }

            if (!stateMachine.TryPrepareRestorePose(
                    unityPosition,
                    unityRotation,
                    snapshot.Health,
                    out Vector3 preparedPosition,
                    out Quaternion preparedRotation))
            {
                return false;
            }

            preparedRestore = new PreparedRestore(
                stateMachine,
                preparedPosition,
                preparedRotation,
                snapshot.Health);
            return true;
        }

        public void PrepareDeathForFrozenTime()
        {
            BattleActorAdapterUtility.PrepareDeathForFrozenTime(enemy.transform);
        }

        private sealed class PreparedRestore : IPreparedBattleActorRestore
        {
            private readonly global::EnemyStateMachine stateMachine;
            private readonly Vector3 position;
            private readonly Quaternion rotation;
            private readonly int health;
            private bool committed;

            public PreparedRestore(
                global::EnemyStateMachine stateMachine,
                Vector3 position,
                Quaternion rotation,
                int health)
            {
                this.stateMachine = stateMachine;
                this.position = position;
                this.rotation = rotation;
                this.health = health;
            }

            public bool Commit()
            {
                if (committed || stateMachine == null)
                {
                    return false;
                }

                committed = true;
                try
                {
                    return stateMachine.TryRestorePose(position, rotation, health);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, stateMachine);
                    return false;
                }
            }
        }
    }
}
