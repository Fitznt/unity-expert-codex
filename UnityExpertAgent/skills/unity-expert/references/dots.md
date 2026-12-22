# DOTS: entity layout, scheduling and diagnosis

Reference scope: Entities 1.4 (docs identify 1.4.8), Collections 2.5 and Burst 1.8. Sources checked 2026-11-24. Read the exact versions in the project's package lock before choosing APIs. Entities, Entities Graphics, Unity Physics and Netcode for Entities are distinct packages. An ECS simulation can run without a renderer. For a project using GameObjects, also consider running a single measured hot loop on contiguous data using Jobs and Burst. A migration has costs in baking, debugging, interaction with managed objects, and maintaining two representations.

## Predict where entities live

An archetype is a set of component **types**. Imagine the set {Position, Energy}. Writing a new energy value updates a slot. Adding Frozen creates or uses a different archetype and transfers the entity. Entities stores each component array contiguously inside a 16 KiB chunk. A chunk can only hold one archetype and one combination of shared component values. Removing an entity can move another into its slot. Keep references by Entity within the same World. A chunk index or row offset is valid only for the iteration that produced it. [Archetypes and chunk layout](https://docs.unity3d.com/Packages/com.unity.entities@1.4/manual/concepts-archetypes.html)

| Data shape | Representation to consider | Consequence to check |
| --- | --- | --- |
| Simulation reads or writes a small value per entity | Unmanaged IComponentData | Keep hot inputs small enough to visit densely. Splitting a struct helps if systems use different fields and the access pattern changes. |
| State toggles often and systems select active entities | IEnableableComponent on an existing component | Flipping the bit preserves the payload and archetype. A disabled required component drops the entity from a normal matching query. Synchronous filtered queries can wait on writers. |
| Stable grouping across many entities | ISharedComponentData | Each distinct value combination partitions chunks. Measure chunk utilization before using a high-cardinality key such as a unique owner ID. Changing the key can relocate the entity within its archetype. |
| Per-entity variable-length records | DynamicBuffer of IBufferElementData | Inline capacity takes chunk space on each entity. Exceeding it moves the elements to external storage. Reacquire buffer references after structural changes. |
| Immutable data reused across many entities | BlobAssetReference to a blob | Keep lookup tables shared. Establish who owns the allocation and whether baking or runtime code manages its lifetime. |

Sources for these choices include [enableable components](https://docs.unity3d.com/Packages/com.unity.entities@1.4/manual/components-enableable-use.html), [shared components](https://docs.unity3d.com/Packages/com.unity.entities@1.4/manual/components-shared-introducing.html), and [dynamic buffers](https://docs.unity3d.com/Packages/com.unity.entities@1.4/manual/components-buffer-introducing.html).

## Find an agent that vanished from an update

In Entities 1.4.8 a query that requires an enabled component omits an agent once you disable that component. A wake-up system using the same filter can never see that agent again. Select the predicate the consumer means. For the batch fixture with 8,000 agents, every fourth Moving component starts paused.

| EntityQueryBuilder condition | Membership observed in the fixture |
| --- | --- |
| `WithAll<Moving>()` | 6,000 with an enabled Moving component |
| `WithDisabled<Moving>()` | 2,000 with a present, disabled Moving component |
| `WithPresent<Moving>()` | All 8,000 regardless of that component bit |
| Add the separate `Disabled` tag to one active agent, then query `WithPresent<Moving>()` | 7,999 because a whole-entity filter now applies |
| Same presence query with `EntityQueryOptions.IncludeDisabledEntities` | 8,000 including the disabled entity |

These counts assume ordinary entities in one World with no further constraints. Presence still requires the component to exist. An absent component and a present disabled component call for different reactivation logic. Check another query's shared filters, world, prefab inclusion and playback point when counts disagree. For a project with only Burst and Collections, try an [activity mask over native arrays](jobs.md) and measure the cost of applying results to GameObjects.

## Put work on the right dependency chain

For a per-entity transform, declare read-only inputs with `in`, mutable outputs with `ref`, and use an `IJobEntity` partial struct for source generation. A system scheduling with explicit job handles must carry the resulting handle forward. Jobs that use a separate native container also need explicit dependencies where ECS cannot infer hazards from component access. Complete the chain at the first point that needs the data on the main thread. A wait immediately after scheduling leaves less potential overlap. Recheck in the Profiler because tiny jobs can cost more to schedule than to run. [Job iteration](https://docs.unity3d.com/Packages/com.unity.entities@1.4/manual/iterating-data-ijobentity.html) and [scheduling](https://docs.unity3d.com/Packages/com.unity.entities@1.4/manual/systems-scheduling-jobs.html)

Use chunk iteration when a calculation needs chunk-local reductions or optional component arrays. Test optional component presence once per chunk. If the query uses enableable components, respect `useEnabledMask` and iterate through `ChunkEntityEnumerator`. Change filters operate on a component's chunk version. A chunk can qualify simply because a system had writable access. For a gameplay event that must happen exactly once for one entity, track explicit per-entity state. [Chunk iteration](https://docs.unity3d.com/Packages/com.unity.entities@1.4/manual/iterating-data-ijobchunk-implement.html) and [query filters](https://docs.unity3d.com/Packages/com.unity.entities@1.4/manual/systems-entityquery-filters.html)

An EntityCommandBuffer records work for a known playback point. A consumer scheduled before playback still sees the earlier structure. Pick a playback system by the first consumer that needs the new state. Use separate buffers for distinct parallel producers and stable sort keys when playback order matters. A temporary Entity returned by an ECB can be used by subsequent commands in that buffer. Resolve relationships within the buffer, or write a stable application identifier that the consumer can query after playback. [Entity command buffers](https://docs.unity3d.com/Packages/com.unity.entities@1.4/manual/systems-entity-command-buffers.html)

## Diagnose a swarm that stutters on state transitions

Suppose 12,000 agents independently switch between patrolling and resting. The baseline uses a normal tag added and removed on every transition. The first question is whether the cost comes from moving entities, waiting for jobs, running the state logic, or drawing the swarm.

1. Replay fixed initial data, a fixed tick count and a predetermined sequence of state transitions. Record the number of agents in each state after every tick. Capture CPU main thread, worker threads and GPU timing in a development player on the target device. Record build settings, versions, device and profiler overhead. Inspect a spike frame and an ordinary frame.
2. Locate the systems changing the tag, their playback point and the first consumer of the state. If a spike is primarily GPU time, test with equivalent rendering disabled before investing in a simulation rewrite. If the CPU trace stalls, inspect outstanding producers of the data the main thread requests.
3. In the comparison variant, give each agent the enableable state component once and change its enabled bit on transitions. Preserve the tick in which consumers observe the change. An immediate enable operation and an ECB played back at end of frame have different visibility. Check active counts and a stable checksum of resulting positions after each tick.
4. Compare distribution of frame times and time spent inside playback over multiple warmed runs. Inspect archetype and chunk occupancy. A less expensive playback marker alone does not establish a frame improvement if the query now blocks at another point. Publish measured timings with the workload. The value 12,000 is a proposed test input.

Smallest independent semantic check for the alternate representation: place the following in an Edit Mode test assembly referencing Entities and NUnit. It constructs a private World and releases it after the test. The expected results test query membership, retained component data and chunk identity. This is a source-reviewed test recipe, pending execution in a project with the matching Entities package.

```csharp
using NUnit.Framework;
using Unity.Entities;

public struct PatrolStateProbe : IComponentData, IEnableableComponent
{
    public int Waypoint;
}

public class PatrolStateProbeTests
{
    [Test]
    public void PausingPatrolRetainsWaypointAndChunk()
    {
        using var world = new World("Patrol state probe");
        var manager = world.EntityManager;
        var agent = manager.CreateEntity(typeof(PatrolStateProbe));
        manager.SetComponentData(agent, new PatrolStateProbe { Waypoint = 3 });
        using var active = manager.CreateEntityQuery(
            ComponentType.ReadOnly<PatrolStateProbe>());
        var originalChunk = manager.GetChunk(agent);

        Assert.That(active.CalculateEntityCount(), Is.EqualTo(1));
        manager.SetComponentEnabled<PatrolStateProbe>(agent, false);
        Assert.That(active.CalculateEntityCount(), Is.Zero);
        Assert.That(manager.GetComponentData<PatrolStateProbe>(agent).Waypoint,
            Is.EqualTo(3));
        Assert.That(manager.GetChunk(agent), Is.EqualTo(originalChunk));
        manager.SetComponentEnabled<PatrolStateProbe>(agent, true);
        Assert.That(active.CalculateEntityCount(), Is.EqualTo(1));
    }
}
```

## Trace stale data, memory errors and unexpected execution costs

- **Baking produces stale or duplicate data.** Bakers can execute repeatedly and in varying order. Read dependencies through Baker APIs and declare external dependencies when needed. Compare a clean open of the SubScene with incremental edits to a referenced asset. Verify both removal and replacement of that reference. [Baker dependencies](https://docs.unity3d.com/Packages/com.unity.entities@1.4/manual/baking-baker-overview.html)
- **A child jumps when switching to simulation.** `LocalTransform` is relative to its parent. Establish the coordinate space of each input. Updating a child from a world position requires conversion. `LocalToWorld` is refreshed by transform systems and may be stale during simulation. Determine the required update point before reading it. [Transform concepts](https://docs.unity3d.com/Packages/com.unity.entities@1.4/manual/transforms-concepts.html)
- **Native allocations leak or fail safety checks.** Identify the owner and last job that touches each allocation. A main-thread Temp allocation cannot be passed into a job. Dispose TempJob allocations within four frames. Dispose Persistent allocations when the owner stops using them. For containers supporting `Dispose(JobHandle)`, pass the final consumer and account for the returned disposal handle before owner teardown. [Allocator lifetimes](https://docs.unity3d.com/Packages/com.unity.collections@2.5/manual/allocator-overview.html)
- **Burst appears to do nothing.** Verify that the hot path actually schedules the intended job and that its Burst target appears in the Inspector. Inspect generated code for the intended architecture. Record Burst and safety-check settings for each run. Measure a warmed player build as Editor compilation and scheduling can distort first-frame comparisons. Generated vector instructions alone tell you little about end-to-end frame time when the job waits for memory. [Burst Inspector](https://docs.unity3d.com/Packages/com.unity.burst@1.8/manual/editor-burst-inspector.html) and [Editor settings](https://docs.unity3d.com/Packages/com.unity.burst@1.8/manual/editor-burst-menu.html)
