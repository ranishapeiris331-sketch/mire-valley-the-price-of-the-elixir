# Game Design Document (GDD) — Mire Valley: The Price of the Elixir

> The living rulebook of the game. When code and this doc disagree, one of them
> is wrong — update both.

## 1. Game overview

- **Genre:** 2D narrative adventure / exploration
- **Perspective:** 2D side/top view (see `PlayerController`, `CameraFollow`)
- **Reference games:** <!-- TODO: "plays like X meets Y" -->

## 2. World & locations

Current scenes in `Assets/Scenes/`:

| Scene | Purpose | Status |
|---|---|---|
| `ControlChamber` | <!-- TODO --> | 🟡 |
| `Factory-Scene` | <!-- TODO --> | 🟡 |
| `Level2_Elixarium` | <!-- TODO --> | 🟡 |
| `Level2_FrontOffice` | <!-- TODO --> | 🟡 |
| `Level2_Glintworks` | <!-- TODO --> | 🟡 |

## 3. Characters

### Player
<!-- TODO: who do you play, what can they do? -->

### NPCs (art exists in `Assets/`)

| NPC | Role in story | Where found | Dialogue topics |
|---|---|---|---|
| Mira (Alchemist) | <!-- TODO --> | <!-- TODO --> | <!-- TODO --> |
| Ember | | | |
| Brask (Foreman) | | | |
| Glint | | | |
| Old Tinker | | | |
| Pipefitter | | | |

## 4. Core mechanics

### Movement & camera
- Player movement: `PlayerController.cs`
- Camera follows player: `CameraFollow.cs`
- Parallax/drift layers: `DriftingLayer.cs`

### Interaction
- Interactables via `Interactable.cs` + `NPC.cs`
- Dialogue shown through `SpeechBubble.cs`

### Scene flow
- Transitions via `SceneExit.cs`, spawns via `PlayerSpawnPoint.cs`
- Scene fade: `ScreenFader.cs`
- Scene layout definitions: `LevelLayout.cs`

<!-- TODO: document exact input mappings (keys/buttons) and any unwritten
rules (e.g. "player spawns at the door they entered from"). -->

## 5. Story & progression

<!-- TODO: act structure, the mystery of the elixir's price, key beats per scene. -->

## 6. UI & feedback

<!-- TODO: speech bubble conventions, fader behavior, any HUD. -->

## 7. Open design questions

<!-- TODO: keep a running list. Each one ideally becomes a GitHub Issue. -->
- [ ]
