using System;
using Rpg.Contracts;
using Rpg.Models;
using UnityEngine;

namespace Rpg.Adapters.Battle
{
    internal static class BattleActorAdapterUtility
    {
        public static ActorSnapshot Capture(Transform actor, int health)
        {
            Vector3 position = actor.position;
            Quaternion rotation = actor.rotation;
            return new ActorSnapshot(
                new PoseSnapshot(
                    new VectorValue(position.x, position.y, position.z),
                    new RotationValue(rotation.x, rotation.y, rotation.z, rotation.w)),
                health);
        }

        public static bool TryPrepareSnapshot(
            ActorSnapshot snapshot,
            int maximumHealth,
            out Vector3 position,
            out Quaternion rotation)
        {
            position = default;
            rotation = default;
            if (snapshot == null || snapshot.Pose == null || !snapshot.Pose.Position.IsFinite ||
                snapshot.Health <= 0 || snapshot.Health > maximumHealth ||
                !snapshot.Pose.Rotation.TryNormalize(out RotationValue normalizedRotation))
            {
                return false;
            }

            VectorValue snapshotPosition = snapshot.Pose.Position;
            position = new Vector3(snapshotPosition.X, snapshotPosition.Y, snapshotPosition.Z);
            rotation = new Quaternion(
                normalizedRotation.X,
                normalizedRotation.Y,
                normalizedRotation.Z,
                normalizedRotation.W);
            return true;
        }

        public static void PrepareDeathForFrozenTime(Transform actor)
        {
            Animator animator = actor.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            }
        }
    }

    public sealed class PlayerBattleActorAdapter : IBattleActorPort<ActorSnapshot>
    {
        private readonly PlayerHealth player;
        private readonly Rigidbody body;

        public PlayerBattleActorAdapter(PlayerHealth player)
        {
            this.player = player != null ? player : throw new ArgumentNullException(nameof(player));
            body = player.GetComponent<Rigidbody>();
        }

        public event Action Died
        {
            add => player.Died += value;
            remove => player.Died -= value;
        }

        public bool IsDead => player.IsDead;
        public int MaximumHealth => player.MaxHealth;

        public ActorSnapshot CaptureSnapshot()
        {
            return BattleActorAdapterUtility.Capture(player.transform, player.CurrentHealth);
        }

        public bool TryPrepareRestore(
            ActorSnapshot snapshot,
            out IPreparedBattleActorRestore preparedRestore)
        {
            preparedRestore = null;
            if (body == null || !body.gameObject.activeInHierarchy || !player.CanRestoreHealth ||
                !BattleActorAdapterUtility.TryPrepareSnapshot(
                    snapshot,
                    MaximumHealth,
                    out Vector3 position,
                    out Quaternion rotation))
            {
                return false;
            }

            preparedRestore = new PreparedRestore(
                player,
                body,
                position,
                rotation,
                snapshot.Health);
            return true;
        }

        public void PrepareDeathForFrozenTime()
        {
            BattleActorAdapterUtility.PrepareDeathForFrozenTime(player.transform);
        }

        private sealed class PreparedRestore : IPreparedBattleActorRestore
        {
            private readonly PlayerHealth player;
            private readonly Rigidbody body;
            private readonly Vector3 position;
            private readonly Quaternion rotation;
            private readonly int health;
            private bool committed;

            public PreparedRestore(
                PlayerHealth player,
                Rigidbody body,
                Vector3 position,
                Quaternion rotation,
                int health)
            {
                this.player = player;
                this.body = body;
                this.position = position;
                this.rotation = rotation;
                this.health = health;
            }

            public bool Commit()
            {
                if (committed || player == null || body == null)
                {
                    return false;
                }

                committed = true;
                try
                {
                    body.velocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                    body.position = position;
                    body.rotation = rotation;
                    return player.TryRestoreHealth(health);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, player);
                    return false;
                }
            }
        }
    }
}
