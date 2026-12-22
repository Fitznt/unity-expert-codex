# C# lifetimes, continuations and assembly boundaries

Use the Unity 6000.3 rules below for runtime code. Check installed-version documentation before porting thread assumptions to another release. Examples here are proposed diagnostics.

## A script compiles in the IDE and fails in Unity

Find the first compiler diagnostic in the actual Editor or player build. Determine which assembly contains the failing file. The nearest enclosing assembly definition or assembly reference can change that answer when files move.

- **Syntax error.** Check the Editor's supported C# language features. Unity 6000.3 documents C# 9 and exceptions to that support. A newer IDE language mode can propose syntax that fails in Unity. A library can also target an API profile unavailable in the selected player. [Compiler reference](https://docs.unity3d.com/6000.3/Documentation/Manual/csharp-compiler.html) · [API compatibility](https://docs.unity3d.com/6000.3/Documentation/Manual/dotnet-profile-support.html)
- **Type missing after introducing an asmdef.** Draw the dependency as consumer → provider. A custom assembly cannot depend on the predefined `Assembly-CSharp`. Move the shared runtime contract into an assembly downstream of both users and reference it from the consumers. An `.asmref` adds files to an existing assembly, whereas an asmdef's reference list describes dependencies between assemblies. [Assembly organization](https://docs.unity3d.com/6000.3/Documentation/Manual/assembly-definitions-intro.html) · [References](https://docs.unity3d.com/6000.3/Documentation/Manual/assembly-definitions-referencing.html)
- **Only the player fails.** A parent asmdef can collect scripts under an `Editor` subfolder. Put editor tools in an Editor-only assembly that references the runtime assembly. Check platform filters, define constraints and optional package version defines on the actual consuming assembly. A guarded method body can still leave an unguarded reference in a base class, attribute or using directive. Build the target configuration after the repair. [Assembly definition fields](https://docs.unity3d.com/6000.3/Documentation/Manual/assembly-definition-file-format.html) · [Player diagnosis](builds.md)

## A callback runs twice or an object keeps receiving updates

Start with the object's lifespan. Count publications separately from subscriptions, log an instance ID and session counter at registration, then repeat the same action after disable/enable, a scene reload and a second Play session. A duplicated publisher produces two emissions even when each listener registered exactly once.

- Own intrinsic dependencies in `Awake`. Activation-bound listeners connect in `OnEnable` and disconnect in `OnDisable`. Initialization that depends on a runtime spawn payload should have an explicit handoff. Creation of an active clone can run callbacks before the factory returns. [Callback order and physics clocks](simulation.md)
- For C# event subscriptions use a named handler or store the original delegate. Removing a fresh closure can leave the old target subscribed. Inspect UnityEvent's persistent Inspector callbacks separately from runtime `AddListener` registrations. Runtime `RemoveListener` handles runtime listeners. [UnityEvent.RemoveListener](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Events.UnityEvent.RemoveListener.html)
- With Domain Reload disabled, reset static session state that belongs to the publisher. Check whether Scene Reload is independently disabled before relying on re-registration. A static event reset can also remove a valid listener that stays alive. Verify one delivery after each entry into Play mode. [Domain reload](https://docs.unity3d.com/6000.3/Documentation/Manual/domain-reloading.html)
- A persistent manager must live on a root GameObject. Its children travel with it. Verify the destination scene's bootstrap does not create a second manager. Remove stale scene subscriptions when the scene unloads. [DontDestroyOnLoad](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Object.DontDestroyOnLoad.html)
- Keep `OnValidate` local to validating changed values. Unity can call it from a loading thread. Move object construction and scene work to an explicit Editor operation. [OnValidate](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/MonoBehaviour.OnValidate.html)

## A delayed result lands on the wrong object

Choose a time source and owner before choosing the API.

| Situation | Mechanism | Reproduction |
| --- | --- | --- |
| Cooldown follows gameplay time | Use scaled elapsed time or a coroutine yielding `WaitForSeconds`. A wait starts at the end of the current frame and resumes at a subsequent frame boundary. | Start a cooldown, pause with timeScale zero, then resume after several real seconds. |
| Pause menu responds during the pause | Use unscaled time or `WaitForSecondsRealtime`. | Pause mid-transition. The menu should finish while gameplay stays paused. |
| Multiple consumers share one asynchronous result | Use a shared Task or a cached value with explicit error and lifetime handling. Unity pools Awaitable objects, so await a given instance once. | Start two requests for the same key and force the first to finish late or fail. |
| CPU-heavy work spans frames | Where managed threads are supported, copy plain data on the main thread, switch to a worker, compute, then return to the main thread before touching Unity objects. Check cancellation during long work. | Disable or recycle the consumer during the computation and confirm the old completion cannot overwrite a new binding. |

[Frame-quantized waits](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/WaitForSeconds.html) · [Awaitable pooling](https://docs.unity3d.com/6000.3/Documentation/Manual/async-awaitable-introduction.html) · [Continuation behavior](https://docs.unity3d.com/6000.3/Documentation/Manual/async-awaitable-continuations.html)

In 6000.3 a main-thread caller awaiting a Unity `async Awaitable` method normally resumes on the main thread. An explicit `BackgroundThreadAsync` switch affects code in that method. When accessing an object within that same method after background work, first await `MainThreadAsync`. An incomplete .NET Task awaited from Unity's main synchronization context normally posts its continuation to a later Update. Avoid blocking that thread waiting for the result. Long-running operations that outlive Play mode need a shutdown signal such as `Application.exitCancellationToken`.

For pooled views the component can survive many bindings. Cache the destruction token while the component is alive. Invalidate the current request on each disable and rebind. This example coalesces same-frame label updates and suppresses a late write after a pool return. Invoke it on the main thread, after activation.

```csharp
using System.Threading;
using UnityEngine;

public sealed class DeferredLabel : MonoBehaviour
{
    [SerializeField] private TextMesh label;
    private int revision;

    private void OnDisable() => revision++;

    public async Awaitable BindAsync(string text)
    {
        if (!isActiveAndEnabled)
            return;

        int request = ++revision;
        CancellationToken lifetime = destroyCancellationToken;
        await Awaitable.NextFrameAsync(lifetime);
        if (!lifetime.IsCancellationRequested && revision == request && label != null)
            label.text = text;
    }
}
```

Have the caller await each operation once. At the owning boundary handle expected destruction cancellation and surface unrelated failures. Start two binds A and B in one frame, expect B on the next. Then start A, disable and re-enable the object, and expect no new write from A. Finally destroy during the wait and check the cancellation path. A revision suppresses outdated results. It does not release handles or cancel expensive upstream I/O. [NextFrameAsync](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Awaitable.NextFrameAsync.html) · [Destruction token](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/MonoBehaviour-destroyCancellationToken.html) · [Addressable ownership](content.md)
