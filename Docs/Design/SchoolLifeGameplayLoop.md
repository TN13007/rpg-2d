# School-Life Gameplay Loop — Design Exploration

**Status:** Exploratory proposal; not an accepted gameplay specification.  
**Related work:** [Issue #33 — assigned seat and Study Session](https://github.com/TN13007/rpg-2d/issues/33), [Epic #45 — reusable gameplay foundation](https://github.com/TN13007/rpg-2d/issues/45).  
**Purpose:** Compare useful patterns from reference games and define a small, testable direction for making school activities engaging.

This document records design hypotheses for discussion and prototyping. It does not change Issue #33's acceptance criteria, authorize a general Activity/Event framework, or describe implemented behavior. Validate the proposed loop in a small playable prototype before adding supporting architecture.

## 1. Design problem

A scheduled class should not amount to walking to a chair, acquiring a movement lock, and pressing a generic Complete button. The player needs meaningful decisions during the activity, visible progress, and a reason to care about the outcome.

The design should avoid two extremes:

- **Passive simulation:** wait for an in-game hour or advance through long blocks of text.
- **Content-heavy minigame collection:** build a completely different minigame for every school subject, multiplying implementation, balancing, UI and testing costs.

The target is a short, active lesson loop that can support different subjects and occasional classroom events without requiring a new game mode for each subject.

## 2. Reference-game patterns

The following comparison extracts high-level design patterns from the reference discussion. It is not an exhaustive mechanical audit of each title; exact game-specific details should be checked against the games before they become implementation requirements.

| Reference | Relevant pattern | Useful lesson | Cost or limitation to avoid |
|---|---|---|---|
| **Persona**, **Uma Musume: Pretty Derby**, **Princess Maker**, **Fire Emblem: Three Houses** | Activities are selected within a broader schedule; choices compete for limited time or opportunities, and events modify the result. | Make the decision about *what to do now* meaningful. Connect short activities to longer-term character growth and relationships. | Do not build a full calendar, timetable simulator or social-simulation framework before the first classroom loop is fun. |
| **Bully** | School subjects can be expressed through distinct interactive class challenges. | A lesson should ask the player to do something, not merely confirm that time passed. A distinctive challenge can make a class memorable. | A unique minigame for every subject is expensive to produce, balance and maintain. |
| **Stardew Valley**, **Skyrim**, **Monster Hunter** | Progress is closely tied to doing activities: practice, gathering, crafting or overcoming challenges. The activity loop itself provides the reason to repeat. | Tie rewards to what the player actually did. Make preparation, challenge, outcome and progression form a satisfying repeatable loop. | Do not copy the scale or grind of a large action/simulation game into a small school activity. |
| **Hogwarts Legacy** | A lesson can introduce a new ability through a short authored activity, after which the player uses that ability in the wider game. | Treat learning as useful when it changes what the player can do outside the classroom. A lesson can be a compact tutorial with an application payoff. | Avoid making classroom content disconnected from exploration and the rest of the player's journey. |
| **Pokémon** (visual presentation reference) | A seated or sleeping pose can be communicated through layered sprites rather than a bespoke full-body animation. | Use inexpensive visual composition for ordinary interactions. | Do not mistake the visual trick for the gameplay loop itself. |

### Synthesis

The strongest direction is to combine three layers:

1. **Schedule and context:** when and where the player attends, and who or what is around them.
2. **A reusable active challenge:** a small number of choices and turns that work across multiple subjects.
3. **Events and consequences:** social, academic, physical or supernatural interruptions that change the player's available choices or the outcome.

The schedule provides context; it should not be the activity. The challenge provides moment-to-moment play; events make repeated sessions less predictable. Rewards connect the lesson to the wider RPG.

## 3. Proposed player-facing loop

### Macro loop: the school day

1. The player sees an upcoming class and its assigned location.
2. The player chooses how to spend the time before class: arrive early, talk to someone, prepare an item or use another available activity.
3. The player reaches the classroom and interacts with the assigned seat during the configured class window.
4. The player starts a short lesson activity.
5. The result affects knowledge, skills, resources or relationships.
6. The player returns to the spatial RPG and can use the result elsewhere.

For the first prototype, only the classroom entry and lesson activity need to be playable. A full daily timetable, weekday calendar and pre-class activity economy are future possibilities, not prerequisites.

### Micro loop: one lesson

A lesson should take a few meaningful turns rather than simulate every minute of a real class.

| Beat | Player experience | Design purpose |
|---|---|---|
| 1. Briefing | See the topic, objective and a small hint about the challenge. | Establish what the player is trying to learn or achieve. |
| 2. Choose an approach | Select an action such as review notes, focus, ask a classmate or try a practice question. | Give the player agency and make resources matter. |
| 3. Resolve an event | A classmate, teacher, physical condition or supernatural occurrence may interrupt. | Add variation and a decision with a trade-off. |
| 4. Continue or adapt | Choose whether to keep studying, respond to the event, recover focus or change approach. | Make the session a sequence of decisions, not a linear presentation. |
| 5. Demonstrate learning | Answer a recall question, solve a short exercise or complete a subject-themed challenge. | Check whether the player can apply what was presented. |
| 6. Result | Show what improved, what was missed and any relationship or story consequence. | Make the reward legible and connect the activity to the wider game. |

A first prototype can compress this into four or five turns. Not every turn needs an interruption; an event should be a possibility that changes the rhythm, not a mandatory popup after every action.

## 4. Reuse the existing Action economy carefully

The project already has a turn-based combat direction and an Action-pool concept. This makes a turn-based lesson worth testing before creating a completely separate minigame system.

**Prototype hypothesis:** a lesson also gives the player a limited number of Actions. The player spends them on learning choices, handling interruptions or recovering from a mistake. The remaining Actions constrain what can be done before the final exercise.

Potential lesson actions:

- **Review:** reliable, modest progress.
- **Focus:** stronger progress, but may reduce flexibility or increase fatigue.
- **Ask a classmate:** gain a hint or useful information, with a relationship consequence.
- **Practice:** attempt the actual problem; higher payoff but may expose a knowledge gap.
- **Observe:** learn a pattern or gather information before committing.
- **Rest:** recover focus or reduce fatigue at the cost of lesson progress.

This is a design hypothesis, not a decision to couple Study Session to combat code. First check whether the current Action-pool rules are genuinely reusable. If they are combat-specific, prototype the same player-facing resource idea locally; extract shared code only when both features demonstrate the same semantics.

Do not add a universal Battle/Activity framework merely to make the two activities look structurally identical.

## 5. Classroom events

Events should be conditional interruptions with choices and consequences. They can be selected from a small lesson-specific pool; the first prototype does not need a general Event Bus, scheduler or universal condition language.

| Event category | Example | Possible player choices | Possible consequences |
|---|---|---|---|
| Social | A classmate asks to compare notes or passes a message. | Help, decline, or postpone until after class. | Relationship changes; spend or preserve focus/actions. |
| Conflict | Another student teases or bullies the player. | Ignore, respond, seek help from the teacher. | Changes to stress, reputation or relationships; different follow-up events may become possible. |
| Teacher | The teacher asks the player to answer unexpectedly. | Attempt an answer, ask for a hint, or admit uncertainty. | Knowledge check, confidence/focus change, teacher reaction. |
| Opportunity | The player notices a useful note or receives an optional challenge. | Investigate, accept, or stay focused on the lesson. | Extra knowledge or reward, balanced against lost time/actions. |
| Supernatural | An unusual object or magical effect appears in the classroom. | Investigate, conceal it, ask for help, or use it. | A lesson modifier, a discovery, or a story flag. |
| Physical | The player becomes tired, hungry or distracted. | Push through, use an item, or recover. | Changes to focus or the effectiveness of later actions. |

Each event definition should answer four questions:

1. **Why can it occur?** For example: this seat, this subject, a relationship threshold, a prior story flag or a controlled random chance.
2. **What does the player choose?** Prefer two or three understandable options.
3. **What changes?** State the cost and reward clearly: progress, Actions, focus, fatigue, relationship or a story flag.
4. **Can it happen again?** Define whether it is once per session, once per day, repeatable or part of a short chain.

### Event-selection guardrails

- Use a small authored pool first; start with roughly three distinct events, not dozens.
- Avoid firing an event on every turn. A quiet turn is useful breathing room.
- Avoid events that only interrupt without offering agency.
- Make the consequences understandable before or immediately after the choice.
- Prevent the same event from repeating in a way that feels like spam.
- Treat bullying carefully: provide meaningful responses and avoid making helpless victimization the only possible outcome.
- Let seat position and nearby characters influence which events are eligible, but do not require a full NPC schedule or relationship framework for the prototype.

## 6. Seat presentation

The chair does not need to become a physical object with a collision body just to show the player sitting.

A low-cost presentation approach:

1. Render the chair as a decorative sprite.
2. Keep interaction detection separate from the chair artwork (for example, a small interaction area or the existing reusable Interactable contract).
3. When the player interacts, place the seated player sprite at the authored seat position and layer it over/around the chair as required by the artwork.
4. Hide or disable the normal moving-player presentation while the seated presentation is active.
5. Restore the normal player presentation and movement when the activity ends or is cancelled.

The same composition principle can be used for sleeping: render the bed, place the player, draw the blanket over the body and keep the head on the appropriate top layer. This is a presentation technique; it should not introduce a general pose/animation framework unless more real use cases require one.

## 7. Rewards and longer-term consequences

A lesson should produce a visible outcome that matters outside the lesson. Candidate rewards include:

- Knowledge or mastery of the topic, which can unlock dialogue, choices or later challenges.
- Character attributes or skills, when the subject logically trains them.
- Relationship changes from helping, refusing, asking or responding to classmates.
- Teacher reputation, access to optional assignments or future opportunities.
- Story flags for discoveries, especially supernatural classroom events.

Do not reward every choice with a positive result. A meaningful trade-off is more interesting than a set of options that all increase a different bar. The result screen should show the player's actions and explain the outcome without overwhelming them with hidden calculations.

## 8. A deliberately small first prototype

Build one playable lesson with:

- One subject and one learning objective.
- Four or five short turns.
- A small set of reusable actions.
- A limited Action budget or equivalent visible resource.
- Three authored events: one social, one teacher-related and one supernatural (or conflict-related).
- Two or three choices per event, each with a visible trade-off.
- One final recall/practice challenge.
- A result summary with one or two meaningful rewards.

The prototype is successful if:

- The player makes meaningful decisions during the lesson rather than waiting.
- The player can explain why one choice was safer, faster or more rewarding than another.
- Events change the available decisions without derailing the whole session.
- Replaying the lesson can produce a different but understandable sequence.
- The lesson ends with a visible result that matters outside the classroom.
- The same basic activity structure could support a second subject by changing content, action tuning and event pool rather than building a completely new minigame.

If the loop is not fun with placeholder art and a small amount of content, adding more data definitions or managers will not fix it.

## 9. Boundaries with current repository work

### Issue #33 remains a separate infrastructure slice

Issue #33 explicitly covers the first classroom journey: assigned-seat interaction, class-window validation, starting one Study Session, typed outcomes, ControlLock ownership and a clean handoff to future activity content. Its non-goals explicitly exclude the study minigame.

This exploration must not silently rewrite those acceptance criteria. In particular:

- Keep the configured class window and assigned-seat validation required by Issue #33.
- Keep the injected WorldClock and token-based ControlLock contracts.
- Do not make the Study Session advance time automatically. The cost and exact point of time advancement remain a separate design decision.
- Do not add the full timetable, once-per-day attendance, general Event System, relationship manager or universal activity framework to Issue #33.
- The mini-game handoff can remain narrow until a playable lesson prototype establishes what data and lifecycle it actually needs.

The current PR should be reviewed against Issue #33 as written. Simplifying its implementation is welcome only when all explicit acceptance criteria remain satisfied.

### Keep the responsibilities distinct

| Concern | Intended owner |
|---|---|
| Class time window and assigned seat | Class definition / classroom configuration |
| Starting, completing or cancelling the activity; owning its ControlLock token | Study Session lifecycle |
| Turn choices, lesson progress and final challenge | The lesson activity itself |
| Event eligibility, choice and consequences | Initially local to the lesson prototype |
| Seated sprite composition | Classroom/player presentation |
| Long-term knowledge, relationship or story rewards | Existing or future progression owners, only when those systems are actually introduced |

These are conceptual boundaries, not a request to create one class or manager for every row.

## 10. Open design questions

Resolve these through the prototype rather than speculative infrastructure:

1. Does the existing Action pool create interesting decisions when used for a lesson, or does the lesson need a simpler resource?
2. What should a lesson primarily improve: knowledge, a character attribute, a practical ability, relationships, or a combination?
3. Should the player choose a study approach before the first turn, or discover the best approach through play?
4. How frequently should social, conflict, teacher and supernatural events occur?
5. Should the seat and neighboring students affect event eligibility or only presentation?
6. When a lesson has a time cost, should the clock advance at start, completion or by explicit activity chunks?
7. How much of the lesson should be authored content versus reusable challenge rules?

## 11. Suggested next step

Do not expand the current Study Session infrastructure to answer these questions. First create a paper prototype or a single classroom test scene for the small lesson described in Section 8. Play it repeatedly, record which choices were interesting and which were filler, then create a focused implementation Issue from the behavior that survives testing.

Only after that prototype is accepted should the team decide whether it needs reusable lesson content, event data, a shared Action-economy component or progression integration.
