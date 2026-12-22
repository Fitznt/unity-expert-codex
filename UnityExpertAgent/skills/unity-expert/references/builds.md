# Player builds, stripping and target diagnosis

Unity 6000.3. Start with one reproducible player configuration. The build profile, effective scene list, target, architecture, development flags, scripting backend, API compatibility, managed stripping level, scripting symbols, resolved packages and content catalog together define the test. Save the first failing log, exact revision and build ID. Compare artifacts from the same revision before attributing a failure to a backend.

## Know which stage failed

| First failing stage | Evidence to collect | Discriminating check |
| --- | --- | --- |
| Editor import or package resolution | Editor and package manager logs, first failed dependency, pinned Unity patch and modules | Open the same revision with the intended editor. Inspect the first resolution failure before chasing missing-type errors. |
| C# player compilation | Compiler diagnostic, target defines and asmdef graph | Check whether a runtime assembly references an Editor-only type or a symbol excluded by a platform filter. [Assembly diagnosis](scripting.md) |
| Managed linking or conversion to C++ | First linker or IL2CPP exception, assembly/type/member identity | Trace reflection, generic instantiations and runtime code generation separately. Check the worked case below. |
| Native compile, link or packaging | First failing compiler, library, Gradle task or Xcode target, architecture, module and toolchain versions | Build a minimal caller using the same binary and ABI. Check for duplicate symbols, missing transitive libraries and wrong target slices. |
| Player startup or level transition | Player log, crash dump, matching symbols, actual scene index and content dependencies | Test a clean install and a retained older save. First establish whether failure occurs before bootstrap, during configuration parsing or during a later content load. |

For a repeatable batch build, choose the saved profile or target at Editor startup. Multiple targets need separate Editor invocations because a target switch can require an assembly reload. For a project with an existing static build method named `Studio.Build.Create` the Editor invocation takes this form. Substitute the actual executable, profile, method and writable log path.

```sh
"<Unity-Editor-executable>" -batchmode -quit -projectPath "<project>" -activeBuildProfile "Assets/Settings/Build Profiles/QA.asset" -executeMethod Studio.Build.Create -logFile "<absolute-log-path>"
```

Use a dedicated build workspace. Make the method fail if `report.summary.result` differs from `BuildResult.Succeeded`. Retain the report's failed steps, output path, artifact size and player symbols. Validate the process exit code and fresh artifact before a player smoke test. A previous successful artifact can survive a failed build in a reused output directory. [Build profiles](https://docs.unity3d.com/6000.3/Documentation/Manual/build-profiles.html) · [Batch build arguments](https://docs.unity.com/en-us/engine/6000.3/manual/building-and-publishing/build-command-line) · [BuildReport](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Build.Reporting.BuildReport.html) · [Log locations](https://docs.unity3d.com/6000.3/Documentation/Manual/log-files.html)

## A reflected factory disappears in a release player

Suppose a save records a type key and a loader finds `Game.Save.V2Reader` by name, creates it and invokes `Read(string)`. An Editor test passes, but a release IL2CPP build fails.

1. Log the failing phase and version key without dumping the save. Verify the type's assembly exists for the target, lookup uses its current name, the constructor can run, and the intended method overload resolves. Distinguish an old key from an absent method. Use a fixture written by the previous release.
2. If the set of readers is known, a static registry mapping allowed keys to concrete constructors and calls makes reachability explicit. For a reflection-driven dependency, preserve the precise assembly, type and members in a project `Assets/link.xml`. An example for a parameterless constructor and a method returning void follows. Replace names and signatures to match the actual managed assembly.
3. Build the same profile and stripping level. Test a valid old save, a current save and an unknown schema key. Compare the rebuilt release with the previous one. If a probe adds a direct reference to the missing member, that reference itself can keep the code alive and hide the original issue.

```xml
<linker>
  <assembly fullname="Game.Runtime">
    <type fullname="Game.Save.V2Reader" preserve="nothing">
      <method signature="System.Void .ctor()" />
      <method signature="System.Void Read(System.String)" />
    </type>
  </assembly>
</linker>
```

`[Preserve]` on a type retains the type and its default constructor. An invoked method may need its own preservation rule. Verify the required member signature in the original assembly. An IL2CPP target also has AOT constraints. Runtime IL emission via `System.Reflection.Emit` needs an alternative such as generated code. Dynamically selected generics can use shared fallback code in this release. For a performance problem, compare a directly exercised concrete instantiation with the measured dynamic path on device. [Preservation rules](https://docs.unity3d.com/6000.3/Documentation/Manual/managed-code-stripping-preserving.html) · [Link XML](https://docs.unity3d.com/6000.3/Documentation/Manual/managed-code-stripping-xml-formatting.html) · [IL2CPP limitations](https://docs.unity3d.com/6000.3/Documentation/Manual/scripting-restrictions.html)

## Adapt the investigation to the target

- **Desktop.** For a native load failure inspect the shipped binary and its dependencies on a clean target machine. Check Windows DLL architecture, macOS binary slices and bundle contents, or Linux case-sensitive names and shared-library resolution. Verify the Plugin Inspector's platform and CPU inclusion separately for Editor and player. Inspect the actual exported symbol when loading succeeds but a specific entry point fails. [Plugin import settings](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/plug-ins/plug-in-inspector)
- **Android.** Locate the first failed Gradle task and the nested cause. A manifest merge conflict, duplicate Java class and missing native library have separate fixes. For a launch crash, match the installed ABI and build ID to the retained symbols. Reproduce a clean launch, deny optional permissions, background and resume. Record any duplicated callbacks. [Gradle](https://docs.unity3d.com/6000.3/Documentation/Manual/android-gradle-overview.html) · [Android symbols](https://docs.unity3d.com/6000.3/Documentation/Manual/android-symbols.html)
- **iOS.** Verify Unity successfully exported the Xcode project before diagnosing the native build, signing and installation. Check device versus simulator compatibility of libraries in the failing target. Express required project changes in a repeatable postprocess step, then export into a fresh directory to expose dependence on manual edits. [iOS build process](https://docs.unity3d.com/6000.3/Documentation/Manual/iphone-BuildProcess.html)
- **Web.** Serve the build over HTTP and inspect failed data, loader and WebAssembly requests, content encoding, MIME type and cache generation. For native browser decompression the response's Content-Encoding must agree with the compressed payload. Check the browser console after a cold and warm load. Unity 6000.3 Web C# runs on one thread. Use a cooperative frame budget for managed work that previously required a worker thread. [Web limitations](https://docs.unity3d.com/6000.3/Documentation/Manual/webgl-technical-overview.html) · [Web delivery](https://docs.unity3d.com/6000.3/Documentation/Manual/webgl-deploying.html)
- **Dedicated Server.** A graphics-free process and the Dedicated Server build target test different configurations. The server target can strip assets and code. Run authoritative simulation ticks, spawn and reconnect a client, and verify that gameplay does not read presentation-only asset data. [Dedicated Server](https://docs.unity3d.com/6000.3/Documentation/Manual/dedicated-server-introduction.html)

Treat these as diagnostic procedures. Record each platform as exercised only after checking the relevant player, hardware and configuration.
