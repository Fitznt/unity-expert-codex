# Editor sessions, upgrades and authoring tools

Use this guide when a command targets an open project, a package changes, or an Inspector edit disappears on reload. The Editor API baseline is Unity 6000.3. The command forms below target Unity CLI and Pipeline 1.0.1. Query the installed CLI for the command names supported by a different version.

## Establish the working project

1. Locate the directory containing `ProjectSettings/ProjectVersion.txt`, `Packages` and `Assets`. Read the editor patch, then compare the direct requests in `manifest.json` with the resolved versions and dependency depths in `packages-lock.json`. A Git, embedded or local package can carry its actual version in its own `package.json`. An installed package can be unused. Confirm the settings asset, assembly or component that consumes it. [Package resolution](https://docs.unity3d.com/6000.3/Documentation/Manual/upm-conflicts.html)
2. For an open Editor, match the full path, main instance and version. Check play state, current stage (main scene or Prefab Mode), loaded scenes and unsaved state before editing. A second Editor may have the same project name. If the CLI shows zero instances, inspect the running process, sandbox visibility, connection package and Editor log before trying to launch a second copy. [Unity CLI reference](https://github.com/Unity-Technologies/skills/blob/main/skills/unity-cli/SKILL.md) · [Log locations](https://docs.unity3d.com/6000.3/Documentation/Manual/log-files.html)
3. For an upgrade, capture a working revision and reproduce one representative build before changing the editor or direct dependencies. Upgrade an isolated checkout with the chosen editor and matching platform modules. Review API Updater edits, package lock changes, importer changes, shader warnings and scene serialization separately. Compare the same build and smoke case. A rollback restores matching source, settings and package files together. [Upgrade procedure](https://docs.unity3d.com/6000.3/Documentation/Manual/upgrade-project.html) · [API Updater](https://docs.unity3d.com/6000.3/Documentation/Manual/APIUpdater.html)

```sh
unity version --json
unity status --json
unity command --project-path "<full-project-path>" --query scene --json
unity command script eval --project-path "<full-project-path>" --help
```

Read registered command parameters from the target Editor. Use a typed command for a supported operation. For a scoped C# probe, inspect the file first, then pass an absolute path via `--file`. A relative path resolves against the Unity project. On CLI 1.0.1 a successful evaluation can return its value directly as JSON. Validate both the exit code and the expected value. After domain reload, resolve objects again and inspect actual state before repeating an interrupted mutation. Otherwise a retried object creation can duplicate an object created before the connection dropped.

## Choose a persistence mechanism

| Change | Apply | Verify |
| --- | --- | --- |
| Inspector field across selected components | Refresh the serialized stream, edit one serialized property, then apply. Use `CanEditMultipleObjects` and a property field that handles mixed values. | Change one field on two objects with different sibling fields. Undo once. Inspect both siblings and the prefab override list. |
| Scene handle modifies a Transform | On a real change, call `Undo.RecordObject` before the write. For a prefab instance record the modified Transform with `PrefabUtility.RecordPrefabInstancePropertyModifications` afterwards. | Drag, undo, redo, save only the intended scene, reopen, compare world and local values. |
| Tool creates or deletes a GameObject, adds a component, or changes parents | Use the matching hierarchy operation such as `Undo.RegisterCreatedObjectUndo`, `Undo.DestroyObjectImmediate`, `Undo.AddComponent` or `Undo.SetTransformParent`. | Undo returns both hierarchy and component count to the starting state. |
| Window owns a selection, preview or callback | Resolve targets when selection changes. Release window-owned previews and detach callbacks on disable. Treat assembly reload as a separate lifetime boundary. | Recompile with the window open, close it, reopen, and perform one action. Count callback invocations and remaining preview objects. |

[SerializedObject](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/SerializedObject.html) · [Undo recording](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Undo.RecordObject.html) · [Prefab modifications](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/PrefabUtility.RecordPrefabInstancePropertyModifications.html) · [Assembly reload events](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AssemblyReloadEvents.html)

A custom inspector for a component with a serialized `radius` field can use this body inside `OnInspectorGUI`. Keep validation in the data owner as well. Serialized writes can bypass C# property setters. A second `Update` before applying the first stream's changes can discard pending edits.

```csharp
serializedObject.Update();
SerializedProperty radius = serializedObject.FindProperty("radius");
if (radius == null)
{
    EditorGUILayout.HelpBox("The selected component has no serialized radius field.", MessageType.Error);
    return;
}
EditorGUILayout.PropertyField(radius);
serializedObject.ApplyModifiedProperties();
```

A PropertyDrawer controls an individual field's presentation. Keep parent stream update and apply in the inspector. Use a separate EditorWindow for cross-asset searches, explicitly binding its operation to a selected target. A Scene tool can draw a gizmo on repaint, but should mutate the target only on a user change.

## Test scene isolation and recovery

For a temporary Edit Mode experiment, retain the original active scene, use `EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive)`, verify the active scene by identity, and create fixtures in that scene. In a `finally` block restore the original active scene and close only the scratch scene. An additive scene can share the main physics world. Check the precise collider identity for a hit. For a requested persistent scene, check the exact destination and `SaveScene` result, then reopen from disk. [NewScene](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/SceneManagement.EditorSceneManager.NewScene.html) · [SaveScene](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/SceneManagement.EditorSceneManager.SaveScene.html)

If a YAML merge produces a scene that opens with missing references, compare the affected asset GUID and local file ID with both revisions. Check the corresponding meta files before accepting a text conflict resolution. Run UnityYAMLMerge against the correct base and inspect unresolved edits in the Editor. Reopen a dependent scene and exercise its references. [Smart Merge](https://docs.unity3d.com/6000.3/Documentation/Manual/SmartMerge.html) · [Ownership and migrations](content.md)
