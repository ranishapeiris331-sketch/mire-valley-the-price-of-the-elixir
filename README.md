# Mire Valley – The Price of the Elixir

A 2D narrative/adventure game prototype built in **Unity 6000.6.6f1**.

> ⚠️ This is an early prototype. Systems and content change frequently.

## Overview

<!-- Fill in: one-paragraph pitch of the game. -->

Explore the mire — the Elixarium, the Factory, Glintworks and the Control Chamber —
meet its residents (Mira the alchemist, Ember, Brask, Glint, the Old Tinker…)
and uncover the price of the elixir.

## Getting started

1. Install **Unity 6000.6.6f1** (exact version matters — use Unity Hub).
2. Clone this repo, then open the project folder via Unity Hub → *Add*.
3. Open a scene from `Assets/Scenes/` and press Play.

Never commit the `Library/`, `Temp/` or `Logs/` folders — they are generated
locally and already git-ignored.

## Project layout

| Path | What lives there |
|---|---|
| `Assets/Scenes/` | Scenes (ControlChamber, Factory, Elixarium, FrontOffice, Glintworks) |
| `Assets/Scripts/` | Gameplay C# (PlayerController, NPC, Interactable, SceneExit, SpeechBubble, ScreenFader, …) |
| `Assets/Art/` | Backgrounds and art |
| `Assets/Prefabs/` | Reusable GameObjects |
| `Assets/Settings/` | Unity settings assets |
| `Packages/` | Package manifest (`manifest.json`) |
| `ProjectSettings/` | Unity project settings |

## How we track work

- **Issues** — every bug, task and design question gets an issue. Use labels like `bug`, `feature`, `art`, `design`.
- **Pull requests** — changes go through PRs so history stays readable.
- **Milestones/Projects** — group issues into prototype milestones.
- Longer design docs can live in a GitHub **wiki** or in `/Docs` here.

## Conventions

- One feature/fix per branch: `feature/<name>`, `fix/<name>`.
- Commit messages in present tense: "Add speech bubble to NPC dialogue".
- Never rename or delete `.meta` files manually — Unity pairs them with assets.

## TODO / known gaps

- [ ] Game design document
- [ ] Scene-by-scene walkthrough
- [ ] Controls & input map documentation
- [ ] Art pipeline notes (where sprites come from, naming rules)
