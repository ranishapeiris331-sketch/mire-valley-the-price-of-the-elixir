# Technical Documentation

> How the project is put together. Keep this current when structure changes.

## Environment

| | |
|---|---|
| Engine | Unity 6000.6.6f1 (exact version required) |
| Render pipeline | <!-- TODO: Built-in / URP --> |
| Language | C# |
| VCS (team) | Unity Version Control (Plastic SCM) |
| VCS (personal/docs) | Git + GitHub |

## Getting a working copy

1. **Team (Unity Version Control):** use the Plastic client/workspace as usual.
2. **Personal (git):**
   ```bash
   git clone https://github.com/ranishapeiris331-sketch/mire-valley-the-price-of-the-elixir.git
   ```
   Open via Unity Hub → Add → select the repo root. Never commit `Library/`,
   `Temp/`, `Logs/` — the `.gitignore` handles this.

## Project structure

| Path | Contents |
|---|---|
| `Assets/Scenes/` | 5 scenes: ControlChamber, Factory, Elixarium, FrontOffice, Glintworks |
| `Assets/Scripts/` | All gameplay code (see table below) |
| `Assets/Prefabs/` | Reusable prefabs |
| `Assets/Art/`, `Assets/Sprites/` | Backgrounds, sprites |
| `Assets/Settings/` | Unity settings assets |
| `Packages/` | `manifest.json` — package dependencies |
| `docs/` | This documentation |

## Script reference

| Script | Responsibility | Notes |
|---|---|---|
| `PlayerController.cs` | Player movement & input | |
| `CameraFollow.cs` | Camera tracking of player | |
| `DriftingLayer.cs` | Parallax / drifting background layers | |
| `Interactable.cs` | Base for interactable objects | |
| `NPC.cs` | NPC behavior | |
| `SpeechBubble.cs` | In-world dialogue display | |
| `SceneExit.cs` | Triggers scene transitions | |
| `PlayerSpawnPoint.cs` | Marks where the player spawns per entry | |
| `ScreenFader.cs` | Fade in/out around transitions | |
| `LevelLayout.cs` | Scene layout definitions | |

<!-- TODO: for each non-obvious script, add 2–3 lines: public API, what
inspectors must be wired up, and gotchas. -->

## Conventions

- **Branches:** `feature/<name>`, `fix/<name>` (git) / task-based checkins (Plastic)
- **Commits:** present tense, one logical change per commit
- **`.meta` files:** always commit together with the asset they describe; never edit by hand
- **Scenes:** one responsibility per scene; shared logic goes in prefabs, not scene overrides
- **Naming:** PascalCase for assets and scripts; no spaces in file names

## Known quirks / gotchas

<!-- TODO: every project has them. E.g. "the Factory scene has legacy
SpriteShape config — don't touch without X". -->

## Build

<!-- TODO: exact steps to produce a working build: File → Build Settings,
scenes in build order, target platform, output folder. -->
