# Unity 严格 MVC 边界

本项目采用 layer-first 目录：顶层固定为 `Contracts`、`Models`、`Controllers`、`Views`、`Adapters`、`Infrastructure`、`Services` 和 `Bootstrap`，Player、Enemy、Battle 等功能名称只作为层内子目录。

## 最终程序集图

依赖只能向下：

```text
Rpg.Contracts
Rpg.Models         -> Rpg.Contracts
Rpg.Controllers    -> Rpg.Contracts, Rpg.Models
Rpg.Views          -> Rpg.Contracts
Rpg.Adapters       -> Rpg.Contracts
Rpg.Infrastructure -> Rpg.Contracts, Rpg.Models
Rpg.Services       -> Rpg.Contracts, Rpg.Models, Rpg.Infrastructure
Rpg.Bootstrap      -> 上述所有具体程序集
```

`Rpg.Contracts`、`Rpg.Models`、`Rpg.Controllers` 开启 `No Engine References`。所有项目程序集引用使用 asmdef GUID；任何运行时程序集都不得引用 Unity 的预定义 `Assembly-CSharp`，也不得形成循环。

## 职责与所有权

| 层 | 负责 | 禁止 |
| --- | --- | --- |
| Contracts | 引擎无关值类型、意图与能力端口、运行门 | Unity 类型、具体实现、业务编排 |
| Models | 状态、规则、战斗快照 | Unity API、场景生命周期、持久化记录 |
| Controllers | 连接语义意图、Model 与端口的纯 C# 用例 | `MonoBehaviour`、输入轮询、组件与静态 Unity API |
| Views | UI、动画和世界呈现 | 用例状态迁移、平台服务 |
| Adapters | 输入、物理、碰撞、NavMesh、帧回调 | 业务策略和具体 Controller |
| Infrastructure | v1 持久化记录、验证和映射 | UI、场景编排 |
| Services | Scene、Time、Cursor、退出与存档能力 | 角色表现 |
| Bootstrap | Application/Scene scope 的组装、订阅和释放 | 可复用领域规则 |

场景中保留的 `PlayerController`、`PlayerHealth`、`PlayerAttackDamage`、`Enemy`、`EnemyStateMachine` 是序列化组合宿主，因此位于 `Bootstrap/Player` 与 `Bootstrap/Enemy`。旧类名与序列化字段暂不美化，原 `.meta` GUID 保持不变；它们只负责把 Views、Adapters 和纯 Controller 组装起来。原 `Adapters/Compatibility` 迁移目录及两个未使用 actor bridge 已删除。

## 生命周期协议

- `ApplicationBootstrap` 是唯一 application scope owner，持有 `GameSessionModel` 和共享 Services，并通过 `DontDestroyOnLoad` 跨场景存活。
- `SubsystemRegistration` 清除静态 owner，并重置仍存活 owner 的 session，兼容关闭 Domain Reload 的 Play。
- `MainSceneBootstrap` 与 `BattleSceneBootstrap` 只拥有当前 scene scope；重复加载前先检查已有实例，销毁时幂等退订 Controller。
- Battle Continue 固定执行 Validate → Prepare both actors → Commit both actors → `Physics.SyncTransforms` → Enable runtime gate。任一前置或提交失败都重新加载 NewGame，不暴露半恢复状态。

## 序列化与验证

`SceneSerializationTests` 固定检查两场景、Build Settings 顺序、活动脚本 GUID、Inspector 关键值及第三方 Prefab overrides。`AssemblyBoundaryTests` 要求八个目标 runtime asmdef 位于各层根目录、每个运行时源文件归属最近的目标 asmdef、依赖无环且纯层不含 Unity API；还会拒绝旧 Compatibility 目录和 `LegacyGameSession` 引用。

移动已序列化 `MonoBehaviour` 时，`.cs` 与 `.meta` 必须作为原子单元处理。脚本 GUID、字段名和值不变并不等价于 Unity 已完成重导入；Unity 被占用时，Missing Script、Domain Reload 开/关流程和 Player smoke 必须明确保留为待验证门。
