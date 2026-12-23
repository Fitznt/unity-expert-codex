# Unity Expert for Codex

**Unity Expert for Codex by [Fitznt](https://github.com/Fitznt)** · [Original repository](https://github.com/Fitznt/unity-expert-codex) · [License](LICENSE)

Use the skill for free, including to make and sell your own games. Your games do not need a credit. Share the skill or a modified version for free under the [same license](LICENSE), credit Fitznt, link to the original and mark your changes. Selling the skill, bundling it with a required purchase or charging for access requires prior written permission from Fitznt.

A community skill for Codex that helps design and build Unity games. It connects a player decision to a relevant example from another game, adapts the idea to your project, and suggests a way to test it. For engineering work it reads the project's Editor patch and package versions, looks up local APIs and checks behavior. Unity 6.3 LTS is the main reference.

**What should a selected item look like?** Suppose you are designing a quiet underwater expedition. In a [Persona 5 developer interview](https://personacentral.com/persona-5-interview-ui-design-sound-music/), the team discusses choosing text colors against the game's theme and deciding what responds to input. In the [fictional expedition palette](UnityExpertAgent/skills/unity-expert/references/design-profile.example.json), white text on a cyan highlight has a contrast ratio of just 1.45 to 1. Keep the numbers on navy, mark the selected row with a cyan depth bracket and show the change in air time before the player commits. The [Unity inventory test](UnityExpertAgent/labs/archetypes/Assets/Editor/InventoryLab.cs) checks what happens to that preview when the list changes.

**Why did my NPCs stop moving?**

For example, consider 8,000 NPCs. After pausing every fourth NPC, a movement query returns 6,000. Where did the others go? In the [Entities lab](UnityExpertAgent/labs/archetypes/Assets/Editor/ArchetypeLab.cs), the paused components still exist. A presence query returns all 8,000, while a disabled-component query returns the missing 2,000. Disabling an entire entity changes the result again. The [DOTS guide](UnityExpertAgent/skills/unity-expert/references/dots.md) shows which filter fits a wake-up system. Projects using GameObjects can try an [activity mask with Jobs](UnityExpertAgent/skills/unity-expert/references/jobs.md).

## Use in a Unity project

Copy the entire [unity-expert folder](UnityExpertAgent/skills/unity-expert) into `.agents/skills/` at the Unity project root. Confirm that `.agents/skills/unity-expert/SKILL.md` exists. Open that project in Codex and start a new chat. Try one of these prompts.

> $unity-expert Unser Rezeptmenü ist schwer lesbar. Was können wir von Persona 5 lernen? Salbeigrün steht schon für Heilung. Nutze Pergament und Pflaume, uGUI und Gamepad. Bitte erst eine Idee mit Spieltest.

> $unity-expert Find a recent co-op game with an unusual way to share information. Verify the feature against a developer source, adapt it to our exploration loop and explain when it would slow us down.

> $unity-expert Check which packages this project actually resolves. How could I simulate 8,000 NPCs with frequent state changes? Show a small correctness test before comparing speed.

> $unity-expert Warum ruckelt meine Kamera, obwohl die Spielfigur in jedem Physikschritt dieselbe Strecke zurücklegt? Prüfe, wann die Position geschrieben und gelesen wird.

> $unity-expert A prefab override looks right in the Inspector and disappears after reopening the scene. Trace the edit and prove the fix survives a reload.

## What the skill knows

The [game design guide](UnityExpertAgent/skills/unity-expert/references/game-design.md) comes with 27 sourced examples across [interface and feedback](UnityExpertAgent/skills/unity-expert/references/games/interface.json), [gameplay systems](UnityExpertAgent/skills/unity-expert/references/games/systems.json) and [worlds and storytelling](UnityExpertAgent/skills/unity-expert/references/games/worlds.json). Each separates an observed feature from a proposed explanation, original Unity adaptation, reason to avoid it and playtest. When a game, patch or recent release needs checking, the skill directs Codex to research it during the request if web access is available. The catalog is a dated snapshot. There is no background updater or model training.

To keep project decisions across chats, put your own optional brief in `Design/game-profile.json` at the project root. Use the fictional example above as a template. Define visual roles, player goals, controls and constraints. The search uses `prefer_tags` to break ties and `exclude_games` to omit titles. Codex interprets the remaining design choices. The scene scanner reads a sample of serialized data. Use a rendered screenshot or gameplay capture to judge the actual appearance.

There are also 25 detailed engineering guides and 500 decision and test entries. Search the [German curriculum](UnityExpertAgent/skills/unity-expert/references/CURRICULUM.md) or browse [project setup through physics](UnityExpertAgent/skills/unity-expert/references/checks-001-160.md), [graphics through localization](UnityExpertAgent/skills/unity-expert/references/checks-161-320.md) and [gameplay through services](UnityExpertAgent/skills/unity-expert/references/checks-321-500.md). The guides and checks are written in English. Each proposed experiment describes what to look for. The [lab record](UnityExpertAgent/skills/unity-expert/references/observations.md) identifies which specific behaviors have been observed.

## Offline lookup

Run these examples from the installed skill directory with Python 3.8 or newer. The scripts use only the standard library. In the example layout `../../..` points back to the Unity project.

```sh
python scripts/design_profile.py ../../..
python scripts/game_references.py inventar farben --project ../../..
python scripts/game_references.py --game "Split Fiction"
python scripts/game_references.py --list
python scripts/palette.py --profile references/design-profile.example.json
python scripts/topic.py 348
python scripts/topic.py Kräfte
python scripts/project_context.py ../../.. --package com.unity.burst --package com.unity.entities
python scripts/lookup.py ../../.. Rigidbody.linearVelocity
python scripts/lookup.py ../../.. "control schemes" --package com.unity.inputsystem
```

Engine lookup searches Editor XML from the matching Hub installation. For a custom Hub root, pass the versioned Managed directory via `--managed`. Package lookup uses matching documentation in the project's package cache. Some packages ship only a short index. An empty lookup means the local search found no matching entry. Check the installed implementation or versioned manual for unresolved cases.

## Reproduce the results

From the repository root, run the first command for an offline consistency check. The next two use the Unity CLI, a licensed local Editor and a disposable project. The first import can download packages. The recorded versions are CLI 1.0.1, Editor 6000.3.26f1 for the suite and 2022.3.47f1 for the additional save check. The helper uses the selected installed Editor and a new temporary directory for each run. Use `--keep` to retain the project and log. Failed runs retain their diagnostics automatically.

```sh
python UnityExpertAgent/labs/check_skill.py
python UnityExpertAgent/labs/run.py
python UnityExpertAgent/labs/run.py --save-only 2022.3.47f1
```

The offline check verifies the catalog structure, local links, bilingual lookup, project preferences, asset sampling and swatch calculations. It does not retrieve the source pages. The Unity suite checks entity storage, query filters, job dependencies, a state-change microbenchmark, coordinate spaces, animation sampling, mesh data, physics, prefab persistence, object identity, inventory selection and save migration. The inventory test uses a detached UI Toolkit tree. Test controller focus, visual readability and player reactions separately. The optional [scene probe](UnityExpertAgent/labs/editor/SceneQueries.cs) is a Unity Pipeline script for an open test project in Edit Mode. It creates and closes an additive scene. It is separate from the batch suite.

The microbenchmark times individual main-thread mutations in the Editor. Use the [verification guide](UnityExpertAgent/skills/unity-expert/references/verification.md) to compare target Player frame times or to design a controlled evaluation of agent behavior.
