using System;
using Rpg.Adapters.Battle;
using Rpg.Contracts;
using Rpg.Models;

/// <summary>Temporary serialized-call-site bridge retained until the U7 compatibility cleanup.</summary>
public sealed class EnemyBattleActorBridge : IBattleActorPort<ActorSnapshot>
{
    private readonly EnemyBattleActorAdapter adapter;

    public EnemyBattleActorBridge(Enemy enemy)
    {
        adapter = new EnemyBattleActorAdapter(
            enemy != null ? enemy : throw new ArgumentNullException(nameof(enemy)),
            enemy.GetComponent<EnemyStateMachine>());
    }

    public event Action Died
    {
        add => adapter.Died += value;
        remove => adapter.Died -= value;
    }

    public bool IsDead => adapter.IsDead;
    public int MaximumHealth => adapter.MaximumHealth;
    public ActorSnapshot CaptureSnapshot() => adapter.CaptureSnapshot();

    public bool TryPrepareRestore(
        ActorSnapshot snapshot,
        out IPreparedBattleActorRestore preparedRestore)
    {
        return adapter.TryPrepareRestore(snapshot, out preparedRestore);
    }

    public void PrepareDeathForFrozenTime() => adapter.PrepareDeathForFrozenTime();
}
