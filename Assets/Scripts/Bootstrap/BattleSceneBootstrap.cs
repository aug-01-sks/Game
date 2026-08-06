using System.Collections;
using Rpg.Contracts;
using Rpg.Controllers.Battle;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Battle scene-scope composition root.</summary>
public sealed class BattleSceneBootstrap : MonoBehaviour
{
    private BattleGameFlowController controller;
    private bool disposed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneLoadedHandler()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != GameSceneIds.Battle.Value || FindObjectOfType<BattleSceneBootstrap>() != null)
        {
            return;
        }

        new GameObject("BattleSceneBootstrap").AddComponent<BattleSceneBootstrap>();
    }

    private void Awake()
    {
        ApplicationBootstrap application = ApplicationBootstrap.Ensure();
        PlayerHealth player = FindObjectOfType<PlayerHealth>();
        Enemy enemy = FindObjectOfType<Enemy>();

        if (player == null || enemy == null)
        {
            Debug.LogError("BattleSceneBootstrap 找不到 PlayerHealth 或 Enemy。", this);
            application.RuntimeGate.Close();
            enabled = false;
            return;
        }

        EnemyStateMachine enemyAI = enemy.GetComponent<EnemyStateMachine>();
        enemyAI?.Initialize(player.transform, player);

        PauseMenuView pauseView = gameObject.AddComponent<PauseMenuView>();
        BattleResultView resultView = gameObject.AddComponent<BattleResultView>();
        BattlePauseInputAdapter pauseInput = gameObject.AddComponent<BattlePauseInputAdapter>();
        controller = new BattleGameFlowController(
            new PlayerBattleActorBridge(player),
            new EnemyBattleActorBridge(enemy),
            pauseView,
            resultView,
            pauseInput,
            application.SaveService,
            application.SceneService,
            application.TimeService,
            application.CursorService,
            application.ApplicationService,
            application.RuntimeGate,
            application.Session);
    }

    private IEnumerator Start()
    {
        yield return null;
        controller?.Start();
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
