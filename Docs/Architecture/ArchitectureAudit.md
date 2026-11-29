# RPG2D Architecture Audit

**Audit date:** 2026-11-30  
**Repository:** `TN13007/rpg-2d`  
**Audited baseline:** `main` at `6d1d0ffe67d62396fdbbe2caa2cac7580480a341`  
**Engine:** Godot 4.7.2 .NET / C#

## 1. Executive summary

The current repository is a focused prototype, not yet a complete RPG runtime. Its strongest implemented vertical path is the player movement + terminal interaction + dialogue + Shop transaction flow. The project already has useful domain boundaries for player currency/Inventory, authored item definitions, dialogue content and Shop transactions. Those should be extended rather than replaced.

The main architectural gap is not a missing universal framework. It is that the current prototype has only a small set of runtime state and one test-scene interaction path, while the intended school-life experience now needs a bounded concept of time, reusable interactables, classroom activity flow and eventually persistence. Those should be introduced only as the next concrete journey requires them.

### Current status at a glance

| Area | Status on audited `main` | Evidence / notes |
|---|---|---|
| Player movement and animation | Implemented prototype | `PlayerController`, `PlayerAnimationController`, `scenes/characters/player.tscn` |
| Player currency and Inventory runtime state | Implemented | `PlayerData`, public mutation APIs and tests |
| Item definitions / typed item loading | Implemented | `ItemDatabase`, `Item`, `data/items/items.json` |
| Initial player-data loading | Implemented prototype | `PlayerDataDatabase.Load()` reads a fixed JSON fixture |
| Save/load of runtime progress | Missing | No serializer/write path; runtime changes remain in memory |
| Terminal interaction | Implemented prototype | `TerminalController`, `PlayerInteractionController`, `TerminalInteractionUI` |
| Dialogue graph and content loading | Implemented prototype | `DialogueDatabase`, `DialogueDefinition`, `DialogueChoiceDefinition`, JSON and user mods |
| Reusable NPC interaction | Proposed, not merged | Draft PR #32 / Issue #18; not part of audited `main` |
| Shop purchase and sale | Implemented prototype | `ShopController`, `ShopData`, `ShopDatabase`, `ShopInteractionUI` |
| World/location transitions | Not implemented in current source inventory | `scenes/world/` contains only the current terminal interactable and placeholders |
| Time/day/calendar/schedule | Missing | No time owner or clock implementation in current `main` |
| School activities / study session | Missing | Issue #33 is an upcoming feature proposal, not implementation |
| Condition/effect system | Missing | No shared condition/effect executor or domain API found |
| Quest/adventure progression | Missing | No quest/adventure runtime implementation found |
| Relationship progression | Missing | No relationship runtime implementation found |
| Turn-based combat | Not implemented | `scripts/features/combat/` is a placeholder |
| Global Event Bus / service locator | Not present | Correctly not introduced without a concrete use case |

## 2. Repository and runtime composition

The repository follows a small feature-oriented layout:

- `scripts/features/exploration/`: player movement, animation and player-side interaction orchestration.
- `scripts/features/interaction/`: terminal interaction presentation and dialogue definitions/loading.
- `scripts/features/playerdata/`: item definitions, Inventory/currency state and player-data fixture loading.
- `scripts/features/shop/`: Shop runtime rules, catalogue loading and Shop UI.
- `data/`: authored item, player-starting-state, Shop and dialogue JSON.
- `scenes/`: reusable Player and Terminal scenes plus prototype test scenes.
- `Tests/`: .NET tests for domain/data behavior.
- `Tools/`: repository validators and tooling tests.

The configured main scene in `project.godot` is `res://scenes/prototypes/terminal_interaction_test.tscn`. It composes a floor, four arena walls, the reusable Player scene and a Terminal. The reusable Player scene contains movement, animation and interaction-controller nodes. There is no application bootstrap composition layer in current code; `scripts/bootstrap/` is a placeholder.

This is appropriate for the current prototype scale. Do not add a bootstrap framework or managers just to fill the planned folders.

## 3. System inventory

### 3.1 Player movement and animation

**Status: Implemented prototype.**

- `PlayerController` owns movement input sampling, normalized movement, velocity and `MoveAndSlide()`.
- `PlayerAnimationController` owns directional facing and AnimationTree state transitions.
- The Player scene composes `CharacterBody2D`, collision, sprite, camera, AnimationPlayer, AnimationTree and the two controllers.
- The movement controller directly calls its animation child. This is a narrow, explicit dependency and currently reasonable.

**Boundary:** movement owns physical movement; animation owns visual state. The interaction controller currently disables the Player's physics processing while an interaction is open to lock movement. There is no general input-ownership/session contract yet.

### 3.2 PlayerData, currency and Inventory

**Status: Implemented domain prototype with tests.**

`PlayerData` is the runtime owner of:
- Currency.
- The Inventory stack collection.
- Read APIs: `GetItemQuantity`, `HasItem`.
- Mutation APIs: `TryAddItem`, `TryRemoveItem`, `TryAddCurrency`, `TrySpendCurrency`.
- Atomic player-side transaction APIs: `TryPurchaseItem`, `TrySellItem`.

The stack collection is exposed as `IReadOnlyList<PlayerItemStack>`; stack constructors are internal and quantity is read-only. Mutation validates positive quantities, compatible item definitions, stack limits and integer overflow. Purchase and sale tests verify that failed transactions leave player data unchanged.

`PlayerInteractionController._Ready()` currently creates the single runtime `ItemDatabase` and `PlayerData` instance, then passes those shared instances into `ShopController.Configure()`. This is the current composition root in practice, even though it is a feature controller rather than a dedicated bootstrap.

**Boundary:** Shop must not edit Inventory stacks or currency directly. It delegates player-side mutation to `PlayerData`. Future Gift/reward/equipment consumers should use the public PlayerData APIs rather than access the private stack list.

### 3.3 Item definitions and content IDs

**Status: Implemented.**

- `data/items/items.json` is authored static content with `schemaVersion`, stable `id`, type discriminator, display fields and stack metadata.
- `ItemDatabase.FromJson()` validates schema version and creates typed `ConsumableItem`, `EquipmentItem` or `QuestItem` definitions.
- `ItemDatabase` stores definitions in a case-insensitive dictionary keyed by stable item ID.
- `PlayerItemStack` holds a reference to the canonical loaded `Item` definition; player starting data stores only `itemId` and quantity.

This is a useful existing static-content/runtime-state split. Keep it. Do not introduce another generic content registry before a second real content domain requires shared registry behavior.

**Observed validation behavior:** malformed or duplicate individual item entries are skipped; an invalid manifest/schema causes loading to fall back to an empty database with a warning. This is intentional behavior in the current implementation and should remain explicit in content-authoring documentation.

### 3.4 Initial player data and persistence

**Status: Initial fixture loading implemented; runtime persistence missing.**

- `data/player/player_data.json` supplies starting currency and Inventory.
- `PlayerDataDatabase.Load(itemDatabase)` reads that file, resolves item IDs through `ItemDatabase` and constructs a new `PlayerData`.
- There is no corresponding save/write API, serialization model for current runtime changes, save slot, versioned save file, or restore path.
- The feature contracts explicitly state that runtime changes are in memory and persistence is outside the prototype.

**Important naming distinction:** `PlayerDataDatabase` is currently a starting-data loader, not a complete save/load system. Loading the same fixture on a new run recreates its configured starting state; it does not restore a previous session.

Do not design a large global save schema yet. Before persistence is implemented, define which runtime systems own durable state and what a save snapshot must include for the first player journey.

### 3.5 Dialogue and interaction

**Status: Terminal-based dialogue flow implemented; reusable interactables are proposed in an unmerged PR.**

On audited `main`:

- `TerminalController` owns a terminal's exported `DialogueId` and subscribes to its `Area2D.BodyEntered` / `BodyExited` signals.
- The Terminal resolves `PlayerInteractionController` from the entering/exiting body and calls `SetCurrentTerminal()` / `ClearCurrentTerminal()`.
- `PlayerInteractionController` owns the active interaction lifecycle: opening, selected choice, navigation, dialogue progression, Shop action routing, prompt visibility and movement lock.
- `TerminalInteractionUI` owns UI construction and presentation. It emits .NET events for hover/confirm intent; it does not own dialogue rules.
- `DialogueDatabase` loads built-in `data/dialogues/dialogues.json` plus sorted JSON files from `user://mods/dialogues`. Mod entries can override built-in dialogue IDs.
- `DialogueDefinition` and `DialogueChoiceDefinition` are authored content models. Choices support next-dialogue navigation, closing the interaction and the specific `openShop` action with `Buying` / `Selling` mode.

The current controller interprets `openShop` directly. This is one explicit feature integration, not a general action execution framework.

**Confirmed coupling / validation gap:** `TerminalController` knows the concrete player node path `PlayerInteractionController`; the player controller stores a concrete `TerminalController`. This is acceptable for the current single interactable prototype but is the boundary to generalize when the same flow is used by NPCs, seats and other world objects. Also, the dialogue loader validates choice IDs and the known Shop mode parameter, but does not validate that every `nextDialogueId` points to a loaded dialogue. A broken link can therefore surface at runtime when navigation is attempted.

#### Unmerged NPC proposal

At audit time, only open PR #32 (`feat/exploration: add first reusable NPC interaction`) proposes:
- A forward-facing `ShapeCast2D` interaction detection path.
- Separate world and interaction physics layers.
- A reusable Villager scene and shared dialogue-interactable controller.
- A shared prompt/interaction path for NPC and Terminal.

PR #32 is Draft and not merged. Its branch is a proposal and must not be counted as implemented on `main`. Issue #18 remains open. Issue #33 depends on that interaction contract.

### 3.6 Shop

**Status: Implemented prototype with unit tests.**

Responsibilities are separated reasonably:

- `ShopDatabase` loads and validates the authored Shop definition from `data/shops/default_shop.json`.
- `ShopController` owns the Godot-facing lifecycle and translates input/UI events into `ShopData` operations.
- `ShopData` owns selected mode, item selection, quantity, purchase stock, feedback and transaction orchestration.
- `ShopInteractionUI` renders the Shop state and emits user-intent events.
- `PlayerData` remains authoritative for player currency and Inventory mutation.

The Buy/Sell mode is selected by dialogue content through `openShop` + `shopMode`. Shop UI does not switch modes. Selling options are derived from the player's current Inventory and group stacks by item ID.

**Confirmed lifecycle mismatch:** `ShopController.Open()` calls `ShopDatabase.LoadDefaultShop()` every time a Shop mode is opened. The loader creates a new `ShopDefinition` from the JSON fixture, and `ShopData` decrements stock on that newly loaded definition. Leaving the Shop and opening it again therefore reloads the original stock. This means stock is not retained across Shop openings in one runtime session, despite the feature contract describing stock as current runtime-session state. Decide whether stock should reset on each visit or persist for the session before introducing broader world persistence; if persistence is intended, keep a session-owned Shop state instead of treating the authored JSON as mutable durable state.

The two debug currency buttons in the Shop UI are test controls and should not be mistaken for a finished economy feature.

### 3.7 World, time and future gameplay domains

**Status: Not implemented on audited `main`.**

- `scenes/world/` contains the Terminal interactable; world-level location scenes and transitions are not present in the current source inventory.
- `data/world/` is a placeholder.
- There is no authoritative in-game clock, day counter, schedule evaluator or time-advance policy.
- There is no classroom, assigned-seat activity, study session, quest/adventure progression, relationship model, condition/effect engine or combat implementation.
- `scripts/features/combat/` is a placeholder.

Issue #33 describes a bounded first school activity and requires a minimal data-driven class time window. That Issue is a future requirement, not evidence that Time already exists. It specifically rules out a full calendar/simulation framework for the first school activity.

## 4. State ownership and data flow

### 4.1 Static content versus mutable runtime state

| Data | Authored source | Runtime representation | Current owner / lifecycle |
|---|---|---|---|
| Item definitions | `data/items/items.json` | `ItemDatabase` dictionary of typed `Item` objects | Shared loaded database; definitions are treated as static |
| Starting player data | `data/player/player_data.json` | `PlayerData` | One instance created by `PlayerInteractionController`; mutable only through its APIs |
| Inventory stack | Item ID + quantity in starting JSON | `PlayerItemStack` referencing canonical `Item` | Owned by `PlayerData`; collection is read-only to consumers |
| Dialogue content | `data/dialogues/dialogues.json` and `user://mods/dialogues/*.json` | `DialogueDatabase` dictionary of definitions | Loaded at PlayerInteractionController startup; mod entries may override IDs |
| Shop definition | `data/shops/default_shop.json` | `ShopDefinition` and `ShopData` | A new definition/data instance is created per Shop open; stock changes are currently lost on close |
| Interaction UI | Constructed in C# | Godot Controls | Owned by TerminalInteractionUI / ShopInteractionUI; transient presentation |
| Current interaction | No separate authored save data | Fields in `PlayerInteractionController` | Controller owns the active terminal/dialogue/selection and open/closed lifecycle |

### 4.2 Current initialization and flow

```text
Godot loads terminal_interaction_test.tscn
  └─ Player scene enters tree
      └─ PlayerInteractionController._Ready()
          ├─ DialogueDatabase.Load()
          ├─ ItemDatabase.Load()
          ├─ PlayerDataDatabase.Load(itemDatabase)
          ├─ Create TerminalInteractionUI
          └─ Create ShopController
              └─ Configure(shared PlayerData, shared ItemDatabase)

Player enters Terminal InteractionArea
  └─ TerminalController.BodyEntered
      └─ PlayerInteractionController.SetCurrentTerminal(this)
          └─ show prompt

Player presses interact
  └─ PlayerInteractionController.OpenInteraction()
      ├─ resolve Terminal.DialogueId
      ├─ show Dialogue through TerminalInteractionUI
      └─ disable PlayerController physics processing

Dialogue choice
  ├─ nextDialogueId → DialogueDatabase lookup → show next dialogue
  ├─ closesInteraction → close UI and restore movement
  └─ openShop + shopMode
      └─ ShopController.Open(mode)
          └─ ShopData → PlayerData transaction APIs
```

### 4.3 Mutation ownership

| State | Authoritative owner | Allowed mutation path |
|---|---|---|
| Currency | `PlayerData` | `TryAddCurrency`, `TrySpendCurrency`, purchase/sale transaction APIs |
| Inventory quantities/stacks | `PlayerData` | `TryAddItem`, `TryRemoveItem`, purchase/sale transaction APIs |
| Item definition | `ItemDatabase` / loaded `Item` | Authored JSON + loader; no runtime gameplay mutation intended |
| Shop stock | Current `ShopDefinition` held by `ShopData` | Decremented by `ShopData.ConfirmPurchase()`; currently recreated on each open |
| Dialogue navigation state | `PlayerInteractionController` | Its own navigation/choice methods |
| Shop selection/mode/quantity | `ShopData` | `ShopController` forwards input and UI events |

No save owner exists yet. No global mutable GameState object or global event system exists in the current source.

## 5. Communication contracts and dependencies

### 5.1 Current communication mechanisms

| Caller | Receiver | Mechanism | Data / intent | Assessment |
|---|---|---|---|---|
| `PlayerController` | `PlayerAnimationController` | Direct child reference + method call | Movement vector | Narrow and appropriate |
| `TerminalController` | `PlayerInteractionController` | Node-path lookup + direct method calls | Enter/exit this terminal | Concrete coupling; acceptable for one terminal, not a reusable world contract |
| `PlayerInteractionController` | `TerminalInteractionUI` | Direct method calls + .NET events back | Dialogue labels, choice list, selection, hover/confirm | Clear UI/controller separation |
| `PlayerInteractionController` | `ShopController` | Direct method calls + .NET `LeaveRequested` event | Configure/open/close/input and return from Shop | Clear feature integration |
| `ShopController` | `ShopData` | Direct method calls | Selection, quantity, transaction and feedback | Appropriate domain/UI separation |
| `ShopData` | `PlayerData` | Direct API calls | Query Inventory/currency and perform transactions | Strong explicit ownership boundary |
| `DialogueDatabase` | Godot filesystem | Direct file API | Built-in and user mod JSON | Explicit loading boundary; no generic content service |

Godot signals are used for the Terminal's physics-area enter/exit notifications. .NET events are used for UI intent and Shop leave notifications. There is no general event dispatcher.

### 5.2 Queries, commands and notifications

- Queries such as `HasItem`, `GetItemQuantity` and `TryGetItem` need immediate results and correctly use direct APIs.
- Commands such as `TryPurchaseItem`, `TrySellItem`, `Open` and `Close` also need immediate success/failure or a synchronous state transition; direct calls are appropriate.
- Notifications such as body entered/exited, choice hovered/confirmed and leave requested are represented by Godot signals or .NET events.
- A global Event Bus would not improve the current single-player/small-feature communication paths. Add one only if a demonstrated fan-out or lifecycle problem cannot be handled cleanly by a local signal/event or explicit API.

### 5.3 Dependency map

```mermaid
flowchart TD
    PlayerScene[Player Scene] --> PlayerController
    PlayerScene --> PlayerInteractionController
    PlayerController --> PlayerAnimationController

    TerminalScene[Terminal Scene] --> TerminalController
    TerminalController --> PlayerInteractionController
    PlayerInteractionController --> DialogueDatabase
    PlayerInteractionController --> TerminalInteractionUI
    PlayerInteractionController --> ShopController

    ShopController --> ShopData
    ShopController --> ShopDatabase
    ShopController --> ShopInteractionUI
    ShopData --> PlayerData
    ShopData --> ItemDatabase
    PlayerDataDatabase --> PlayerData
    PlayerDataDatabase --> ItemDatabase
    ItemDatabase --> ItemDefinitions[items.json]
    PlayerDataDatabase --> PlayerFixture[player_data.json]
    DialogueDatabase --> DialogueFiles[dialogues.json + user mods]
    ShopDatabase --> ShopFixture[default_shop.json]
```

The graph is intentionally a map of current dependencies, not a proposed architecture target.

## 6. Confirmed issues, risks and unknowns

### 6.1 Confirmed issues / contract mismatches

1. **Runtime player progress is not persistent.** `PlayerDataDatabase` reads a starting fixture but no write/save/restore path exists. This is explicitly outside the current feature contract.
2. **Shop stock resets on every Shop opening.** The controller reloads a new Shop definition for each `Open()`; stock decrements are held only by that instance. This conflicts with the feature contract's statement that stock is runtime-session state.
3. **Dialogue target references are not validated at load.** `DialogueDatabase.IsValid()` validates dialogue fields, unique choice IDs and the supported Shop mode, but does not resolve `nextDialogueId` references against the loaded database. Missing targets are warned about only when the player attempts navigation.
4. **Interaction is concrete-Terminal-specific on main.** The Player controller stores a `TerminalController`, and Terminal resolves a specific `PlayerInteractionController` node path. It is not yet a general interaction contract.

### 6.2 Risks to address only when the next feature needs them

- **Input ownership:** the current interaction lock disables Player physics processing. A future activity/session may also own input. Avoid multiple features independently toggling the same processing flag; define a small explicit control-lock contract when a second real owner appears.
- **Save ownership:** adding persistence before identifying which systems own durable state risks serializing UI/transient controller state or creating a monolithic save object.
- **Time semantics:** a class schedule needs deterministic time and clear pause/advance rules while dialogue or a study activity is active. Issue #33 already calls out this requirement. Implement only the clock behavior that slice needs.
- **Static ID references:** item IDs are resolved through ItemDatabase; dialogue links are not yet fully checked; Shop references are validated for shape/uniqueness but item existence is checked when building purchase options. A shared content-reference validation pass may become useful if more content domains are added.
- **Shop session semantics:** confirm whether stock should persist across repeated openings, locations or only a day. That is a design rule, not something to infer from the current fixture.

### 6.3 Unknown / product decisions

- Whether the first school-life slice needs time to advance continuously, in discrete activity steps, or only when the player completes a blocking activity.
- Whether player progress must survive application restart in the first school slice, or whether session-only progress is acceptable for the first playable prototype.
- Whether Shop stock should reset per visit, per day or persist until restocked.
- The concrete first study mini-game and whether it needs to pause world time.

These are not reasons to build a general simulation framework now. Resolve only the decisions that block the first playable slice.

## 7. Recommended implementation sequence

The order below reflects current repository dependencies and the upcoming school-life journey. It is not a mandate to implement every possible system.

| Order | Work | Why now / reuse | Completion condition |
|---|---|---|---|
| 0 | Merge and verify the shared NPC/interactable interaction contract (Issue #18 / Draft PR #32) | The next school activity needs the same front-facing interaction behavior as NPC/Terminal. Reuse the current Player interaction lifecycle and dialogue content; do not build a second interaction system. | PR #32 passes updated CI and owner playtest; Terminal regression passes; a reusable interactable can supply its own dialogue/configuration. |
| 1 | Define a minimal time value and class-window rule for Issue #33 | Class availability is the first real time-dependent gameplay rule. Do not create a full calendar, timetable or simulation manager. | A deterministic clock/value can be set in tests; class-window start/end boundaries behave correctly; time does not advance while the blocking dialogue/study flow owns the activity. |
| 2 | Implement the assigned-seat classroom interaction and study-session handoff (Issue #33) | This is the first bounded school-life player journey and will reveal the actual requirements for activity state and input ownership. | Player can use the assigned seat during the configured window, receives clear unavailable feedback outside it, starts exactly one study session and regains control cleanly. |
| 3 | Decide and implement the smallest persistence contract needed by the first complete journey | Current PlayerData is session-only. Save only state that the journey must retain; reuse PlayerData APIs and stable item IDs. | A deterministic save/restore test preserves the agreed player state and rejects/handles unsupported schema data without corrupting runtime state. |
| 4 | Validate content references at load boundaries as new content domains appear | Item definitions already use stable IDs. Dialogue next-node links and Shop item references have validation gaps. Extend the owning loaders rather than adding a universal database layer. | Invalid references produce actionable diagnostics and do not fail later during player navigation/transaction. |
| 5 | Add condition/effect logic only when an actual school/adventure rule repeats | Current code has no demonstrated shared effect use case. A simple direct rule may be clearer than a generic executor. | At least two real features need the same condition/effect semantics and tests show the shared contract removes duplication. |
| 6 | Add an event dispatcher only if local events become insufficient | Current Godot signals and .NET events cover the observed notifications. | A concrete cross-feature fan-out/lifecycle problem is documented and a local event contract is demonstrably inadequate. |

**Static IDs/data:** continue using the existing JSON manifests and stable IDs. Do not build a second database/registry system. Add schema/reference checks at the owning loader as actual content references expand.

**Save/load:** do not make it the first implementation step solely because it is a foundational concept. The current next feature depends first on interaction and time. Decide the minimum durable state after the first slice clarifies what must survive.

## 8. Vertical slice recommendation

### 8.1 Technical slice — time-gated interactable

Use one deterministic classroom activity to prove the new boundaries:

1. Load one authored class window.
2. Set the in-game time to a known test value.
3. Interact with the assigned seat through the shared interactable path.
4. Evaluate whether the class is active.
5. Return an unavailable explanation or a study action.
6. Start and end one study session without leaking input ownership or advancing time unexpectedly.

Automate before/at/after boundary tests. Keep the clock injectable/settable in tests; do not use wall-clock time or arbitrary sleeps.

### 8.2 Playable slice — first school-life day

A small coherent player journey:

1. Enter the classroom and recognize the assigned seat.
2. Approach and interact with the seat.
3. Discover that studying is available only during the configured class period.
4. Choose **Học** during the active window and enter a minimal study-session placeholder with a clear mini-game handoff.
5. Finish/leave the session and return to movement with consistent interaction state.
6. Preserve one visible result only if the slice needs it (for example, a study completion flag or a small reward); do not prebuild grades, academic progression or a full schedule system.

The first slice should reuse Player movement, shared interaction/dialogue, existing data conventions and existing validation. It does not require Quest Manager, Relationship Manager, generic Condition/Effect, global Event Bus, full calendar, or a complete save system unless the chosen player journey demonstrates that need.

## 9. Follow-up work ordered by dependency

1. **Issue #18 / PR #32 — shared NPC/interactable contract:** complete technical verification and owner playtest before building the assigned-seat interaction on top of it.
2. **Issue #33 — scheduled class from assigned seat:** introduce the minimum deterministic time/class-window behavior as part of the actual classroom journey; avoid a generic calendar framework.
3. **Persistence decision/task:** create only after confirming which player/activity state must survive the first playable journey.
4. **Dialogue/content reference validation:** address the missing dialogue target validation and Shop/item reference diagnostics when expanding authored content; this can be a small independent maintenance task.
5. **Shop stock lifecycle decision/fix:** decide reset semantics and align runtime ownership with the feature contract before treating Shop stock as persistent world state.

## 10. Audit limitations

- This audit inspects the latest `main` source tree, tracked scenes/data, current architecture/feature documentation, tests, current project configuration, open Issues and open PR #32.
- Unmerged PR code is treated as a proposal, not as part of the implementation baseline.
- The audit is static repository inspection. It does not claim that Godot was launched, the project was imported, the .NET test suite was executed or the current game was manually playtested during this audit.
- The configured CI workflow runs Godot import, .NET build, Godot C# build, main-scene smoke test and the unified repository validator. Documentation changes should pass the Markdown/link validation in that workflow.

## Evidence index

- Runtime composition and project setup: `project.godot`, `README.md`, `scenes/prototypes/terminal_interaction_test.tscn`, `scenes/characters/player.tscn`.
- Player and interaction: `scripts/features/exploration/PlayerController.cs`, `PlayerAnimationController.cs`, `PlayerInteractionController.cs`, `scripts/features/interaction/TerminalController.cs`, `TerminalInteractionUI.cs`.
- Dialogue: `scripts/features/interaction/data/DialogueDefinition.cs`, `DialogueChoiceDefinition.cs`, `DialogueDatabase.cs`, `data/dialogues/dialogues.json`.
- Player data and item definitions: `scripts/features/playerdata/PlayerData.cs`, `PlayerDataDatabase.cs`, `Item.cs`, `ItemDatabase.cs`, `data/player/player_data.json`, `data/items/items.json`.
- Shop: `scripts/features/shop/ShopController.cs`, `ShopData.cs`, `ShopDatabase.cs`, `ShopInteractionUI.cs`, `data/shops/default_shop.json`.
- Feature contracts: `docs/features/player_data_contract.md`, `docs/features/inventory_contract.md`, `docs/features/shop_contract.md`.
- Tests: `Tests/PlayerDataTests.cs`, `ItemDatabaseTests.cs`, `DialogueChoiceDefinitionTests.cs`, `ShopDataTests.cs`, `ShopDatabaseTests.cs`, `ShopSellingTests.cs`.
- Repository conventions and verification: `AGENTS.md`, `WORKFLOW.md`, `CONTRIBUTING.md`, `Docs/Architecture/ProjectStructure.md`, `TestingStrategy.md`, `.github/workflows/ci.yml`.
- Pending reusable NPC interaction proposal: Issue #18 and Draft PR #32.
- Next player-facing school feature: Issue #33.
