# Jobs, native data and a GameObject bridge

Use this route for an expensive, independent loop over homogeneous data. Verify whether the project actually uses Entities. A project with Collections and Burst can already schedule jobs over native arrays. The examples use Unity 6000.3, Burst 1.8 and Collections 2.6. For archetype and query changes see [DOTS](dots.md).

## What belongs in the job

Consider a crowd represented by GameObjects. Keep a stable mapping from simulation slot to actor and a generation counter when slots are recycled. Copy only inputs that changed. Simulate over value data. Back on the main thread, apply outputs only to actors whose generation still matches. Include this transfer in the cost. If the measured bottleneck is skinning, rendering, animation or Transform writeback, changing the decision loop can leave frame time unchanged.

A minimal independent kernel advances a counter only for active slots. In a real simulation replace that operation with the per-agent computation. Keep the tests for paused and resumed agents.

```csharp
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

[BurstCompile]
struct AdvanceActive : IJobParallelFor
{
    [ReadOnly] public NativeArray<byte> Active;
    public NativeArray<int> Steps;

    public void Execute(int index)
    {
        if (Active[index] != 0)
            Steps[index]++;
    }
}
```

Schedule with `new AdvanceActive { Active = active, Steps = steps }.Schedule(steps.Length, 64, inputsReady)`. Ensure arrays have equal lengths. Save the returned handle and pass it to dependent jobs. Schedule independent work before completing the last consumer. A smaller batch can improve load balancing for irregular work, while extra scheduling can dominate tiny iterations. Sweep batch sizes on the target. For a very sparse population, compare a compact list of active indices. A job that scatters results through an index list needs a proven one-writer rule and a container access pattern supported by the safety system. One option is to write a dense output array and scatter during the existing presentation step.

For neighbor queries, each parallel iteration can read the previous tick's complete position array and write its own next position. Swap buffers after the last dependent job. In-place reads of neighbors while they are being updated make results depend on scheduling. With thousands of near-neighbor tests, compare a spatial index against all-pairs work before trying to tune SIMD.

## What owns the memory

The job struct is copied at schedule time. A NativeArray copied into it still views the same allocation. Changing a scalar field of the caller's job instance afterwards cannot change that scheduled job. Returning results in a field modified only on the worker loses the result. Write to an owned native output instead.

Use one owner per allocation and record every reader and writer. Two independent readers can overlap when both declare read-only access. A subsequent writer must depend on both handles. After a scheduled disposal, the storage is unavailable to new consumers. At owner teardown account for the final disposal handle. A safety exception warrants checking the data dependencies, lifetime and aliases before relaxing any checks.

For a `using var` NativeArray local, C# can reject indexer assignment with CS1654 because the value-type variable is read-only. Keep disposal in the owning scope and fill the array in a method that takes the NativeArray by value. The method writes through the view and leaves disposal to its owner. Only write when all earlier jobs accessing the allocation have completed.

## Experiments

1. Process 1,025 elements in batches of 64. Write `3*i - 1` in the producer and sum them in a dependent job. The expected total is 1,573,375. Check the last element separately to catch a dropped remainder. Repeat at lengths 0, 1, 63, 64 and 65 with an explicit empty case.
2. With 8,000 slots pause every fourth. Exactly 6,000 counters should advance. Wake all and step again. Each initially paused counter must now be one, each other counter two. Compare slot-by-slot before aggregating timings.
3. Measure a serial baseline, scheduled work, the first blocking consumer and total frame cost. Keep state, capacity and presentation equivalent. Compare warmed builds and report safety-check configuration. A Burst-enabled setting alone cannot establish that a specific path ran optimized machine code. Inspect the compiled target and worker trace.

[Parallel-for jobs](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Unity.Jobs.IJobParallelFor.html) · [Dependencies](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Unity.Jobs.JobHandle.CombineDependencies.html) · [Burst Inspector](https://docs.unity3d.com/Packages/com.unity.burst@1.8/manual/editor-burst-inspector.html)
