# Project Structure

The layout is intentionally small and feature-oriented. Folders provide homes for real work; they do not authorize creating every possible subsystem immediately. Game-owned folders and non-C# resource files use Godot's recommended `snake_case`; C# files match their PascalCase class names.

## Repository tree

```text
RPG-2D/
├── .github/
│   ├── ISSUE_TEMPLATE/
│   ├── workflows/
│   └── PULL_REQUEST_TEMPLATE.md
├── assets/
│   ├── audio/ninja_adventure/
│   ├── characters/ninja_adventure/
│   │   ├── animals/
│   │   ├── animated/
│   │   ├── bosses/
│   │   ├── characters/
│   │   └── monsters/
│   ├── effects/ninja_adventure/
│   ├── environment/ninja_adventure/
│   ├── items/ninja_adventure/
│   ├── licenses/ninja_adventure/
│   ├── reference/ninja_adventure/
│   └── ui/ninja_adventure/
├── data/
│   ├── dialogues/
│   ├── items/
│   ├── player/
│   ├── shops/
│   ├── study/
│   └── world/
├── Docs/
│   ├── Architecture/
│   └── Design/
├── scenes/
│   ├── characters/
│   ├── prototypes/
│   └── world/
├── scripts/
│   ├── bootstrap/
│   ├── core/
│   ├── testing/
│   └── features/
│       ├── combat/
│       ├── exploration/
│       ├── interaction/
│       ├── playerdata/
│       ├── shop/
│       └── study/
├── Tests/
├── Tools/
│   └── Tests/
├── RPG2D.csproj
├── Tests/RPG2D.Tests.csproj
├── AGENTS.md
├── CONTRIBUTING.md
├── README.md
├── WORKFLOW.md
└── project.godot
```

## Player control ownership

`PlayerController` owns one `ControlLock` instance shared with the Player's interaction and feature controllers. Features acquire independent disposable tokens with centralized diagnostic labels (`LockOwners.Dialogue`, `LockOwners.Shop` and `LockOwners.Study`). The Player remains unable to move while any token is outstanding. Each owner releases only its own token and disposes it during `_ExitTree()` cleanup; a feature must not toggle `PlayerController` physics processing directly to acquire or release movement ownership. Outstanding owner tags are exposed for debug leak diagnostics.

## Session and time ownership

`GameSessionHost` is the persistent Godot autoload that creates one `GameSession` for the application lifetime. `GameSession` holds references to the shared `PlayerData`, `ItemDatabase`, `WorldClock` and session-scoped `ShopState`; it does not create, locate or coordinate services. Each gameplay scene with a Player uses `GameplaySceneRoot` to obtain the session once and inject only the required dependencies into `PlayerInteractionController`. Feature controllers do not look up autoloads or global services. `WorldClock` uses a one-based day index and integer minute-of-day; it advances only through explicit `Advance(int minutes)` calls and is independent of `SceneTree.Paused`.

## Study Session ownership

`StudyClassDatabase` loads the authored class and study-content manifests for the active gameplay scene. It validates the half-open minute window, assigned `StudySeatController.InteractableId`, dialogue ID and mini-game handoff content ID against the loaded scene/content. `StudySessionData` owns at most one active Study Session for the Player interaction flow. The Study Session owns its own `LockOwners.Study` token and releases only that token on completion, cancellation or teardown. The clock is read from the injected `WorldClock`; opening or closing interaction UI and the Study Session do not advance time.

## Responsibilities

| Folder | Responsibility |
|---|---|
| `assets/audio/` | Imported music, sound effects and jingles. |
| `assets/characters/` | Player, NPC, animal, boss and monster artwork, grouped by source. |
| `assets/environment/` | Backgrounds, tilesets, props and environmental animation. |
| `assets/effects/` | Visual effects and particles. |
| `assets/items/` | Item and equipment artwork. |
| `assets/ui/` | Interface icons, frames and visual elements. |
| `assets/licenses/` | Third-party licenses retained with the imported source. |
| `assets/reference/` | Vendor readmes, previews and source reference images; not runtime content. |
| `data/` | Authored game content grouped by domain; stable IDs are separate from player-facing labels. |
| `scenes/` | Godot scenes grouped by player-facing feature or composition role. |
| `scripts/bootstrap/` | Persistent `GameSessionHost` autoload and per-scene dependency composition. |
| `scripts/core/` | Plain C# runtime context and deterministic time domain objects. |
| `scripts/testing/` | Godot runtime integration harnesses used by automated verification. |
| `scripts/features/` | Feature-owned gameplay and presentation code, grouped by domain. |
| `scripts/features/shop/` | Shop definitions, transaction coordination, UI and session-stock rules. `ShopState` owns mutable stock; authored `ShopDefinition` values remain defaults. |
| `scripts/features/exploration/` | Player movement, animation, player-side interaction orchestration and the Player-owned `ControlLock` contract. |
| `scripts/features/interaction/` | Dialogue interactable configuration, dialogue UI and dialogue definitions/loading. |
| `scripts/features/playerdata/` | Typed item definitions, Inventory/currency state and player-data loading. |
| `scripts/features/shop/` | Shop state and transaction rules, authored catalogue loading, and interaction UI. |
| `scripts/features/study/` | Class/content validation, Study Session lifecycle and its UI. |
| `Tests/` | .NET tests for pure game/domain behavior and integration seams. |
| `Tools/` | Repository validation and development utilities, including `CheckScenes.py` for Godot TSCN structure checks. |
| `Tools/Tests/` | Python unit tests for repository tooling. |
| `Docs/Design/` | Intended player experience and accepted gameplay rules. |
| `Docs/Architecture/` | Current code ownership, boundaries and runtime/data flows. |

`PlayerInteractionController` uses a forward-facing 12×12 `ShapeCast2D` to discover dedicated `InteractionArea` nodes on physics layer 2. Each interactable scene owns its Area2D shape independently of its solid collision shape, so NPC and Terminal can control their interaction footprint without changing movement physics. The controller filters candidates by Player facing direction, then performs a separate direct-space ray query on world physics layer 1 from the Player to each candidate. The Player's own collider is excluded; if the first world-layer hit belongs to the candidate itself, line of sight is clear, but any other world collider blocks the candidate. This deliberately avoids relying on the ordering or collision points returned by a multi-hit ShapeCast when deciding whether a thin wall occludes a target. Among visible candidates, the nearest one is selected. This preserves a forgiving area-based target footprint while preventing interaction through walls. Each interactable scene supplies its own `DialogueId` and `CanCancelInteraction`; classroom seats extend the shared contract with a stable `InteractableId`. NPC dialogue cannot be cancelled with Escape, while Terminal and seat interactions can. `PlayerInteractionController` owns prompt visibility, dialogue navigation, cancellation, validated dialogue-driven prototype scene transitions and the Dialogue lock token. `ShopController` owns a separate Shop token. The Study Session owns a separate Study token and displays a placeholder with a stable content ID for the future mini-game handoff. `PlayerController` owns the shared `ControlLock` and gates movement until every active token is released.\n\nKeep scenes, scripts, data and assets separate by purpose. Keep feature-specific code near its feature. Shared code requires a real second consumer. Do not create empty classes, placeholder managers or generic abstractions to populate folders. The `.godot/` cache and generated build output must not be committed.

Use snake_case for scene/resource files (for example, `player_movement_test.tscn`) and PascalCase for C# files (for example, `PlayerController.cs`). Godot node names remain PascalCase. Imported vendor content below the `ninja_adventure` marker preserves upstream names. See [Coding standards](CodingStandards.md) for naming and ownership rules, and [Testing strategy](TestingStrategy.md) for test placement.
