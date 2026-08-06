using System;
using Rpg.Adapters.Battle;
using Rpg.Contracts;
using Rpg.Models;

/// <summary>Temporary serialized-call-site bridge retained until the U7 compatibility cleanup.</summary>
public sealed class PlayerBattleActorBridge : IBattleActorPort<ActorSnapshot>
{
    private readonly PlayerBattleActorAdapter adapter;

    public PlayerBattleActorBridge(PlayerHealth player)
    {
        adapter = new PlayerBattleActorAdapter(
            player != null ? player : throw new ArgumentNullException(nameof(player)));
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
