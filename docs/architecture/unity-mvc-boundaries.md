# Unity MVC assembly boundaries

This document defines the target dependency direction for first-party runtime code. It is an architectural contract, not a claim that every legacy script has already moved into a custom assembly. At the U1 baseline only `Rpg.Contracts` and the two test assemblies exist; the remaining runtime code still compiles in Unity's predefined assembly while later units migrate it.

## Allowed dependency graph

Dependencies point downward only:

```text
Rpg.Contracts
Rpg.Models         -> Rpg.Contracts
Rpg.Controllers    -> Rpg.Contracts, Rpg.Models
Rpg.Views          -> Rpg.Contracts
Rpg.Adapters       -> Rpg.Contracts
Rpg.Infrastructure -> Rpg.Contracts, Rpg.Models
Rpg.Services       -> Rpg.Contracts, Rpg.Models, Rpg.Infrastructure
Rpg.Bootstrap      -> all concrete runtime assemblies
```

`Rpg.Contracts`, `Rpg.Models`, and `Rpg.Controllers` must use `No Engine References`. Runtime assemblies must not form cycles. Project assembly references use asmdef GUIDs; tests may reference runtime assemblies but runtime assemblies never reference tests.

## Ownership

| Layer | Owns | Must not own |
| --- | --- | --- |
| Contracts | Engine-neutral scene IDs, small value types, capability ports, read-only runtime gate | Unity types, concrete implementations, orchestration |
| Models | Domain state, rules, snapshots | Unity API, persistence records, scene lifecycle |
| Controllers | Pure use-case coordination between intents, Models, and ports | `MonoBehaviour`, frame callbacks, input polling, Unity components |
| Views | UI and world presentation | Use-case state transitions, platform services |
| Adapters | Input, physics, collision, NavMesh, Unity frame/lifecycle callbacks | Domain policy |
| Infrastructure | Persistence records and low-level runtime facilities | UI or use-case orchestration |
| Services | Scene, time, cursor, exit, save and application-facing platform operations | Unity presentation |
| Bootstrap | Application/scene composition, subscription and disposal | Reusable domain rules |

## U1 contracts and compatibility

- `Rpg.Contracts` is auto-referenced during migration and has `No Engine References` enabled.
- `SceneId` and `GameSceneIds` are the canonical, engine-neutral names for `Main` and `BattleScene`.
- `IRuntimeGate` exposes only the permission pure use cases need to observe. The Unity boundary will own the policy that opens or closes it in later units.
- All first-party callers use `GameSceneIds`. The obsolete `Core/GameSceneNames.cs` bridge and its `.meta` were removed only after a full-project name/GUID zero-reference audit.

## Enforcement

`Assets/Tests/EditMode/Architecture/AssemblyBoundaryTests.cs` parses project asmdefs and rejects:

- cycles;
- dependencies not listed above, including reverse dependencies into Controllers, Views, Adapters, Services, Infrastructure, or Bootstrap;
- unresolved GUID-form project references;
- loss of `No Engine References` or Unity API tokens in Contracts.

Serialization is a separate boundary. Existing scene-bound `MonoBehaviour` class names, script `.meta` GUIDs, Inspector data, and third-party Prefab overrides remain unchanged until a later migration unit explicitly rebinds and verifies them. The exact U1 characterization is recorded in `unity-mvc-migration-baseline.md`.
