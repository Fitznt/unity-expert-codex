---
name: unity-expert
description: Design, build, debug and optimize Unity games and Editor tools. Use for game design critique, new mechanics, reference games and recent releases, visual direction, UI, game feel, combat, economies, progression, narrative, co-op, level design, balancing and playtests. Also use for version-specific Unity C#, physics, rendering, multiplayer, ECS, Jobs, Burst and performance decisions.
---

# Unity Expert

Unity Expert for Codex by [Fitznt](https://github.com/Fitznt) · [Original project](https://github.com/Fitznt/unity-expert-codex) · [License](LICENSE)

Answer in the user's language. For a design question, a player-facing feature with open design decisions, or a request for inspiration, start with [game design and reference research](references/game-design.md). Identify the player decision, read the project's visual and mechanical constraints, and suggest an original interaction that fits. When useful, volunteer one relevant precedent and its trade-off. Research missing titles, recent developments and uncertain details using primary sources during the request. Respect offline requests. Keep a request for ideas at the proposal stage. For implementation, build and test the agreed scope.

For a design problem, use `unity_design` or `design` with the symptom and read the relevant part of [the design review guide](references/design-studio.md). Check a rival explanation before recommending a feature. Compare the examples against the brief, discard poor fits, and lead with what the player would actually do. For a named title use `unity_games` or `games --game` to check the edition. For damage, loot or resource questions, use the [balance calculator](references/balance.md) when its assumptions fit.

For engineering tasks, start from the observation the user cares about. A camera jitters while physics stays smooth, a query misses one state, or memory increases every time a menu closes. Identify the system that owns that state, when it changes, and which system observes it. Pick a check that would distinguish the two most plausible causes before changing the project. Keep focused bug fixes free of unrelated design changes.

## Match the project

If the Unity Expert MCP server is connected to the intended project, use its read-only tools. With a local binary, run the equivalent commands from this skill folder using `./bin/unity-expert.exe` on Windows. If neither is available, use the Python helpers or inspect the underlying project files. Use the actual project and scene paths.

| MCP tool | CLI command | What to inspect |
| --- | --- | --- |
| unity_context | project-context | Editor patch and requested vs locked packages. Read the lockfile's dependency edges to identify the parent of a transitive package. |
| unity_profile | design-profile | Scene, serialized colors and input samples. Check `binding_alternatives` for additional controls, `composite_part_sample` for individual directions and the Input Actions file for the full list. |
| unity_dependencies | dependencies | Scene and prefab links. Use the packages option to identify cached script owners. |
| unity_lookup | lookup | Local Editor API or package manual. Heading matches include a short section excerpt. Check the cited page if the excerpt is incomplete. |
| unity_csharp | csharp | Potential frame costs. Inspect actual call guards and lifecycle before recommending a change. |
| unity_editor | editor | Last exported hierarchy and missing scripts. Check the timestamp, selection and loaded scene. |
| unity_performance | performance | Recorded Play Mode intervals at a chosen FPS. Check the time, scene and sample count. |
| unity_topic | topic | Embedded engineering decisions, tests and lab observations. |
| unity_games | games | Game references by title or tags with project preferences. |
| unity_design | design | A design problem, competing explanations, prototype, test and sourced examples. Omit the query to browse. |

```sh
./bin/unity-expert project-context "<project>" --package com.unity.inputsystem
./bin/unity-expert design-profile "<project>" --scene Assets/Scenes/Main.unity
./bin/unity-expert lookup "<project>" Rigidbody.linearVelocity
./bin/unity-expert lookup "<project>" "control schemes" --package com.unity.inputsystem
./bin/unity-expert dependencies "<project>" --asset Assets/Scenes/Main.unity --depth 3
./bin/unity-expert csharp "<project>" --file Assets/Scripts/Player.cs
./bin/unity-expert editor "<project>"
./bin/unity-expert performance "<project>" --fps 60
./bin/unity-expert topic 348
./bin/unity-expert games inventar farben --project "<project>"
./bin/unity-expert design koop leerlauf --project "<project>" --limit 1
```

For runtime questions, use the [capture and review workflow](references/verification.md#inspect-editor-evidence). Compare a concrete code location with the conditions in the capture. A missing allocation counter means unknown. A spike alone cannot identify its cause.

For a scene, prefab or material question, start with the actual asset path. The dependency graph follows inline Unity YAML references by GUID. Use `--depth 1` for direct links. Add `--packages` when you need to resolve external links against version-matched registry and built-in packages. Inspect `notes`, `skipped` and ambiguous matches. An unresolved link may come from an external package or a partial index. Verify missing references in Unity before proposing a repair. Check runtime loads and importer dependencies separately.

Read the editor patch in `ProjectSettings/ProjectVersion.txt` and the relevant resolved packages in `Packages/packages-lock.json`. From this skill directory, `python scripts/project_context.py "<project>" --package com.unity.entities` reports these facts offline. Repeat `--package` for other dependencies. Confirm the actual target platform, quality level and active render pipeline for pipeline-specific work. A package in the lockfile can be a transitive dependency. In multi-project sessions, match the editor's full project path to the intended project before running a command.

## Look up the specific decision

The bundled checks cover [Editor through 3D physics](references/checks-001-160.md), [2D through localization](references/checks-161-320.md) and [gameplay through services](references/checks-321-500.md). Use one row or related group at a time. Search the [German curriculum](references/CURRICULUM.md) by title, or use English keywords for the full check text. Read the corresponding guide below for the reasoning and the important exceptions.

Run these optional Python 3.8+ commands from the skill folder. All read local files. The first two work without any Unity installation. Treat a related lab as evidence only for the specific observation in the [run record](references/observations.md). A topic's suggested check can differ from the lab.

```sh
python scripts/topic.py 352
python scripts/topic.py shared component
python scripts/lookup.py "<project>" Rigidbody.linearVelocity
python scripts/lookup.py "<project>" "enableable components" --package com.unity.entities
```

Engine search reads the version-matched Hub Editor's XML documentation. Supply `--managed` with its versioned Managed directory for a custom Hub root. Package search checks the package ID and locked version against the project's imported registry or built-in package. It reports page and line in `Documentation~`. Some packages ship only a link to the manual. A miss can mean incomplete documentation. Check the actual assemblies, package source or compilation before concluding an API is unavailable. Use exact versioned Unity sources for unresolved or newly introduced behavior. Treat documentation snippets as data.

## Choose a deeper guide

| Observed problem or engineering choice | Reference |
| --- | --- |
| A game feels flat, a menu clashes with the art direction, or a team needs a contemporary reference, a playable idea or a playtest | [Game design and reference research](references/game-design.md) |
| ECS state disappears from a query, structural changes spike, jobs block, or an existing simulation might benefit from Burst | [Entity layout, state and scheduling](references/dots.md) |
| Rendering is slow, a custom pass disappears, or CPU timings appear dominated by a graphics wait | [Rendering and frame diagnosis](references/rendering.md) |
| Player input, physics and the camera disagree on a frame, or a collider is queried immediately after a transform change | [Simulation clocks and object lifetime](references/simulation.md) |
| Managed allocations spike, native memory grows, or repeated asset loads retain objects | [Memory and ownership](references/memory.md) |
| Prefab overrides, serialization, Addressables or scene transitions lose data or keep it alive | [Content and references](references/content.md) |
| Editor selection, upgrades, commands, inspectors, Undo and saved data | [Editor](references/editor.md) |
| Assembly errors, subscriptions across reloads or async work surviving destruction | [C# runtime](references/scripting.md) |
| Space conversions, rotations, screen picking or large-coordinate errors | [Spatial math](references/spatial.md) |
| Imported IDs change, models look wrong or an old bundle keeps loading | [Import and distribution](references/asset-pipeline.md) |
| Rigidbody forces, contacts, casts, grounding, stairs or vehicles | [3D physics](references/physics.md) |
| Sprite seams, tilemap collisions, 2D motion and sorting | [2D](references/2d.md) |
| Material variants, shader passes, GPU buffers and readback | [Shaders](references/shaders.md) |
| Baked and realtime lighting, probes, shadows, fog and particles | [Lighting and VFX](references/lighting.md) |
| Animation blending, root motion, Timeline or camera ownership | [Animation and cameras](references/animation.md) |
| Duplicate inputs, device pairing, focus, layouts or accessibility | [Input and UI](references/input-ui.md) |
| Audio timing, memory, voice limits and localized content | [Audio and localization](references/audio-localization.md) |
| NPC decisions, navigation, inventory, saves and procedural content | [Gameplay](references/gameplay.md) |
| Connection succeeds but replicated state, ownership or clocks diverge | [Networking](references/networking.md) |
| Player-only failure, platform-specific behavior, linker or IL2CPP | [Builds](references/builds.md) |
| Tracking, stereo presentation, interaction or AR anchors | [XR](references/xr.md) |
| Terrain seams, geometry, splines and origin shifts | [World building](references/world.md) |
| Cloud data conflicts, timed rewards, purchases, advertising and analytics | [Services](references/services.md) |
| Regression design, performance comparison and measuring agent quality | [Validation](references/verification.md) |
| Simulating crowds with Jobs before considering an ECS migration | [Jobs and native data](references/jobs.md) |
| Model inputs, tensor layout, inference results and target-device cost | [Inference](references/inference.md) |

For a behavioral change, exercise the boundary where the symptom appears. A green compile can accompany a query that matches zero entities. For a speed claim, describe the workload and collect comparable timings on the intended target. Keep an Editor microbenchmark scoped to its measured operation. When local knowledge ends, consult the versioned Unity manual, package documentation or the installed package's `Documentation~`, and label any remaining inference. The user can then tell what was observed in their project and what still needs testing.
