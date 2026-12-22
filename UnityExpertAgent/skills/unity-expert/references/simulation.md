# Lifecycle, physics timing and motion

Scope: Unity 6000.3, classic GameObjects and the 3D Rigidbody API. Sources checked on 2026-11-24. The experiments describe observable predictions for a test scene. Physics2D, DOTS and scripted simulation have their own settings and stepping APIs.

## Establish who owns state and when

For a failure, write down the object that owns the state, every writer, each callback, and the first reader that observes the problem. Include animators, parent transforms, networking, camera scripts and physics interpolation. Read the project's fixed timestep, time scale, simulation mode, Enter Play Mode settings and input update mode.

Use `Awake` for local references. For subscriptions tied to enabled state, pair `OnEnable` and `OnDisable`. Unity can call one object's `Awake` after another object's `OnEnable`. Resolve cross-object startup requirements explicitly. A prefab created during gameplay may initialize after consumers have started. Treat initialization as an explicit operation if it depends on spawn data supplied by a factory. A prefab instantiated active can run its callbacks before `Instantiate` returns to that factory. [Awake](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/MonoBehaviour.Awake.html) · [Event ordering](https://docs.unity3d.com/6000.3/Documentation/Manual/execution-order.html)

If a callback fires twice on the second Play session, inspect static event subscriptions and the exact Play Mode reload settings. With domain reload disabled, static fields and event handlers can survive entering Play again. Reset owned static state at subsystem registration as appropriate, and unsubscribe when its owner ends. If scene reload is also disabled, inspect instance state independently. Check two consecutive Play sessions and an ordinary scene transition. [Domain reload settings](https://docs.unity3d.com/6000.3/Documentation/Manual/domain-reloading.html)

## Map input, simulation and presentation onto their clocks

| Kind of state | Update decision | Failure signal |
|---|---|---|
| Continuous movement intent | Sample at the configured input update and retain the latest value for the physics consumer. | Motion rate changes with display rate. Count simulation steps and inspect where displacement is integrated. |
| Discrete actions such as a jump | Queue or latch the edge until the simulation consumes it. Decide how repeated taps should be preserved and expire stale commands when input ownership changes. | Fast taps vanish on frames with no fixed step, or fire repeatedly when multiple steps read the same edge. |
| A kinematic moving platform | For continuous scripted physics motion, issue its next pose in the physics step. Integrate a speed in units/second using the step duration. | Transform writes from a render callback fight physics or cause staggered contacts. |
| A camera following a simulated body | Sample the displayed pose after the target's presentation update. Choose one camera writer and coordinate it with the target's interpolation. | The collider trajectory looks regular while the view judders or oscillates. |

With default fixed-step simulation Unity can execute zero, one or several fixed updates before a rendered frame. Lowering the step duration increases work per second. Under load, catch-up steps can lengthen an already slow frame. Count the steps on that frame before tuning solver quality. In scripted simulation, calling `Physics.Simulate` advances physics but does not dispatch `FixedUpdate`. Arrange the simulation driver and its gameplay inputs to share a step count. [Fixed updates](https://docs.unity3d.com/6000.3/Documentation/Manual/fixed-updates.html) · [Manual simulation](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Physics.Simulate.html)

## Worked experiment: the platform judders under a following camera

Create a cube with a kinematic Rigidbody in a disposable scene, attach the component below and remove other position writers. Use an independent stationary camera first. At a 0.02 s fixed timestep and a speed of 2 units/s the simulation should move 0.04 units per step while enabled. Preserve the project's original settings when repeating the experiment.

```csharp
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public sealed class PlatformTimingProbe : MonoBehaviour
{
    [SerializeField] private float speed = 2f;
    private Rigidbody body;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        Vector3 step = Vector3.right * (speed * Time.fixedDeltaTime);
        body.MovePosition(body.position + step);
    }
}
```

1. With interpolation off, compare fixed-step displacement with displayed movement at a render rate above the physics rate. Several rendered samples may share the same simulation pose. Count observed fixed steps when checking distance.
2. Enable Interpolate on the body and repeat. The displayed path should become smoother and lag the simulation by one fixed interval. Extrapolation predicts ahead and can overshoot when a contact abruptly changes velocity. Verify contacts against the simulated pose when investigating gameplay.
3. Add the follow camera. If the stationary view is smooth but the follow view jitters, inspect when the camera reads the target. Restore additional writers individually to isolate the conflict. Log into a small buffer if timing matters, since per-frame Console logging can disturb the test.

[Rigidbody.MovePosition](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody/moveposition) · [Rigidbody interpolation](https://docs.unity3d.com/6000.3/Documentation/Manual/rigidbody-interpolation.html)

## Diagnose a stale query after moving a collider

When a script changes a collider's Transform and an immediate query sees the old position, check the queried physics scene, layer mask, trigger policy, ray origin and transform synchronization. With automatic sync disabled, batch the Transform changes, call `Physics.SyncTransforms()` once where an immediate query needs the new pose, then query. Reproduce using a ray originating outside the collider. Compare an immediate query before explicit sync, the same query after sync, and a query after the next ordinary physics step. Identify the exact collider hit. Repeated global sync calls in a movement loop warrant measuring and revisiting who writes the pose. [Physics.SyncTransforms](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Physics.SyncTransforms.html)
