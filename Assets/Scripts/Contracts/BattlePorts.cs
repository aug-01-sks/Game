using System;

namespace Rpg.Contracts
{
    public enum BattleResult
    {
        Victory,
        Defeat
    }

    /// <summary>
    /// Publishes pause-menu intents. The Controller owns subscriptions and removes them on Dispose;
    /// the View remains owned by its scene Bootstrap.
    /// </summary>
    public interface IBattlePauseView
    {
        event Action ResumeRequested;
        event Action SaveMainRequested;
        event Action SaveExitRequested;
        void SetVisible(bool visible);
    }

    /// <summary>
    /// Publishes result navigation intents and receives semantic results. The Controller owns subscriptions;
    /// the scene Bootstrap owns the View lifetime.
    /// </summary>
    public interface IBattleResultView
    {
        event Action RetryRequested;
        event Action MainMenuRequested;
        void Show(BattleResult result);
        void SetVisible(bool visible);
    }

    /// <summary>
    /// Adapter publishes one TogglePauseRequested per platform key-down. The Controller owns unsubscription.
    /// </summary>
    public interface IBattlePauseInput
    {
        event Action TogglePauseRequested;
    }

    /// <summary>
    /// Controller calls Save/TryLoad. False is the complete failure signal and must have no navigation side effect.
    /// The Bootstrap owns the concrete service lifetime.
    /// </summary>
    public interface IBattleSavePort<TSnapshot, THealthLimits> : ISaveAvailabilityPort
    {
        bool Save(TSnapshot snapshot);
        bool TryLoad(THealthLimits limits, out TSnapshot snapshot);
    }

    /// <summary>
    /// Compatibility actor boundary. The Controller subscribes to Died and owns unsubscription.
    /// Capture returns the current engine-neutral snapshot. TryRestore returns false when the actor cannot
    /// apply it. The scene Bootstrap owns actor/bridge disposal; PrepareDeathForFrozenTime must complete
    /// before time is frozen.
    /// </summary>
    public interface IBattleActorPort<TSnapshot>
    {
        event Action Died;
        bool IsDead { get; }
        int MaximumHealth { get; }
        TSnapshot CaptureSnapshot();
        bool TryRestore(TSnapshot snapshot);
        void PrepareDeathForFrozenTime();
    }
}
