using Rpg.Contracts;
using Rpg.Controllers.Main;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Main scene-scope composition root.</summary>
public sealed class MainSceneBootstrap : MonoBehaviour
{
    private MainMenuController controller;
    private bool disposed;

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
        ApplicationBootstrap application = ApplicationBootstrap.Ensure();
        MainMenuView view = gameObject.AddComponent<MainMenuView>();
        controller = new MainMenuController(
            view,
            application.SaveService,
            application.SceneService,
            application.TimeService,
            application.CursorService,
            application.ApplicationService,
            application.Session);
        controller.Start();
    }

    private void OnDestroy()
    {
        DisposeScene();
    }

    private void DisposeScene()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        controller?.Dispose();
        controller = null;
    }
}
