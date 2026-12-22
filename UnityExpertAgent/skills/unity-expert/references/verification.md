# Choose a test that can catch the bug

The [observations](observations.md) record individual checks already run. The decision tables give proposed experiments. A claim belongs to the exact behavior, package and environment exercised.

## Reproduce the smallest observable difference

Write an initial state, action and expected observation first. For example, start with two prefab instances, modify the collider size on one, save, reopen and inspect both the source and the modified instance. Looking at the immediate value in the Inspector misses failures that only occur on serialization.

| Failure boundary | Appropriate evidence | Common blind spot |
| --- | --- | --- |
| Pure scoring rule, inventory migration or coordinate math | Small deterministic cases, including empty input and a boundary value | An identical formula in the expected and actual paths can duplicate a bug. Derive a small expected result independently. |
| Editor import, prefab inheritance or undo | Edit Mode fixture with a disposable asset, save/reload and stable references | A value in a cached object can survive while the file remains stale. |
| Spawn timing, coroutines, controller motion or scene switching | Play Mode test observing the actual callback or state transition, with a bounded wait | Waiting an arbitrary number of rendered frames can skip the relevant fixed step. |
| Stripping, shaders, device permissions, GPU latency or memory pressure | Player build on the affected target with recorded settings and comparable content | A headless Editor can validate mesh arrays but cannot validate visible triangles, shadows or GPU timing. |

Use the project's existing test assemblies and platform filters. For a new fixture, place Editor-only dependencies in an Edit Mode assembly. Reference the runtime assembly under test. Arrange each test so a failed assertion still releases owned resources. Use a frame-yielding test only where a frame boundary matters. For an expected log, check the exact failing action and message. A successful runner exit with zero discovered cases is inconclusive. Record counts, failed names and the first actionable stack. [Unity Test Framework](https://docs.unity3d.com/6000.3/Documentation/Manual/com.unity.test-framework.html) · [Build diagnosis](builds.md)

## Evaluate a proposed speedup

Match input and final state before comparing cost. Define the timed scope explicitly. Alternate order across warmed pairs, keep the same target, power mode, build settings and instrumentation, and record spread as well as a central estimate. For frame pacing, include a high percentile using enough frames across repeatable runs. A six-sample microbenchmark is suitable for reporting its six-sample median and range. It cannot characterize tail frame latency. Verify the change still matters in the production workload with representative asset and presentation costs.

## Evaluate the skill itself

Use a fresh task and the same project snapshot for each arm. Give the same model the same time and tools, once with the skill available and once without it. Keep expected outcomes outside the prompt. Include at least one case where the suggested package is absent. A useful answer must recognize that fact, choose a compatible route and state how the result would be checked.

Score project correctness, reproduced behavior, unintended changes, and unsupported claims separately. Include failures, retries and required human interventions. A Unity experiment that proves a physical or API behavior covers one underlying fact. To report an agent success rate, retain independent task outcomes and the model configuration.
