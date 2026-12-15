# Requirements — Mire Valley: The Price of the Elixir

> Testable statements of what the game must do. Write each so someone could
> verify it — if you can't test it, it's not a requirement.

## Functional requirements

### Player & camera
- **FR-1:** The player character moves with <!-- TODO: keys --> at a speed of <!-- TODO -->.
- **FR-2:** The camera follows the player without showing areas outside the level bounds.
- **FR-3:** The player can interact with flagged objects/NPCs using <!-- TODO: key -->.

### Dialogue & NPCs
- **FR-4:** When the player interacts with an NPC, a speech bubble appears with the NPC's line.
- **FR-5:** Dialogue advances with <!-- TODO: input --> and cannot be skipped past accidentally mid-line.
- **FR-6:** Each NPC has at least <!-- TODO: N --> lines of dialogue per scene.

### Scene transitions
- **FR-7:** Walking into a designated exit triggers a fade-out → scene load → fade-in.
- **FR-8:** The player spawns at the correct entry point for the direction they came from.
- **FR-9:** No scene transition may drop the player out of bounds or inside geometry.

### Audio & visuals
- **FR-10:** <!-- TODO: e.g. Ambient loops per scene with seamless crossfade. -->

## Non-functional requirements

- **NFR-1:** Runs at 60 FPS on a mid-range laptop (integrated graphics OK).
- **NFR-2:** All art imports correctly on a fresh clone of the repo (no missing-prefab errors).
- **NFR-3:** Project opens cleanly in Unity 6000.6.6f1 with zero console errors.
- **NFR-4:** <!-- TODO: e.g. Build size target, load time target. -->

## Verification

Each requirement gets checked in the [Testing Plan](../process/testing-plan.md)
and linked to a GitHub issue when it fails.

## Change log

| Date | Requirement | Change | Why |
|---|---|---|---|
| | | | |
