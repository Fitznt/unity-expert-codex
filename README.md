<a href="#quickstart"><img src="docs/media/unity-expert.jpg" width="100%" alt="Unity Expert for Codex by Fitznt"></a>

<p align="center">
  <a href="https://github.com/Fitznt/unity-expert-codex/releases/latest"><img src="https://img.shields.io/github/v/release/Fitznt/unity-expert-codex?display_name=tag&amp;label=release&amp;labelColor=192433&amp;color=ff995d" alt="Latest release"></a>&nbsp;
  <a href="https://github.com/Fitznt/unity-expert-codex/actions/workflows/ci.yml?query=branch%3Amain"><img src="https://github.com/Fitznt/unity-expert-codex/actions/workflows/ci.yml/badge.svg?branch=main&amp;event=push" alt="Test status on main"></a>
</p>

<p align="center"><strong>A Codex skill for debugging Unity projects and testing game ideas.</strong><br>
Check the packages you actually use, track down a stutter or plan your next playtest.</p>

<p align="center">
  <a href="https://github.com/Fitznt/unity-expert-codex/releases/latest/download/unity-expert-windows-x64.zip"><img src="docs/media/windows.svg" height="39" alt="Download the latest Windows x64 ZIP"></a>&nbsp;
  <a href="#quickstart"><img src="docs/media/setup.svg" height="39" alt="Quickstart"></a>
</p>

<p align="center"><a href="docs/README.de.md">Deutsch</a> &nbsp;·&nbsp; <a href="docs/guide.md">Guide</a> &nbsp;·&nbsp; <a href="docs/guide.md#connect-via-mcp">MCP</a> &nbsp;·&nbsp; <a href="ROADMAP.md">Roadmap</a></p>

## Why does my follow camera stutter?

<a href="docs/media/camera-en.mp4?raw=true">
  <picture>
    <source media="(prefers-reduced-motion: reduce)" srcset="docs/media/camera-still.jpg">
    <img src="docs/media/camera.webp" width="100%" alt="Unity Play Mode at one-third speed. The roadside posts jump on the left and glide past on the right with Rigidbody interpolation.">
  </picture>
</a>

**[Download Camera Lab for Unity (ZIP)](https://github.com/Fitznt/unity-expert-codex/releases/download/v0.3.1/CameraLab-6000.3.26f1.zip)** · [Source & instructions](examples/CameraLab/README.md#run-the-experiment) · [24-second video](docs/media/camera-en.mp4?raw=true) · [Frame data](docs/media/camera-samples.csv)

Watch the roadside posts at one-third speed. Both trucks travel at 12 m/s. We set physics to 20 Hz and captured 60 fps in Unity 6.3 to make the mismatch visible. On the left, the camera holds twice, then jumps 60 cm. On the right, setting the Rigidbody to **Interpolate** gives 20 cm per frame, with one physics step of delay (50 ms here).

**Try it in Unity 6000.3.26f1.** Extract the ZIP, add the `CameraLab` folder in Unity Hub and open `Assets/CameraLab.unity`. Press **Play**. Once the replay starts, pause near frame 140 and step through three frames with **+1**. [Ask Codex to explain the difference](examples/CameraLab/README.md#ask-codex).

**Does the left camera jump just once on your machine?** [Compare your three readings with the reference](https://github.com/Fitznt/unity-expert-codex/discussions/3) and share your Unity version.

<details>
<summary><strong>Try the same check in your project</strong></summary>

```text
$unity-expert My follow camera stutters. Find where the target moves and
where the camera reads its position. How can I test interpolation on the
same route without changing the physics rate?
```

In the recording, two kinematic bodies use `MovePosition` in `FixedUpdate`. The camera reads each displayed Transform in `LateUpdate` with the same offset. Compare consecutive values in the `off_x` and `on_x` columns of the CSV. Positions are in metres. [Timing guide](UnityExpertAgent/skills/unity-expert/references/simulation.md#worked-experiment-the-platform-judders-under-a-following-camera)

</details>

## Why does 72.7 FPS still feel choppy?

> $unity-expert We’re aiming for 50 FPS. Which frames missed the budget, and where should I look first?

<p>
<picture>
  <source media="(max-width: 640px)" srcset="docs/media/frame-times-mobile.svg">
  <img src="docs/media/frame-times.svg" width="100%" alt="In 100 synthetic samples, five take longer than 20 ms. The longest takes 65 ms at sample 51.">
</picture>
</p>

At 50 FPS you have **20 ms** per frame. Five intervals ran long. Sample **51** took **65 ms**, more than three times the budget. Reproduce that moment in the Unity Profiler to see which work or wait took the time.

This chart uses the [synthetic test capture](UnityExpertAgent/labs/customer-trial/frames.json). The analyzer reads exported intervals and reports the numbers. [Replay this example](docs/guide.md#replay-the-frame-chart) or [capture your own scene](docs/guide.md#capture-a-hierarchy-and-play-mode-frames).

## Quickstart

**Windows x64 · One PowerShell command**

Open PowerShell in your Unity project folder, next to `Assets`, `Packages` and `ProjectSettings`. Copy the whole block and paste it once.

```powershell
& {
    $repo = 'https://raw.githubusercontent.com/Fitznt/unity-expert-codex'
    $commit = 'd0a368279d8badfc98b0df930bfc5c958e50bdd8'
    $sha256 = 'B1A67B54551E4EB215C346195314B8969024C121212C938B42C4DBC32248C3C1'
    $url = "$repo/$commit/install.ps1"
    $script = (Invoke-WebRequest -UseBasicParsing -ErrorAction Stop -Uri $url).RawContentStream
    $script.Position = 0
    if ((Get-FileHash -InputStream $script -Algorithm SHA256).Hash -ne $sha256) {
        throw 'Installer checksum mismatch'
    }
    & ([scriptblock]::Create([Text.Encoding]::UTF8.GetString($script.ToArray())))
}
```

The command checks the [installer](https://github.com/Fitznt/unity-expert-codex/blob/d0a368279d8badfc98b0df930bfc5c958e50bdd8/install.ps1) and the pinned **v0.3.1** ZIP with SHA-256. It adds the skill and Rust analyzer to `.agents/skills/unity-expert/` and leaves existing installations untouched. The [Windows button](https://github.com/Fitznt/unity-expert-codex/releases/latest/download/unity-expert-windows-x64.zip) downloads the latest stable release. [Updates and offline setup](docs/guide.md#use-in-a-unity-project)

<details>
<summary><strong>Install manually from a ZIP or source</strong></summary>

1. Extract the [Windows x64 ZIP](https://github.com/Fitznt/unity-expert-codex/releases/latest/download/unity-expert-windows-x64.zip) for the compiled analyzer, or use the [skill folder](UnityExpertAgent/skills/unity-expert) from source.
2. Copy the entire `unity-expert` folder into `.agents/skills/` next to `Assets`. Check for `.agents/skills/unity-expert/SKILL.md`.

</details>

**Open a new Codex chat** in that project and try this prompt.

```text
$unity-expert Which Unity version and Input System package are in use?
Show the files you checked. Leave the project unchanged.
```

In one test project we found Unity `6000.3.26f1` in `ProjectSettings/ProjectVersion.txt` and Input System `1.20.0` in `Packages/packages-lock.json`. Check those files against the answer for your project.

<details>
<summary><strong>Do I need Rust, Python or an Editor plugin?</strong></summary>

The Windows ZIP includes the Rust executable. The skill works without compiling it. The optional [Python scripts](docs/guide.md#offline-lookup) support local lookups, palette checks and balance calculations. The [Editor package](UnityExpertAgent/editor-package/package.json) adds hierarchy and Play Mode exports. The [MCP server](docs/guide.md#connect-via-mcp) exposes ten read-only tools for a single project.

</details>

## What can the faster player do while they wait?

[![A climber offers a rope while their partner weighs a longer path through the valley.](docs/media/climbers.png)](UnityExpertAgent/skills/unity-expert/references/design-studio.md)

> $unity-expert My co-op partner reaches every ledge first. Give us one way to play together without taking away my choice of route.

**Try a rope.** The first climber can rig a shortcut. Their partner can take it or keep climbing. Before you build it, swap roles on the same route. If the waiting follows the role, check which action is blocking the other player.

**Playtest it.** Compare the longest wait on each run and ask the second climber why they chose their route. A shorter wait means little if one person now makes every decision.

[See the design case](UnityExpertAgent/skills/unity-expert/references/design-cases.json#L110-L118) · [Browse 84 game studies](UnityExpertAgent/skills/unity-expert/references/games) · [Add your own game brief](docs/guide.md#what-the-skill-knows)

## More problems to try

<details>
<summary><strong>Where did 2,000 of my 8,000 NPCs go?</strong></summary>

Disable the `Moving` component on every fourth NPC. How many still have the component?

| Query | Unity lab result |
| --- | ---: |
| `WithAll<Moving>()` | 6,000 active |
| `WithDisabled<Moving>()` | 2,000 paused |
| `WithPresent<Moving>()` | 8,000 present |

The paused NPCs still have their components. [Inspect the test](UnityExpertAgent/labs/archetypes/Assets/Editor/ArchetypeLab.cs#L67-L87) or [read the lab notes](UnityExpertAgent/skills/unity-expert/references/observations.md).

</details>

<details>
<summary><strong>Why does the camera shake when my Rigidbody moves smoothly?</strong></summary>

> $unity-expert My character moves the same distance each physics step. Show me when the game writes the position and when the camera reads it.

Compare a fixed camera with the follow camera on the same path. The [simulation guide](UnityExpertAgent/skills/unity-expert/references/simulation.md) explains how to log physics steps alongside rendered frames.

</details>

<details>
<summary><strong>How can one extra damage point save an entire hit?</strong></summary>

At 24 damage, an enemy with 100 HP takes five hits. At 25 damage it takes four. Use the [balance calculator](UnityExpertAgent/skills/unity-expert/references/balance.md) to find which upgrades actually change the hit count in your game.

</details>

Explore [500 Unity checks](UnityExpertAgent/skills/unity-expert/references/CURRICULUM.md), [30 design cases](UnityExpertAgent/skills/unity-expert/references/design-studio.md) and [the lab results](docs/guide.md#reproduce-the-results). The main reference is Unity 6.3 LTS.

## Community and updates

[Ask a question](https://github.com/Fitznt/unity-expert-codex/discussions/categories/q-a) · [Suggest an idea](https://github.com/Fitznt/unity-expert-codex/discussions/categories/ideas) · [Share your own example](https://github.com/Fitznt/unity-expert-codex/discussions/categories/show-and-tell)

English and German are welcome. See the [roadmap](ROADMAP.md) for what comes next. Choose **Watch → Custom → Releases** on the [repository](https://github.com/Fitznt/unity-expert-codex) for version updates.

[Report a reproducible Unity problem](https://github.com/Fitznt/unity-expert-codex/issues/new?template=unity-case.yml) with your Unity version, what you expected and what happened. Leave out private code and assets.

---

**Unity Expert for Codex by [Fitznt](https://github.com/Fitznt/unity-expert-codex)** · Free to use in commercial games. Redistribution requires credit and the [same license](LICENSE). Selling access requires prior written permission.
