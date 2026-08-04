using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneLoadedHandler()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode loadSceneMode)
    {
        if (scene.name != GameSceneNames.Main ||
            FindObjectOfType<MainMenuController>() != null)
        {
            return;
        }

        new GameObject("MainMenuController").AddComponent<MainMenuController>();
    }

    private void Awake()
    {
        BuildInterface();
    }

    public void StartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(GameSceneNames.Battle);
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_STANDALONE_WIN
        Application.Quit();
#endif
    }

    private void BuildInterface()
    {
        RuntimeUiFactory.EnsureEventSystem();

        GameObject canvasObject = RuntimeUiFactory.CreateCanvas("MainMenuCanvas", 0);
        canvasObject.transform.SetParent(transform, false);

        Image background = RuntimeUiFactory.CreateImage(
            "Background",
            canvasObject.transform,
            new Color(0.025f, 0.04f, 0.08f, 1f));
        RuntimeUiFactory.Stretch(background.rectTransform);

        Image glow = RuntimeUiFactory.CreateImage(
            "CenterGlow",
            background.transform,
            new Color(0.08f, 0.22f, 0.32f, 0.7f));
        RuntimeUiFactory.SetRect(
            glow.rectTransform,
            new Vector2(720f, 600f),
            Vector2.zero);

        Text title = RuntimeUiFactory.CreateText(
            "Title",
            background.transform,
            "RPG BATTLE",
            64,
            FontStyle.Bold,
            Color.white);
        RuntimeUiFactory.SetRect(
            title.rectTransform,
            new Vector2(700f, 100f),
            new Vector2(0f, 170f));

        Text subtitle = RuntimeUiFactory.CreateText(
            "Subtitle",
            background.transform,
            "ENTER THE ARENA",
            22,
            FontStyle.Normal,
            new Color(0.55f, 0.82f, 0.95f));
        RuntimeUiFactory.SetRect(
            subtitle.rectTransform,
            new Vector2(500f, 50f),
            new Vector2(0f, 105f));

        Button startButton = RuntimeUiFactory.CreateButton(
            "StartGameButton",
            background.transform,
            "START GAME",
            new Vector2(0f, 10f));
        startButton.onClick.AddListener(StartGame);

        Button exitButton = RuntimeUiFactory.CreateButton(
            "ExitButton",
            background.transform,
            "EXIT",
            new Vector2(0f, -85f));
        exitButton.onClick.AddListener(ExitGame);
    }
}
