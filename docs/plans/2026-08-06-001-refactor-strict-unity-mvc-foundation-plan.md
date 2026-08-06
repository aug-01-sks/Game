---
title: Unity 严格 MVC 地基重构 - Plan
type: refactor
date: 2026-08-06
deepened: 2026-08-06
artifact_contract: ce-unified-plan/v1
artifact_readiness: implementation-ready
product_contract_source: ce-plan-bootstrap
execution: code
implementation_baseline: 74df2d9
---

# Unity 严格 MVC 地基重构 - Plan

## Goal Capsule

在不改变现有游戏行为的前提下，把第一方 Unity 代码迁移为可强制检查的 MVC 边界：Model 和 Controller 为纯 C#，Unity 生命周期与 API 留在 View、Adapter、Service 和 Bootstrap。迁移覆盖 Main、Player、Enemy、Battle、存档与场景组装。

执行基线为 `feat/strict-unity-mvc` 分支的提交 `74df2d9`。U1、U2 已作为前置基线落地，后续实施从 U3 开始；U1、U2 保留在本文中用于需求追踪和回归，不得重复执行或还原。实现者不得覆盖已经完成的目录搬迁、`.meta` GUID 保留和 `Assets/Scenes/BattleScene.unity` 调参。

权威顺序如下：

1. 本计划的 Product Contract 和会话已定决策。
2. 当前工作区中的行为与序列化数据。
3. `docs/solutions/architecture-patterns/unity-runtime-scene-flow.md` 记录的运行时不变量。
4. Unity 2022.3 官方 asmdef、Test Framework 和 Asset Metadata 约束。
5. 实现阶段对非行为性细节的工程判断。

遇到以下情况必须停止并报告，而不是猜测：无法确认脚本 GUID 或 Inspector 值是否已保留；需要修改第三方 Prefab；必须改变现有输入、战斗、存档或场景流程才能继续；有效 v1 存档无法无损迁移。

## Product Contract

### Summary

项目采用按架构层组织的严格 Unity MVC。顶层目录保持 `Models`、`Controllers`、`Views`、`Adapters`、`Services`、`Infrastructure`、`Bootstrap` 和共享 `Contracts`。功能名称只允许作为层内子目录，不回到 feature-first 顶层组织。

### Problem Frame

当前目录名称已有 MVC 外形，但职责仍混合。多个 Controller 继承 `MonoBehaviour`，直接读取输入、驱动物理与动画、访问 NavMesh、切场景和读写存档。`BattleSaveData` 还让 Models 依赖 `UnityEngine`。因此目录不能提供真实依赖边界，纯业务规则也难以在 EditMode 中独立验证。

### Actors

- A1. 玩家：通过菜单、输入和战斗 UI 使用现有流程，重构后不应感知行为变化。
- A2. 项目维护者：能从目录和程序集依赖判断职责，并能用自动化测试验证纯业务规则。

### Key Product Decisions

- KD1. 顶层采用架构层优先，所有真正的领域 Model 集中在 `Assets/Scripts/Models`；存档记录等持久化 DTO 不因“装数据”而冒充 Model。Governs R1, R2, R10.
- KD2. 采用 Unity 严格 MVC + Adapter：Controller 连接意图、Model 和输出端口，但不继承 `MonoBehaviour`；Unity API 由边界实现承担。Governs R2-R5.
- KD3. 本次是保持行为的地基重构，不迁移新 Input System，不改 UI 视觉，不新增玩法，不修改第三方资源。Governs R6-R16.

### Requirements

#### Architecture and ownership

- R1. 第一方运行时代码必须按架构层放置，Models 保持统一顶层目录，功能分组只出现在各层内部。
- R2. Models 必须是纯 C# 状态、规则和值对象，不引用 `UnityEngine` 或继承 Unity 类型。
- R3. Controllers 必须是纯 C# 用例协调者，不读取 Unity 输入，不拥有 Unity 生命周期，不操作组件或静态 Unity API。
- R4. Views 负责呈现和场景实体表现，Adapters 负责输入、物理、碰撞、NavMesh 与帧回调，Services/Infrastructure 负责场景、时间、光标、退出、存档和运行时设施。
- R5. Application Bootstrap 必须持有跨场景会话与共享服务；Main/Battle Scene Bootstrap 只持有各自场景对象，并负责构造、启用、退订与销毁。

#### Preserved player and enemy behavior

- R6. 玩家移动必须保留当前旧 Input Manager 轴、归一化、加减速、转向、接地和跳跃队列语义，输入在 `Update` 采样，物理在 `FixedUpdate` 执行。
- R7. 玩家攻击必须保留攻击总时长、伤害时点、有效窗口、每次挥击对同一敌人只命中一次、受击取消攻击和受击锁。
- R8. 敌人必须保留 Patrol、Chase、Attack、Return 状态和当前距离阈值、归巢、攻击延迟、攻击间隔及 Return 不立即重追的语义。
- R9. 玩家与敌人的死亡、受击、攻击和移动动画优先级必须保持现状，低优先级状态不得覆盖高优先级状态。

#### Preserved menu, battle, and persistence behavior

- R10. Main 的 Start、Continue 和 Exit 语义必须保持；Continue 请求只消费一次，无有效存档时不可用。
- R11. Pause、Resume、Save & Main、Save & Exit、Victory、Defeat、Retry 和 Result/Main 必须保持当前时间尺度、光标和导航顺序。
- R12. 终局必须只接受第一个结果；死亡 Animator 必须先切换到 unscaled time，再冻结 `Time.timeScale`。
- R13. v1 `battle-save.json` 的嵌套字段形状与语义必须兼容；保存不得破坏上一份有效文件，恢复必须先验证完整数据，再原子恢复双方角色，任何失败都进入全新战斗，不允许半恢复。

#### Migration safety and verification

- R14. 所有保留或移动的序列化组件及活动场景绑定必须保留原 `.meta` GUID、Inspector 参数、Scene override 和第三方 Prefab 边界；只有在场景改绑并通过全项目零引用审计后，才可删除已被取代兼容桥的 `.cs` 与 `.meta`。
- R15. asmdef 必须形成无循环单向依赖，并用 `No Engine References` 强制 Contracts、Models 和 Controllers 的纯 C# 边界。
- R16. 每个纯规则和 Controller 用例必须有 EditMode 测试；真实场景、帧、MonoBehaviour 生命周期和序列化连接只用最小 PlayMode 与人工 smoke 验证。

### Key Flows

- F1. Main 启动：Bootstrap 组装菜单；View 发 Start 或 Continue 意图；Controller 更新会话并经场景端口进入 Battle。
- F2. Battle 更新：Unity Adapter 采样输入、物理和传感快照；Controller 编排 Model；View/Adapter 执行呈现、运动和碰撞输出。
- F3. Continue 恢复：验证完整存档；关闭运行时 Tick；恢复 Rigidbody、NavMesh、生命与 View；同步物理；最后启用输入和 AI。
- F4. Pause 与终局：Controller 经时间、光标和 View 端口切换状态；首个死亡事实决定结果；Retry/Main 离场前恢复时间。
- F5. 场景生命周期：Application Bootstrap 跨场景保留同一会话；Scene Bootstrap 每次只创建一套场景对象并在卸载时幂等销毁；关闭 Domain Reload 时静态注册与会话状态不会泄漏。

### Acceptance Examples

- AE1. Covers R1-R5, R15. Given 编译第一方程序集，When 检查依赖，Then Contracts、Models、Controllers 均无 UnityEngine 引用，且 View/Adapter 通过端口而非具体 Controller 交互。
- AE2. Covers R5, R10-R12. Given Main 与 Battle 反复切换并 Retry，When 每个场景加载，Then 只有一个 Bootstrap、一个运行时 UI 树和一套 Controller，旧事件不会再次响应。
- AE3. Covers R5, R10. Given Main 请求 Continue 后卸载或直接从 `BattleScene` 进入 Play，When Battle 初始化，Then前者消费 Application scope 中同一请求且仅一次，后者使用 NewGame；关闭 Domain Reload 后第二次进入 Play 也没有旧会话。
- AE4. Covers R10, R13. Given 存档缺失、损坏、版本不支持、场景名错误或角色数据非法，When Continue 初始化 Battle，Then 整份恢复被拒绝并安全开始 NewGame。
- AE5. Covers R11, R13. Given Pause 中保存失败，When 玩家选择 Save & Main 或 Save & Exit，Then 仍停留 Pause，时间保持冻结且不切场景或退出。
- AE6. Covers R13. Given 有效 v1 存档，When Continue 执行 Prepare → Commit → Enable，Then所有结构与 Unity 前置条件先无副作用预检；输入与 AI 只在姿态、速度、NavMesh home/path、生命、View 和 `Physics.SyncTransforms` 全部完成后启用。
- AE7. Covers R7. Given一次攻击产生多个 Collider 重入，When伤害窗口打开，Then同一敌人只受一次伤；玩家受击或死亡后窗口立即关闭且不会恢复旧伤害。
- AE8. Covers R6-R7. Given Pause、受击或死亡，When玩家输入移动、跳跃或攻击，Then不积压新意图；Resume 只从暂停点继续有效计时。
- AE9. Covers R8. Given距离位于每个状态阈值边界，When敌人 Tick，Then按现有 Patrol → Chase → Attack → Chase/Return → Patrol 语义转换，Return 期间不直接重追。
- AE10. Covers R8-R9. Given敌人攻击等待中发生受击、死亡、离开范围或导航失败，When延迟到达，Then旧攻击不造成伤害，AI 与 NavMesh 进入安全状态。
- AE11. Covers R11-R12. Given玩家和敌人在同一帧发出死亡，When Battle Controller 处理，Then只接受第一个终局、只显示一个 Result、只删除一次存档。
- AE12. Covers R9, R12. Given Victory 或 Defeat，When冻结时间，Then败方死亡动画继续以 unscaled time 播放，游戏输入和 AI 均停止。
- AE13. Covers R14. Given Unity 重新导入迁移后的 `BattleScene`，When检查 Hierarchy 与 Inspector，Then无 Missing Script；所有活动绑定的原 GUID、引用、`attackDuration: 0.8` 等用户值和第三方 Prefab 保持不变；已删除 GUID 均通过全项目零引用审计。
- AE14. Covers R16. Given批处理测试进程返回，When判断结果，Then必须解析 NUnit XML 和 Unity 日志；不能只依赖进程退出码。

### Success Criteria

- `Assets/Scripts/Models`、`Assets/Scripts/Controllers` 和 `Assets/Scripts/Contracts` 不含 Unity API 或 `MonoBehaviour`。
- Player、Enemy、Main、Battle、存档恢复和场景生命周期的测试矩阵通过。
- `Main.unity` 与 `BattleScene.unity` 无 Missing Script 或丢失引用，现有 Inspector 参数不漂移。
- 有效 v1 存档可继续加载；无效存档不会导致半恢复。
- `docs/solutions/architecture-patterns/unity-runtime-scene-flow.md` 和新增架构文档反映最终路径与职责。

### Scope Boundaries

包括第一方 Player、Enemy、Menu、Battle、Save、Scene、Runtime UI 和 Bootstrap。排除新玩法、新 Input System、UI 视觉重做、Prefab 化改造、第三方 MVC/DI 框架、第三方角色 Prefab 修改和 Samples 改造。

## Planning Contract

### Key Technical Decisions

- KTD1. 顶层使用 layer-first，层内才允许 Player、Enemy、Battle 等子目录。(session-settled: user-directed — chosen over feature-first organization: Models must remain centralized by architectural layer.) Governs R1, R2, R10.
- KTD2. Controller 是纯 C# 用例对象，Unity 帧回调和能力通过 Adapter/Service 端口进入。(session-settled: user-directed — chosen over classic direct-observation MVC and full-mediator MVP: Unity APIs stay behind adapters while Controllers coordinate use cases.) Governs R2-R5.
- KTD3. 新建纯 C# `Rpg.Contracts` 作为小粒度能力端口、Scene ID 和引擎无关值类型的依赖底座。Controllers、Views、Adapters 和 Services 都可引用 Contracts，但它们不互相反向引用，也不在 Contracts 中放具体实现。Governs R3-R5, R15.
- KTD4. 目标程序集图为 Contracts 与 Models 在底层；Controllers 只引用两者；Views 与 Adapters 只引用 Contracts；Infrastructure 引用 Contracts/Models；Services 引用 Contracts/Models/Infrastructure；Bootstrap 是唯一引用全部具体程序集的顶层。Governs R4, R5, R15.
- KTD5. asmdef 渐进加入。被测代码必须在对应单元测试落地前进入可引用的自定义程序集；迁移期保持 `Auto Referenced`，只在目录已纯化后启用 `No Engine References`，并使用 GUID 形式的程序集引用。Governs R14-R16.
- KTD6. 已挂在场景中的旧 MonoBehaviour 先作为兼容 View/Adapter 保留原 `.meta` 和序列化字段，再委托新纯 Controller；场景回归通过后才删除兼容桥。Governs R14, R16.
- KTD7. 纯类立即进入明确命名空间；已序列化 MonoBehaviour 先保留原类名和绑定完成职责迁移，场景门通过后才改为 View/Adapter 名称；namespace 美化不与序列化类型改名同批执行。Governs R14.
- KTD8. `BattleSaveData` 不再作为领域 Model。Models 提供引擎无关的 battle snapshot；Infrastructure 保留与真实 v1 金样相同的嵌套 persistence record。保存使用同目录临时文件写入并替换正式文件，失败时保留上一份有效存档。Governs R2, R13.
- KTD9. `GameSessionModel` 改为 Application Bootstrap 持有的 application-scope 实例；Main/Battle Scene Bootstrap 共享它，Continue 请求仍只消费一次，运行初始化负责清除上一次 Play 的状态。Governs R5, R10, R13.
- KTD10. Unity Adapter 拥有 `Update`、`FixedUpdate` 和 Unity 协程边界。纯 Model/Controller 接收语义意图、传感快照和 delta，并用显式运行门控制 Pause、Restore、Result 和 Dispose。Governs R3, R6-R12.
- KTD11. Continue 采用 Prepare → Commit → Enable：Prepare 无副作用验证记录、角色上限、旋转、位置和 NavMesh 前置条件；Commit 在运行门关闭时应用；提交失败通过重建 scene scope/NewGame 基线恢复，不假设 Unity 副作用可反向赋值回滚。Governs R13.
- KTD12. Test Framework 1.1.33 采用独立 EditMode/PlayMode 测试程序集；批处理包装脚本负责创建结果目录、运行 Unity 并解析 XML/日志。Governs R16.
- KTD13. 迁移期先把 Controllers 下现有 MonoBehaviour 连同 `.meta` 移入 `Adapters/Compatibility`，再创建可测试的 `Rpg.Controllers`；Player 迁移期间保留双向伤害端口，使新 Player/旧 Enemy 与旧 Enemy/新 Player 都能运行。Governs R3-R5, R7-R8, R14-R16.

### High-Level Technical Design

下图定义允许的编译依赖，不规定具体接口签名。

```mermaid
flowchart BT
    Contracts[Rpg.Contracts\n纯端口和值类型]
    Models[Rpg.Models\n纯状态与规则]
    Controllers[Rpg.Controllers\n纯用例协调]
    Views[Rpg.Views\nUI 与实体呈现]
    Adapters[Rpg.Adapters\nInput Physics NavMesh Lifecycle]
    Infrastructure[Rpg.Infrastructure\n持久化记录与运行设施]
    Services[Rpg.Services\nScene Time Cursor App Save]
    Bootstrap[Rpg.Bootstrap\nApplication + Scene Roots]

    Controllers --> Contracts
    Controllers --> Models
    Views --> Contracts
    Adapters --> Contracts
    Infrastructure --> Contracts
    Infrastructure --> Models
    Services --> Contracts
    Services --> Models
    Services --> Infrastructure
    Bootstrap --> Controllers
    Bootstrap --> Views
    Bootstrap --> Adapters
    Bootstrap --> Services
    Bootstrap --> Models
```

运行时由 Unity 边界发起 Tick，但用例所有权仍在纯 Controller。

```mermaid
sequenceDiagram
    participant U as Unity Input/Physics/UI
    participant A as View or Adapter
    participant C as Pure Controller
    participant M as Pure Model
    participant P as Output Port
    participant B as Bootstrap

    U->>A: raw event / frame callback
    A->>C: semantic intent + snapshot + delta
    C->>M: apply rule or query state
    M-->>C: state/event result
    C->>P: render, move, navigate, save, or scene intent
    P-->>A: Unity-side effect
    B-->>C: application/scene create, enable, disable, dispose
```

Continue 恢复必须在运行门关闭时完成。

```mermaid
flowchart LR
    Read[读取真实 v1 形状] --> Prepare{结构与 Unity 前置条件通过?}
    Prepare -- 否 --> NewGame[重建 scene scope 为 NewGame]
    Prepare -- 是 --> Gate[关闭 Input AI Combat Tick]
    Gate --> Player[Commit Player pose velocity health]
    Player --> Enemy[清 path Warp 恢复 home health]
    Enemy --> Render[刷新 View]
    Render --> Sync[Physics.SyncTransforms]
    Sync --> Enable[Enable 运行门]
    Player -. 任一步失败 .-> NewGame
    Enemy -. 任一步失败 .-> NewGame
```

### Implementation Constraints

- 使用 Unity `2022.3.55f1`、AI Navigation `1.1.7`、旧 Input Manager 和 Test Framework `1.1.33`。
- asmdef 作用于所在目录整棵子树，且自定义程序集不能循环引用；不得在现有混合 Controllers 根目录上先行添加 no-engine asmdef。
- 测试程序集不能引用 `Assembly-CSharp`。U2 中必须在对应测试编译前建立 Models/Infrastructure/Services 可引用程序集；U3 先迁走 Controllers 中旧 MonoBehaviour，再建立 Controllers 程序集。
- `No Engine References` 同时移除 UnityEngine 与 UnityEditor；Editor-only 测试能力只能存在于测试程序集。
- `Override References` 不用于项目内层依赖；项目内引用使用 Assembly Definition References。
- 文件系统移动必须同时移动同名 `.meta`。先验证 GUID 与场景，再处理类职责；不要在一批中同时移动、改类名、改 namespace 和改行为。
- 当前场景组件是第三方角色 Prefab 的 Scene override，只修改 `Assets/Scenes/BattleScene.unity`，不修改 `Assets/RPG Tiny Hero Duo/Prefab`。
- `RuntimeUiFactory` 是 presentation detail，必须在 U3 移入 `Views/UI`，避免 Views 反向引用 Infrastructure。
- `GameSceneNames` 必须在 U1 转为 Contracts 中的引擎无关 Scene ID，避免 Services/Bootstrap 反向引用默认程序集。
- 运行时 UI 继续使用 `LegacyRuntime.ttf`；本次不迁移为 Prefab。
- Unity Editor 正打开同一项目时，批处理测试可能因项目锁失败；实现者需关闭 Editor 或使用隔离工作区。

### Sequencing

当前基线已经建立 Contracts、Scene ID、纯 Model、可引用的持久化程序集和测试入口。实施从 U3 开始：建立 Application scope，把旧 MonoBehaviour 一次性移到兼容目录，再让纯 Main/Battle Controller 经端口运行。Player 迁移先通过新旧双向战斗门，再迁移 Enemy。最后完成 Prepare → Commit → Enable 恢复、场景组装、剩余 asmdef 和序列化验收。每个阶段都必须保持项目可编译。

### Risks and Mitigations

- 当前代码基线是提交 `74df2d9`；`.codex/` 是未跟踪的会话可视化资产，不属于实施输入。开始每个单元前检查 `git status --short`，只修改该单元文件，不恢复旧路径，也不覆盖用户后来产生的改动。
- `.meta` 丢失会令 Scene 组件失联。所有移动都携带 `.meta`，并在 Unity 重新导入后运行 Scene serialization gate。
- U3-U7 每个单元开始前记录当前提交、受影响文件清单与哈希，并以独立提交作为可恢复检查点；回滚只恢复该单元列出的脚本、`.meta`、asmdef 和场景文件，禁止 broad reset，恢复后重复编译、GUID 审计、Scene serialization gate 和 Unity 重导入检查。
- 自己生成再读取的存档测试可能掩盖格式漂移。使用迁移前手写 v1 金样验证旧 JSON → snapshot 和 snapshot → 原嵌套字段形状。
- 直接写正式存档可能先截断旧文件。临时文件写入或替换失败时保持旧文件不变并清理临时文件。
- 纯层和 Unity 层可能因端口放错位置形成循环。所有共享输入/输出端口放在 Contracts，具体实现不进入 Contracts。
- Continue 可能在恢复前推进一帧或在 Commit 中途失败。Bootstrap 默认关闭运行门，Prepare 不产生副作用；Commit 失败时重建 scene scope，只有完整恢复或 NewGame 初始化完成后才启用。
- NavMesh 位置或存档数值可能非法。验证 NaN、Infinity、Quaternion、生命范围和 NavMesh 可恢复性；任何失败整包拒绝。
- 许可证或 `LicensingClient` 可能阻止自动 PlayMode。必须保留 XML/日志，并在交付中明确未运行的门；静态编译不能冒充 PlayMode 通过。

## Implementation Units

### U1. 建立边界合同、测试入口和迁移基线

**Goal:** 在不改变运行行为的情况下，建立后续迁移可依赖的纯端口层、测试程序集和序列化保护清单。

**Requirements:** R1, R4, R14-R16; AE1, AE13, AE14.

**Dependencies:** None.

**Files:**

- Add `Assets/Scripts/Contracts/Rpg.Contracts.asmdef` and engine-neutral port/value-type files under `Assets/Scripts/Contracts`.
- Move the meaning of `Assets/Scripts/Core/GameSceneNames.cs` into an engine-neutral Scene ID contract, then remove the default-assembly dependency.
- Add `Assets/Tests/EditMode/Rpg.Tests.EditMode.asmdef` and `Assets/Tests/PlayMode/Rpg.Tests.PlayMode.asmdef`.
- Add `Assets/Tests/EditMode/Architecture/AssemblyBoundaryTests.cs` and `Assets/Tests/EditMode/Architecture/SceneSerializationTests.cs`.
- Add `Tools/Invoke-UnityTests.ps1`.
- Add `docs/architecture/unity-mvc-boundaries.md` with the allowed dependency graph, current component GUID/Inspector baseline, and ownership rules.
- Add `docs/architecture/unity-mvc-migration-baseline.md` with current Scene component fileID, MonoScript GUID, serialized fields, Prefab overrides, removed Run/Jump components, and `attackDuration: 0.8`.
- Inspect but do not normalize `Assets/Scenes/BattleScene.unity` and the moved script `.meta` files.

**Approach:** Contracts 只包含引擎无关的输入意图、输出端口、运行门和数据快照，不放具体实现。测试 asmdef 使用 Test Assemblies，EditMode 限 Editor，PlayMode 引用运行时程序集。测试包装脚本把 Editor 路径作为参数或任务专用环境变量，解析 NUnit XML 与日志。

**Test Scenarios:**

- Architecture test 读取 asmdef 并拒绝层循环、错误反向引用和纯层 Engine References。
- Scene serialization test 记录并检查当前一方 MonoScript GUID、Build Settings 场景顺序和关键 Inspector 值，且不得重新引入当前已删除的 Run/Jump 组件。
- Test wrapper 在 Editor 路径缺失、项目锁、XML 缺失或测试失败时返回明确失败。

**Verification:** Contracts 单独编译；测试程序集被 Test Runner 发现；基线测试在任何职责迁移前通过。

### U2. 纯化 Models、会话和 v1 存档表示

**Goal:** 让 Models 可开启 `No Engine References`，并建立原子、兼容的存档边界。

**Requirements:** R2, R10, R13, R15-R16; AE3, AE4, AE6.

**Dependencies:** U1.

**Files:**

- Update `Assets/Scripts/Models/HealthModel.cs` and `Assets/Scripts/Models/GameSessionModel.cs` without changing their preserved behavior.
- Replace `Assets/Scripts/Models/BattleSaveData.cs` with engine-neutral battle/actor/pose snapshot Models.
- Add `Assets/Scripts/Models/Rpg.Models.asmdef` with `No Engine References`.
- Add `Assets/Scripts/Infrastructure/Rpg.Infrastructure.asmdef`, `Assets/Scripts/Services/Rpg.Services.asmdef`, and v1 persistence records/mapping under `Assets/Scripts/Infrastructure/Persistence` before tests reference them.
- Update `Assets/Scripts/Services/GameSaveService.cs` to validate and map records atomically.
- Add a handwritten pre-migration fixture at `Assets/Tests/Fixtures/v1-battle-save.json`.
- Add `Assets/Tests/EditMode/Models/HealthModelTests.cs`, `GameSessionModelTests.cs`, and `BattleSnapshotTests.cs`.
- Add `Assets/Tests/EditMode/Infrastructure/SaveCompatibilityTests.cs`.

**Approach:** 保留 v1 JSON 的 `version`、`sceneName`、player/enemy position `{x,y,z}`、rotation `{x,y,z,w}` 和 health 嵌套形状。Persistence record 使用纯数值字段；Model snapshot 不引用 Unity 类型。保存先写同目录临时文件，写入成功后替换正式文件；任何失败都保留上一份有效存档并清理临时文件。会话改为 application-scope 实例，兼容桥暂时让旧 Mono Controller 可继续编译。

**Test Scenarios:**

- Health 覆盖非正伤害、clamp、Changed/Died 顺序、重复死亡和 Restore。
- Session 覆盖默认 NewGame、Continue 单次消费和运行初始化重置。
- 手写旧格式 fixture 验证旧 JSON → snapshot，并验证 snapshot → JSON 仍保留原嵌套字段，而不是只做新格式自循环 round-trip。
- 截断 JSON、错版本、错场景、缺 actor、非法浮点、无效旋转和越界生命全部整包拒绝。
- 注入临时写入失败和正式替换失败时，旧正式文件仍可加载，且不残留可被误认的临时存档。

**Verification:** Models asmdef 开启 no-engine 后编译；EditMode tests 通过；现有有效 v1 fixture 可读取并映射回等价 snapshot。

### U3. 纯化 Main/Battle 用例与平台 Service 端口

**Goal:** 先把菜单与战斗流程从 Unity API 中拆出，并通过兼容端口继续驱动现有 Player/Enemy 组件。

**Requirements:** R3-R5, R10-R12, R14, R16; F1, F4; AE2-AE5, AE11-AE13.

**Dependencies:** U1, U2.

**Files:**

- Refactor `Assets/Scripts/Controllers/Menu/MainMenuController.cs` and `Assets/Scripts/Controllers/Battle/BattleGameFlowController.cs` into pure C# Controllers.
- Before adding `Assets/Scripts/Controllers/Rpg.Controllers.asmdef`, perform the only compatibility move in the migration: move `PlayerController.cs`, `PlayerAttackDamage.cs`, and `PlayerHealth.cs` with their existing `.meta` files into `Assets/Scripts/Adapters/Compatibility/Player`; move `Enemy.cs` and `EnemyStateMachine.cs` with their existing `.meta` files into `Assets/Scripts/Adapters/Compatibility/Enemy`. Do not rename their serialized classes in this unit.
- Add or update engine-neutral Main, Battle, platform, actor-event and actor-snapshot port interfaces under `Assets/Scripts/Contracts`; record for each port whether the Controller calls it or subscribes to it, its failure result, subscription owner and disposal owner.
- Add `Assets/Scripts/Bootstrap/ApplicationBootstrap.cs` to own the application-scope session and shared services across scene loads.
- Update `Assets/Scripts/Bootstrap/MainSceneBootstrap.cs` and `BattleSceneBootstrap.cs` in U3 so they construct pure Controllers with `new`, connect Views and compatibility actor adapters through Contracts, and dispose subscriptions idempotently. U6 completes their final Player/Enemy and restore wiring rather than fixing U3 compilation for the first time.
- Update `Assets/Scripts/Views/UI/MainMenuView.cs`, `PauseMenuView.cs`, and `BattleResultView.cs` to implement Contracts and keep semantic events.
- Update `Assets/Scripts/Services/SceneService.cs` and add Time, Cursor, Application and runtime-gate service adapters under `Assets/Scripts/Services`.
- Add `Assets/Scripts/Adapters/Battle/BattlePauseInputAdapter.cs`; it owns the `Update` polling of Escape and emits one semantic TogglePause intent per key-down instead of letting the pure Controller poll input.
- Add temporary actor compatibility Adapters/Bridges under `Assets/Scripts/Adapters/Compatibility`; they implement actor ports declared in Contracts, while the interfaces themselves remain in Contracts.
- Move `Assets/Scripts/Infrastructure/RuntimeUiFactory.cs` and its `.meta` into `Assets/Scripts/Views/UI/RuntimeUiFactory.cs` as a presentation detail.
- Update `Assets/Tests/EditMode/Rpg.Tests.EditMode.asmdef` to reference `Rpg.Controllers` by asmdef GUID before adding Controller tests.
- Add `Assets/Tests/EditMode/Controllers/MainMenuControllerTests.cs` and `BattleGameFlowControllerTests.cs`.

**Approach:** Application Bootstrap 跨 Main/Battle 保留同一 session；Scene Bootstrap 不拥有它。使用 `SubsystemRegistration` 清除上一次 Play 的静态 owner 引用，使用 `BeforeSceneLoad` 确保唯一的 `DontDestroyOnLoad` Application root；重复创建时保留既有 owner 并销毁新实例。该协议必须同时支持 Main 首场景与直接从 BattleScene Play，后者默认 NewGame。Main/Battle Controller 只接收语义事件并调用端口。所有 `Time`、`Cursor`、`Application`、`SceneManager`、存档 IO、Animator 和 actor pose 操作移出 Controller。迁走旧 MonoBehaviour 后立即建立 Controllers asmdef，让 U3 测试直接引用被测程序集。兼容移动前后都运行序列化基线检查；Unity 重导入后检查 BattleScene 无 Missing Script、原 GUID、字段和第三方 Prefab override 不变，再继续纯化 Controller。

**Test Scenarios:**

- Start 即使删除旧存档失败也明确产生 NewGame；Continue 有效、失效和一次性消费行为保持。
- Main 请求 Continue 后卸载场景，Battle 从同一 Application scope 消费一次；直接进入 Battle 使用 NewGame。
- Pause/Resume 的时间、光标和运行门调用顺序正确；保存失败不离开 Pause。
- 菜单 Exit、成功 Save & Main 和成功 Save & Exit 的 fake-port 测试锁定保存、时间、光标、导航或退出的调用顺序，且每项只执行一次。
- 同帧双死亡只接受首个结果；Result、存档删除和导航各执行一次。
- Retry/Main 离场前恢复时间；Dispose 后 View/Model 事件不再触发动作。
- Escape 首次按下只发一个 TogglePause 意图，再次按下恢复；终局后 Escape 被忽略，Controller 本身不读取 Unity 输入。
- 五个兼容脚本移动前后，`SceneSerializationTests` 均通过；Unity 重导入后 BattleScene 的十个一方脚本绑定、Inspector 值和第三方 Prefab override 与迁移基线一致。

**Verification:** Controllers 不引用 UnityEngine；用 fake ports 的 EditMode tests 全部通过；现有 UI View 仍只发语义事件；Scene serialization gate 与 Unity 重导入检查通过。

### U4. 迁移 Player 为纯规则、纯 Controller 和 Unity 边界

**Goal:** 将 Player 的移动、攻击、生命规则与 Input/Rigidbody/Collider/Animator/UI 分离，同时保留 Scene 绑定。

**Requirements:** R2-R7, R9, R14, R16; F2; AE7-AE8, AE13.

**Dependencies:** U1-U3.

**Files:**

- Add pure Player Models under `Assets/Scripts/Models/Player`.
- Add the pure Player Controller as a new file under `Assets/Scripts/Controllers/Player`; refactor the serialized legacy scripts already moved by U3 under `Assets/Scripts/Adapters/Compatibility/Player` to delegate to it. Do not move or replace their preserved `.meta` files again.
- Refactor the compatibility `PlayerAttackDamage.cs` and `PlayerHealth.cs` in place while preserving their original class names, `.meta` GUIDs and Inspector values until final scene rebind.
- Add Player input, motor, combat and lifecycle adapters under `Assets/Scripts/Adapters/Player`.
- Refactor `Assets/Scripts/Views/Animation/CharacterAnimationController.cs`, `Views/UI/HealthBar.cs`, and `Views/World/WeaponHitBoxDamage.cs` behind presentation/hit ports without concrete Enemy references.
- Add `Assets/Tests/EditMode/Controllers/PlayerMovementControllerTests.cs` and `PlayerCombatControllerTests.cs`.
- Add `Assets/Tests/PlayMode/CombatAdaptersPlayModeTests.cs` for the smallest real Collider/Rigidbody boundary cases.

**Approach:** Adapter 在 Update 采样最新输入，在 FixedUpdate 执行纯 Controller 产生的运动意图。攻击窗口和受击锁由纯时间推进状态管理；HitBox 只报告语义命中并按一次挥击去重。View 只呈现动画与血条。迁移期间保留场景组件 GUID，待新组合稳定后移除多余兼容逻辑。伤害配置以迁移基线中 `WeaponHitBoxDamage.damage: 20` 为现行真值；迁移到新的攻击配置时必须显式携带该值并增加断言，不能采用源码中新字段的默认值，也不能把旧字段当作孤立字段直接删除。

**Test Scenarios:**

- 移动输入归一化、加减速、转向和单次跳跃排队保持当前参数。
- 攻击窗口精确覆盖 damageTime 到 damageTime + damageActiveTime；多 Collider 重入只命中一次。
- 受击和死亡取消攻击并立即关闭 HitBox；Pause 冻结攻击与 hit recovery。
- 动画优先级 Death > Hit > Attack > Jump > Locomotion。
- PlayMode 验证 Update/FixedUpdate 交接、Rigidbody 冲量和真实 Collider 命中。
- 兼容门分别验证新 Player 攻击旧 Enemy、旧 Enemy 攻击新 Player；两向都通过后才允许进入 U5。

**Verification:** Player Controller/Models 无 Unity 引用；Scene serialization gate 无 GUID/字段漂移；Player EditMode 和最小 PlayMode tests 通过。

### U5. 迁移 Enemy 为纯 AI、纯 Controller 和 NavMesh 边界

**Goal:** 将 Enemy 状态、攻击和生命规则与 NavMesh、Transform、Animator、Collider/Rigidbody、HealthBar 分离。

**Requirements:** R2-R5, R8-R9, R14, R16; F2; AE9-AE10, AE13.

**Dependencies:** U1-U4.

**Files:**

- Add pure Enemy AI/health Models under `Assets/Scripts/Models/Enemy`.
- Add pure `Assets/Scripts/Controllers/Enemy/EnemyController.cs`.
- Refactor U3 已迁入 `Assets/Scripts/Adapters/Compatibility/Enemy` 的 `Enemy.cs` 与 `EnemyStateMachine.cs` in place，并让它们委托新纯 Controller；不得再次移动或替换其 `.meta` 文件。
- Add navigation, sensing, attack and lifecycle adapters under `Assets/Scripts/Adapters/Enemy`.
- Refactor `Assets/Scripts/Views/Animation/EnemyAnimationController.cs` and `Views/World/EnemyBarItem.cs` as presentation-only Views.
- Add `Assets/Tests/EditMode/Models/EnemyAiModelTests.cs` and `Assets/Tests/EditMode/Controllers/EnemyControllerTests.cs`.
- Extend PlayMode coverage for NavMesh initialization and death cleanup.

**Approach:** Adapter 把距离、home、目标状态和导航结果作为引擎无关 snapshot 传入。Model/Controller 决定状态和期望动作，NavMesh Adapter 执行 path、Warp 与 destination。Agent 未上 NavMesh、采样失败或 Warp 失败时返回明确失败，不调用非法 NavMesh API。

**Test Scenarios:**

- 四态完整转移、所有距离边界、Return 不重追和 home 更新语义保持。
- Attack delay、range recheck、cooldown、Pause、受击/死亡取消均可由纯时间测试。
- 死亡事件单次，AI/path/攻击停止，碰撞、重力、动画与 HealthBar 输出保持现状。
- NavMesh 无效、采样失败和 Warp 失败不会抛异常或造成旧攻击落地。

**Verification:** Enemy Model/Controller 无 Unity 引用；AI EditMode tests 通过；BattleScene 中 Enemy 组件、参数与第三方 Prefab override 保持有效。

### U6. 完成原子恢复、Bootstrap 组装和场景生命周期

**Goal:** 用最终 Player/Enemy 端口替换兼容桥，并让 Bootstrap 安全拥有整套对象生命周期。

**Requirements:** R4-R5, R10-R14, R16; F3-F5; AE2-AE6, AE11-AE13.

**Dependencies:** U2-U5.

**Files:**

- Refactor `Assets/Scripts/Bootstrap/MainSceneBootstrap.cs` and `BattleSceneBootstrap.cs` as composition roots.
- Complete `Assets/Scripts/Services/GameSaveService.cs`, `SceneService.cs`, runtime gate, time, cursor and application implementations.
- Update the relocated `Assets/Scripts/Views/UI/RuntimeUiFactory.cs` only as needed to keep current runtime UI behavior and `LegacyRuntime.ttf`.
- Update `Assets/Scenes/Main.unity` and `Assets/Scenes/BattleScene.unity` only for required first-party bindings.
- Add `Assets/Tests/PlayMode/SceneBootstrapPlayModeTests.cs`, `BattleRestorePlayModeTests.cs`, and `BattleLifecyclePlayModeTests.cs`.

**Approach:** Application Bootstrap 持有跨场景 session；Scene Bootstrap 在启用 Input/AI 前完成 NewGame 或 Continue 初始化。Continue 的 Prepare 先验证 snapshot、角色 Max、有限旋转、位置和所有 NavMesh 前置条件且不改状态；Commit 再清 Player velocity、清 Enemy path、Warp、重建 home、恢复生命/View并同步物理。任一步失败重建 scene scope 为 NewGame，最后才 Enable 运行门。Scene Bootstrap 记录所有订阅和可销毁对象，OnDestroy 路径幂等退订；运行初始化先退订再订阅 sceneLoaded，并清除上一次 Play 的 application state。

**Test Scenarios:**

- Main/Battle 直接加载、反复重载、Retry/Main 后只有一个 Bootstrap、Canvas/EventSystem 和订阅集合。
- 关闭 Domain Reload 连续进入 Play 时不会重复 sceneLoaded 或保留旧会话。
- v1 Continue 恢复 pose、velocity、health、NavMesh home/path，恢复前没有输入、AI 或攻击 Tick。
- 对 Player、Enemy、NavMesh、View 和 Physics 的每个 Commit 步骤注入失败，断言运行门保持关闭，随后重建的 NewGame 无旧 pose、health、path 或订阅残留。
- 依赖缺失时只报告一次明确错误，禁用半初始化对象和运行门。
- Pause/Resume、Victory/Defeat、Retry/Main 的 time、cursor、UI 和死亡动画顺序保持。
- 真实 UI 状态断言覆盖：Main 首帧 Continue 是否可用与完整存档验证一致；Battle 首帧 Pause/Result 均隐藏；Pause 时仅 Pause 显示；Resume 后两者均隐藏；终局时 Pause 隐藏且只显示一个标题正确的 Result；Retry/Main 后无旧面板残留。
- PlayMode 覆盖成功 Save & Main 闭环；Standalone 继续验证真实 Save & Exit 与菜单 Exit。

**Verification:** PlayMode tests 通过；无重复 UI/订阅；无 Missing Script；Main → Battle → Pause/Continue/Result → Retry/Main 闭环可重复运行。

### U7. 收紧程序集、清理兼容桥并完成回归文档

**Goal:** 在行为已由测试保护后，落实最终单向依赖并移除迁移遗留。

**Requirements:** R1-R16; AE1-AE14.

**Dependencies:** U1-U6.

**Files:**

- Add/finalize asmdefs under `Assets/Scripts/Controllers`, `Views`, `Adapters`, `Infrastructure`, `Services`, and `Bootstrap`.
- Remove only superseded compatibility code under `Assets/Scripts/Adapters/Compatibility` after Scene bindings point to final components.
- After ApplicationBootstrap and both Scene Bootstraps no longer reference it, remove `LegacyGameSession` and its static accessor/reset bridge; keep only the ApplicationBootstrap startup hooks required by the ownership protocol. Require a full-project zero-reference audit plus Domain Reload disabled regression before deletion.
- Update all architecture and behavior tests under `Assets/Tests`.
- Update `docs/solutions/architecture-patterns/unity-runtime-scene-flow.md` and finalize `docs/architecture/unity-mvc-boundaries.md`.
- Verify `ProjectSettings/EditorBuildSettings.asset`, `Assets/Scenes/Main.unity`, and `Assets/Scenes/BattleScene.unity`.

**Approach:** U7 只收紧尚未建立的 Views、Adapters 和 Bootstrap 等程序集；Models、Infrastructure、Services、Controllers 已在前序单元建立。每加一个 asmdef 就立即编译，禁止自定义程序集反向依赖 Assembly-CSharp。兼容桥删除前先切换场景绑定、运行全项目 GUID 引用审计并通过 Unity 重导入与 PlayMode；随后把 `.cs` 与 `.meta` 作为不可分割单元删除，再重复全部门。失败时同时恢复脚本、meta 和场景绑定。最终把遗留 MonoBehaviour 改为 View/Adapter 名称，但不同时做 namespace 美化。

**Test Scenarios:**

- Assembly graph 与 KTD4 完全一致，无循环和纯层 Unity 引用。
- 最终场景使用 `EnemyView`、Player View/Adapter 和 Animation View 等职责名称；迁移 GUID 与 Inspector 值仍保持。
- EditMode、PlayMode、Scene serialization 和 v1 compatibility 全套通过。
- Domain Reload 开启/关闭各跑完整流程。
- Windows Standalone 以 Main 为首场景，退出路径真实退出。

**Verification:** 所有可运行的自动门和人工 smoke 通过；受环境阻止的门明确记录为未验证且不得宣称通过；文档路径与职责准确；没有未使用兼容桥、重复订阅、孤立序列化字段或失败尝试代码。

## Verification Contract

### Automated gates

在 Unity Editor 未占用项目且任务专用环境变量指向 2022.3.55f1 Editor 时运行：

```powershell
powershell -ExecutionPolicy Bypass -File Tools/Invoke-UnityTests.ps1 -Platform EditMode
powershell -ExecutionPolicy Bypass -File Tools/Invoke-UnityTests.ps1 -Platform PlayMode
```

包装脚本内部等价调用 Unity Test Framework 的 `-runTests -batchmode -projectPath . -testPlatform EditMode|PlayMode -testResults ...`，并把结果写到 `TestResults/`。通过条件是 NUnit XML 显示零失败且 Unity 日志无编译错误、Missing Script 或未处理异常。

运行纯层静态门：

```powershell
rg -n "using UnityEngine|UnityEngine\\.|MonoBehaviour" Assets/Scripts/Contracts Assets/Scripts/Models Assets/Scripts/Controllers
rg -n "Input\\.|Rigidbody|Animator|NavMesh|SceneManager|Time\\.|Cursor\\.|Application\\." Assets/Scripts/Controllers
```

两条命令的通过结果均为无匹配。随后检查 `git status --short`，确认没有第三方资源或 Samples 变更，也没有计划外 `.meta` 删除。

### Manual Unity gates

- Domain Reload 开启和关闭各执行 Main → Start → Battle → Pause → Resume → Victory/Defeat → Retry → Main。
- 执行 Main → Continue，核对位置、旋转、生命、Enemy home/path 和首帧运行门。
- 模拟保存失败，确认 Pause 不离场；直接从 BattleScene Play，确认无 stale Continue。
- 检查 Hierarchy/Inspector 无 Missing Script、引用和值丢失，尤其保留当前 BattleScene 用户改动。
- Windows Standalone 验证 Main 为首场景，Save & Exit 与菜单 Exit 真正退出。

若 Unity 许可证或环境阻止 PlayMode/Standalone，交付必须明确列出未运行的门和原因。不得用 `dotnet build` 或静态扫描替代它们并宣称完成。

## Definition of Done

- Product Contract 的 R1-R16 均有实现和对应验证证据。
- U1-U7 的所有可运行测试场景与 Verification 结果满足；环境阻止的门保留明确的未验证记录且不得冒充通过。
- Contracts、Models、Controllers 为纯 C# 且由 asmdef 编译边界强制。
- Bootstrap 是唯一具体组装点；所有订阅、运行门和 Controller 生命周期可重复创建与幂等销毁。
- Player、Enemy、Menu、Battle、v1 存档和场景行为与当前工作区基线一致。
- Main 与 BattleScene 无 Missing Script、字段漂移或第三方 Prefab 修改。
- EditMode、PlayMode、序列化与人工 smoke 全部通过，或存在明确且用户可见的环境验证缺口。
- 架构与运行时文档已经更新，无旧路径或职责描述。
- 所有临时兼容桥、失败尝试、死代码、孤立字段和调试资产已清理；计划文件本身不记录执行进度。

## Appendix

### Repository Evidence

- `Assets/Scripts/Models/HealthModel.cs` 是现有纯 Model 样板。
- `Assets/Scripts/Views/UI/MainMenuView.cs`、`PauseMenuView.cs`、`BattleResultView.cs` 是语义事件 View 样板。
- `Assets/Scripts/Bootstrap/MainSceneBootstrap.cs` 与 `BattleSceneBootstrap.cs` 是现有 composition root 起点。
- `Assets/Scripts/Controllers/Player`、`Controllers/Enemy` 和 `Controllers/Battle` 展示了需要拆出的 Unity API 混合职责。
- `docs/solutions/architecture-patterns/unity-runtime-scene-flow.md` 记录了场景回调、死亡事件、unscaled 动画、timeScale、字体和 smoke 流程。
- `ProjectSettings/ProjectVersion.txt` 固定 Unity `2022.3.55f1`；`Packages/packages-lock.json` 固定 Test Framework `1.1.33`。

### External Sources

- Unity 2022.3 Assembly Definition Files: https://docs.unity3d.com/2022.3/Documentation/Manual/ScriptCompilationAssemblyDefinitionFiles.html
- Unity 2022.3 Assembly Definition properties: https://docs.unity3d.com/2022.3/Documentation/Manual/class-AssemblyDefinitionImporter.html
- Unity 2022.3 Asset Metadata: https://docs.unity3d.com/2022.3/Documentation/Manual/AssetMetadata.html
- Unity Test Framework 1.1 EditMode vs PlayMode: https://docs.unity3d.com/Packages/com.unity.test-framework@1.1/manual/edit-mode-vs-play-mode-tests.html
- Unity Test Framework 1.1 command line: https://docs.unity3d.com/Packages/com.unity.test-framework@1.1/manual/reference-command-line.html
