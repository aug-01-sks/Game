using System.Collections;
using Rpg.Contracts;
using Rpg.Models;
using Rpg.Services;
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
    private GameSessionModel session;

    private bool initialized;
    private bool isPaused;
    private bool battleEnded;

    public void Initialize(
        PlayerHealth player,
        Enemy battleEnemy,
        PauseMenuView battlePauseView,
        BattleResultView battleResultView,
        GameSaveService gameSaveService,
        SceneService gameSceneService,
        GameSessionModel gameSession = null)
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
        session = gameSession ?? LegacyGameSession.Current;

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

        if (session.ConsumeLoadMode() == BattleLoadMode.Continue &&
            saveService.TryLoad(
                new ActorHealthLimits(playerHealth.MaxHealth, enemy.MaxHealth),
                out BattleSnapshot data))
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
        session.RequestNewGame();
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

        BattleSnapshot data = new BattleSnapshot(
            GameSceneIds.Battle.Value,
            CreateActorData(playerHealth.transform, playerHealth.CurrentHealth),
            CreateActorData(enemy.transform, enemy.CurrentHealth));

        return saveService.Save(data);
    }

    private static ActorSnapshot CreateActorData(Transform actor, int health)
    {
        Vector3 position = actor.position;
        Quaternion rotation = actor.rotation;
        return new ActorSnapshot(
            new PoseSnapshot(
                new VectorValue(position.x, position.y, position.z),
                new RotationValue(rotation.x, rotation.y, rotation.z, rotation.w)),
            health);
    }

    private void RestoreBattle(BattleSnapshot data)
    {
        if (data == null || data.Player == null || data.Enemy == null)
        {
            return;
        }

        RestorePlayer(data.Player);
        RestoreEnemy(data.Enemy);
        Physics.SyncTransforms();
    }

    private void RestorePlayer(ActorSnapshot data)
    {
        Vector3 position = ToUnityVector(data.Pose.Position);
        Quaternion rotation = ToUnityRotation(data.Pose.Rotation);
        Rigidbody playerBody = playerHealth.GetComponent<Rigidbody>();
        if (playerBody != null)
        {
            playerBody.position = position;
            playerBody.rotation = rotation;
            playerBody.velocity = Vector3.zero;
            playerBody.angularVelocity = Vector3.zero;
        }
        else
        {
            playerHealth.transform.SetPositionAndRotation(position, rotation);
        }

        playerHealth.RestoreHealth(data.Health);
    }

    private void RestoreEnemy(ActorSnapshot data)
    {
        Vector3 position = ToUnityVector(data.Pose.Position);
        Quaternion rotation = ToUnityRotation(data.Pose.Rotation);
        EnemyStateMachine enemyAI = enemy.GetComponent<EnemyStateMachine>();
        if (enemyAI != null)
        {
            enemyAI.RestorePose(position, rotation);
        }
        else
        {
            enemy.transform.SetPositionAndRotation(position, rotation);
        }

        enemy.RestoreHealth(data.Health);
    }

    private static Vector3 ToUnityVector(VectorValue value)
    {
        return new Vector3(value.X, value.Y, value.Z);
    }

    private static Quaternion ToUnityRotation(RotationValue value)
    {
        return new Quaternion(value.X, value.Y, value.Z, value.W);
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
