using System;
using Rpg.Contracts;
using Rpg.Models;
using UnityEngine;

public sealed class EnemyBattleActorBridge : IBattleActorPort<ActorSnapshot>
{
    private readonly Enemy enemy;

    public EnemyBattleActorBridge(Enemy enemy)
    {
        this.enemy = enemy != null ? enemy : throw new ArgumentNullException(nameof(enemy));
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
        Vector3 position = enemy.transform.position;
        Quaternion rotation = enemy.transform.rotation;
        return new ActorSnapshot(
            new PoseSnapshot(
                new VectorValue(position.x, position.y, position.z),
                new RotationValue(rotation.x, rotation.y, rotation.z, rotation.w)),
            enemy.CurrentHealth);
    }

    public bool TryRestore(ActorSnapshot snapshot)
    {
        if (snapshot == null || snapshot.Pose == null)
        {
            return false;
        }

        Vector3 position = new Vector3(
            snapshot.Pose.Position.X,
            snapshot.Pose.Position.Y,
            snapshot.Pose.Position.Z);
        Quaternion rotation = new Quaternion(
            snapshot.Pose.Rotation.X,
            snapshot.Pose.Rotation.Y,
            snapshot.Pose.Rotation.Z,
            snapshot.Pose.Rotation.W);

        EnemyStateMachine stateMachine = enemy.GetComponent<EnemyStateMachine>();
        if (stateMachine != null)
        {
            stateMachine.RestorePose(position, rotation);
        }
        else
        {
            enemy.transform.SetPositionAndRotation(position, rotation);
        }

        enemy.RestoreHealth(snapshot.Health);
        return true;
    }

    public void PrepareDeathForFrozenTime()
    {
        Animator animator = enemy.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        }
    }
}
