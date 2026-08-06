using Rpg.Models;
using Rpg.Services;
using UnityEngine;

/// <summary>
/// 主菜单 Controller：处理菜单意图，不负责创建 UI。
/// </summary>
public class MainMenuController : MonoBehaviour
{
    private MainMenuView view;
    private GameSaveService saveService;
    private SceneService sceneService;
    private GameSessionModel session;
    private bool initialized;

    public void Initialize(
        MainMenuView menuView,
        GameSaveService gameSaveService,
        SceneService gameSceneService,
        GameSessionModel gameSession = null)
    {
        if (initialized)
        {
            return;
        }

        view = menuView;
        saveService = gameSaveService;
        sceneService = gameSceneService;
        session = gameSession ?? LegacyGameSession.Current;

        view.StartRequested += StartGame;
        view.ContinueRequested += ContinueGame;
        view.ExitRequested += ExitGame;
        view.SetContinueAvailable(saveService.HasSave());

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        initialized = true;
    }

    private void OnDestroy()
    {
        if (!initialized || view == null)
        {
            return;
        }

        view.StartRequested -= StartGame;
        view.ContinueRequested -= ContinueGame;
        view.ExitRequested -= ExitGame;
    }

    public void StartGame()
    {
        session.RequestNewGame();
        saveService.DeleteSave();
        Time.timeScale = 1f;
        sceneService.LoadBattle();
    }

    public void ContinueGame()
    {
        if (!saveService.HasSave())
        {
            view.SetContinueAvailable(false);
            return;
        }

        session.RequestContinue();
        Time.timeScale = 1f;
        sceneService.LoadBattle();
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
