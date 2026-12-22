# Memory ownership, profiling and repeatable comparisons

Applies to Unity 6.3 (6000.3). Snapshot workflow uses Memory Profiler 1.1. Addressables examples use the 2.7 documentation. Check package versions against the project lock. Sources checked 2026-11-24. The experiments below have no measured result attached.

## Choose a measurement from the symptom

| Symptom | First capture | Question the capture answers |
| --- | --- | --- |
| Frame hitches while an inventory grid refreshes | CPU Usage Timeline in a development player, across main and worker threads | Which work occupied or blocked the frame? Does collection coincide with the hitch? Which call allocated the temporary objects? |
| Memory rises each time the inventory closes | Memory Profiler snapshots taken at the same idle point across repeated cycles | Which object types or allocation groups retain more bytes or instances each cycle? What still owns them? |
| The OS terminates a player during a scene transition | Sample the memory timeline and platform memory footprint throughout the transition | When are the outgoing scene, incoming assets and temporary buffers resident simultaneously? An idle snapshot can miss the peak. |
| Memory stays high after leaving a scene | Compare object counts, used and reserved pools, and platform resident memory | Are assets still live, is capacity available for reuse, or is externally allocated memory responsible? |

The Memory module supplies frame counters and the separate Memory Profiler package inspects individual captures. Counter availability and the portion of process memory Unity can attribute vary by platform. Record the selected target, counter name and unit. A reserved pool can stay large after its used bytes fall. Driver allocations, plug-ins and OS accounting can leave gaps between Unity totals and process footprint. [Memory module counters](https://docs.unity3d.com/6000.3/Documentation/Manual/ProfilerMemory.html) and [snapshot collection](https://docs.unity3d.com/Packages/com.unity.memoryprofiler@1.1/manual/snapshots.html)

## Trace managed allocation pressure

1. Reproduce a fixed action on the target player after its initialization has settled. First capture ordinary frame timing. Inspect the slow frame's critical path, including job waits, before attributing the hitch to GC.
2. In a separate short capture, enable allocation call stacks, select a GC.Alloc sample on the allocating thread and navigate to the application call site. Look for repeated result-array creation, growing list capacity, captured lambdas, boxed values passed through interfaces, or per-frame string formatting. Make one change at the call site.
3. Repeat the timing capture with the original instrumentation settings. GC.Alloc counts newly allocated managed bytes. Objects can die before the next sample or remain live for many frames. A collection slice can run later than the allocation that created pressure. Compare bytes per operation, collection time and frame-time percentiles separately.
4. Check the other side of the trade. Reusing a List across updates leaves its high-water capacity allocated. A pool that retains every object from a one-off spike can lower temporary allocations and raise the steady memory footprint. Measure both under a workload that includes a peak and a return to baseline.

Incremental collection distributes portions of the work over several frames, subject to platform support and project configuration. Holding managed references through static events, static collections or long-lived closures keeps their targets reachable across scene changes. Identify the owning reference and the event where its lifetime should end. [Garbage collector overview](https://docs.unity3d.com/6000.3/Documentation/Manual/performance-garbage-collector.html)

## Find a native resource that survives teardown

For every suspect record the allocator or loading API, owner, other consumers, final use and matching release operation. Distinct acquisition paths can return the same visible asset while requiring different cleanup.

| Acquisition | Owner and end of lifetime |
| --- | --- |
| An instance of a material obtained through Renderer.material | Access can instantiate a material unique to the renderer. Cache the owned instance when it is created and destroy it at teardown. Re-reading the property of the same renderer generally returns its instance. Inspectors that only read asset settings can use sharedMaterial. Mutating a shared asset affects other users. |
| An object created with new Mesh, new Material or new Texture2D | Track the specific runtime-created object. Destroy it when its final consumer is done. Observe after the destruction point has passed. Do not destroy a borrowed project asset during ordinary instance cleanup. |
| A native collection or GraphicsBuffer owned by runtime code | Dispose the owner after its last consumer finishes. A container struct may have aliases to the same allocation. Establish a single disposal owner. For jobs, include the final reader or writer in the disposal dependency chain. |
| An Addressables load handle | Retain the load through all consumers and release the acquired handle once. A manual Object.Instantiate of the loaded prefab does not acquire a new Addressables reference. For an instance obtained from InstantiateAsync, pair the creation with ReleaseInstance using the instance or its handle as supported by the chosen tracking mode. AssetBundle dependencies can keep memory resident after a release. |

See [Renderer.material ownership](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Renderer-material.html), [destruction timing](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Object.Destroy.html), [native allocator disposal](https://docs.unity3d.com/Packages/com.unity.collections@2.5/manual/allocator-overview.html) and [Addressables lifetime](https://docs.unity3d.com/Packages/com.unity.addressables@2.7/manual/MemoryManagement.html).

## Worked experiment: inventory preview materials

**Hypothesis.** A preview panel spawns renderers, changes each preview's material color and destroys the renderers on close. Each open-close cycle leaves newly created Material instances alive. This predicts growth in native Material count at equivalent idle checkpoints even if managed allocations per frame are small.

1. **Fix the workload.** Use a deterministic list of items, identical material sources and repeated open-close input. Log the number created and destroyed, open and close ticks and any outstanding asynchronous loads. After close, wait for deferred destruction and pending releases. Choose a defined idle checkpoint such as the second rendered frame after these conditions hold.
2. **Establish the baseline.** Warm up once. Record snapshot A at idle, B after one further cycle and C after a further ten cycles. Compare A to B for first-use costs and B to C for continued growth. Filter Unity Objects to Material. Rank by count and size difference and inspect sample instances, incoming references and the code that acquires them. Duplicate names suggest candidates but do not establish identical ownership.
3. **Isolate the cause.** If each preview owns a unique material, keep the exact instance when creating it and destroy it on close. If every preview intentionally uses the same unmodified asset, reading the shared material can avoid a private instance. Confirm colors, rendering and any surviving preview still work across simultaneous panels. A lower material count caused by breaking rendering fails the experiment.
4. **Compare A/B builds.** Run baseline and modified builds on the same target, alternating their order across fresh process launches. Pin editor version, package lock, scripting backend, quality, render resolution and input sequence. Evaluate idle Material count growth per cycle, tracked used memory, peak transition memory and CPU frame time. Collect timing in separate runs without snapshot capture or allocation stacks. Report raw results, number of runs, spread and unresolved variance.

A stable post-warm-up count while reserved bytes plateau supports allocator reuse as one explanation. Increasing post-cleanup counts with a matching owner and acquisition path support a retention hypothesis. If Unity's object counts stabilize while process footprint keeps rising, inspect native allocation groups, graphics resources, and platform tools before changing the GC policy. [Memory Profiler comparison workflow](https://docs.unity3d.com/Packages/com.unity.memoryprofiler@1.1/manual/snapshots-comparison.html)
