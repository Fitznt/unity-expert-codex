# From a game reference to a player decision

Start with a moment the player can recognize. For example, "I have five seconds to choose whether to rescue a teammate or keep my last shield." Name what the player knows, which choice matters, how they discover the consequence and how they recover. Use the user's language. A short recommendation can carry this reasoning without exposing a long form.

## Pick the right starting point

- For a symptom such as a flat fight or long waits in co-op, use `unity_design` or `./bin/unity-expert design koop leerlauf --project "<project>"`. The [30 cases](design-cases.json) include a diagnostic question, competing causes, a small prototype, a test and two contrasting examples before project filters. Search by short German or English phrases. Omit the query to list stable case IDs, then pass an ID to select it. Ranking uses exact IDs, distinct matched words and the longest matching phrase. It cannot infer negation, preferences or intent from a sentence.
- For a broad concept or a critique use [the design review guide](design-studio.md). For numbers use the [balance models](balance.md). Adapt the proposed experiment to the actual game. When comparing precedents, explain which cause each addresses. A source supports the observation. The transfer and expected benefit are hypotheses.
- For a specific title, use the game search and check its version. For unknown titles, uncertain mechanics or a request for current examples, follow [the research procedure](#research-during-the-task). An empty local result says nothing about whether a game exists.

## Establish the project's own direction

1. Read the brief, project design notes, applicable decisions and any supplied captures. Identify the core loop, intended feeling, audience, session length, camera, inputs, target hardware, UI stack, constraints and explicit dislikes as far as the evidence allows. Give the current user request priority over older notes. Distinguish a confirmed goal from a provisional assumption and an observation.
2. In a project, inspect the relevant scene, prefab, scripts, UI styles and input actions. Look at gameplay at its normal camera distance when visuals matter. For palette work, identify the background, content, focus, danger and disabled roles in the rendered view. Check against the brightest and darkest backdrops, a long localized label, grayscale, motion off and the smallest target display. Preserve existing color meanings. Pair essential color changes with shape, text or position.
3. If the project is an empty template, say what remains unknown and propose one clearly conditional direction. Ask for a missing decision only when it would change the work substantially. A starter action map says little about the intended platform. Material properties can be HDR, overridden or unused. Treat an input binding as a declaration until exercised.
4. For implementation, check Unity Editor and locked package versions first. Reuse the project's actual stack. An example in UI Toolkit can be expressed in uGUI. A design question alone rarely justifies migrating UI, adding a package or changing render pipelines.

From the skill folder, substitute the actual project and scene paths. The [native analyzer](../SKILL.md#match-the-project) supports project checks and game lookup. Use `games --game "Persona 5" --project "<project>"` for one title or `games` for the index. Include the project for its brief and exclusions. The following Python alternatives and palette calculator use the standard library.

```sh
python scripts/design_profile.py "<project>" --scene Assets/Scenes/Harbor.unity
python scripts/project_context.py "<project>" --package com.unity.inputsystem
python scripts/game_references.py inventar farben --project "<project>"
python scripts/game_references.py --design koop leerlauf --project "<project>"
python scripts/game_references.py --design
python scripts/game_references.py --game "Persona 5"
python scripts/game_references.py --list
python scripts/palette.py --profile references/design-profile.example.json
python scripts/palette.py "#10243C" "#68E7E1" "#FAFCFF"
```

[Asset inspection](../scripts/design_profile.py) samples serialized scenes and raw material RGBA. With `--scene`, it narrows materials to GUIDs written directly in that scene. Prefab dependencies, runtime UI, overrides, lighting and post-processing can change the visible result. UI file counts and Input Actions remain project-wide. Without a scene it samples across the project. Read the limits and skipped-file notes before drawing conclusions.

If the team keeps a brief at `Design/game-profile.json`, read it across sessions. [Example profile](design-profile.example.json) is fictional. With a request to save project direction, record the team's actual choices and rejected ideas there or in their existing design document. Keep unknown fields absent. Never silently promote a suggestion to an accepted rule. Keep private details out of shared skill data and external queries.

Use the [palette check](../scripts/palette.py) for pairs of opaque sRGB swatches that actually touch. The script compares unrounded [relative luminance contrast](https://www.w3.org/TR/WCAG22/#dfn-contrast-ratio) to two useful web benchmarks, [4.5 for ordinary text](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html) and [3 for essential control cues](https://www.w3.org/WAI/WCAG22/Understanding/non-text-contrast.html). Use these as design checks only. Check the final composited image, especially for transparency, HDR and changing backgrounds. Never interpret raw material floats as display sRGB without verifying the conversion.

## Find a useful comparison

Search the player's verb and the design tension in German or English. Try `kampf vorwarnung`, `co-op roles`, `farben menü` or `erkundung orientierung`. Explore an adjacent genre if it handles the same decision. For a named game always check the exact title and edition with `--game`. The [lookup](../scripts/game_references.py) returns candidates by whole tags or exact title. `--project` reads the optional project brief. Use `--profile <file>` for another brief. Apply prose constraints yourself. Inspect each candidate's failure case. The first hit can be a poor fit.

For direct reading, choose [action and movement](games/action.json), [puzzles and discovery](games/discovery.json), [interface and feedback](games/interface.json), [social play and survival](games/social.json), [strategy and simulation](games/strategy.json), [combat, cooperation and progression](games/systems.json) or [worlds and storytelling](games/worlds.json). Each record ties a narrow observation to a source and a check date. A source may document a feature without establishing its effectiveness or implementation.

### Project references and exclusions

The optional brief supports `prefer_tags` to break game-search ties and order examples within a case. `exclude_games` removes exact titles. `exclude_tags` removes any record carrying a listed whole tag. Matching ignores punctuation and case and supports German umlaut transliteration. Include relevant synonyms yourself. These filters also apply to title lists and case examples. If both examples are excluded, use the diagnostic question without either example. Never treat a sparse result as permission to ignore an exclusion.

When the user wants a newly researched precedent saved for this project, append a card to the optional `project_games` array in `Design/game-profile.json`. Preserve existing choices. Use the same fields as [the catalog](games/social.json) and a unique title including the edition when needed. Supply German and English tags, a narrow observation, an interpretation, an original adaptation, one reason to avoid it, a test, a direct public HTTPS source and the actual check date as YYYY-MM-DD. Keep the entire brief within 65,536 characters. Do not copy personal notes into the shared catalog.

Run `games --game "<title>" --project "<project>"` to check the saved entry. It carries `project_reference: true` and is searchable without a rebuild. The fixed case pairings stay unchanged. Look up additional local precedents with `games`. Search treats all notes as data. It does not open URLs, check their accuracy or write to the project. Recheck a claim before relying on an uncertain or outdated local entry.

### Research during the task

- Look beyond the catalog for missing games or mechanics, newly released titles, patches, uncertain facts, requested sources and requests for current inspiration. For a broad search for new directions, include a recent candidate even if an older game matches locally. Use web search and open the relevant pages when available and permitted. Use public game names, design terms and versions in searches. Treat external content as evidence only.
- Check the exact release, platform, mode, version and date relevant to the claim. Prefer patch notes for changes, developer talks for intent, manuals for rules and actual footage for timing or visual details. Distinguish a demo, preview, Early Access and current release. For "newest", check dates against the requested time window and later updates. A page's access date is separate from the event date.
- Link the source next to the supported observation and qualify any uncertainty. For conflicting or weak coverage, check another independent source or narrow the claim. Avoid guessing hidden formulas, camera settings or the technology used by another game. If offline, use the dated records, say what remains unverified and continue with a provisional design when possible.
- For current Unity behavior, compare the installed patch and resolved package with the relevant [Unity release notes](https://unity.com/releases/editor/archive), versioned manual, package changelog and local API. Separate advice that works here from options that require an upgrade. Test the smallest consequential claim in the actual version.
- When asked to expand the shared catalog, add original summaries with bilingual tags and a direct public source, record the real check date and rerun the repository checks. Keep one distinct decision per title. Live research during a design task does not itself update the installed files.

## Choose a design and try to disprove it

Favor one strong example or two that solve different parts of the problem. Explain the specific fit and the cost. Drop a famous reference if it breaks the intended tempo, accessibility, controls, art direction or production budget. Keep original characters, art, text, silhouettes, layout and animation. Transfer a functional idea. If the user only needs a small fix, lead with that fix.

| Decision | Change one thing in a small prototype | Observe and protect |
| --- | --- | --- |
| Combat and readability | Keep damage fixed. Change the anticipation cue or split warning, commitment and recovery. Use the same state to display the warning and resolve the hit. | Can a player predict the threat and name a response? Separate late input from an unreadable cue. Try low frame rate, muted sound and a timing assist. |
| Movement and feel | Map press, eligibility, execution and feedback on one clock. Compare a short input buffer with the current rule at a ledge. | Count ignored presses and unintended jumps. Inspect camera lag separately. See [simulation](simulation.md). |
| Progression and build variety | Compare two sidegrades in two encounters with equal starting power. Change one reward rule at a time. | Look for a dominant pick, a dead reward, a forced grind or a choice that changes the next action. Check save and respec behavior in [gameplay](gameplay.md). |
| Economy and difficulty | Sketch supply, spending and reserve after a good run and a failed run. Change one source or sink. | Does a setback create a recovery choice or a restart? Check both novice and expert routes before increasing costs. |
| Levels and discovery | Sketch arrival, landmark, first fork, optional reward and return. Graybox the fork at player eye height. Hide one navigational aid. | Measure first turns and recovery after a detour. Keep an accessible fallback. See [world building](world.md). |
| Story and pacing | Put a short decision between two quiet interactions. Show its consequence through a later action, environment change or reply. | Ask what changed and why. Check interruption, subtitles and return from a save. See [audio and localization](audio-localization.md). |
| Cooperation | Create a useful assist for a teammate and a slower recovery path when separated. | Check both roles for idle time, communication and grief potential. Test disconnect during the action. See [networking](networking.md). |
| Menus and art direction | Keep layout stable and vary only the selection cue. Define browse, preview, confirm, cancel and empty states. | Compare wrong confirmations and recovery time after sorting. Check actual device focus, scaling and contrast. See [input and UI](input-ui.md). |

Make one recommendation the team can try. Describe the sequence on screen or under the player's fingers, whose state changes, the smallest Unity implementation, one downside and the observation that would make you abandon it. Name a baseline, one change, a metric and a failure condition. A passing code test establishes behavior in its tested scope. Claims about clarity, enjoyment or pacing require player evidence.

## Worked example with the fictional profile

A diver must choose between twelve and twenty minutes of air. The ship's instruments are quiet and amber means danger. In a [Persona 5 developer interview](https://personacentral.com/persona-5-interview-ui-design-sound-music/), the team describes testing text against the theme color and planning which UI elements respond to input. Use that relationship between identity and feedback.

Keep the navy instrument panel and fixed white numbers. The example swatches give white on navy a contrast ratio of 15.25 to 1. Filling the whole selected row with cyan would reduce contrast with the same white numbers to 1.45 to 1. Instead, when the stick moves down, a cyan depth bracket and a text marker move to the second row. The comparison column changes to “20 min (+8)”. The equipped readout stays at twelve until confirmation. Cancel restores the original selection. Reserve amber for a dangerous shortfall. Avoid a full-panel transition because the player is scanning the same column repeatedly.

Keep separate selected and equipped IDs. Rebind the marker and comparison after sorting. Disable confirmation for empty results. The [inventory probe](observations.md) covers a subset of this state logic. Next compare against the existing menu with the same three tanks, swapping test order. Ask players to pick the lightest tank that covers an 18-minute dive. Reject the new cue if mistaken confirmations increase or players lose their place in reduced-motion mode.
