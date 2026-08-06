public enum BattleLoadMode
{
    NewGame,
    Continue
}

/// <summary>
/// 跨场景保存本次运行所选择的进入战斗方式。
/// </summary>
public static class GameSessionModel
{
    private static BattleLoadMode pendingLoadMode = BattleLoadMode.NewGame;

    public static void RequestNewGame()
    {
        pendingLoadMode = BattleLoadMode.NewGame;
    }

    public static void RequestContinue()
    {
        pendingLoadMode = BattleLoadMode.Continue;
    }

    public static BattleLoadMode ConsumeLoadMode()
    {
        BattleLoadMode result = pendingLoadMode;
        pendingLoadMode = BattleLoadMode.NewGame;
        return result;
    }
}
