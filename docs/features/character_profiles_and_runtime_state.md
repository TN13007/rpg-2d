# Character Profiles and Runtime State

## Responsibility

The Character feature separates authored identity from mutable condition:

- `CharacterDatabase` loads and validates immutable character profiles.
- `CharacterProfile` stores adult identity, role and declared personality/preference/boundary tag references.
- `CharacterData` owns mutable runtime state for all loaded profiles in one GameSession.
- `CharacterRuntimeState` owns one character's Energy, Fatigue, Mood and current outfit reference.
- `CharacterStatusSnapshot` exposes a read-only copy for UI and other consumers.

`GameSession` stores references to `CharacterDatabase` and `CharacterData`; it rejects construction when the two objects do not reference the same authored database. `CharacterData.Database` exposes the exact database used to create its runtime states. `GameSessionHost` composes them at application startup.

## Authored data

The catalogue is `data/characters/characters.json` and uses `schemaVersion: 1`.

- `tagIds` declares the allowed stable tag IDs.
- Each profile has a unique `id`, a player-facing `displayName`, an explicit integer `age` of at least 18 and a `role` of `Player` or `Npc`.
- `personalityTags`, `preferenceTags` and `boundaryTags` contain references into `tagIds`.
- The catalogue must contain exactly one Player profile. The sample catalogue includes two distinct adult NPCs.

Loading fails with a descriptive exception for a missing/unsupported schema, missing required fields, underage or missing age, invalid role, duplicate profile/tag IDs, profile or tag IDs with leading/trailing whitespace, missing Player profile, multiple Player profiles, or empty/unknown/duplicate tag references. Invalid content is not silently skipped.

The tag registry is intentionally only an ID catalogue. It does not score compatibility, infer consent, or evaluate reactions. Relationship and context-aware NPC decisions remain in their owning future feature.

## Runtime state contract

Every loaded profile receives an independent runtime state with these defaults:

| Value | Range / values | Default | Mutation |
|---|---|---|---|
| Energy | Integer 0–100 | 100 | `TryChangeEnergy(delta)` |
| Fatigue | Integer 0–100 | 0 | `TryChangeFatigue(delta)` |
| Mood | `Calm`, `Happy`, `Upset` | `Calm` | `TrySetMood(value)` |
| Current outfit | Nullable stable ID | `null` | `TrySetCurrentOutfitId(id)` |

Energy and Fatigue mutations are additive and deterministic. A requested change that would leave the documented range is rejected and does not mutate state; values are not clamped. Mood rejects undefined enum values. A current outfit ID may be cleared with `null`; a blank ID or an ID with leading/trailing whitespace is rejected. Cross-reference validation against authored outfit definitions belongs to the Outfit feature when that catalogue exists.

The status UI reads `CharacterStatusSnapshot`. The snapshot is immutable and does not expose mutation methods. NPC personality, preferences and boundaries are authored profile data; NPC readiness/reaction is not stored in these physical/emotional values.

## Ownership and lifecycle

`CharacterData` is created once by `GameSessionHost` and retained by `GameSession`. Direct gameplay scene changes retain the same database, owner and per-character state object. Currency and Inventory remain owned by `PlayerData`; character condition is not added to that class.

## Persistence boundary

Energy, Fatigue, Mood and CurrentOutfitId are durable character state candidates for the pending versioned SaveData design. Character profiles and their declared tags remain authored content and are not copied into save data. The active Scenario's transient NPC readiness/reaction is not part of this state. This Issue does not implement serialization.

## Deliberate exclusions

- No arbitrary stat dictionary, stat catalogue or numeric Mood.
- No relationship scoring, NPC schedule, reaction evaluation or Scenario logic.
- No character creator or unrestricted body sliders.
- No body/proportion variant contract yet: the visual spike PR #70 is still awaiting owner visual review, so this feature does not encode assumptions from its current placeholder artwork.
- No outfit catalogue or visual layering implementation; only the nullable current outfit reference is reserved.
