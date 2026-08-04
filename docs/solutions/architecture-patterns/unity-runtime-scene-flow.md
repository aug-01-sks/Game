---
title: Unity 运行时场景流程与事件驱动战斗结算
date: 2026-08-04
category: architecture-patterns
module: unity-game-flow
problem_type: architecture_pattern
component: tooling
severity: medium
applies_when:
  - "Unity 项目需要从主菜单进入战斗场景，并支持重试或返回主菜单"
  - "场景控制器和小型 UI 需要在运行时按场景自动创建"
tags:
  - unity-2022-3
  - scene-lifecycle
  - runtime-ui
  - event-driven
  - battle-results
  - time-scale
  - platform-exit
---

# Unity 运行时场景流程与事件驱动战斗结算

## Context

这个模式解决一条完整的游戏闭环：构建从 `Main` 场景启动，主菜单进入 `BattleScene`，玩家或敌人死亡后显示结算 UI，随后可以重试或返回主菜单。退出按钮在 Unity Editor 中停止 Play，在 Windows Standalone 中退出进程。

当前实现把 `Main` 放在 Build Settings 第一位，把 `BattleScene` 放在第二位（`ProjectSettings/EditorBuildSettings.asset:7`）。`Main` 场景只保存基础相机和灯光；主菜单与结算 UI 由运行时代码创建。

## Guidance

### 用 `BeforeSceneLoad` 注册逐场景回调

`RuntimeInitializeOnLoadMethod` 标记的方法在每次进入 Play 或启动 Player 时按指定阶段执行一次，不会在每次 `SceneManager.LoadScene` 时重新执行。需要覆盖后续场景切换时，应在 `BeforeSceneLoad` 阶段订阅 `SceneManager.sceneLoaded`：

```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
private static void RegisterSceneLoadedHandler()
{
    SceneManager.sceneLoaded -= HandleSceneLoaded;
    SceneManager.sceneLoaded += HandleSceneLoaded;
}
```

先移除再添加同一个静态处理器，可以避免禁用 Domain Reload 或重复初始化时留下重复订阅。回调还应按场景名过滤，并在创建控制器前检查现有实例。对应实现位于 `Assets/Scripts/MainMenuController.cs:7` 和 `Assets/Scripts/BattleGameFlowController.cs:14`。

### 用领域事件连接死亡和结算

生命组件只负责发布死亡事实，不直接决定场景或 UI：

```csharp
public event Action Died;

private void Die()
{
    // Existing death handling...
    Died?.Invoke();
}
```

`PlayerHealth` 与 `Enemy` 分别发布 `Died`（`Assets/Scripts/PlayerHealth.cs:6`、`Assets/Scripts/Enemy.cs:9`）。`BattleGameFlowController` 在 `OnEnable` 订阅、在 `OnDisable` 退订，将玩家死亡映射为失败，将敌人死亡映射为胜利（`Assets/Scripts/BattleGameFlowController.cs:47`）。`battleEnded` 确保一次战斗只接受第一个结算结果。

### 暂停世界前切换死亡动画的时间源

`Time.timeScale = 0` 会冻结使用缩放时间的普通 Animator。显示结算时，应先将失败角色的死亡 Animator 切换为 `AnimatorUpdateMode.UnscaledTime`，再暂停世界：

```csharp
Animator deathAnimator = defeatedActor != null
    ? defeatedActor.GetComponentInChildren<Animator>()
    : null;
if (deathAnimator != null)
{
    deathAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
}

Time.timeScale = 0f;
```

顺序见 `Assets/Scripts/BattleGameFlowController.cs:124`。这样战斗逻辑停止后，死亡表现仍能继续播放。

### 每次离开结算界面前重置暂停状态

当前实现的正常游戏速度是 `1`，因此 Retry 和 Main 都先把 `Time.timeScale` 重置为 `1`，再加载目标场景（`Assets/Scripts/BattleGameFlowController.cs:83`）。主菜单的 Start 也执行相同重置，防止编辑器中的残留暂停状态影响战斗（`Assets/Scripts/MainMenuController.cs:30`）。如果项目支持慢动作或嵌套暂停，应由统一的时间管理器恢复进入结算前的基准值，而不是固定写回 `1`。

### legacy uGUI 运行时文本使用当前 Unity 版本支持的内置字体

运行时创建 legacy `UnityEngine.UI.Text` 且需要 Unity 内置字体时，应使用 Unity 2022.3 提供的资源名：

```csharp
Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
```

当前工厂缓存该字体，并创建 Overlay Canvas、CanvasScaler、EventSystem、文本和按钮（`Assets/Scripts/RuntimeUiFactory.cs:9`、`Assets/Scripts/RuntimeUiFactory.cs:124`）。不要在 Unity 2022.3 的内置 legacy 字体调用中沿用旧示例的 `Arial.ttf` 资源名。项目自带字体或 TextMeshPro 不受这条规则约束。

运行时 UI 适合原型或结构很小的界面。它减少场景依赖，但 Scene 视图和 Inspector 中看不到最终层级；布局、文案、配色或本地化需要频繁迭代时，应改用场景对象或 Prefab，只保留流程控制与事件绑定代码。

### 用编译符号隔离退出行为

```csharp
#if UNITY_EDITOR
UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_STANDALONE_WIN
Application.Quit();
#endif
```

对应实现位于 `Assets/Scripts/MainMenuController.cs:36`。新增 Android、WebGL 等目标时，应明确添加相应分支或统一的 Player 退出策略。

## Why This Matters

该模式把三个容易相互污染的生命周期分开：

- 场景加载负责创建正确的流程控制器。
- 生命组件只发布死亡事件。
- 结算控制器负责胜负、暂停、UI 和导航。

它避免三类常见回归：首次启动正常但第二次切换不再创建控制器；暂停结算后死亡动画停在第一帧；重试或返回主菜单后新场景仍继承 `Time.timeScale = 0`。

## When to Apply

- 主菜单加一个主要战斗场景，Retry 通过整场景重载完成干净重置。
- 玩家和单个关键敌人的死亡可以直接决定胜负。
- UI 较小，可以接受运行时生成和代码驱动布局。
- 同时支持 Unity Editor 与 Windows Standalone 的退出行为。

如果战斗包含多个敌人、波次、Additive Scene 或异步加载，应把单个 `Enemy.Died` 升级为战斗目标聚合器。如果多个场景共享复杂 UI，应优先使用 Prefab 或持久化 UI 根节点。

## Examples

建议按以下 smoke test 验证完整闭环：

1. 从 `Main` 启动，确认全屏菜单和按钮可操作。
2. 点击 Start，确认进入 `BattleScene` 且 `Time.timeScale == 1`。
3. 分别触发敌人和玩家死亡，确认显示 VICTORY/DEFEAT、战斗暂停且死亡动画继续播放。
4. 连续执行 Retry，确认场景干净重载且不会重复创建控制器或 UI。
5. 选择 Main，确认时间恢复且菜单重新出现。
6. 在 Editor 点击 Exit，确认停止 Play。
7. 构建 Windows Standalone，确认首场景为 `Main`，Exit 会关闭应用。

静态 C# 编译和场景结构检查可以发现类型错误、字体资源名、Build Settings 顺序和注册逻辑问题，但不能替代 PlayMode 与 Windows Player 的运行验证。本次实现的静态检查通过；由于执行环境无法连接 Unity `LicensingClient` IPC，PlayMode 与 Windows Player smoke test 仍需要在正常 Unity 环境中执行。

## Related

- 暂无相关项目学习文档。
