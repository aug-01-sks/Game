using System.Collections;
using Rpg.Adapters.Battle;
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
        EnemyStateMachine enemyAI = enemy != null ? enemy.GetComponent<EnemyStateMachine>() : null;

        if (player == null || enemy == null || enemyAI == null)
        {
            Debug.LogError("BattleSceneBootstrap 找不到 PlayerHealth、Enemy 或 EnemyStateMachine。", this);
            application.RuntimeGate.Close();
            enabled = false;
            return;
        }

        if (!player.CanRestoreHealth || !enemy.enabled || !enemyAI.enabled)
        {
            Debug.LogError(
                "BattleSceneBootstrap found an incomplete Player or Enemy MVC binding.",
                this);
            application.RuntimeGate.Close();
            enabled = false;
            return;
        }

        enemyAI.Initialize(player.transform, player);

        PauseMenuView pauseView = gameObject.AddComponent<PauseMenuView>();
        BattleResultView resultView = gameObject.AddComponent<BattleResultView>();
        BattlePauseInputAdapter pauseInput = gameObject.AddComponent<BattlePauseInputAdapter>();
        controller = new BattleGameFlowController(
            new PlayerBattleActorAdapter(player),
            new EnemyBattleActorAdapter(enemy, enemyAI),
            pauseView,
            resultView,
            pauseInput,
            application.SaveService,
            new BattleFlowServices(
                application.SceneService,
                application.TimeService,
                application.CursorService,
                application.ApplicationService,
                application.RuntimeGate,
                new PhysicsBattleRestoreFinalizer()),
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
