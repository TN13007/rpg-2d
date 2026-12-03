# Testing Strategy

Testing verifies observable behavior and protects previously working behavior. A passing build is not proof that a gameplay feature works.

## Test levels

| Level | Purpose | Location |
|---|---|---|
| Unit | Deterministic rules/state transformations without scene rendering | `Tests/` |
| Integration | Collaborating components, content loading and scene/service boundaries | `Tests/` |
| Tooling | Repository validators, naming and documentation checks | `Tools/Tests/` |
| Runtime smoke | Project import, main scene load and critical transitions | Godot headless/editor |
| Manual playtest | Input feel, collision, readability, pacing, UI and player journey | Godot editor/game |

Prefer unit tests for pure rules. Use integration tests when behavior depends on multiple real components. Assert public behavior rather than private implementation details.

## Test naming and structure
- .NET test project: `Tests/RPG2D.Tests.csproj`.
- C# test files/classes use PascalCase, e.g. `PlayerMovementTests.cs`.
- Test methods use descriptive PascalCase: `Move_WhenBlocked_DoesNotChangePosition`.
- Group tests by behavior/feature; avoid one giant test class.
- Python repository-tool tests live in `Tools/Tests/` and use `Test*.py`.
- Keep fixtures minimal, deterministic and independent between tests.

## Coverage expectations

For each behavior change, consider:
1. Normal successful behavior.
2. Invalid or unavailable input.
3. Boundaries: zero, maximum, empty, missing reference and exact thresholds.
4. State invariants and resource accounting.
5. Regression cases for the reported bug or previously broken flow.

A test must fail when the intended behavior is broken and pass when it is correct. Do not add tests merely to increase test count.

## Godot scene structure validator

Run the repository's TSCN structural checker from the project root:

```bash
python Tools/CheckScenes.py
python Tools/CheckScenes.py scenes/world/characters/npc.tscn
```

The checker follows the Godot 4 text-scene section order: scene descriptor, external resources, internal resources, nodes and connections. It checks the descriptor, section ordering, one scene root, node-parent paths, duplicate resource/node identifiers, resource references and resolvable `res://` paths. It reports file and line numbers and exits non-zero when it finds an issue.

The checker also enforces PascalCase for authored node names in `[node]` sections. It does not inspect runtime-generated nodes. This is intentionally a structural pre-check, not a second implementation of Godot's text-resource parser. It cannot prove every property value, resource type, script contract or runtime behavior is valid. Godot itself remains authoritative: CI still runs the headless editor import, C# build and configured main-scene smoke test after this checker.

## Godot Input Action naming validator

When `project.godot` is included in a change, `Tools/CheckProjectNaming.py` reads its `[input]` section and checks that each Input Action identifier uses snake_case. The validator stops at the next section header and ignores settings outside `[input]`. Regression tests cover valid names, invalid names and section boundaries. The check does not rename actions or rewrite the project file; a failing change must update the action name and all code references deliberately.

## Godot verification

Automated tests cannot fully validate scene wiring, exported properties, node paths, input maps, animation timing, collision placement, visual hierarchy or player comprehension.

When a change affects scenes, nodes, resources, signals, input, collision, animation, UI or transitions:
- Open the project in Godot 4.7.2 .NET.
- Confirm resource import completes without errors.
- Open/run the main scene and each affected scene.
- Exercise the changed journey using actual input.
- Check Output and Debugger for errors and warnings.
- Record what was manually exercised and what remains untested.

For the initial player movement prototype, manually verify:
- WASD and arrow keys move in all four directions.
- Diagonal movement is not faster than cardinal movement.
- The player keeps facing the last movement direction while idle.
- Walk frames animate and return to the idle frame when input stops.
- The collision body cannot pass through any arena boundary.
- Camera2D follows the player without visible subpixel jitter.

The CI workflow also launches the configured main scene headlessly for three frames after the C# build. This catches scene/resource startup failures, but does not prove interactive controls or collision feel. Use headless import/build/smoke checks where supported, but do not claim they replace manual playtesting.

## ControlLock integration test

The CI workflow runs `scripts/testing/ControlLockIntegrationTestRunner.cs` only when invoked with `--control-lock-integration-test`. It instantiates the real Player scene and verifies movement before locking, zero velocity and stable position while locked, idle animation while locked, independent nested token release, movement restoration after the final release, and Shop token acquisition/release including ShopController scene-tree teardown. Normal game launches leave this runner idle.

This automated scene test does not replace manual verification of Dialogue UI cancellation, DialogueController teardown, or the full Terminal/NPC/Shop journey. Record those separately in the PR.

## GameSession scene-change integration test

The CI workflow starts the configured project with the test-only user argument:

```bash
godot --headless --path . -- --session-integration-test
```

`GameSessionIntegrationTestRunner` is a persistent autoload that remains idle during normal game launches. It runs only when the explicit test argument is supplied. The runner changes directly between the Player movement scene and Terminal interaction scene using `SceneTree.ChangeSceneToFile()`. It verifies that the `GameSessionHost`, `GameSession`, `PlayerData`, `ItemDatabase` and `WorldClock` retain their object identities, and that each gameplay scene injects the same PlayerData and ItemDatabase into its Player interaction controller. It also confirms that pausing the SceneTree does not implicitly change the explicit WorldClock. The runner exits non-zero when an assertion fails.

This verifies scene lifecycle and dependency wiring; it does not replace manual testing of the interaction UI or movement feel.

## Local and CI validation

Run from the repository root:

```bash
python Tools/Validate.py --base origin/main --head HEAD
```

For a PR branch, add `--branch <branch-name> --check-branch`. The unified script runs Python tooling tests, the TSCN structure and Node naming checker, Markdown link/anchor validation, changed-path/JSON/Input Action naming validation and .NET Release tests. It then verifies C# style diagnostics `IDE1006`, `IDE0011` and `IDE0040`, followed by whitespace formatting for both the application and test projects. Both projects treat compiler warnings as errors. It stops at the first failed command and propagates the non-zero exit code. GitHub Actions calls the same entry point.

## Interaction occlusion playtest

For changes to forward-facing interaction detection, use `scenes/prototypes/terminal_interaction_test.tscn` and verify the collision ordering with actual input:

- Stand on the Player side of `NpcOcclusionTestWall`, face the NPC through the wall and confirm that no interaction prompt appears and pressing E does not open dialogue.
- Walk around the end of the wall until there is a clear path to the NPC; confirm that the prompt appears and E opens dialogue.
- Stand close to an NPC, turn away, and confirm that its prompt disappears and it cannot be activated behind the Player.
- Confirm that the Terminal still exposes its prompt and opens its dialogue when approached from an unobstructed side.

A successful scene import or C# build does not prove these spatial collision behaviors; record manual results separately from CI.

## ShopState stock and transaction tests

The Shop unit tests verify that runtime stock is initialized from authored defaults once per stable ShopId, retained across ShopData/ShopController reopen, and isolated between different shop IDs. Definition reconciliation preserves existing quantities, initializes newly authored item IDs, tombstones removed ItemIds so an already-open ShopData cannot revive or sell them, and only re-enables an intentionally reintroduced ItemId through full-catalog reconciliation. It also clamps stock when an authored maximum decreases and reports removed shop/item IDs through diagnostics. Reconciliation validates the complete incoming catalog before mutating current state, and a ShopId removed by full-catalog reconciliation is treated as empty stock when an old definition is accessed, preventing even an already-open ShopData from completing a purchase; the ID is re-enabled only when explicitly reintroduced by a later full catalog. Purchase tests cover zero stock, insufficient currency, missing item definitions and inventory rejection; every failed purchase leaves PlayerData and runtime stock unchanged. Successful purchases decrement stock exactly once after PlayerData accepts the transaction. Tests also cover case-insensitive stable IDs and ensure authored ShopDefinition stock is never modified.

## Study Session and classroom tests

The .NET Study tests cover class-window validation and the half-open interval `[StartMinute, EndMinute)`, including the exact start/end boundaries, missing or wrong assigned seats, missing dialogue/content/seat references, one active session, re-entrant starts, cancellation, completion, token ownership and re-entry during the same class window.

The GameSession scene integration runner also loads `scenes/prototypes/classroom_study_test.tscn`. It verifies that the authored class resolves against the scene's assigned and non-assigned seats, the dialogue's `startStudy` choice resolves to the class, and the same session dependencies are injected after the scene change.

For the manual classroom journey:

- From Terminal Interaction Test, open the Terminal and choose **Kiểm thử lớp học**.
- Use F5 to advance to 07:30 (before class), F6 to 08:00 (exact start), F7 to 08:30 (during class), and F8 to 09:00 (exact end). These prototype-only controls call `WorldClock.Advance`; they do not run automatically.
- Try **Học** from the non-assigned seat and confirm the WrongSeat feedback.
- At 07:30, try the assigned seat and confirm the class has not started.
- At 08:00 and 08:30, start a Study Session. Confirm movement is locked, Space completes it, Escape cancels it, and movement returns after either action.
- Start another session in the same class window after the previous one ends. At 09:00, confirm the class-ended feedback.
- Confirm opening/closing dialogue and the Study Session itself do not advance time. Recheck Terminal, NPC Dialogue and Shop Buy/Sell.

## Test quality
- Tests must be deterministic and independent of wall-clock time, network and machine-specific paths unless explicitly testing that dependency.
- Avoid arbitrary sleeps; use controlled inputs or synchronization.
- Do not swallow exceptions in test helpers.
- Regression tests assert the externally observable symptom.
- Keep test data small and representative.
- Update tests when behavior contracts change; do not weaken assertions just to make CI green.
- If a behavior cannot be automated reliably, state why and provide a reproducible manual procedure in the PR.

## Prototype test-scene navigation

Both prototype gameplay scenes provide a reciprocal Terminal route so the player can move between the focused movement test and the interaction test without restarting the project. The PlayerMovementTest scene contains a Terminal whose dialogue offers the TerminalInteractionTest scene; the Terminal in TerminalInteractionTest offers the return route to PlayerMovementTest. Dialogue choices use the validated changeScene action with a project-local res:// scene path. The GameSession integration runner validates that both dialogue routes are loaded, point to the expected scenes, and are assigned to the Terminal node in each scene. This checks authored route configuration, not physical interaction or UI usability; manually approach each Terminal, press E, select the route and verify that the destination scene loads.
