using Rpg.Contracts;
using Rpg.Models;
using Rpg.Services;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// BattleScene 的组合入口。仅在这里搜索场景对象，其余 Controller 使用注入的引用。
/// </summary>
public sealed class BattleSceneBootstrap : MonoBehaviour
{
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
        PlayerHealth player = FindObjectOfType<PlayerHealth>();
        Enemy enemy = FindObjectOfType<Enemy>();

        if (player == null || enemy == null)
        {
            Debug.LogError("BattleSceneBootstrap 找不到 PlayerHealth 或 Enemy。", this);
            enabled = false;
            return;
        }

        EnemyStateMachine enemyAI = enemy.GetComponent<EnemyStateMachine>();
        enemyAI?.Initialize(player.transform, player);

        PauseMenuView pauseView = gameObject.AddComponent<PauseMenuView>();
        BattleResultView resultView = gameObject.AddComponent<BattleResultView>();
        BattleGameFlowController controller = gameObject.AddComponent<BattleGameFlowController>();

        controller.Initialize(
            player,
            enemy,
            pauseView,
            resultView,
            new GameSaveService(),
            new SceneService(),
            LegacyGameSession.Current);
    }
}
