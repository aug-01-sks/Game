using System.Collections;
using Rpg.Contracts;
using UnityEngine;

/// <summary>
/// 战斗流程 Controller。负责协调 Model、View 和 Service，不再创建 UI。
/// </summary>
public class BattleGameFlowController : MonoBehaviour
{
    private PlayerHealth playerHealth;
    private Enemy enemy;
    private PauseMenuView pauseView;
    private BattleResultView resultView;
    private GameSaveService saveService;
    private SceneService sceneService;

    private bool initialized;
    private bool isPaused;
    private bool battleEnded;

    public void Initialize(
        PlayerHealth player,
        Enemy battleEnemy,
        PauseMenuView battlePauseView,
        BattleResultView battleResultView,
        GameSaveService gameSaveService,
        SceneService gameSceneService)
    {
        if (initialized)
        {
            return;
        }

        playerHealth = player;
        enemy = battleEnemy;
        pauseView = battlePauseView;
        resultView = battleResultView;
        saveService = gameSaveService;
        sceneService = gameSceneService;

        playerHealth.Died += ShowDefeat;
        enemy.Died += ShowVictory;

        pauseView.ResumeRequested += ResumeBattle;
        pauseView.SaveMainRequested += SaveAndReturnToMainMenu;
        pauseView.SaveExitRequested += SaveAndExitGame;
        resultView.RetryRequested += RetryBattle;
        resultView.MainMenuRequested += ReturnToMainMenu;

        initialized = true;
    }

    private IEnumerator Start()
    {
        Time.timeScale = 1f;
        pauseView?.SetVisible(false);
        resultView?.SetVisible(false);
        SetGameplayCursor();

        yield return null;

        if (GameSessionModel.ConsumeLoadMode() == BattleLoadMode.Continue &&
            saveService.TryLoad(out BattleSaveData data))
        {
            RestoreBattle(data);
        }
    }

    private void Update()
    {
        if (!initialized || battleEnded)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SetPaused(!isPaused);
        }
    }

    private void OnDestroy()
    {
        if (!initialized)
        {
            return;
        }

        if (playerHealth != null)
        {
            playerHealth.Died -= ShowDefeat;
        }

        if (enemy != null)
        {
            enemy.Died -= ShowVictory;
        }

        if (pauseView != null)
        {
            pauseView.ResumeRequested -= ResumeBattle;
            pauseView.SaveMainRequested -= SaveAndReturnToMainMenu;
            pauseView.SaveExitRequested -= SaveAndExitGame;
        }

        if (resultView != null)
        {
            resultView.RetryRequested -= RetryBattle;
            resultView.MainMenuRequested -= ReturnToMainMenu;
        }
    }

    public void RetryBattle()
    {
        ResumeTime();
        GameSessionModel.RequestNewGame();
        sceneService.LoadBattle();
    }

    public void ReturnToMainMenu()
    {
        ResumeTime();
        SetMenuCursor();
        sceneService.LoadMainMenu();
    }

    public void ResumeBattle()
    {
        SetPaused(false);
    }

    public void SaveAndReturnToMainMenu()
    {
        if (!TrySaveBattle())
        {
            Debug.LogError("保存失败，无法返回主菜单。");
            return;
        }

        isPaused = false;
        ResumeTime();
        SetMenuCursor();
        sceneService.LoadMainMenu();
    }

    public void SaveAndExitGame()
    {
        if (!TrySaveBattle())
        {
            return;
        }

        ResumeTime();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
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
        saveService.DeleteSave();
        pauseView.SetVisible(false);
        resultView.Show(title);

        Animator deathAnimator = defeatedActor != null
            ? defeatedActor.GetComponentInChildren<Animator>()
            : null;
        if (deathAnimator != null)
        {
            deathAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
        }

        Time.timeScale = 0f;
        SetMenuCursor();
    }

    private void SetPaused(bool paused)
    {
        isPaused = paused;
        pauseView.SetVisible(paused);
        Time.timeScale = paused ? 0f : 1f;

        if (paused)
        {
            SetMenuCursor();
        }
        else
        {
            SetGameplayCursor();
        }
    }

    private bool TrySaveBattle()
    {
        if (playerHealth == null || enemy == null || playerHealth.IsDead || enemy.IsDead)
        {
            return false;
        }

        BattleSaveData data = new BattleSaveData
        {
            version = GameSaveService.CurrentVersion,
            sceneName = GameSceneIds.Battle.Value,
            player = CreateActorData(playerHealth.transform, playerHealth.CurrentHealth),
            enemy = CreateActorData(enemy.transform, enemy.CurrentHealth)
        };

        return saveService.Save(data);
    }

    private static ActorSaveData CreateActorData(Transform actor, int health)
    {
        return new ActorSaveData
        {
            position = actor.position,
            rotation = actor.rotation,
            health = health
        };
    }

    private void RestoreBattle(BattleSaveData data)
    {
        if (data == null || data.player == null || data.enemy == null)
        {
            return;
        }

        RestorePlayer(data.player);
        RestoreEnemy(data.enemy);
        Physics.SyncTransforms();
    }

    private void RestorePlayer(ActorSaveData data)
    {
        Rigidbody playerBody = playerHealth.GetComponent<Rigidbody>();
        if (playerBody != null)
        {
            playerBody.position = data.position;
            playerBody.rotation = data.rotation;
            playerBody.velocity = Vector3.zero;
            playerBody.angularVelocity = Vector3.zero;
        }
        else
        {
            playerHealth.transform.SetPositionAndRotation(data.position, data.rotation);
        }

        playerHealth.RestoreHealth(data.health);
    }

    private void RestoreEnemy(ActorSaveData data)
    {
        EnemyStateMachine enemyAI = enemy.GetComponent<EnemyStateMachine>();
        if (enemyAI != null)
        {
            enemyAI.RestorePose(data.position, data.rotation);
        }
        else
        {
            enemy.transform.SetPositionAndRotation(data.position, data.rotation);
        }

        enemy.RestoreHealth(data.health);
    }

    private static void ResumeTime()
    {
        Time.timeScale = 1f;
    }

    private static void SetGameplayCursor()
    {
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    private static void SetMenuCursor()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }
}
