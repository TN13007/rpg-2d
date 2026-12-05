# WORKFLOW — Project Status and Delivery Handoff

**Repository:** [TN13007/rpg-2d](https://github.com/TN13007/rpg-2d)  
**Engine:** Godot 4.7.2 .NET / C#  
**Last reviewed:** 2026-12-05

This is the single changing project-status and handoff tracker. Do not create separate session logs, status trackers, decision logs or learning trackers. Latest `main` is the implemented baseline; open or unmerged PRs are proposals.

## Sources of truth

| Question | Source |
|---|---|
| Intended player experience | [Design](Docs/Design/README.md) |
| Scope boundaries and vertical-slice order | [Project Scope & Architecture Reset](Docs/Design/ProjectScopeAndArchitectureReset.md) |
| Code and content placement | [Project structure](Docs/Architecture/ProjectStructure.md) |
| Coding and naming rules | [Coding standards](Docs/Architecture/CodingStandards.md) |
| Test scope and verification | [Testing strategy](Docs/Architecture/TestingStrategy.md) |
| Actual project behavior | Latest `main`, scenes, scripts, data and tests |
| Current problem and acceptance criteria | GitHub Issue |
| Proposed solution and verification | Pull Request |
| Git and collaboration rules | [CONTRIBUTING.md](CONTRIBUTING.md) |
| Agent navigation and implementation guardrails | [AGENTS.md](AGENTS.md) |
| Current handoff | This file |

## Product direction

The working direction is an **adult character-driven 2D scenario sandbox** within a spatial RPG shell. The player develops a character through a small number of meaningful activities, explores locations, meets adult NPCs, configures scenarios (participants, location, outfit, props, poses and available interactions), and sees NPC responses shaped by profiles, preferences, relationships and context. Progression and exploration exist to open new characters, places and choices; repetitive stat grinding is not the goal.

The first vertical slice is defined by [Epic #60 — the first adult character-driven scenario sandbox](https://github.com/TN13007/rpg-2d/issues/60). It uses a small modern date journey as the initial content fixture, not as a permanent setting restriction:
- **Scenario A — planned date:** work and character progression, shopping/preparation, a timed NPC pickup, restaurant interaction, a preset-based private Scenario with supported customization, completion, rest and next-day return.
- **Scenario B — evening in the park:** player-assembled sandbox setup, time/context restrictions, a less familiar NPC, missing requirements, Welcome/Hesitate/Decline outcomes, hard personal boundaries, early exit and state consistency.

All characters participating in adult-oriented scenarios must be explicitly adults; age is required and validated. A personal boundary cannot be overridden by relationship scores or changing location. Context restrictions are separate and may change when their declared context changes.

The initial multi-actor presentation baseline is static layered artwork. A bounded Godot `Skeleton2D` / `Bone2D` / `Polygon2D` prototype will evaluate skeletal deformation on a sample character; it is not a commitment to use skeletal meshes for every pose or two-actor composition. Keep the first slice narrow and prove the player journey before expanding the system set. Design direction is not proof of implementation.

## Current project snapshot

- The project foundation is merged into `main`: Godot 4.7.2 .NET / C#, naming standards, tests and CI.
- Issue [#6 — asset import and controllable player scene](https://github.com/TN13007/rpg-2d/issues/6) is closed as completed.
- PR [#28 — typed item hierarchy](https://github.com/TN13007/rpg-2d/pull/28) is merged into `main`.
- PR [#24 — Shop purchase flow](https://github.com/TN13007/rpg-2d/pull/24) is merged. The Shop transaction flow is now part of `main`.
- PR [#30 — Shop UI redesign](https://github.com/TN13007/rpg-2d/pull/30) and PR [#31 — dialogue-driven Shop modes](https://github.com/TN13007/rpg-2d/pull/31) are merged. Shop Buy/Sell mode selection now belongs to the shared Dialogue graph.
- PR [#38 — RPG2D architecture audit](https://github.com/TN13007/rpg-2d/pull/38) is merged. The current architecture baseline and recommended implementation sequence are documented in [Architecture Audit](Docs/Architecture/ArchitectureAudit.md).
- PR [#41 — mandatory post-merge documentation sync](https://github.com/TN13007/rpg-2d/pull/41) is merged. Every merge now requires a documentation synchronization pass before dependent implementation work continues.
- PR [#32 — first reusable NPC interaction](https://github.com/TN13007/rpg-2d/pull/32) is merged into `main`; Issue #18 is closed. The Player now has a reusable front-facing NPC/Terminal interaction path.
- PR [#54 — token-based ControlLock](https://github.com/TN13007/rpg-2d/pull/54) is merged into `main` at `ecb48fc`. Dialogue and Shop own independent movement-lock tokens; CI includes a real Player/Shop integration runner.
- PR [#55 — persistent GameSession and WorldClock](https://github.com/TN13007/rpg-2d/pull/55) is merged into `main` at `a615955`; Issue #46 is closed. The persistent session now owns PlayerData, ItemDatabase and WorldClock.
- PR [#56 — session-scoped ShopState](https://github.com/TN13007/rpg-2d/pull/56) is squash-merged into `main` at `96e2571`; Issue #47 is closed. `GameSession` now owns mutable ShopState; stock remains stable across shop reopen and gameplay scene changes, and purchase mutations occur only after PlayerData accepts the transaction. The PR also adds reciprocal Terminal navigation between the two prototype test scenes.
- PR [#71 — adult CharacterProfile and runtime state](https://github.com/TN13007/rpg-2d/pull/71) is merged into `main` at `d257414`. Issue #62 is complete. `GameSession` now owns the matching `CharacterDatabase` and `CharacterData`; per-character Energy, Fatigue and Mood state survives gameplay scene changes. Character profile/tag IDs and outfit references reject leading/trailing whitespace. This establishes the runtime-state foundation required by Issue #63.

## Agent-owned delivery protocol

**Primary objective:** deliver the requested implementation end to end. Learning is valuable, but it is a separate, non-blocking outcome. Do not require the user to supervise routine technical steps or agree on a learning objective before each task.

1. **Inspect:** read the active Issue and acceptance criteria; inspect the latest `main`, related open/merged PRs, working branch and Git state, relevant documentation, implementation, data and tests. Treat unmerged PRs as proposals. Never assume the local or remote branch is current without checking.
2. **Resolve decisions:** distinguish missing product decisions from questions answerable through repository inspection, tests or logs. Make a conservative, reversible choice when requirements and existing conventions are sufficient. Ask the user only for decisions that materially change the intended experience, information unavailable to the agent, or experiential feedback such as game feel. Ask one focused question and continue all independent work.
3. **Plan:** define the intended outcome, scope, non-goals, affected responsibilities and verification. Create a temporary Implementation Brief for cross-feature work when it reduces ambiguity; do not create permanent duplicate planning documents.
4. **Implement:** work on the task branch, keep changes focused, preserve existing project conventions and complete the player-facing slice where practical. Update tests, fixtures and data alongside implementation. Perform a documentation-impact review for every task; update affected canonical documents in this same task branch and PR rather than leaving documentation as a follow-up chore. Do not stop after writing code or after the first successful test.
5. **Verify and repair:** run the repository validator and all focused tests/build/runtime checks required by the change. When a check fails, inspect its output, trace the cause, fix it and rerun the affected checks. Repeat until successful. Do not ask the user to diagnose technical failures that can be investigated from code, tests, logs or repository state.
6. **Review and push:** inspect the complete diff against the target base; check acceptance criteria, regressions, scope creep, data/scene references and documentation consistency. Commit coherent changes and push the task branch. Open or update a PR so the repository's PR-triggered CI can run.
7. **CI hard gate:** verify every required check and every applicable CI job has completed successfully on the exact latest PR head commit. A green result on an older commit is not sufficient. If CI fails, inspect the failing job/log, fix code or configuration issues, push and repeat verification. Retry transient infrastructure failures where appropriate. Never report implementation-ready status or ask for user playtesting before this gate passes. If CI cannot run because of an external service, missing permission or repository configuration, report the specific blocker and do not claim success.
8. **User validation:** request manual playtesting only for behavior that cannot be reliably established through automated checks or available runtime inspection, such as game feel, timing, visual readability or an input/scene interaction that requires hands-on play. First complete the technical checks and CI gate. Give the user a short, specific test target and identify the exact PR commit being tested. If the user reports a defect, resume the verify-and-repair loop, push the fix and pass CI again before the next handoff. If the change is adequately covered by automation, do not request a redundant manual test.
9. **Deliver:** update the PR with the actual implementation, decisions, test evidence, limitations and any remaining user-validation result. Update this handoff only when the current project state or next action changes. Report the result only after the applicable completion gates are satisfied. Do not merge unless the repository owner explicitly authorizes it.
10. **Post-merge documentation sync (mandatory):** after every PR is merged, inspect the merge commit and the resulting `main` state before starting dependent work. Compare the merged changes with the canonical documents and update any document that is missing, stale or inconsistent with the implementation. If the PR already contains the complete documentation update, verify that it is accurate on `main`; do not create a duplicate follow-up PR. If documentation is incomplete, create a focused follow-up documentation branch/PR and pass the documentation validation before treating the merge handoff as synchronized. Update the `WORKFLOW.md` snapshot, last-reviewed date and next handoff whenever the merge changes project status or the next action. Never assume that a passing CI or a merged PR automatically means documentation is synchronized.

### Implementation-ready and completion criteria

**Implementation-ready for owner review** means all of the following are true:

- Issue acceptance criteria are satisfied, or any explicitly deferred item is documented and agreed.
- Implementation, relevant tests, fixtures and data are updated.
- Documentation impact has been reviewed for every task; all affected canonical documents are synchronized in the same PR, or the PR records why no update is needed.
- Local validation and all applicable feature-specific checks pass.
- The full diff has been reviewed and contains no known unintended changes.
- All required CI checks and applicable CI jobs pass on the latest PR head commit.
- Required experiential/manual validation has been completed by the project owner, or is explicitly identified as the only remaining owner decision.

A task is **not ready for handoff** while a diagnosable code, test, build or CI failure remains. A task is **merged/closed** only after the repository owner reviews and merges the PR. These are separate states: the agent is responsible for making the PR implementation-ready; the owner retains merge authority.

### User-intervention boundaries

The agent owns repository exploration, implementation, technical debugging, automated testing, diff review, branch/PR maintenance and CI repair. The user should not be asked to perform these routine steps.

Ask the user only when:
- a product or design decision cannot be determined from the Issue, accepted design or existing behavior;
- the required information or bug reproduction exists only in the user's runtime/environment;
- hands-on evaluation is necessary for game feel, visual readability, usability or other experiential qualities;
- an external permission or service constraint prevents further progress.

Before asking, inspect relevant code and data, search existing issues/PRs, read available logs and attempt the available reproduction methods. State what is already known, what cannot be established and the single decision or observation needed.

### Documentation synchronization

Documentation is part of delivery, not optional cleanup after implementation. For every task, inspect whether the change alters accepted player experience, rules, feature behavior, data/content formats, public APIs, architecture/responsibility boundaries, project structure, setup/build/test commands or contributor/agent workflow.

When the change affects durable project knowledge:
- Update the existing canonical document that owns the information (Design for intended player experience and rules; Architecture for technical responsibilities/contracts; feature documentation for feature behavior and data; README/setup docs for project usage; WORKFLOW for current status and next handoff; AGENTS/CONTRIBUTING for agent or collaboration rules).
- Make the documentation change in the same task branch and PR as the implementation, so code and documentation are reviewed and merged together.
- Describe the behavior and contract that actually exist, not plans or assumptions. Keep examples, paths, names, schemas and commands synchronized with the implementation.
- Update links/references and remove obsolete instructions when a change supersedes them. Do not create a second document when an existing canonical home already exists.

Every PR must record the documentation-impact decision. If no document needs changing, explicitly say that documentation was reviewed and no update is required, with a short reason (for example: internal refactor with no user-visible, API, data, architecture or workflow change). Do not create a changelog, session note or prose document for a trivial change merely to satisfy a checkbox.

Documentation synchronization is complete only when affected documents match the implementation and their applicable Markdown/link/anchor validation passes. A missing required documentation update blocks implementation-ready status just like a failing test.

**Every merge triggers a post-merge documentation pass.** Review the merged PR against the new `main` baseline, even when the PR was documentation-only or already included documentation changes. Confirm that the canonical documents describe the merged implementation and that `WORKFLOW.md` reflects the current project snapshot and next handoff. If the PR's documentation is already complete, no duplicate edit is needed; if it is incomplete or inaccurate, update the canonical source in a follow-up PR. Do not rewrite unrelated documents or create a changelog. The next implementation task must not proceed on the assumption that documentation is current until this pass is complete.

### Verification selection

| Change type | Expected verification |
|---|---|
| Pure data or domain logic | Focused unit tests, validation and regression suite |
| JSON/schema/content | Data validation and relevant loader tests |
| Dialogue, inventory or transactions | Unit/integration tests plus runtime journey when scene/input wiring is affected |
| Scene, UI, input, collision or transitions | Godot import/build/smoke tests and hands-on gameplay where automation cannot verify usability |
| Animation, camera, timing or combat feel | Automated structural checks plus owner playtest for the experiential result |
| Documentation only | Markdown/link/anchor validation and diff review |

Do not request manual testing merely to repeat assertions already proven by reliable automated checks. Do not treat a successful build as proof of correct gameplay behavior.

## Current handoff

**Current delivery:** Epic [#60 — adult character-driven scenario sandbox](https://github.com/TN13007/rpg-2d/issues/60) is the accepted product direction. Its first decomposition is created as focused Issues, ordered primarily by player journey:

1. [#61 — visual composition and Polygon2D rig spike](https://github.com/TN13007/rpg-2d/issues/61)
2. [#62 — adult CharacterProfile and runtime state](https://github.com/TN13007/rpg-2d/issues/62)
3. [#63 — workday, preparation and rest](https://github.com/TN13007/rpg-2d/issues/63)
4. [#64 — date locations and timed NPC pickup](https://github.com/TN13007/rpg-2d/issues/64)
5. [#65 — relationship and context-aware NPC reactions](https://github.com/TN13007/rpg-2d/issues/65)
6. [#66 — runtime OutfitState and layered appearance](https://github.com/TN13007/rpg-2d/issues/66)
7. [#67 — preset and sandbox two-character Scenarios](https://github.com/TN13007/rpg-2d/issues/67)
8. [#69 — compact in-session action and status UI](https://github.com/TN13007/rpg-2d/issues/69)
9. [#68 — date and park vertical-slice integration](https://github.com/TN13007/rpg-2d/issues/68)

The visual spike is first because its evidence can change the Outfit and Scenario presentation design. Some work may proceed in parallel only where dependencies and data contracts are clear.

**Supporting open Issues:** #17 Dialogue flow and #19 Shop interaction remain relevant and should be verified/reused rather than reimplemented. #49 content-reference validation, #50 typed flags, #51 typed operation outcomes and #52 versioned Save/Load remain relevant; #49/#50 now reference the new product direction, #51 no longer references the school-specific StudySession, and #52 is expanded to account for the durable Character, Relationship and Outfit state introduced by #60.

**Temporarily on hold:**
- [#45 — school-life foundation Epic](https://github.com/TN13007/rpg-2d/issues/45) is superseded as a product roadmap; completed generic foundations #46–#48 remain valid.
- [#33 — assigned-seat classroom journey](https://github.com/TN13007/rpg-2d/pull/33) remains Draft and is marked On hold.
- [#59 — school-life gameplay-loop exploration](https://github.com/TN13007/rpg-2d/pull/59) remains Draft and is marked On hold.
- [#20 — Gift interaction](https://github.com/TN13007/rpg-2d/issues/20), [#21 — old interaction parent Epic](https://github.com/TN13007/rpg-2d/issues/21) and [#42 — multiple nearby NPC target-selection test](https://github.com/TN13007/rpg-2d/issues/42) are marked On hold because they are not required to prove the first A/B vertical slice.

GitHub does not expose a native paused Issue state or an existing `on-hold` label in this repository. The deferred Issues therefore remain open with an explicit title/body status note; the two school PRs remain Draft. No history or completed foundation work was deleted.

**Current handoff:** [#62 — adult CharacterProfile and runtime state](https://github.com/TN13007/rpg-2d/issues/62) is complete and merged in [PR #71](https://github.com/TN13007/rpg-2d/pull/71) at `d257414`. PR [#73 — grid exploration and World Map navigation](https://github.com/TN13007/rpg-2d/pull/73) remains open and unmerged on `feat/issue-63-daily-routine`. It is under the scope and scene-ownership reset defined in [Project Scope & Architecture Reset](Docs/Design/ProjectScopeAndArchitectureReset.md). The three map scenes must remain independent scene resources, each with its own serialized `TileMapLayer` layout visible in the Editor; shared `TileSet` and controller code are allowed, but scene inheritance, runtime map population and `[Tool]` preview generation are not substitutes. The current repair adds distinct authored layouts and an integration assertion for all three scenes; CI and owner Editor inspection remain separate verification gates.

**Next player-facing proof:** complete one playable daily routine using the existing `WorldClock`, `DailyRoutine`, `PlayerData` and `CharacterRuntimeState`: enter/leave the house, perform the concrete Work action, rest, and advance to the next day. Keep each action's rules in the existing domain owner; do not introduce a generic Activity/Condition/Effect/Location/Event framework. After that, connect the NPC/date Scenario journey. Combat remains part of the broader game direction but is a separate proof milestone, not a reason to expand the first daily-life slice prematurely.

PR [#70 — visual composition and Polygon2D rig spike](https://github.com/TN13007/rpg-2d/pull/70) remains open and unmerged; its SVG illustration has not received owner visual approval. Do not encode body/proportion variants or commit to a production art pipeline until the owner accepts the visual evidence.

**Previous foundation delivery:** PR [#56 — session-scoped ShopState](https://github.com/TN13007/rpg-2d/pull/56) is merged into `main` at `96e2571`; Issue #47 is closed after automated verification and owner playtesting. The owner confirmed Shop stock and player Inventory persist through the tested scene flow.

## Learning evidence

Learning evidence is separate from delivery acceptance. Capture it only when it is demonstrated and useful; it must not block implementation or force a separate lesson into every task.

```text
YYYY-MM-DD — Issue / topic
Learning: Not assessed / Needs practice / With support / Independent
Evidence: what the learner explained, changed or verified independently
Remaining gap: one specific concept or skill
Next practice: one small exercise
```

Do not keep a chronological session log. Issues and PRs retain delivery history; this file keeps only the current handoff and meaningful learning evidence.
