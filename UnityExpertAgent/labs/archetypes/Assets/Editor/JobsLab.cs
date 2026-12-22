using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace UnityExpertLab
{
    public static class JobsLab
    {
        [BurstCompile(CompileSynchronously = true)]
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

        [BurstCompile(CompileSynchronously = true)]
        struct Producer : IJobParallelFor
        {
            [WriteOnly] public NativeArray<int> Output;
            public void Execute(int index) => Output[index] = index * 3 - 1;
        }

        [BurstCompile(CompileSynchronously = true)]
        struct Consumer : IJob
        {
            [ReadOnly] public NativeArray<int> Input;
            [WriteOnly] public NativeArray<int> Sum;

            public void Execute()
            {
                int value = 0;
                for (int i = 0; i < Input.Length; i++)
                    value += Input[i];
                Sum[0] = value;
            }
        }

        public static void Run()
        {
            // A partial final batch catches loops that assume an even partition.
            const int count = 1025;
            using var data = new NativeArray<int>(count, Allocator.TempJob);
            using var sum = new NativeArray<int>(1, Allocator.TempJob);
            var handle = new Producer { Output = data }.Schedule(count, 64);
            try
            {
                handle = new Consumer { Input = data, Sum = sum }.Schedule(handle);
            }
            finally
            {
                handle.Complete();
            }
            int expected = 3 * count * (count - 1) / 2 - count;
            if (sum[0] != expected || data[count - 1] != 3 * (count - 1) - 1)
                throw new InvalidOperationException($"Job reduction expected {expected}, observed {sum[0]}");
            Debug.Log($"UNITY_EXPERT_JOBS_PASS elements={count} batch=64 sum={sum[0]} burstEnabled={BurstCompiler.IsEnabled}");
            CompareActivity();
        }

        static void CompareActivity()
        {
            const int count = 8000;
            using var activity = new NativeArray<byte>(count, Allocator.TempJob);
            using var steps = new NativeArray<int>(count, Allocator.TempJob);
            RunActivityTicks(activity, steps);
        }

        static void RunActivityTicks(NativeArray<byte> active, NativeArray<int> steps)
        {
            int count = active.Length;
            for (int i = 0; i < count; i++)
                active[i] = (byte)(i % 4 == 0 ? 0 : 1);
            var job = new AdvanceActive { Active = active, Steps = steps };
            job.Schedule(count, 64).Complete();
            int advanced = 0;
            for (int i = 0; i < count; i++)
            {
                if (steps[i] != active[i])
                    throw new InvalidOperationException($"Unexpected update at index {i}");
                advanced += steps[i];
                active[i] = 1;
            }
            job.Schedule(count, 64).Complete();
            for (int i = 0; i < count; i++)
            {
                if (steps[i] != (i % 4 == 0 ? 1 : 2))
                    throw new InvalidOperationException($"Wake-up failed at index {i}");
            }
            Debug.Log($"UNITY_EXPERT_ACTIVITY_PASS firstTick={advanced} secondTick={count}");
        }
    }
}
