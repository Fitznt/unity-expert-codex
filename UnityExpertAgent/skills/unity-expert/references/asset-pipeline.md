# Asset import, identity and delivery

Unity 6000.3. Diagnose an asset at the first boundary where its meaning changes. Compare the source and meta file, the imported objects in the target platform's Editor, the built content, and the objects actually loaded on device. A fresh Editor preview can coexist with an outdated remote bundle.

## Build a deterministic importer

Unity tracks dependencies during import. If an unrelated edit causes repeated refreshes, log only the affected paths and the callback that queues work. Trace the first mutation that makes a previously imported path dirty again. [Refresh and dependencies](https://docs.unity3d.com/6000.3/Documentation/Manual/AssetDatabaseRefreshing.html)

| Requirement | Hook and ownership | Failure to reproduce |
| --- | --- | --- |
| Apply a project rule before importing an existing file type | In a scoped `AssetPostprocessor` preprocess callback, configure that importer. Test the asset path, type and desired final value. | An unguarded post-import `SaveAndReimport` can keep scheduling the same path. Count passes for one unchanged file. |
| Update an index after a batch | In static `OnPostprocessAllAssets` process imported, deleted and moved paths, matching each move to its old path by index. Write output only if its semantic content changes. | Move, rename and delete one fixture. Verify its prior key disappears and the output does not trigger a rewrite of itself. |
| Parse a project-specific format into several objects | Register a versioned `ScriptedImporter` for the custom extension. Build stable objects in `OnImportAsset` using its context and select the main object explicitly. | Import reordered records twice and reload a previously saved consumer. Observe which logical record the consumer sees. |

[Texture preprocessing](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AssetPostprocessor.OnPreprocessTexture.html) · [Batch callback](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AssetPostprocessor.OnPostprocessAllAssets.html) · [Scripted importers](https://docs.unity3d.com/6000.3/Documentation/Manual/ScriptedImporters.html)

If parsing another source file's bytes, declare the source dependency. If the result depends on another importer's output, declare the artifact dependency. A model's source bytes may stay identical when its import settings change. Test both a source edit and a settings-only edit. Keep the importer free of machine-specific absolute paths, current time and unseeded random IDs. Use culture-invariant parsing for numeric data. Bump the importer version when an algorithm change should invalidate earlier outputs. [Source dependency](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AssetImporters.AssetImportContext.DependsOnSourceAsset.html) · [Artifact dependency](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AssetImporters.AssetImportContext.DependsOnArtifact.html)

## A palette entry points at the wrong sub-asset after a reorder

Suppose a custom palette contains the records `red-17` and `blue-23`. In `context.AddObjectToAsset("swatch/" + record.Id, swatch)` use a durable source ID, unique within this imported file. Validate duplicates before emitting the objects. A row index, mutable display label or new GUID on each pass breaks identity when the source changes. The identifier string lets the importer match objects between imports. The serialized consumer refers to the asset GUID and a numeric local file ID. Inspect the latter as a `long`. [Importer identifiers](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AssetImporters.AssetImportContext.AddObjectToAsset.html) · [GUID and local ID](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AssetDatabase.TryGetGUIDAndLocalFileIdentifier.html)

This read-only method belongs in an Editor assembly. Compare the same objects by stable logical key in the source or by a known consumer reference. A display name alone can be ambiguous.

```csharp
static void InspectImportedObjects(string assetPath)
{
    foreach (var item in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(assetPath))
    {
        if (item == null)
            continue;
        if (UnityEditor.AssetDatabase.TryGetGUIDAndLocalFileIdentifier(
            item, out string guid, out long localId))
        {
            UnityEngine.Debug.Log(
                $"{guid} / {localId} / {item.GetType().Name} / {item.name}", item);
        }
    }
}
```

Save a prefab referencing blue. Record the identity, insert a new first record, reorder, change the blue display label, reimport and reopen the prefab. Expect the same blue ID and updated label. Repeat in a clean project copy retaining original meta files. Delete blue in a separate case and verify the consumer reports a missing reference or an explicit migration. An unrelated swatch silently taking over the reference is a failed test. [Enumerate imported objects](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AssetDatabase.LoadAllAssetsAtPath.html)

## Separate import fidelity from file size

**A smoothness mask looks too dark.** Inspect whether the source stores a color or numerical data. For a linear workflow an sRGB color texture receives a sample conversion, while masks usually require linear interpretation. Verify a known middle value in the shader. For instance an sRGB value of 0.5 decodes to about 0.214. Test with compression disabled on the fixture, then reintroduce the effective platform format. Check alpha, channel packing, mip level and shader sampling before adjusting authored values. [Texture color interpretation](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/TextureImporter-sRGBTexture.html)

**A small download takes substantial memory.** Record actual loaded width, height, `graphicsFormat`, mip count, resident levels, platform override and read/write flag. A 2048² RGBA32 texture uses 16 MiB for its top level alone. A full chain adds about one third for an uncompressed square texture. For a block format, round each level up to whole blocks in each axis, multiply by bytes per block and sum resident levels. Include array slices and cubemap faces. Track any readable CPU copy separately. Compare the prediction with a device capture because fallback formats, streaming and allocation overhead can change residency. [Platform settings](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/TextureImporter.GetPlatformTextureSettings.html) · [GPU formats](https://docs.unity3d.com/6000.3/Documentation/Manual/texture-compression-formats.html) · [Readable textures](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/TextureImporter-isReadable.html) · [Memory diagnosis](memory.md)

**A model is rotated, compressed or loses materials.** Use a reference with a marked forward axis, a one-unit edge and an animated socket. Check authoring units and the imported root transform. Axis conversion may be baked into geometry and animation or represented by a compensating root transform. Compare world-space socket paths at the first and last samples before adding another rotation. Check material creation settings and sub-asset references across reimport. Measure mesh compression's build savings against visible error in thin geometry and normals. Inspect vertex formats, stream strides and index width for runtime costs. Disabling mesh readability can save CPU storage, but first exercise all consumers such as procedural mesh edits and runtime collider creation. [Axis conversion](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/ModelImporter-bakeAxisConversion.html) · [Material creation](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/ModelImporter-materialImportMode.html) · [Mesh compression](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/modelimportermeshcompression) · [Readable meshes](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/ModelImporter-isReadable.html)

## Choose a delivery path and diagnose stale content

| Needed behavior | Candidate | Check in a built player |
| --- | --- | --- |
| Small, always-shipped Unity assets looked up by key | Resources | Inspect the build report for unused inclusions. Assets under Resources are bundled even without another reference. |
| Ship original bytes such as a seed database | StreamingAssets | Treat as read-only. Resolve `Application.streamingAssetsPath`. On Android and Web the location can be a URL requiring UnityWebRequest. |
| Retain a user's mutable copy across launches | persistentDataPath | Test first launch, relaunch and update with an older schema on the target. An update should preserve user edits while migrating defaults. Check platform support. |
| Deliver replaceable Unity assets | Addressables or managed AssetBundles | Verify the target-specific build, catalog or manifest version, dependencies, cache and release path. [Addressables ownership](content.md) |

[Resources](https://docs.unity3d.com/6000.3/Documentation/Manual/LoadingResourcesatRuntime.html) · [StreamingAssets](https://docs.unity3d.com/6000.3/Documentation/Manual/StreamingAssets.html) · [Persistent data](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Application-persistentDataPath.html)

For raw bundles, inspect the manifest's transitive dependencies before loading an asset. Ensure those bundles are loaded when resolving the asset and keep them available while dependents use them. If two bundles each embed a large common texture, compare build layouts with one shared dependency. Measure the additional request and the time that shared data stays resident. LZMA favors compact distribution and requires decompression of the full stream. LZ4 allows chunk access. On platforms using Unity's built-in bundle cache a downloaded LZMA bundle can be recompressed to LZ4. [Bundle dependencies](https://docs.unity3d.com/6000.3/Documentation/Manual/AssetBundles-Dependencies.html) · [Compression tradeoffs](https://docs.unity3d.com/6000.3/Documentation/Manual/assetbundles-compression-format.html)

**A new host still serves yesterday's map.** Inspect the requested catalog version, bundle content hash, final filename and cache key. For caching overloads of `UnityWebRequestAssetBundle.GetAssetBundle` the default cache identity uses filename and version. Changing only the directory or host can leave that identity unchanged. Use distinct `CachedAssetBundle.name` values for logically different bundles with identical filenames and change the content version when bytes change. Compare a cold v1 load, a warm v1 load, a v2 upgrade and an interrupted v2 update. Verify an embedded content marker on each successful load. Distinguish the Unity cache from HTTP and CDN caches by checking whether a network request actually happened. [Cache identity](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Networking.UnityWebRequestAssetBundle.GetAssetBundle.html)
