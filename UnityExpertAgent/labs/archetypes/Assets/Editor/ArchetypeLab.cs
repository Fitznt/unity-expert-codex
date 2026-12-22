using System;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace UnityExpertLab
{
    public struct Moving : IComponentData, IEnableableComponent {}
    public struct Waypoint : IComponentData, IEnableableComponent
    {
        public int Index;
    }

    public struct Team : ISharedComponentData
    {
        public int Number;
    }
    public struct Selected : IComponentData {}

    public static class ArchetypeLab
    {
        public static void Run()
        {
            using var world = new World("Isolated archetype experiment");
            var manager = world.EntityManager;
            var entity = manager.CreateEntity(typeof(Moving));
            using var moving = manager.CreateEntityQuery(ComponentType.ReadOnly<Moving>());

            var original = manager.GetChunk(entity);
            int before = moving.CalculateEntityCount();
            manager.SetComponentEnabled<Moving>(entity, false);
            int disabled = moving.CalculateEntityCount();
            bool stayed = manager.GetChunk(entity).Equals(original);
            manager.SetComponentEnabled<Moving>(entity, true);
            int enabled = moving.CalculateEntityCount();
            manager.AddComponent<Selected>(entity);
            bool relocated = !manager.GetChunk(entity).Equals(original);
            if (before != 1 || disabled != 0 || enabled != 1 || !stayed || !relocated)
                throw new InvalidOperationException($"Unexpected ECS state: {before}/{disabled}/{enabled}, same chunk {stayed}, relocated {relocated}");

            Debug.Log($"UNITY_EXPERT_ARCHETYPES_PASS enabled query {before}/{disabled}/{enabled}; same chunk after disabling: {stayed}; moved after adding type: {relocated}");

            var other = manager.CreateEntity(typeof(Waypoint), typeof(Team));
            manager.SetComponentData(other, new Waypoint { Index = 17 });
            var peer = manager.CreateEntity(typeof(Waypoint), typeof(Team));
            if (!manager.GetChunk(other).Equals(manager.GetChunk(peer)))
                throw new InvalidOperationException("The shared-value control requires a co-located pair.");
            manager.SetSharedComponent(other, new Team { Number = 1 });
            var split = manager.GetChunk(other);
            if (split.Equals(manager.GetChunk(peer)) || !split.Archetype.Equals(manager.GetChunk(peer).Archetype))
                throw new InvalidOperationException("Expected different partitions of one archetype.");
            manager.SetComponentEnabled<Waypoint>(other, false);
            if (manager.GetComponentData<Waypoint>(other).Index != 17 || !manager.GetChunk(other).Equals(split))
                throw new InvalidOperationException("Disabling a component should retain its data and chunk.");

            using var commands = new EntityCommandBuffer(Unity.Collections.Allocator.Temp);
            commands.AddComponent<Selected>(other);
            if (manager.HasComponent<Selected>(other))
                throw new InvalidOperationException("Deferred tag visible before playback.");
            commands.Playback(manager);
            if (!manager.HasComponent<Selected>(other) || manager.IsComponentEnabled<Waypoint>(other))
                throw new InvalidOperationException("Playback failed to preserve the expected state.");
            Debug.Log("UNITY_EXPERT_PARTITIONS_PASS same archetype, separate teams, waypoint=17, tag visible after playback");
            TestMembership();
        }

        static void TestMembership()
        {
            using var world = new World("Activity filters");
            var manager = world.EntityManager;
            using var agents = new NativeArray<Entity>(8000, Allocator.Temp);
            manager.CreateEntity(manager.CreateArchetype(typeof(Moving)), agents);
            for (int i = 0; i < agents.Length; i += 4)
                manager.SetComponentEnabled<Moving>(agents[i], false);

            using var active = new EntityQueryBuilder(Allocator.Temp).WithAll<Moving>().Build(manager);
            using var paused = new EntityQueryBuilder(Allocator.Temp).WithDisabled<Moving>().Build(manager);
            using var present = new EntityQueryBuilder(Allocator.Temp).WithPresent<Moving>().Build(manager);
            using var inclusive = new EntityQueryBuilder(Allocator.Temp).WithPresent<Moving>()
                .WithOptions(EntityQueryOptions.IncludeDisabledEntities).Build(manager);
            if (active.CalculateEntityCount() != 6000 || paused.CalculateEntityCount() != 2000 ||
                present.CalculateEntityCount() != 8000)
                throw new InvalidOperationException("Enableable component query partition mismatch.");
            manager.AddComponent<Disabled>(agents[1]);
            if (present.CalculateEntityCount() != 7999 || inclusive.CalculateEntityCount() != 8000)
                throw new InvalidOperationException("Whole-entity disabling was not distinguished from component state.");
            Debug.Log("UNITY_EXPERT_FILTERS_PASS active=6000 paused=2000 present=8000 afterDisabled=7999 inclusive=8000");
        }
    }
}
