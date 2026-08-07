# Unity MVC migration baseline

This is the serialization characterization for U1. The sole migration baseline is commit `b8b86dd` (`chore(mvc): checkpoint layer-first migration baseline`) as observed on 2026-08-06. The scene and existing moved `.meta` files were read for this record and were not edited by U1.

## Scene and build identity

| Artifact | Stable fact | SHA-256 at `b8b86dd` |
| --- | --- | --- |
| `Assets/Scenes/Main.unity` | meta GUID `45f1b96d3a7c4edaa173346c5bd6a101` | `6BA4BB647064E63BAE95BADC79AF95CB2B33589E0DBAA29DD6E382D43657F9C7` |
| `Assets/Scenes/BattleScene.unity` | meta GUID `17d7363a736834942b54e89aeaad144a` | `B8E30A99D4CDEDE94728E4D45981BED8F872BC3B31584F6B28986123AF3DA2B3` |
| `ProjectSettings/EditorBuildSettings.asset` | enabled order is `Main` then `BattleScene` | `501AC5CF056E2FDE23E18092D1478C738AC6FAC7999643096D8E40F8BD441AE3` |

`Main.unity` has no scene-serialized first-party `MonoBehaviour`; its menu/bootstrap/UI are created at runtime. `BattleScene.unity` contains the first-party bindings below. A blank reference value such as `{fileID: 0}` is recorded as-is and is not inferred.

## BattleScene first-party component bindings

| Component fileID | Script and MonoScript GUID | Serialized fields at baseline |
| --- | --- | --- |
| `132547102` | `Controllers/Enemy/Enemy.cs` — `f63d3aa3b120d4345bfd249218751e05` | `maxHealth: 200`; `healthBar: 1104153763`; `disableColliderOnDeath: 1`; `animationController: 0` |
| `132547105` | `Controllers/Enemy/EnemyStateMachine.cs` — `72a7504cf8b25c74094e4eebbaece3af` | `player: 1571742571`; `agent: 132547104`; `animationController: 0`; `patrolRadius: 8`; `detectionRange: 10`; `attackRange: 2`; `loseTargetRange: 15`; `maxChaseDistance: 20`; `patrolWaitTime: 2`; `attackDamage: 10`; `attackInterval: 1.2`; `damageDelay: 0.3`; `playerHealth: 1571742573` |
| `132547106` | `Views/Animation/EnemyAnimationController.cs` — `d218f17026d966f409c18104f05fedf9` | `animator: 132547103`; `idleState: Idle_Battle_SwordAndShield`; `moveState: MoveFWD_Normal_InPlace_SwordAndShield`; `attackState: Attack01_SwordAndShiled`; `hitState: GetHit01_SwordAndShield`; `deathState: Die01_SwordAndShield`; **`attackDuration: 0.8`**; `hitDuration: 0.6`; `crossFadeTime: 0.1` |
| `955421570` | `Views/World/EnemyBarItem.cs` — `7f1b27e0d9b69474ab07a8d8459e1d1a` | `enemy: 0`; `offset: {x: 0, y: 2.2, z: 0}` |
| `1104153763` | `Views/UI/HealthBar.cs` — `e3a2a2e5ca857644abd4a506af14dc27` | `healthSlider: 955421569`; `healthCanvas: 1104153759`; `lookAtCamera: 1`; `hideWhenDead: 1` |
| `1243029188` | `Views/World/WeaponHitBoxDamage.cs` — `5252de6f55321bf4aab1a4beaf100267` | `damage: 20`; `enemyLayer.serializedVersion: 2`; `enemyLayer.m_Bits: 8` |
| `1571742561` | `Controllers/Player/PlayerController.cs` — `77b6cd0b8791e214db115ee84cbba30e` | `_rigidbody: 1571742562`; `_moveSpeed: 10`; `_jumpSpeed: 10`; `_turnSpeed: 720`; `_acceleeration: 25`; `_deceleration: 30` |
| `1571742569` | `Controllers/Player/PlayerAttackDamage.cs` — `e74b54173c1050a4eaacc8d213baaf54` | `animationController: 0`; **`attackDuration: 0.8`**; `damageTime: 0.1`; `damageActiveTime: 0.3`; `weaponCollier: 1243029184`; `weaponDamage: 1243029188` |
| `1571742573` | `Controllers/Player/PlayerHealth.cs` — `4f29717e1aceb8a4b97d8ea65c92a9b2` | `maxHealth: 300`; `healthBar: 1794384075`; `animationController: 0`; `playerAttack: 0` |
| `1571742574` | `Views/Animation/CharacterAnimationController.cs` — `4eaf16e1e884a934d9371c39a497bfcb` | `animator: 1571742572`; state names `Idle_Battle_SwordAndShield`, `MoveFWD_Normal_InPlace_SwordAndShield`, `JumpFull_Normal_RM_SwordAndShield`, `Attack01_SwordAndShiled`, `GetHit01_SwordAndShield`, death state single space; `jumpDuration: 0.8`; **`attackDuration: 0.8`**; `hitDuration: 0.6`; `crossFadeTime: 0.1` |
| `1794384075` | `Views/UI/HealthBar.cs` — `e3a2a2e5ca857644abd4a506af14dc27` | `healthSlider: 289963938`; `healthCanvas: 1794384073`; `lookAtCamera: 1`; `hideWhenDead: 1` |

The GUIDs above are also the GUIDs in the corresponding existing `.cs.meta` files. Those `.meta` files are migration assets and must move with their scripts without changing GUID.

## Third-party Prefab instance overrides

No file under `Assets/RPG Tiny Hero Duo/Prefab` is modified. The character instances are Scene overrides in `BattleScene.unity`.

### Player instance `409998176`

- Source Prefab GUID: `2dfbb63c9cdf7504faf4ff26b0581598`.
- Root name override: `MaleCharacterPBR`.
- Root transform: position `(-1.574, 0, -2.132)`, rotation `(0, 0, 0, 1)`; another child transform keeps position `(0, 0.092, 0)` and rotation x/z `-0.025034066`/`0.0012542872`.
- Animator controller override GUID: `a6084d28e9abe97438d9ba931d011d52`.
- Added child GameObject `1794384074`.
- Added components: `1571742563`, `1571742562`, `1571742561`, `1571742569`, `1571742573`, `1571742574`, `1243029184`, `1243029188`.
- `m_RemovedComponents: []` and `m_RemovedGameObjects: []`.

### Enemy instance `700867388`

- Source Prefab GUID: `257c304c754d3b247a51ef5bea7a90d0`.
- Root name/tag overrides: `FemaleCharacterPolyart`, tag `Enemy`.
- Root position `(-3.288044, 0.03, -6.6588907)`, rotation `(0, 0, 0, 1)`.
- 60 descendant `m_Layer` overrides set layer `3`.
- Animator controller override GUID: `0931737313528ca44be6216c31518739`.
- Added GameObjects: `1945949652`, `1104153762`.
- Added components: `132547095`, `132547094`, `132547102`, `132547104`, `132547105`, `132547106`.
- `m_RemovedComponents: []` and `m_RemovedGameObjects: []`.

## Removed Run/Jump component characterization

The `b8b86dd` baseline intentionally removed two obsolete scene components from the player Prefab instance:

| Removed component | Former scene fileID | Former MonoScript GUID | Former serialized fields |
| --- | --- | --- | --- |
| `RunAnimationController` | `1571742566` | `26ba09f176d2b224398a8153272cc335` | `animationController: 0`; `moveThreshold: 0.1` |
| `JumpAnimationController` | `1571742567` | `c5688e3549504f04e99846d0223ab8b7` | `animationController: 0`; `groundTag: Ground` |

Their `.cs` files and GUIDs are absent from the U1 baseline, their fileIDs are absent from the player instance's `m_AddedComponents`, and neither class may be reintroduced. Jump presentation still legitimately exists inside `CharacterAnimationController`; the deleted component name/GUID/fileID, not the word “jump”, is the regression boundary.

## Automated characterization

`SceneSerializationTests` checks Build Settings order, every tabled first-party script binding against its `.meta`, critical Inspector values, both third-party Prefab boundaries, null `m_Script` references, and the Run/Jump deletion. `AssemblyBoundaryTests` checks the allowed asmdef graph and Contracts purity. `SceneAvailabilityTests` gives PlayMode discovery a minimal build-index integration check without loading or modifying either scene.

These tests protect serialized text before Unity reimport. They do not replace opening the scenes after reimport and visually checking Hierarchy/Inspector for Missing Script or lost object references.
