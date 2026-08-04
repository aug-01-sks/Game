using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class BattleGameFlowController : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Enemy enemy;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private Text resultTitle;

    private bool battleEnded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneLoadedHandler()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode loadSceneMode)
    {
        if (scene.name != GameSceneNames.Battle ||
            FindObjectOfType<BattleGameFlowController>() != null)
        {
            return;
        }

        new GameObject("BattleGameFlow").AddComponent<BattleGameFlowController>();
    }

    private void Awake()
    {
        if (playerHealth == null)
        {
            playerHealth = FindObjectOfType<PlayerHealth>();
        }

        if (enemy == null)
        {
            enemy = FindObjectOfType<Enemy>();
        }

        BuildResultInterface();
    }

    private void OnEnable()
    {
        if (playerHealth != null)
        {
            playerHealth.Died += ShowDefeat;
        }

        if (enemy != null)
        {
            enemy.Died += ShowVictory;
        }
    }

    private void Start()
    {
        Time.timeScale = 1f;

        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }
    }

    private void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.Died -= ShowDefeat;
        }

        if (enemy != null)
        {
            enemy.Died -= ShowVictory;
        }
    }

    public void RetryBattle()
    {
        ResumeTime();
        SceneManager.LoadScene(GameSceneNames.Battle);
    }

    public void ReturnToMainMenu()
    {
        ResumeTime();
        SceneManager.LoadScene(GameSceneNames.Main);
    }

    private void ShowVictory()
    {
        ShowResult("VICTORY", enemy);
    }

    private void ShowDefeat()
    {
        ShowResult("DEFEAT", playerHealth);
    }

    private void ShowResult(string title, Component defeatedActor)
    {
        if (battleEnded)
        {
            return;
        }

        battleEnded = true;

        if (resultTitle != null)
        {
            resultTitle.text = title;
        }

        if (resultPanel != null)
        {
            resultPanel.SetActive(true);
        }

        Animator deathAnimator = defeatedActor != null
            ? defeatedActor.GetComponentInChildren<Animator>()
            : null;
        if (deathAnimator != null)
        {
            deathAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
        }

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private static void ResumeTime()
    {
        Time.timeScale = 1f;
    }

    private void BuildResultInterface()
    {
        if (resultPanel != null)
        {
            return;
        }

        RuntimeUiFactory.EnsureEventSystem();

        GameObject canvasObject = RuntimeUiFactory.CreateCanvas("BattleResultCanvas", 100);
        canvasObject.transform.SetParent(transform, false);

        Image panel = RuntimeUiFactory.CreateImage(
            "ResultPanel",
            canvasObject.transform,
            new Color(0.01f, 0.015f, 0.03f, 0.88f));
        RuntimeUiFactory.Stretch(panel.rectTransform);

        Image card = RuntimeUiFactory.CreateImage(
            "ResultCard",
            panel.transform,
            new Color(0.06f, 0.11f, 0.17f, 0.98f));
        RuntimeUiFactory.SetRect(card.rectTransform, new Vector2(640f, 430f), Vector2.zero);

        resultTitle = RuntimeUiFactory.CreateText(
            "ResultTitle",
            card.transform,
            "VICTORY",
            58,
            FontStyle.Bold,
            Color.white);
        RuntimeUiFactory.SetRect(
            resultTitle.rectTransform,
            new Vector2(560f, 100f),
            new Vector2(0f, 105f));

        Button retryButton = RuntimeUiFactory.CreateButton(
            "RetryButton",
            card.transform,
            "RETRY",
            Vector2.zero);
        retryButton.onClick.AddListener(RetryBattle);

        Button mainButton = RuntimeUiFactory.CreateButton(
            "MainMenuButton",
            card.transform,
            "MAIN MENU",
            new Vector2(0f, -95f));
        mainButton.onClick.AddListener(ReturnToMainMenu);

        resultPanel = panel.gameObject;
        resultPanel.SetActive(false);
    }
}
