# Serialized data, prefabs and content lifetime

Sources checked 2026-11-24 for Unity 6000.3 and Addressables 2.7. Check the installed package in `Packages/packages-lock.json` and the project's actual loading API before using a package-specific operation. The exercises below are proposed checks.

## Choose the representation around identity

Suppose two enemy components use a damage curve. If each enemy owns an independent value, an inline serializable field can store it. To share designer-authored settings across prefab assets, store a reference to a ScriptableObject asset. Keep mutable per-enemy cooldowns on the enemy or in a per-enemy state object. Editing a shared object changes the value that all its consumers read. Clone or explicitly construct per-instance state when needed.

For a graph of polymorphic C# nodes within one host, `[SerializeReference]` can preserve type, null entries and shared node references within that host. Separate host objects own separate managed-reference registries. Use a Unity asset reference when the same node must retain identity across multiple hosts. Unity's default inline class serialization can expand a shared object into separate values after a round trip. Select a representation by testing the required identity after saving and reopening. [Serialization rules](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/code-reload-serialization/script-serialization/rules) · [SerializeReference](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/serializereference)

When existing assets lose a value after a code change, inspect the serialized field name, field type and asset history. For a compatible field rename retain the old name with `FormerlySerializedAs`; changing data shape needs a migration that reads the old representation. An asset move must keep its corresponding meta file so GUID references survive. Check references to imported sub-assets as well, since these resolve through both an asset GUID and an object file ID. Validate with an asset saved by the previous version, a variant and an overridden scene instance. Reopen them from disk before accepting the migration. [Unity prefab reference format](https://docs.unity.com/en-us/engine/6000.3/manual/working-with-scenes/text-scene-format/yaml-prefab-serialization) · [Field renames](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Serialization.FormerlySerializedAsAttribute.html)

## Choose the correct authoring target

| Requested change | Where to edit | Check after saving and reopening |
|---|---|---|
| One placed enemy gets a larger detection radius | Override the serialized property on that scene instance. Editor tools can use SerializedObject and ApplyModifiedProperties to record it. | Another instance and the source prefab retain their radii. |
| All enemies of a reusable elite type share the radius | Set it on the elite variant and inspect inherited and overridden values on its placed instances. | Ordinary enemies keep the base radius. Existing elite overrides take precedence. |
| The default radius changes for all inheriting enemies | Edit the base prefab, or apply that specific override to the intended source asset. Inspect the selected target for a nested prefab. | Unmodified instances inherit the new default. Individually overridden properties keep their value. |

A prefab instance combines a source reference with instance modifications. In a custom inspector, edit through SerializedProperty where practical. For direct object edits, integrate Undo before the change and record prefab instance property modifications after it. Confirm the intended override survives scene save/reopen and Undo works; a changed Inspector value in memory alone is weak evidence. [Override prefab instances](https://docs.unity.com/en-us/engine/6000.3/manual/working-with-gameobjects/prefabs/override/prefab-instance-overrides) · [Prefab editing API](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/prefabutility/setpropertymodifications)

## Assign one owner to each acquired Addressables reference

| Acquisition | Owner's responsibility |
|---|---|
| `LoadAssetAsync<T>` | Keep its handle until the final consumer of that acquisition is finished. Call `Addressables.Release(handle)` once for that acquisition. Copying a handle struct does not acquire another reference. |
| Load a prefab once, then use `Object.Instantiate` for pooled clones | The pool owns the original load. Despawned inactive clones still use the prefab's dependencies. Destroy the live and pooled clones before releasing the pool's load. |
| `Addressables.InstantiateAsync` | Match the instance to `ReleaseInstance`. Preserve the instantiation handle when using `trackHandle: false` and release by handle. |
| `Addressables.LoadSceneAsync` additively | Keep the successful scene load handle in an owner that survives the transition. Pass it to `Addressables.UnloadSceneAsync` when retiring the scene. The returned unload operation also has its own handle-lifetime option. |

Decrementing a reference may leave its bundle in use by other assets. Diagnose persistent memory by checking both operation ownership and bundle dependencies. Repeatedly dropping the final reference before loading another asset from the same bundle can produce unload/reload churn. Inspect built content and the target Player for an accurate dependency test. [Memory management](https://docs.unity3d.com/Packages/com.unity.addressables@2.7/manual/MemoryManagement.html) · [Release assets](https://docs.unity3d.com/Packages/com.unity.addressables@2.7/manual/UnloadingAddressableAssets.html) · [Operation handles](https://docs.unity3d.com/Packages/com.unity.addressables@2.7/manual/AddressableAssetsAsyncOperationHandle.html)

## Worked transition: keep the lobby available until a match is ready

1. Keep the transition owner in a persistent bootstrap scene. Start an additive match load and record which request owns the handle. Coalesce repeated clicks for the same pending transition.
2. On failure, inspect the operation exception, clean up the failed handle according to the overload's ownership rules, and keep the lobby usable. When the user backs out during loading, let the owner process the eventual completion and dispose of a successfully loaded obsolete scene. Ignoring a late callback leaves its resources owned.
3. If activation is deferred, activate once preparation that can run independently has finished. Unity queues some operations behind a scene waiting for activation. Waiting on a second queued load to authorize the first scene's activation can stall the transition. Load those prerequisites first or permit activation.
4. Once the scene is activated and ready, set the active scene if newly spawned objects should belong there. Transfer persistent resource ownership explicitly. A surviving object that depends on a scene bundle needs a retained dependency owner. Unload the lobby with its owning API and verify completion.
5. Exercise lobby → match → lobby twice with built content, once with a missing remote bundle and once with a return request during the load. Check active scene, duplicate objects, handle ownership and recovery. In the Editor, a scene available from the Asset Database can mask failures in delivering remote content. [Load Addressable scenes](https://docs.unity3d.com/Packages/com.unity.addressables@2.7/manual/LoadingScenes.html)
