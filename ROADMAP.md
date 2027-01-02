# Unity Expert for Codex · Roadmap

[Overview](README.md) · [Deutsch](docs/ROADMAP.de.md) · [Latest release](https://github.com/Fitznt/unity-expert-codex/releases/latest) · [Test results](https://github.com/Fitznt/unity-expert-codex/actions/workflows/ci.yml?query=branch%3Amain)

**[Join the conversation in issue #2](https://github.com/Fitznt/unity-expert-codex/issues/2)** · Tell us in English or German which Unity task you would like to try next.

## In progress

**Reproducing Camera Lab on other setups.** The reference run uses Unity `6000.3.26f1`. We are collecting examples where the camera behaves differently and checking which Unity versions and settings are involved.

[![Two trucks on the same road. Watch the white posts to compare camera motion.](docs/media/camera-still.jpg)](examples/CameraLab/README.md#run-the-experiment)

[Run Camera Lab](examples/CameraLab/README.md#run-the-experiment) and step through three frames near frame 140. The left view should jump once by 60 cm and the right should advance 20 cm per frame. [Share your results in discussion #3](https://github.com/Fitznt/unity-expert-codex/discussions/3).

## Up next

**Test the quickstart.** We want to find out where Unity developers get stuck between downloading the project and seeing their first camera comparison. [Which step needs a better explanation?](https://github.com/Fitznt/unity-expert-codex/discussions/categories/q-a)

## Later

| Idea | Goal |
| --- | --- |
| Project site | Compare camera motion in your browser, including on mobile. |
| AI tools | Run the same Unity task and compare setup, project access and results. |
| Languages | Translate the quickstart and prompts. [Which language would help you?](https://github.com/Fitznt/unity-expert-codex/issues/2) |
| Mascot | Try a climber and a robot as a project icon and on release artwork. |

## Available now

- **[GitHub Discussions](https://github.com/Fitznt/unity-expert-codex/discussions)** is open for [questions](https://github.com/Fitznt/unity-expert-codex/discussions/categories/q-a), [ideas](https://github.com/Fitznt/unity-expert-codex/discussions/categories/ideas) and [your own examples](https://github.com/Fitznt/unity-expert-codex/discussions/categories/show-and-tell). [Report reproducible bugs in Issues](https://github.com/Fitznt/unity-expert-codex/issues/new?template=unity-case.yml).
- **[Windows release v0.3.1](https://github.com/Fitznt/unity-expert-codex/releases/tag/v0.3.1)** includes the skill, Rust analyzer, ten read-only MCP tools and optional Unity Editor package.
- **[Added to `main` since v0.3.1](https://github.com/Fitznt/unity-expert-codex/compare/v0.3.1...main)** are the [PowerShell installer](README.md#quickstart), [camera comparison](README.md#why-does-my-follow-camera-stutter), [playable Unity project](examples/CameraLab/README.md) and [automated checks](docs/guide.md#reproduce-the-results).

Choose **Watch → Custom → Releases** on the [repository](https://github.com/Fitznt/unity-expert-codex) for new versions. The order of planned work can change with feedback.
