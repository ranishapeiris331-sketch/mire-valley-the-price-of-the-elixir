# 🌾 Mire Valley — The Price of the Elixir

<p align="center">
  <img src="Assets/Art/Level2_GlintWorks.gif" alt="Glintworks level gameplay" width="720">
</p>

A **2D narrative adventure** built in Unity, set across the connected spaces of a
town sustained by a mysterious elixir — the Elixarium, the Factory, the
Glintworks, the Front Office and the Control Chamber — and the people caught in
it: Alchemist Mira, Ember, Foreman Brask, Glint, the Old Tinker and the Pipefitter.

> **Status:** early prototype — core traversal, dialogue and scene-flow systems
> are playable across 5 scenes.

## Tech

| | |
|---|---|
| **Engine** | Unity 6000.6.6f1 |
| **Language** | C# |
| **Genre** | 2D narrative adventure / exploration |
| **Version control** | Git + Unity Version Control |

## Systems implemented

- **Player & camera** — character controller (`PlayerController`) with smooth follow camera (`CameraFollow`)
- **NPC interaction** — interactable system (`Interactable`, `NPC`) with in-world **speech-bubble dialogue** (`SpeechBubble`)
- **Scene flow** — exits with fade transitions (`SceneExit`, `ScreenFader`) and **directional spawn points** — the player enters each scene from the correct side (`PlayerSpawnPoint`)
- **Atmosphere** — parallax drifting background layers (`DriftingLayer`), hand-drawn backdrops per location
- **Data-driven scene layout** (`LevelLayout`)

## Screenshots

<p align="center">
  <img src="Assets/Elixarium_Backdrop.png" alt="Elixarium" width="420">
  <img src="Assets/Factory_Backdrop.png" alt="Factory" width="420">
</p>

## Project documentation

Full design and technical documentation lives in [`docs/`](docs/README.md):
vision & scope, game design document, requirements, technical reference,
development plan and testing plan.

---

*Personal prototype project. Code and assets in this repository are not licensed for reuse.*
