using System;

namespace Rpg.Contracts
{
    /// <summary>
    /// Publishes semantic menu intents. The Controller subscribes and owns unsubscription;
    /// the View and its Bootstrap owner control the publisher lifetime.
    /// </summary>
    public interface IMainMenuView
    {
        event Action StartRequested;
        event Action ContinueRequested;
        event Action ExitRequested;

        /// <summary>Called by the Controller; presentation failures must not throw.</summary>
        void SetContinueAvailable(bool available);
    }

    /// <summary>
    /// Save availability used by Main. False means unavailable or an IO/validation failure.
    /// Delete returns false on failure; callers may deliberately continue with NewGame.
    /// The Bootstrap owns the concrete service lifetime.
    /// </summary>
    public interface ISaveAvailabilityPort
    {
        bool HasSave();
        bool TryDeleteSave();
    }
}
