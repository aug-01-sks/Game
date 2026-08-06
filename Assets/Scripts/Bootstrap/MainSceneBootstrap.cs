using Rpg.Contracts;
using Rpg.Models;
using Rpg.Services;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Main 场景的组合入口，负责创建并连接 View、Controller 和 Service。
/// </summary>
public sealed class MainSceneBootstrap : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeSession()
    {
        LegacyGameSession.ResetRuntimeState();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneLoadedHandler()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != GameSceneIds.Main.Value || FindObjectOfType<MainSceneBootstrap>() != null)
        {
            return;
        }

        new GameObject("MainSceneBootstrap").AddComponent<MainSceneBootstrap>();
    }

    private void Awake()
    {
        MainMenuView view = gameObject.AddComponent<MainMenuView>();
        MainMenuController controller = gameObject.AddComponent<MainMenuController>();
        controller.Initialize(
            view,
            new GameSaveService(),
            new SceneService(),
            LegacyGameSession.Current);
    }
}
