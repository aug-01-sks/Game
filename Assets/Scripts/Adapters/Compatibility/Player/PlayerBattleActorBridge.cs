using System;
using Rpg.Contracts;
using Rpg.Models;
using UnityEngine;

public sealed class PlayerBattleActorBridge : IBattleActorPort<ActorSnapshot>
{
    private readonly PlayerHealth player;

    public PlayerBattleActorBridge(PlayerHealth player)
    {
        this.player = player != null ? player : throw new ArgumentNullException(nameof(player));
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
        return Snapshot(player.transform, player.CurrentHealth);
    }

    public bool TryRestore(ActorSnapshot snapshot)
    {
        if (snapshot == null || snapshot.Pose == null)
        {
            return false;
        }

        Vector3 position = Vector(snapshot.Pose.Position);
        Quaternion rotation = Rotation(snapshot.Pose.Rotation);
        Rigidbody body = player.GetComponent<Rigidbody>();
        if (body != null)
        {
            body.position = position;
            body.rotation = rotation;
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        else
        {
            player.transform.SetPositionAndRotation(position, rotation);
        }

        player.RestoreHealth(snapshot.Health);
        return true;
    }

    public void PrepareDeathForFrozenTime()
    {
        Animator animator = player.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        }
    }

    private static ActorSnapshot Snapshot(Transform transform, int health)
    {
        Vector3 position = transform.position;
        Quaternion rotation = transform.rotation;
        return new ActorSnapshot(
            new PoseSnapshot(
                new VectorValue(position.x, position.y, position.z),
                new RotationValue(rotation.x, rotation.y, rotation.z, rotation.w)),
            health);
    }

    private static Vector3 Vector(VectorValue value) => new Vector3(value.X, value.Y, value.Z);
    private static Quaternion Rotation(RotationValue value) => new Quaternion(value.X, value.Y, value.Z, value.W);
}
