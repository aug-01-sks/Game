namespace Rpg.Models
{
    public enum BattleLoadMode
    {
        NewGame,
        Continue
    }

    /// <summary>Application-scope request state owned by ApplicationBootstrap.</summary>
    public sealed class GameSessionModel
    {
        private BattleLoadMode pendingLoadMode = BattleLoadMode.NewGame;

        public BattleLoadMode PendingLoadMode => pendingLoadMode;

        public void RequestNewGame()
        {
            pendingLoadMode = BattleLoadMode.NewGame;
        }

        public void RequestContinue()
        {
            pendingLoadMode = BattleLoadMode.Continue;
        }

        public BattleLoadMode ConsumeLoadMode()
        {
            BattleLoadMode result = pendingLoadMode;
            pendingLoadMode = BattleLoadMode.NewGame;
            return result;
        }

        public void ResetRuntimeState()
        {
            pendingLoadMode = BattleLoadMode.NewGame;
        }
    }
}
