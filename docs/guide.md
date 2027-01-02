# Unity Expert for Codex · Guide

[Unity Expert for Codex by Fitznt](https://github.com/Fitznt/unity-expert-codex) · [Quickstart](../README.md#quickstart) · [Auf Deutsch](README.de.md) · [License](../LICENSE)

[Camera Lab](../examples/CameraLab/README.md#run-the-experiment) · [Frame chart](#replay-the-frame-chart) · [Game design](#what-the-skill-knows) · [Python](#offline-lookup) · [Rust CLI](#optional-rust-analyzer) · [Editor](#capture-a-hierarchy-and-play-mode-frames) · [MCP](#connect-via-mcp) · [Lab results](#reproduce-the-results)

## Replay the frame chart

The [frame data](../UnityExpertAgent/labs/customer-trial/frames.json) is a synthetic Play Mode export. The chart in the README plots the 100 intervals in file order. The CLI returns JSON. It uses the total elapsed time to compute effective FPS and counts only intervals strictly longer than the target frame time.

You can reproduce the chart on Windows with the [prebuilt analyzer](https://github.com/Fitznt/unity-expert-codex/releases/latest/download/unity-expert-windows-x64.zip) and a checkout of this repository. Open PowerShell 7 at the repository root. This example prompts for the executable path and creates a separate sample project in the system temporary directory. It leaves the sample there for inspection. You do not need to launch Unity.

```powershell
$analyzer = Read-Host 'Full path to unity-expert.exe'
$sample = Join-Path ([System.IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString())
$fixture = 'UnityExpertAgent/labs/customer-trial/frames.json'
$version = (Get-Content -Raw -LiteralPath $fixture | ConvertFrom-Json).editor_version
foreach ($folder in 'ProjectSettings', 'Assets', 'Packages', 'Library/UnityExpert') {
    New-Item -ItemType Directory -Path (Join-Path $sample $folder) | Out-Null
}
Set-Content -LiteralPath "$sample/ProjectSettings/ProjectVersion.txt" -Value "m_EditorVersion: $version"
Set-Content -LiteralPath "$sample/Packages/manifest.json" -Value '{"dependencies":{}}'
Copy-Item -LiteralPath $fixture -Destination "$sample/Library/UnityExpert/frames.json"
& $analyzer performance $sample --fps 50
```

Look for `over_budget = 5`, `worst_sample_1based = 51` and `frame_ms.max = 65`. The P95 and P99 values are 20 and 40 ms. The graph illustrates this example. The intervals include waits, so they cannot identify the cause of the spike. For the validation cases, see the [replay notes](../UnityExpertAgent/labs/customer-trial/README.md).

## More examples from Unity projects

A community skill for Codex that helps design and build Unity games. It connects a player decision to a relevant example from another game, adapts the idea to your project, and suggests a way to test it. For engineering work it reads the project's Editor patch and package versions, looks up local APIs and checks behavior. Unity 6.3 LTS is the main reference.

**What should a selected item look like?** Suppose you are designing a quiet underwater expedition. In a [Persona 5 developer interview](https://personacentral.com/persona-5-interview-ui-design-sound-music/), the team discusses choosing text colors against the game's theme and deciding what responds to input. In the [fictional expedition palette](../UnityExpertAgent/skills/unity-expert/references/design-profile.example.json), white text on a cyan highlight has a contrast ratio of just 1.45 to 1. Keep the numbers on navy, mark the selected row with a cyan depth bracket and show the change in air time before the player commits. The [Unity inventory test](../UnityExpertAgent/labs/archetypes/Assets/Editor/InventoryLab.cs) checks what happens to that preview when the list changes.

**Why did my NPCs stop moving?**

For example, consider 8,000 NPCs. After pausing every fourth NPC, a movement query returns 6,000. Where did the others go? In the [Entities lab](../UnityExpertAgent/labs/archetypes/Assets/Editor/ArchetypeLab.cs), the paused components still exist. A presence query returns all 8,000, while a disabled-component query returns the missing 2,000. Disabling an entire entity changes the result again. The [DOTS guide](../UnityExpertAgent/skills/unity-expert/references/dots.md) shows which filter fits a wake-up system. Projects using GameObjects can try an [activity mask with Jobs](../UnityExpertAgent/skills/unity-expert/references/jobs.md).

## Use in a Unity project

**Windows x64.** Run the [Quickstart command](../README.md#quickstart) in Windows PowerShell 5.1 or PowerShell 7 from the folder containing `Assets`, `Packages/manifest.json` and `ProjectSettings/ProjectVersion.txt`. It verifies the SHA-256 of a specific [installer revision](https://github.com/Fitznt/unity-expert-codex/blob/d0a368279d8badfc98b0df930bfc5c958e50bdd8/install.ps1) before running it. The installer checks the [v0.3.1 ZIP](https://github.com/Fitznt/unity-expert-codex/releases/tag/v0.3.1) before extraction. It installs only the skill and its compiled analyzer. It leaves Unity packages, Editor settings and `.codex` alone.

**Updates.** A second run leaves the existing skill in place. To upgrade, move your current `.agents/skills/unity-expert/` outside `.agents/skills/` as a backup. Install the desired release and compare your edits before copying them back. If a folder is missing `SKILL.md`, inspect it before moving it. The installer stops when it finds a partial installation.

**Offline on Windows.** Save the installer and matching ZIP above on your machine. Run this from the Unity project root, replacing the example paths. The same ZIP checksum applies.

```powershell
& 'C:\Downloads\install.ps1' -ArchivePath 'C:\Downloads\unity-expert-0.3.1-windows-x64.zip'
```

**Manual setup.** Extract the [Windows release](https://github.com/Fitznt/unity-expert-codex/releases/latest/download/unity-expert-windows-x64.zip) or use the [skill folder from source](../UnityExpertAgent/skills/unity-expert). Copy the entire `unity-expert` folder into `.agents/skills/` at the Unity project root. The release includes the optional Editor package separately.

After setup, confirm that `.agents/skills/unity-expert/SKILL.md` exists. Open that project in Codex and start a new chat. Try one of these prompts.

> $unity-expert Unser Rezeptmenü ist schwer lesbar. Was können wir von Persona 5 lernen? Salbeigrün steht schon für Heilung. Nutze Pergament und Pflaume, uGUI und Gamepad. Bitte erst eine Idee mit Spieltest.

> $unity-expert Find a recent co-op game with an unusual way to share information. Verify the feature against a developer source, adapt it to our exploration loop and explain when it would slow us down.

> $unity-expert Check which packages this project actually resolves. How could I simulate 8,000 NPCs with frequent state changes? Show a small correctness test before comparing speed.

> $unity-expert Warum ruckelt meine Kamera, obwohl die Spielfigur in jedem Physikschritt dieselbe Strecke zurücklegt? Prüfe, wann die Position geschrieben und gelesen wird.

> $unity-expert A prefab override looks right in the Inspector and disappears after reopening the scene. Trace the edit and prove the fix survives a reload.

## What the skill knows

The [game design guide](../UnityExpertAgent/skills/unity-expert/references/game-design.md) includes **84 sourced game studies**. Browse [action](../UnityExpertAgent/skills/unity-expert/references/games/action.json), [puzzles and discovery](../UnityExpertAgent/skills/unity-expert/references/games/discovery.json), [interface and feedback](../UnityExpertAgent/skills/unity-expert/references/games/interface.json), [social play and survival](../UnityExpertAgent/skills/unity-expert/references/games/social.json), [strategy and simulation](../UnityExpertAgent/skills/unity-expert/references/games/strategy.json), [gameplay systems](../UnityExpertAgent/skills/unity-expert/references/games/systems.json) and [worlds and storytelling](../UnityExpertAgent/skills/unity-expert/references/games/worlds.json). Each separates an observed feature from a proposed explanation, original Unity adaptation, reason to avoid it and playtest. When a game, patch or recent release needs checking, the skill directs Codex to research it during the request if web access is available. The catalog is a dated snapshot. There is no background updater or model training.

Start with a player problem using **30 design cases**. Try `design koop leerlauf` when an expert climber waits for a beginner. If traversal is the bottleneck, [PEAK](https://store.steampowered.com/app/3527290/PEAK/) suggests letting the leader prepare an easier route. If a partner waits for a resource, [Overcooked! 2](https://store.steampowered.com/app/728880/Overcooked_2/) suggests shortening a handoff. The [design review guide](../UnityExpertAgent/skills/unity-expert/references/design-studio.md) shows how to distinguish those causes and test whether the follower still makes meaningful decisions.

The [balance calculator](../UnityExpertAgent/skills/unity-expert/references/balance.md) checks fixed-damage breakpoints, the wait for a first drop with or without a guarantee, and how many runs the starting budget can finance. For example, an increase from 24 to 25 damage against 100 health saves a whole hit even though the previous four increases saved none.

To keep project decisions across chats, put your own optional brief in `Design/game-profile.json` at the project root. Use the fictional example above as a template. Define visual roles, player goals, controls and constraints. The search uses `prefer_tags` to break ties and `exclude_games` or `exclude_tags` to filter references. Save additional sourced cards under [project_games](../UnityExpertAgent/skills/unity-expert/references/game-design.md#project-references-and-exclusions) to search those titles locally without rebuilding the executable. Codex interprets the remaining design choices. The scene scanner reads a sample of serialized data. Use a rendered screenshot or gameplay capture to judge the actual appearance.

There are also 25 detailed engineering guides and 500 decision and test entries. Search the [German curriculum](../UnityExpertAgent/skills/unity-expert/references/CURRICULUM.md) or browse [project setup through physics](../UnityExpertAgent/skills/unity-expert/references/checks-001-160.md), [graphics through localization](../UnityExpertAgent/skills/unity-expert/references/checks-161-320.md) and [gameplay through services](../UnityExpertAgent/skills/unity-expert/references/checks-321-500.md). The guides and checks are written in English. Each proposed experiment describes what to look for. The [lab record](../UnityExpertAgent/skills/unity-expert/references/observations.md) identifies which specific behaviors have been observed.

## Offline lookup

Run these examples from the installed skill directory with Python 3.8 or newer. The scripts use only the standard library. In the example layout `../../..` points back to the Unity project.

```sh
python scripts/design_profile.py ../../..
python scripts/game_references.py inventar farben --project ../../..
python scripts/game_references.py --game "Split Fiction"
python scripts/game_references.py --list
python scripts/game_references.py --design
python scripts/game_references.py --design "Koop Leerlauf" --project ../../..
python scripts/balance.py loot --chance 0.1 --attempts 20 --guarantee 20
python scripts/palette.py --profile references/design-profile.example.json
python scripts/topic.py 348
python scripts/topic.py Kräfte
python scripts/project_context.py ../../.. --package com.unity.burst --package com.unity.entities
python scripts/lookup.py ../../.. Rigidbody.linearVelocity
python scripts/lookup.py ../../.. "control schemes" --package com.unity.inputsystem
```

Engine lookup searches Editor XML from the matching Hub installation. For a custom Hub root, pass the versioned Managed directory via `--managed`. Package lookup uses matching documentation in the project's package cache. Some packages ship only a short index. An empty lookup means the local search found no matching entry. Check the installed implementation or versioned manual for unresolved cases.

## Optional Rust analyzer

The [native command-line tool](../UnityExpertAgent/core) reads a project, traces file references, searches Unity documentation, reviews C# callbacks and summarizes Editor captures. It embeds 500 Unity checks, 84 game records and 30 design cases at build time. Rebuild after changing those files. All native queries run without Python. The optional balance and palette calculators and lab scripts use Python.

Build from the repository root with a stable Rust toolchain. The first build downloads the dependencies pinned in Cargo.lock.

```sh
cargo build --locked --release --manifest-path UnityExpertAgent/core/Cargo.toml
cargo test --locked --release --manifest-path UnityExpertAgent/core/Cargo.toml
```

Copy `unity-expert` (Windows `unity-expert.exe`) from `UnityExpertAgent/core/target/release/` into `.agents/skills/unity-expert/bin/` in your Unity project. Create the `bin` folder if needed. Codex will prefer this executable for supported checks. To run it directly, start in the installed skill directory and substitute your scene path. On Windows use `./bin/unity-expert.exe`.

```sh
./bin/unity-expert project-context ../../.. --package com.unity.inputsystem
./bin/unity-expert design-profile ../../.. --scene Assets/Scenes/SampleScene.unity
./bin/unity-expert lookup ../../.. Rigidbody.linearVelocity
./bin/unity-expert lookup ../../.. "control schemes" --package com.unity.inputsystem
./bin/unity-expert dependencies ../../.. --asset Assets/Scenes/SampleScene.unity --packages
./bin/unity-expert topic 348
./bin/unity-expert games inventar farben --project ../../..
./bin/unity-expert games --game "Split Fiction"
./bin/unity-expert design
./bin/unity-expert design "boss telegraph" --project ../../.. --limit 1
./bin/unity-expert csharp ../../.. --limit 20
./bin/unity-expert editor ../../..
./bin/unity-expert performance ../../.. --fps 60
```

The dependency query follows inline Unity YAML object references and resolves each GUID from sibling `.meta` files. It groups repeated references within each source file, retains cycles and lists ambiguous GUIDs. By default it follows three levels under `Assets`. Use `--depth 1` for direct links or set a depth up to 16. The optional `--packages` step checks cached registry and built-in packages against the lockfile and reports the package file and version as an endpoint.

The scan visits up to 50,000 files per indexed tree, reads up to 1 MiB per metadata file and 8 MiB per serialized asset, and reports up to 2,000 edges. Check `notes` and `skipped` for limits. Runtime loads, binary serialization, importer settings and individual subasset IDs require further inspection in Unity. An unresolved GUID can also belong to a package outside the scanned set.

### Capture a hierarchy and Play Mode frames

For Unity 6.3, open Package Manager, choose **Install package from disk** and select [editor-package/package.json](../UnityExpertAgent/editor-package/package.json). Alternatively, copy the folder into `Packages/com.unityexpert.editor`. The plugin is Editor-only.

1. Select the objects to inspect. In **Tools → Unity Expert → Inspector**, choose **Inspect and save editor.json**. Check loaded scenes, inactive objects and missing scripts.
2. Enter Play Mode, warm up, click **Start capture**, reproduce the workload, then click **Stop and save frames.json**.
3. Use `editor` and `performance` to read the latest exports in `Library/UnityExpert`. Check their capture timestamps. The tool reports nearest-rank percentiles, intervals over budget, effective FPS and available allocation counters. The [verification guide](../UnityExpertAgent/skills/unity-expert/references/verification.md#inspect-editor-evidence) explains scope and limitations.

The `csharp` command works independently of the plugin. It lists source positions and suggested measurements for frequent Unity callbacks. Confirm the runtime cost with a representative capture.

### When does the analyzer help?

In an offline trial on a small fictional project, 20 Codex agents using the skill and 10 using ordinary local tools met all four scoring criteria on their assigned questions. The trial found no improvement in answer scores. Each of the ten questions had two skill runs and one control run.

A separate task asked four fresh agents for reusable PowerShell checks of exported frame times. All four answers passed the same 13 cases. The two answers calling the installed analyzer took 8 and 9 nonblank lines. The two standalone implementations took 54 and 53. The analyzer already implements the statistics and validation. These counts describe the code a project would maintain, excluding the analyzer itself. We did not measure chat time, cost or developer productivity.

[Inspect the answers and replay the 13 cases](../UnityExpertAgent/labs/customer-trial/README.md) with Python and PowerShell 7.

### Connect via MCP

The optional stdio server binds to one Unity project at startup. It exposes [ten read-only tools](../UnityExpertAgent/skills/unity-expert/SKILL.md#match-the-project), including `unity_games` for named references and `unity_design` for design problems. Replace both paths in this example with absolute paths for your installation. Add it to the trusted project's `.codex/config.toml` and start a fresh session. Use the executable name with `.exe` on Windows. [Codex project configuration](https://developers.openai.com/codex/config-basic/) · [MCP configuration](https://developers.openai.com/codex/mcp/)

```toml
[mcp_servers.unity_expert]
command = "/path/to/project/.agents/skills/unity-expert/bin/unity-expert"
args = ["mcp", "/path/to/project"]
```

The server reads local files when called. Treat project content as data. The editor and performance tools require corresponding exports. Use the installed skill directly when MCP is unavailable. To check the stdio protocol or run the plugin in a disposable project from the repository root, use the commands below. The Editor test requires an installed, licensed Unity 6000.3.26f1.

```sh
python UnityExpertAgent/labs/check_mcp.py
python UnityExpertAgent/labs/check_game_search.py
python UnityExpertAgent/labs/check_editor.py --editor "/path/to/Unity"
```

### Compare CLI performance

Run the [comparison](../UnityExpertAgent/labs/compare_core.py) from the repository root after building. The synthetic cases need only the executable and Python. Add `--project "<project>" --lookup Rigidbody --package-lookup com.unity.inputsystem "control schemes"` to include an imported project, its matching Hub Editor and the Input System manual.

```sh
python UnityExpertAgent/labs/compare_core.py --files 10000 --runs 7
```

The original 0.1.0 Windows x64 run used Python 3.12.14, Rust 1.100.1 (GNU release build), Unity 6000.3.26f1 and Input System 1.20.0. The sample project contained one scene and one Input Actions asset. Each command ran once to warm up, then seven times in alternating order. The table shows median milliseconds including process startup, reading and output. The comparison checks the JSON values or lookup text on each run. These figures describe local analysis latency. Game frame times and Editor performance require separate profiling.

| Query | Python (ms) | Rust release (ms) |
| --- | ---: | ---: |
| Project version and packages | 50.45 | 5.96 |
| Project asset sample | 56.49 | 8.09 |
| Editor XML search | 179.68 | 26.35 |
| Input System manual search | 92.03 | 37.31 |
| Asset sample with 10,010 synthetic files | 274.74 | 47.76 |
| Selected scene with 10,010 synthetic files | 511.64 | 176.94 |

## Reproduce the results

The [CI workflow](../.github/workflows/ci.yml) runs on branch pushes and pull requests. You can also start it from [GitHub Actions](https://github.com/Fitznt/unity-expert-codex/actions/workflows/ci.yml). Open a failed job and expand the first failing step to see the input or assertion that failed.

| Job | What it checks |
| --- | --- |
| Skill and Camera Lab | Local links, design cases, balance, the 451 recorded camera samples the downloadable project and a simulated Windows release change |
| Rust and CLI on Linux and Windows | Rust unit tests, Python and Rust output comparisons, asset dependencies, MCP requests and the PowerShell frame analysis cases |
| Windows installer | A clean installation from the pinned release ZIP, corrupt archives and preservation of local edits |

The CLI checks build the executable from the checked-out source with `Cargo.lock`. The installer job downloads the published Windows ZIP separately. The Unity Editor runs described below stay local and require a licensed installation.

<details>
<summary>Run the content and CLI checks locally</summary>

Start at the repository root with Git, Python 3.12, stable Rust via rustup and PowerShell 7 on your path. Cargo may need to download the locked dependencies on the first run. The ZIP check compares the files in the download with the Git index. Stage any intended project changes before rebuilding the ZIP.

```sh
python UnityExpertAgent/labs/check_skill.py
python examples/CameraLab/check_samples.py docs/media/camera-samples.csv
python UnityExpertAgent/labs/check_camera_zip.py
python .github/scripts/test_windows_download.py
cargo +stable test --locked --release --manifest-path UnityExpertAgent/core/Cargo.toml
cargo +stable build --locked --release --manifest-path UnityExpertAgent/core/Cargo.toml
python UnityExpertAgent/labs/check_game_search.py
python UnityExpertAgent/labs/compare_core.py --runs 1 --files 100
python UnityExpertAgent/labs/check_mcp.py
python UnityExpertAgent/labs/customer-trial/replay.py
```

</details>

For the follow camera experiment, [download Camera Lab](https://github.com/Fitznt/unity-expert-codex/releases/download/v0.3.1/CameraLab-6000.3.26f1.zip) and follow its [recording check](../examples/CameraLab/README.md#verify-a-recording). The sample records positions in Play Mode and builds the replay from that run. Compare the exported CSV to the [original recording](media/camera-samples.csv). [Compare three frames with other Unity developers](https://github.com/Fitznt/unity-expert-codex/discussions/3).

<details>
<summary>Rebuild the Camera Lab ZIP after changing the example</summary>

Stage the intended files under `examples/CameraLab` and review them. From the repository root in PowerShell, package the staged project with the top-level license. Extract it into an empty folder and run the recording check there before committing the source and ZIP together.

```powershell
$tree = git write-tree
git archive --format=zip --prefix=CameraLab/ --add-file=LICENSE --output=examples/CameraLab.zip "${tree}:examples/CameraLab"
```

</details>

To test the installer offline on Windows x64, run the following command from the repository root with a local copy of the release ZIP. The test uses a temporary project and checks corrupt archives, repeat runs, partial installations and preservation of local edits.

```powershell
./UnityExpertAgent/labs/check_install.ps1 -ArchivePath 'C:\Downloads\unity-expert-0.3.1-windows-x64.zip'
```

<details>
<summary>Publish a Windows release and check the README download</summary>

1. Attach `unity-expert-X.Y.Z-windows-x64.zip` to the draft for tag `vX.Y.Z` before publishing. The ZIP must include the complete skill, license and Windows executable. Keep the versioned filename for the pinned installer.
2. On publication of a stable release, the [Windows download workflow](../.github/workflows/windows-download.yml) verifies the archive against the SHA-256 from GitHub and adds a byte-for-byte copy named `unity-expert-windows-x64.zip`. It skips prereleases, leaves matching files alone and stops on a conflict. For immutable releases, attach both names to the draft before publishing.
3. Check the [workflow result](https://github.com/Fitznt/unity-expert-codex/actions/workflows/windows-download.yml) and compare the [README download](https://github.com/Fitznt/unity-expert-codex/releases/latest/download/unity-expert-windows-x64.zip) with the versioned archive on the [latest release](https://github.com/Fitznt/unity-expert-codex/releases/latest). If the attachment arrived late or the publish event did not start a run, select **Run workflow** on `main` to check the latest release again.
4. Update the version and ZIP checksum in [install.ps1](../install.ps1) and the installer job's download URL in [CI](../.github/workflows/ci.yml). Test and publish that commit first. Then update the pinned commit ID, installer SHA-256 and version references in both quickstarts and this guide. Hash the raw script served by GitHub so local line endings do not affect the result. Keep the Windows buttons on the stable filename.

</details>

These two commands use the Unity CLI, a licensed local Editor and a disposable project. The first import can download packages. The recorded versions are CLI 1.0.1, Editor 6000.3.26f1 for the suite and 2022.3.47f1 for the additional save check. The helper uses the selected installed Editor and a new temporary directory for each run. Use `--keep` to retain the project and log. Failed runs retain their diagnostics automatically.

```sh
python UnityExpertAgent/labs/run.py
python UnityExpertAgent/labs/run.py --save-only 2022.3.47f1
```

The offline check verifies the catalog structure, local links, bilingual lookup, project preferences, asset sampling and swatch calculations. It does not retrieve the source pages. The Unity suite checks entity storage, query filters, job dependencies, a state-change microbenchmark, coordinate spaces, animation sampling, mesh data, physics, prefab persistence, object identity, inventory selection and save migration. The inventory test uses a detached UI Toolkit tree. Test controller focus, visual readability and player reactions separately. The optional [scene probe](../UnityExpertAgent/labs/editor/SceneQueries.cs) is a Unity Pipeline script for an open test project in Edit Mode. It creates and closes an additive scene. It is separate from the batch suite.

The microbenchmark times individual main-thread mutations in the Editor. Use the [verification guide](../UnityExpertAgent/skills/unity-expert/references/verification.md) to compare target Player frame times or to design a controlled evaluation of agent behavior.

## License

Use the skill for free, including to make and sell your own games. Your games do not need a credit. Share the skill or a modified version for free under the [same license](../LICENSE), credit Fitznt, link to the original and mark your changes. Selling the skill, bundling it with a required purchase or charging for access requires prior written permission from Fitznt.
