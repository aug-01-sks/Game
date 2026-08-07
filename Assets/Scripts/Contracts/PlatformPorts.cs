namespace Rpg.Contracts
{
    /// <summary>Controller calls this port. Scene loading is fire-and-forget and owned by the Service.</summary>
    public interface ISceneService
    {
        void LoadMainMenu();
        void LoadBattle();
    }

    /// <summary>Controller calls Pause/Resume; the Service owns Unity time-scale state.</summary>
    public interface ITimeService
    {
        void Pause();
        void Resume();
    }

    /// <summary>Controller requests semantic cursor modes; the Service owns Unity cursor state.</summary>
    public interface ICursorService
    {
        void SetGameplay();
        void SetMenu();
    }

    /// <summary>Controller requests application exit. The Service owns player/editor-specific behavior.</summary>
    public interface IApplicationService
    {
        void Quit();
    }
}
