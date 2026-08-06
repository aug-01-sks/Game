---
title: Unity 严格 MVC 的运行时场景流与战斗恢复
date: 2026-08-06
category: architecture-patterns
module: unity-game-flow
problem_type: architecture_pattern
component: runtime
severity: medium
tags:
  - unity-2022-3
  - strict-mvc
  - scene-lifecycle
  - atomic-restore
---

# Unity 严格 MVC 的运行时场景流与战斗恢复

## 问题

Unity 场景实体依赖 `MonoBehaviour`、输入、物理、Animator 和 NavMesh，而业务规则需要可独立测试。如果 Controller 同时承担帧回调、组件访问、切场景和存档，MVC 目录只是外形，无法形成真实依赖边界。

## 结构

运行时由 Unity 边界发起，业务决策仍由纯 Controller 完成：

```text
Unity callback / UI event
        ↓
View or Adapter -- semantic data --> pure Controller --> Model
        ↑                                  |
        └──────── output port ─────────────┘

ApplicationBootstrap
  ├─ GameSessionModel（跨场景）
  ├─ shared Services
  └─ MainSceneBootstrap / BattleSceneBootstrap（逐场景创建与释放）
```

输入属于 Adapter：`Update` 采样旧 Input Manager，`FixedUpdate` 执行物理。动画与 UI 属于 View。Controller 只接收移动、攻击、暂停、继续等语义输入，并调用端口，不引用 Unity API。

## 场景流

1. `ApplicationBootstrap` 在 `BeforeSceneLoad` 确保唯一 owner，持有 session 与共享服务并跨场景保留。
2. `MainSceneBootstrap` 创建 `MainMenuView` 和纯 `MainMenuController`。Start/Continue 先更新 session，再通过 Scene port 进入 `BattleScene`。
3. `BattleSceneBootstrap` 找到场景中的 Player/Enemy 组合宿主，创建暂停、结果 View 与 Battle Controller；场景卸载时统一退订并 Dispose。
4. Pause/Result 先关闭 runtime gate，再调整时间与光标。终局只接受第一次死亡事实；败方 Animator 先切到 unscaled time，再冻结世界。
5. Retry/Main/Exit 离场前恢复时间；Main 路径立即切回菜单光标，Retry 由新 Battle 初始化恢复游戏光标，Exit 直接退出进程。

## 原子 Continue

Continue 不是“边读边赋值”，而是严格的 Prepare → Commit → Enable：

1. Infrastructure 先验证完整 v1 JSON、场景 ID、有限位置、可归一化旋转与双方生命上限。
2. runtime gate 保持关闭；Player 预检 Rigidbody，Enemy 预检 NavMesh sample/warp，Prepare 阶段不得改变实体。
3. 只有双方 Prepare 都成功才依次 Commit；之后执行 `Physics.SyncTransforms`。
4. 全部成功后才开启输入与 AI。任一步失败都丢弃 Continue 请求并重载当前战斗为 NewGame，避免半恢复。

## 关闭 Domain Reload

静态注册必须“先退订再订阅”。`SubsystemRegistration` 清除 `ApplicationBootstrap` 静态 owner，并重置仍存活 session；下一次 Play 重新建立唯一 application root。Scene Bootstrap 仍需在每次 `sceneLoaded` 时检查已有实例，防止重复 UI、Controller 和事件订阅。

## 序列化迁移原则

场景绑定靠脚本 `.meta` GUID，不靠目录名。移动 `PlayerController`、`Enemy` 等序列化宿主时必须同时移动 `.cs + .meta`，保留类名、字段名、Inspector 值和第三方 Prefab overrides。类型重命名与 namespace 美化应另开批次，并要求 Unity 重导入后确认无 Missing Script。

## 验证清单

- 八个 runtime asmdef 符合单向依赖图，Contracts/Models/Controllers 无 Unity API。
- `Main` 在 Build Settings 第一位，`BattleScene` 第二位；两场景无空脚本引用。
- Main → Battle → Pause/Resume → Victory/Defeat → Retry/Main 可重复运行，无重复 UI/订阅。
- 有效 v1 存档完整恢复；损坏、越界或 NavMesh 无效时进入 NewGame，不发生半恢复。
- Domain Reload 开启与关闭各跑一次完整流程。
- Windows Standalone 从 Main 启动，Exit 真实退出。

静态编译和 YAML/GUID 检查不能替代 Unity 重导入、PlayMode 与 Standalone smoke；环境阻止的门必须明确记录为未验证。
