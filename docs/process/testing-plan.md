# Testing Plan

> How we verify the game. Manual smoke tests for now; add automated tests when
> scripts stabilize.

## Smoke test checklist (run before every team sync / after big merges)

| # | Check | Requirement | Pass? |
|---|---|---|---|
| 1 | Project opens in Unity with zero console errors | NFR-3 | ☐ |
| 2 | Player moves in all directions in every scene | FR-1 | ☐ |
| 3 | Camera follows without showing out-of-bounds | FR-2 | ☐ |
| 4 | Interacting with each NPC shows a speech bubble | FR-4 | ☐ |
| 5 | Every scene exit transitions with fade, no hang | FR-7 | ☐ |
| 6 | Player spawns at the correct point after each transition | FR-8 | ☐ |
| 7 | No player-stuck spots / out-of-bounds access found | FR-9 | ☐ |
| 8 | Audio plays where expected | FR-10 | ☐ |

## Regression watchlist

<!-- TODO: bugs that keep coming back. Each gets a GitHub issue and a line here. -->

| Bug | Issue | Status |
|---|---|---|
| | | |

## Playtesting protocol

<!-- TODO: for M3 — who to test, what to observe (not ask), what to record. -->

## Bug reporting

File a GitHub Issue with label `bug` using this shape:

```
Title: [Scene] One-line summary
Steps: 1. … 2. … 3. …
Expected: …
Actual: …
Build/commit: <git hash or Plastic changeset>
Screenshot/video: if visual
```
