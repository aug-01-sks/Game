namespace Rpg.Models
{
    public enum BattleLoadMode
    {
        NewGame,
        Continue
    }

    /// <summary>
    /// Application scope 的会话状态。Bootstrap 应持有并在场景间共享同一实例。
    /// </summary>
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

    /// <summary>
    /// U2 兼容桥：让尚未迁移的旧场景组件共享一个实例，而不复制会话真源。
    /// U3 的 ApplicationBootstrap 将接管该实例的所有权。
    /// </summary>
    public static class LegacyGameSession
    {
        private static readonly GameSessionModel current = new GameSessionModel();

        public static GameSessionModel Current => current;

        public static void ResetRuntimeState()
        {
            current.ResetRuntimeState();
        }
    }
}
