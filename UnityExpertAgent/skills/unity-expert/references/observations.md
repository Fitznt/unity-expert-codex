# Observations from the Unity Expert lab

The main run used a headless Windows Editor 6000.3.26f1, Entities 1.4.8, Burst 1.8.30 and Collections 2.6.8. Each line connects a narrow result to relevant curriculum IDs. Other experiments in the topic tables are still proposals. Within the source repository run `python UnityExpertAgent/labs/run.py` from its root. The installable skill can use this record without the lab source.

| Topic IDs | Logged probe | Observation |
| --- | --- | --- |
| 348, 352, 353, 355, 357 | ARCHETYPES | A one-entity query returned 1, 0, 1 while disabling and re-enabling Moving. The entity retained its chunk when paused and moved when a new tag type was added. |
| 347, 348, 352, 365, 367 | PARTITIONS | Two peers started in the same chunk. Assigning a different shared team split the chunks within one archetype. A disabled waypoint retained index 17. A deferred tag first appeared after playback. |
| 348, 357 | FILTERS | With 8,000 entities and every fourth Moving component paused, the enabled, disabled and present queries returned 6,000, 2,000 and 8,000. Adding the whole-entity Disabled tag to one active agent reduced presence to 7,999. Including disabled entities restored 8,000. |
| 381, 382, 383, 384, 387, 393 | JOBS | An IJobParallelFor wrote 1,025 elements in batches of 64. A dependent IJob produced 1,573,375 and the final element matched. Burst was enabled in the Editor. |
| 383, 387, 394 | ACTIVITY | With a byte activity mask, 6,000 of 8,000 counters advanced on the first tick. All advanced on the second. Every slot matched its expected value. This kernel uses Jobs, Collections and Burst without calling Entities. |
| 348, 355, 356, 420 | TOGGLE_BENCH | For 4,096 main-thread changes the six-sample median was 2.642 ms for structural tag changes and 0.523 ms for enabled-bit changes. Scope and variation are given below. |
| 24, 25, 26, 27, 28, 70, 71, 261, 477, 478 | SPACE | Rotating 90° around Y with scale (2,3,4) and translation (4,2,1) mapped local forward to point (8,2,1), vector (4,0,0) and direction (1,0,0). A half-time keyframe sampled local Z=1. Detaching retained world position. A generated triangle had a +Z normal and size (1,1,0). |
| 30, 141, 145, 146, 147, 150, 176 | QUERIES | A one-hit buffer stored one result where the full ray found two. Ignoring triggers left one solid. After moving and synchronizing it, the ray hit zero solids. A separate 2D overlap detected only the newly added 2D shape. |
| 121, 124, 126, 151 | FORCES | A 2 kg body with gravity and damping off received input 10 along X for one scripted step of 0.02 s. Force, Acceleration, Impulse and VelocityChange gave 0.1, 0.2, 5 and 10 m/s from rest. |
| 81, 89, 90, 96 | PREFAB | After a scene save and reopen the overridden instance had size 3 on each axis, the source retained size 1 and the prefab reference still resolved. |
| 95, 96, 97 | IDENTITY | Cloning a ScriptableObject duplicated inline data. Changing one inline node left its sibling at 41. Two managed references in the clone shared the change to 42. The original held 41. |
| 290, 292, 335 | INVENTORY | In a detached UI Toolkit tree the selection marker and class followed a tank ID after reordering. The preview showed +8 minutes without equipping it. After confirmation and filtering, the new preview showed -8. Empty results disabled confirmation. Restoring the list selected the equipped tank. This checks state and label text only. Controller focus, rendered appearance and player comprehension need separate tests. |
| 18, 96, 100, 127, 338 | SAVE | On 6000.3.26f1 and 2022.3.47f1, a missing schema field with initializer 7 read as 7, and a raw integer read as 0. Migration retained 42 coins. Reflection found Rigidbody.linearVelocity on the tested 6.3 patch only. |

## Timing limits

Intel Core i7-13700K, Windows batch Editor, no graphics. Each variant used a fresh World of 1,024 entities. A quarter changed state on each of 16 ticks after 16 warm-up ticks. Six pairs alternated order. The timed section included individual EntityManager calls. Checks of group membership, count and ID sum occurred outside that section on each tick. The observed ranges were 2.600–2.650 ms for add/remove and 0.521–0.615 ms for enabling/disabling in the recorded run. Earlier runs varied, including medians of 4.659 and 0.830 ms in another session. These timings apply to the mutation loop. Query cost, rendering, job contention and total Player frame time require their own measurements.

## Additional Editor check

In the interactive 6000.3.26f1 Editor with Pipeline 1.0.1, an additive scratch scene confirmed that a child of a disabled parent retained activeSelf=true and reported activeInHierarchy=false. After synchronization a ray no longer hit that collider. The probe closed the scratch scene. Edit Mode required EditorSceneManager.NewScene. The new scene was already active in this run, so a redundant SetActiveScene returned false despite the requested scene being current. Verify the resulting scene identity.
