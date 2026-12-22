using System;
using System.Diagnostics;
using System.Globalization;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace UnityExpertLab
{
    public struct BenchmarkId : IComponentData
    {
        public int Value;
    }

    public static class ToggleBenchmark
    {
        const int Population = 1024;
        const int Groups = 4;
        const int Ticks = 16;
        const int Pairs = 6;

        public static void Run()
        {
            var structural = new double[Pairs];
            var enableable = new double[Pairs];
            for (int pair = 0; pair < Pairs; pair++)
            {
                bool bitsFirst = pair % 2 == 1;
                double first = Measure(bitsFirst);
                double second = Measure(!bitsFirst);
                structural[pair] = bitsFirst ? second : first;
                enableable[pair] = bitsFirst ? first : second;
            }

            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(Entity).Assembly);
            Debug.Log($"UNITY_EXPERT_TOGGLE_BENCH_PASS editor={Application.unityVersion} entities={package?.version} " +
                $"cpu={SystemInfo.processorType} population={Population} groups={Groups} ticks={Ticks} " +
                $"operationsPerSample={Population / Groups * Ticks} pairs={Pairs} order=alternating " +
                $"warmupTicksPerSample={Ticks} scope=main_thread_EntityManager_mutations " +
                $"units=ms_per_sample structural({Describe(structural)}) enableable({Describe(enableable)})");
        }

        static double Measure(bool bits)
        {
            using var world = new World("Toggle benchmark");
            var manager = world.EntityManager;
            ComponentType tag = bits ? ComponentType.ReadOnly<Moving>() : ComponentType.ReadOnly<Selected>();
            var archetype = manager.CreateArchetype(typeof(BenchmarkId), tag);
            using var entities = new NativeArray<Entity>(Population, Allocator.Persistent);
            manager.CreateEntity(archetype, entities);
            for (int i = 0; i < Population; i++)
                manager.SetComponentData(entities[i], new BenchmarkId { Value = i + 1 });

            using var active = manager.CreateEntityQuery(ComponentType.ReadOnly<BenchmarkId>(), tag);
            RunTicks(manager, entities, active, bits); // Two complete disable/enable cycles restore every tag.
            return RunTicks(manager, entities, active, bits) * 1000.0 / Stopwatch.Frequency;
        }

        static long RunTicks(EntityManager manager, NativeArray<Entity> entities, EntityQuery active, bool bits)
        {
            long elapsed = 0;
            var enabledGroups = new bool[Groups];
            for (int group = 0; group < Groups; group++)
                enabledGroups[group] = true;

            for (int tick = 0; tick < Ticks; tick++)
            {
                int group = tick % Groups;
                bool enable = !enabledGroups[group];
                long start = Stopwatch.GetTimestamp();
                for (int i = group; i < Population; i += Groups)
                {
                    if (bits)
                        manager.SetComponentEnabled<Moving>(entities[i], enable);
                    else if (enable)
                        manager.AddComponent<Selected>(entities[i]);
                    else
                        manager.RemoveComponent<Selected>(entities[i]);
                }
                elapsed += Stopwatch.GetTimestamp() - start;
                enabledGroups[group] = enable;
                CheckState(active, enabledGroups, tick);
            }
            return elapsed;
        }

        static void CheckState(EntityQuery active, bool[] enabledGroups, int tick)
        {
            int expectedCount = 0;
            long expectedSum = 0;
            for (int i = 0; i < Population; i++)
            {
                if (!enabledGroups[i % Groups])
                    continue;
                expectedCount++;
                expectedSum += i + 1;
            }

            using var ids = active.ToComponentDataArray<BenchmarkId>(Allocator.Temp);
            long observedSum = 0;
            foreach (var id in ids)
            {
                if (id.Value < 1 || id.Value > Population || !enabledGroups[(id.Value - 1) % Groups])
                    throw new InvalidOperationException($"Unexpected active ID {id.Value} on tick {tick}");
                observedSum += id.Value;
            }
            if (ids.Length != expectedCount || observedSum != expectedSum)
                throw new InvalidOperationException($"Tick {tick}: expected {expectedCount}/{expectedSum}, observed {ids.Length}/{observedSum}");
        }

        static string Describe(double[] samples)
        {
            Array.Sort(samples);
            int middle = samples.Length / 2;
            double median = (samples[middle - 1] + samples[middle]) / 2;
            return string.Format(CultureInfo.InvariantCulture, "median={0:F3},min={1:F3},max={2:F3}",
                median, samples[0], samples[samples.Length - 1]);
        }
    }
}
