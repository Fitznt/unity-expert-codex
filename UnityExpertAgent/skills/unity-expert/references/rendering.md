# Rendering and frame-time diagnosis

Use for missed frame budgets, unexpected render passes, GPU cost and pipeline mismatches. Sources checked against Unity 6000.3 on 2026-11-24. The procedures below are proposed experiments. Collect timings on the user's device before estimating a gain.

## Identify the renderer that produced the image

Read the Editor version and resolved URP/HDRP package version. At runtime inspect the selected quality level and `GraphicsSettings.currentRenderPipeline`. A quality level can supply its own pipeline asset. A null active asset selects Built-in. In URP inspect the renderer selected for this particular camera, the renderer data and enabled renderer features. Record whether the event is in a base camera, overlay, shadow map, reflection or editor-only view. A single material can participate in several passes. [Active render pipeline](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Rendering.GraphicsSettings-currentRenderPipeline.html) · [Pipeline feature matrix](https://docs.unity.com/en-us/engine/6000.3/manual/render-pipelines/choose-a-render-pipeline/feature-comparison)

## Locate the expensive work

For a 60 Hz target a display interval is 16.67 ms. CPU and GPU can work on different frames concurrently. Follow the dependency that delays presentation. Capture a fixed camera path on the target in a development Player. Record output size, internal render scale, quality level, graphics API, refresh rate, frame cap and VSync. Treat first-use stalls as a separate capture. For steady motion, let assets and shaders warm up, then report median and 95th-percentile frame times across the same interval. Preserve a representative slow frame and its surrounding frames.

| Observation | What to inspect next | Single-variable experiment |
|---|---|---|
| Render thread spends time in `Gfx.WaitForCommands` | Concurrent main-thread scripting, culling and job dependencies | Disable the suspected CPU work for the same camera path and compare main-thread active time. |
| Main thread waits under `Gfx.WaitForPresentOnGfxThread` | Render-thread work at the same instant, GPU duration if available, and VSync/target-frame waits | Repeat at a lower internal resolution with the same cap and inspect GPU time. A steady capped FPS can hide a change. |
| Render thread spends substantial active time submitting commands | SetPass count, draw events, extra cameras, material variants and shadow passes | Temporarily exclude one expensive renderer group or camera pass. Compare active submission time and event count. |
| GPU time grows when the view fills with transparent surfaces | Overlapping transparent draws, fragment shading, blending and render-target bandwidth | Hide the overlapping layer while holding camera, lighting and resolution constant. Reintroduce it with reduced pixel coverage. |
| A hitch occurs only on the first encounter | Look for shader creation, asset loading, upload or managed collection on that frame | Compare the first encounter with a second pass in the same run, then repeat from a fresh launch. |

Read inclusive and child markers together. A thread blocked on Present may be waiting for refresh or for the GPU. Draws, SetPass calls, vertices and shadow casters quantify different operations. Use those counters to select an experiment and measure its time separately. [CPU marker meanings](https://docs.unity3d.com/6000.3/Documentation/Manual/profiler-markers.html) · [Rendering counters](https://docs.unity3d.com/6000.3/Documentation/Manual/ProfilerRendering.html)

## Diagnose an absent effect

1. Reproduce with the affected camera, target build settings and the same renderer asset. Compare against an ordinary opaque object on the same layer to spot a camera or culling problem.
2. Step through the Frame Debugger to find the first event where the expected pixels disappear. Check camera, pass, shader, bound textures, render target, depth, stencil and blending. A correct intermediate followed by an incorrect final frame points to a later pass.
3. For a URP Render Graph effect, inspect the recorded passes and texture lifetimes in Render Graph Viewer. Trace the intended output to its consumer. If the graph drops the pass, check that the pass declares its reads and writes and that the consumer actually reads its output. If it executes, inspect its attachment and the injection point. Capture an equivalent Player frame when the issue occurs only in a build.
4. Validate a repair with the target camera, a second camera if supported, and a quality-level switch if it selects a different renderer. Measure with frame debugging disabled.

[Frame Debugger](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/graphics-performance-profiling/profile-rendering/frame-debugger/frame-debugger) · [URP Render Graph Viewer](https://docs.unity.com/en-us/engine/6000.3/manual/render-pipelines/universal-render-pipeline/customizing-urp/render-graph/view)

## Worked experiment: a fog-heavy view misses 60 Hz

Fix the camera in the affected scene. Acquire A at render scale 1.0, B at 0.7, then A again. At fixed aspect ratio B renders roughly 49% as many internal pixels before upscaling. Record GPU frame time and active CPU submission for each run. An improvement in GPU time at B with stable CPU time supports a pixel-dependent cost. Screen-space lighting, transparency and post effects are all candidates. Repeat at scale 1.0 toggling just the fog pass. Check for visible changes to depth edges, transparent particles and camera stacking. Report the cost isolated by the second test. If the GPU counter is unavailable, report that limitation and corroborate with platform capture or timings from an uncapped diagnostic run where supported.
