using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public class BattleGameFlowController : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Enemy enemy;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private Text resultTitle;
    [SerializeField] private GameObject PausePanel;

    private bool isPaused;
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
        BuildPauseInterface();
    }

    private void Update()
    {
        if (battleEnded)
            return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SetPaused(!isPaused);
        }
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

    private IEnumerator Start()
    {
        Time.timeScale = 1f;

        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }

        if (PausePanel != null)
        {
            PausePanel.SetActive(false);
        }
        yield return null;

        if (GameSaveSystem.ConsumeContinueRequest() && GameSaveSystem.TryLoad(out BattleSaveData data))
        {
            RestoreBattle(data);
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
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(GameSceneNames.Main);
    }

    private void ShowVictory()
    {
        ShowResult("胜利", enemy);
    }

    private void ShowDefeat()
    {
        ShowResult("失败", playerHealth);
    }

    private void ShowResult(string title, Component defeatedActor)
    {
        if (battleEnded)
        {
            return;
        }

        battleEnded = true;
        GameSaveSystem.DeleteSave();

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
            "胜利者",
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
            "重试",
            Vector2.zero);
        retryButton.onClick.AddListener(RetryBattle);

        Button mainButton = RuntimeUiFactory.CreateButton(
            "MainMenuButton",
            card.transform,
            "主菜单",
            new Vector2(0f, -95f));
        mainButton.onClick.AddListener(ReturnToMainMenu);

        resultPanel = panel.gameObject;
        resultPanel.SetActive(false);
    }

    private void BuildPauseInterface()
    {
        RuntimeUiFactory.EnsureEventSystem();
        GameObject canvasObject = RuntimeUiFactory.CreateCanvas("PauseCanvas", 200);
        canvasObject.transform.SetParent(transform, false);

        Image panel = RuntimeUiFactory.CreateImage(
            "PausePanel",
            canvasObject.transform,
            new Color(0.01f, 0.015f, 0.03f, 0.9f));
        RuntimeUiFactory.Stretch(panel.rectTransform);

        Image card = RuntimeUiFactory.CreateImage(
            "PauseCard",
            panel.transform,
            new Color(0.06f, 0.11f, 0.17f, 0.98f));
        RuntimeUiFactory.SetRect(card.rectTransform, new Vector2(640f, 500f), Vector2.zero);

        Text Title = RuntimeUiFactory.CreateText(
            "PauseTitle",
            card.transform,
            "已暂停",
            52,
            FontStyle.Bold,
            Color.white);
        RuntimeUiFactory.SetRect(Title.rectTransform, new Vector2(500f, 80f), new Vector2(0f, 160f));

        Button resumeButton = RuntimeUiFactory.CreateButton(
            "ResumeButton",
            card.rectTransform,
            "继续游戏",
            new Vector2(0f, 60f));
        resumeButton.onClick.AddListener(ResumeBattle);

        Button mainButton = RuntimeUiFactory.CreateButton(
            "SaveMainButton",
            card.rectTransform,
            "保存并返回主菜单",
            new Vector2(0f, -35f));
        mainButton.onClick.AddListener(SaveAndReturnToMainMenu);

        Button exitButton = RuntimeUiFactory.CreateButton(
            "SaveExitButton",
            card.rectTransform,
            "保存并退出",
            new Vector2(0f, -130f));
        exitButton.onClick.AddListener(SaveAndExitGame);

        PausePanel = panel.gameObject;
        PausePanel.SetActive(false);
    }

    private void RestoreBattle(BattleSaveData data)
    {
        if (playerHealth != null)
        {
            Rigidbody playerBody = playerHealth.GetComponent<Rigidbody>();

            if (playerBody != null)
            {
                playerBody.position = data.player.position;
                playerBody.rotation = data.player.rotation;
                playerBody.velocity = Vector3.zero;
                playerBody.angularVelocity = Vector3.zero;
            }
            else
            {
                playerHealth.transform.SetPositionAndRotation(data.player.position, data.player.rotation);
            }
            playerHealth.RestoreHealth(data.player.health);
        }

        if (enemy != null)
        {
            EnemyStateMachine enemyAI = enemy.GetComponent<EnemyStateMachine>();

            if (enemyAI != null)
            {
                enemyAI.RestorePose(data.enemy.position, data.enemy.rotation);
            }
            else
            {
                enemy.transform.SetPositionAndRotation(data.enemy.position, data .enemy.rotation);
            }
            enemy.RestoreHealth(data.enemy.health);
        }
        Physics.SyncTransforms();
    }

    private void SetPaused(bool paused)
    {
        isPaused = paused;
        if (PausePanel != null)
        {
            PausePanel.SetActive(paused);
        }
        Time.timeScale = paused ? 0f : 1f;
        Cursor.visible = paused;
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
    }

    public void ResumeBattle()
    {
        SetPaused(false);
    }

    public void SaveAndReturnToMainMenu()
    {
        if (!GameSaveSystem.Save(playerHealth, enemy))
        {
            Debug.LogError("保存失败，无法返回主菜单。");
            return;
        }
        isPaused = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(GameSceneNames.Main);
    }

    public void SaveAndExitGame()
    {
        if (!GameSaveSystem.Save(playerHealth, enemy))
            return;
        Time.timeScale = 1f;
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }


}
