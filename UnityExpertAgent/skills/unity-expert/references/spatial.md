# Object identity and spatial reasoning

Unity 6000.3. Use these checks when a transform follows the wrong parent, placement depends on scale, clicks land off target, or a GameObject appears enabled yet a query misses it.

## Identify the intended object

- Verify the scene, prefab stage or instance, hierarchy path and specific component. `GetComponent<T>` returns a matching component with unspecified ordering when several qualify. Bind the intended component explicitly or enumerate and select by a stable property. Adding `RequireComponent` to an existing script checks dependencies on future additions. Audit already-authored prefabs and variants separately. [GetComponent](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/GameObject.GetComponent.html) · [RequireComponent](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/RequireComponent.html)
- A child with `activeSelf == true` can have `activeInHierarchy == false` because an ancestor is disabled. Check the effective hierarchy state and the individual component's enabled flag. Separate a tag used for gameplay identity from a layer used for filtering. A layer index of 8 corresponds to a mask of 256. Check for a missing named layer before shifting a bit or select known layers with `LayerMask.GetMask`. [Hierarchy activation](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/GameObject-activeInHierarchy.html) · [Layer masks](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/LayerMask.GetMask.html)
- `Destroy` schedules removal. Immediately remove a despawned object from gameplay eligibility when same-frame readers might still use it. A managed wrapper may outlive its native counterpart. Use Unity's overloaded equality on a UnityEngine.Object-typed variable. Casting it to `object` or an interface changes the available equality operator. The null-conditional operator checks CLR null. [Destruction timing](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Object.Destroy.html) · [Unity object equality](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Object-operator_eq.html)

## Choose the transform from what a quantity means

For frame `t`, think of a world point as translation plus a linear transform of local coordinates. A displacement has no translation. A heading usually needs just the orientation. These differ visibly under nonuniform scale.

| Quantity | Local to world | Invariant to test |
| --- | --- | --- |
| Muzzle position in a weapon's coordinates | `t.TransformPoint(p)` | Local zero maps to the weapon origin. InverseTransformPoint recovers the offset if the matrix is invertible. |
| Displacement measured in model units | `t.TransformVector(v)` | Result matches the difference between transformed points `p + v` and `p` within float tolerance. |
| Aim heading independent of mesh size | `t.TransformDirection(d)` | Length is preserved. Translation and scale have no effect. |
| Mesh surface normal with nonuniform scale | `t.worldToLocalMatrix.transpose.MultiplyVector(n).normalized` | The result stays perpendicular to transformed tangent vectors for an invertible linear transform. Derive the inverse transpose by requiring the transformed dot product to stay zero. |

[TransformPoint](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Transform.TransformPoint.html) · [TransformVector](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Transform.TransformVector.html) · [TransformDirection](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Transform.TransformDirection.html)

**Diagnostic fixture.** Take a parent at (4, 2, 1), yaw +90°, local scale (2, 3, 4), with no ancestor. For local (0, 0, 1) the expected point is (8, 2, 1), the displacement (4, 0, 0) and the heading (1, 0, 0). Compare with a distance tolerance appropriate to scene units, for example 0.0001 at this scale. If all three look correct at identity, repeat under rotation plus unequal scale. Round-tripping through a singular scale has no unique inverse.

Use `SetParent(parent, false)` when local values should carry across. Specify local position, rotation and scale when snapping a held item to a socket. Use `true` when preserving a world pose, then compare the required world points. A rotated child under a nonuniformly scaled parent can yield shear. A three-component scale cannot fully describe that matrix. If rigid attachments must retain their shape, keep a scale-neutral socket and scale a visual child independently. [SetParent](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Transform.SetParent.html) · [lossyScale](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Transform-lossyScale.html)

## Turn without flipping

For planar steering project the displacement onto the movement plane. If the projected distance is below a chosen dead zone, preserve orientation. For a field of view of 90°, compare the normalized dot product with `cos(45°)`. For a horizontal test, project both directions first. A cross product changes sign when its arguments swap. Parallel vectors cannot supply a stable side axis. At exactly 180° define a preferred side or preserve the previous turn sign. [Vector dot](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Vector3.Dot.html) · [Vector cross](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Vector3.Cross.html)

```csharp
static Quaternion FaceOnPlane(Quaternion current, Vector3 delta,
    Vector3 up, float maxDegreesThisStep, float deadZone)
{
    if (up.sqrMagnitude < 1e-10f)
        return current;
    Vector3 forward = Vector3.ProjectOnPlane(delta, up);
    if (forward.sqrMagnitude <= Mathf.Max(deadZone * deadZone, 1e-10f))
        return current;
    var target = Quaternion.LookRotation(forward, up);
    return Quaternion.RotateTowards(current, target, Mathf.Max(0f, maxDegreesThisStep));
}
```

Pass degrees per second times the owning clock's step. For a fixed-duration turn use Slerp with a captured start and a normalized elapsed fraction. Repeatedly interpolating from the current orientation with a constant fraction gives easing whose rate depends on update frequency. For exponential smoothing toward a stationary target use `1 - exp(-rate * dt)` as the fraction. Avoid accumulating rotations by reading back Euler angles each step. Several angle triples can represent the same orientation. Compare orientations with `Quaternion.Angle` and verify the per-step limit at different frame rates. [ProjectOnPlane](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Vector3.ProjectOnPlane.html) · [LookRotation](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Quaternion.LookRotation.html) · [RotateTowards](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Quaternion.RotateTowards.html)

## Pick a point and test camera assumptions

For a flat board, derive a world ray from the actual rendering camera using `ScreenPointToRay`, intersect a Plane through the board with its world normal and evaluate `ray.GetPoint(distance)` only on a successful forward intersection. Convert the result with `board.InverseTransformPoint`, then test in local board bounds. A ray parallel to the plane needs an explicit no-hit path. For uneven terrain use a collider query instead. When using `ScreenToWorldPoint` the supplied z is depth from the camera plane in world units. A near-plane ray distance has a different origin and direction. [ScreenPointToRay](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Camera.ScreenPointToRay.html) · [Plane.Raycast](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Plane.Raycast.html) · [ScreenToWorldPoint](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Camera.ScreenToWorldPoint.html)

Test center and corners, a tilted board, a split viewport, and both projection modes. A standard orthographic view spans twice `orthographicSize` vertically. Perspective coverage changes with depth. A renderer's world-space axis-aligned bounds can expand when a long object rotates. Use that box as a broad filter and perform the precise test in the intended shape's frame. [Orthographic size](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Camera-orthographicSize.html) · [Renderer bounds](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Renderer-bounds.html)

For a reproducible placement bug save the seed, generation order, inputs and generator version. Other consumers can perturb the global Unity random sequence. Isolate the generator's state, or restore the previously captured state in a finally block for a synchronous isolated probe. For distant-coordinate jitter, repeat the same relative geometry near the origin. If the error scales with coordinate magnitude, inspect float precision and the set of systems that would need a coordinated origin shift, including particles, trails and simulation histories. [Random.state](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Random-state.html)
