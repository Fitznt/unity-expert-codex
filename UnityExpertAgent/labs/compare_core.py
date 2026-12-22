"""Compare Python and Rust outputs and time complete CLI calls (Python 3.8+)."""

import argparse
import json
import os
from pathlib import Path
from statistics import median
import subprocess
import sys
import tempfile
from time import perf_counter


ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "skills/unity-expert/scripts"
BINARY = ROOT / "core/target/release" / ("unity-expert.exe" if os.name == "nt" else "unity-expert")
SCENE = "Assets/Scenes/Harbor.unity"


def create_fixture(project, files):
    assets = project / "Assets"
    packages = project / "Packages"
    settings = project / "ProjectSettings"
    for folder in (assets / "Scenes", assets / "Materials", packages, settings):
        folder.mkdir(parents=True)

    (settings / "ProjectVersion.txt").write_text("m_EditorVersion: 6000.3.26f1\n", encoding="utf-8-sig")
    manifest = {"com.example.tools": "1.2.3", "com.example.local": "file:../local"}
    locked = {
        "com.example.tools": {"version": "1.2.3", "source": "registry"},
        "com.example.indirect": {"version": "2.0.0-pre.1", "source": "registry"},
    }
    for name, entries in (("manifest", manifest), ("packages-lock", locked)):
        (packages / f"{name}.json").write_text(json.dumps({"dependencies": entries}), encoding="utf-8")

    for index, name in enumerate(("Harbor", "Island"), 1):
        guid = f"{index:032x}"
        scene = f"%YAML 1.1\nCamera:\n  m_Ref: {{guid: {guid}}}\nLight:\nCanvas:\nRectTransform:\n"
        (assets / f"Scenes/{name}.unity").write_text(scene, encoding="utf-8")
        (assets / f"Materials/{name}.mat.meta").write_text(f"guid: {guid}\n", encoding="utf-8")
        (assets / f"Materials/{name}.mat").write_text(
            f"  - _BaseColor: {{r: {index}.5, g: 0.125, b: 2e-2, a: 1}}\n", encoding="utf-8")
    (assets / "Scenes/Binary.unity").write_bytes(b"\0binary")
    actions = {"maps": [{"name": "UI", "bindings": [
        {"action": "Choose", "path": "<Gamepad>/buttonSouth"},
        {"action": "Choose", "path": "<Keyboard>/enter"},
        {"action": "Choose", "path": "<Keyboard>/enter"},
        {"action": "Move", "path": "2DVector", "isComposite": True},
        {"action": "Move", "path": "<Keyboard>/w", "name": "up", "isPartOfComposite": True},
        {"action": "Move", "path": "<Keyboard>/s", "name": "down", "isPartOfComposite": True},
        {"action": "Move", "path": "<Gamepad>/leftStick"},
        {"action": None, "path": "<Keyboard>/tab"},
    ]}]}
    (assets / "Controls.inputactions").write_text(json.dumps(actions), encoding="utf-8-sig")
    (assets / "Menu.uxml").write_text("<UXML/>", encoding="utf-8")
    (assets / "Menu.uss").write_text(".selected { opacity: 1; }", encoding="utf-8")

    # Put unrelated material GUIDs before Materials so the scene query must inspect them.
    for index in range(files):
        folder = assets / "Generated" / f"Area{index // 50:05d}"
        if index % 50 == 0:
            folder.mkdir(parents=True)
        pair = index // 2
        suffix = (".mat", ".prefab", ".cs", ".txt", ".prefab")[pair % 5]
        path = folder / f"Asset{pair:06d}{suffix}"
        if index % 2:
            path.with_suffix(suffix + ".meta").write_text(f"guid: {pair + 100:032x}\n", encoding="utf-8")
        elif suffix == ".mat":
            path.write_text("  - _Tint: {r: 0.1, g: 0.5, b: 1, a: 1}\n", encoding="utf-8")
        else:
            path.touch()


def invoke(command, label, *, as_text=False):
    start = perf_counter()
    try:
        result = subprocess.run(command, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, timeout=120)
    except (OSError, subprocess.TimeoutExpired):
        raise RuntimeError(f"{label} failed to start or timed out.") from None
    elapsed_ms = (perf_counter() - start) * 1000
    if result.returncode:
        raise RuntimeError(f"{label} exited with status {result.returncode}.")
    if as_text:
        return result.stdout.replace(b"\r\n", b"\n"), elapsed_ms
    try:
        return json.loads(result.stdout), elapsed_ms
    except ValueError:
        raise RuntimeError(f"{label} returned invalid JSON.") from None


def compare(binary, project, runs, label, action, *options):
    script = SCRIPTS / (action.replace("-", "_") + ".py")
    commands = {
        "Python": [sys.executable, "-B", "-X", "utf8", script, project, *options],
        "Rust": [binary, action, project, *options],
    }
    as_text = action == "lookup"
    expected, _ = invoke(commands["Python"], f"{label} Python", as_text=as_text)
    actual, _ = invoke(commands["Rust"], f"{label} Rust", as_text=as_text)
    if actual != expected:
        raise RuntimeError(f"{label} output mismatch during warm-up.")

    times = {"Python": [], "Rust": []}
    for trial in range(runs):
        order = ("Python", "Rust") if trial % 2 == 0 else ("Rust", "Python")
        for language in order:
            data, elapsed = invoke(commands[language], f"{label} {language}", as_text=as_text)
            if data != expected:
                raise RuntimeError(f"{label} {language} output changed in trial {trial + 1}.")
            times[language].append(elapsed)
    python_ms, rust_ms = median(times["Python"]), median(times["Rust"])
    print(f"{label:<32} {python_ms:10.2f} {rust_ms:10.2f} {python_ms / rust_ms:10.2f}x")


def verify_graph(binary, project):
    """Test depth, cycles, duplicate GUIDs and package version selection through the CLI."""
    assets = project / "Assets"

    def write_asset(folder, name, guid, references):
        body = ["%YAML 1.1", "--- !u!1 &1", "GameObject:"]
        for key in references:
            body.append(f"  - {{fileID: 1, guid: {key:032x}, type: 3}}")
        (folder / name).write_text("\n".join(body), encoding="utf-8")
        (folder / (name + ".meta")).write_text(f"guid: {guid:032x}\n", encoding="utf-8")

    write_asset(assets, "Dock.unity", 10, [11, 11, 12, 13, 14])
    write_asset(assets, "Boat.prefab", 11, [10, 15])
    write_asset(assets, "One.mat", 12, [])
    write_asset(assets, "Two.mat", 12, [])
    write_asset(assets, "Sail.mat", 15, [])
    for version, guid in [("1.2.3", 13), ("0.0.1", 14)]:
        package = project / "Library/PackageCache" / f"com.example.tools@{version}"
        package.mkdir(parents=True)
        info = {"name": "com.example.tools", "version": version}
        (package / "package.json").write_text(json.dumps(info), encoding="utf-8")
        write_asset(package, "Tool.asset", guid, [])

    command = [binary, "dependencies", project, "--asset", "Assets/Dock.unity"]
    direct, _ = invoke([*command, "--depth", "1"], "Direct dependencies")
    nested, _ = invoke([*command, "--packages"], "Nested dependencies")
    if [edge["status"] for edge in direct["edges"]] != ["resolved", "ambiguous", "unresolved", "unresolved"]:
        raise RuntimeError("Unexpected direct, duplicate or external references.")
    if nested["scanned"] != ["Assets/Dock.unity", "Assets/Boat.prefab", "Assets/Sail.mat"]:
        raise RuntimeError("Nested references lost a material or visited a cycle twice.")
    expected = [("resolved", "Assets/Boat.prefab"), ("ambiguous", None),
                ("package", "Packages/com.example.tools/Tool.asset"), ("unresolved", None),
                ("resolved", "Assets/Dock.unity"), ("resolved", "Assets/Sail.mat")]
    if [(edge["status"], edge.get("to")) for edge in nested["edges"]] != expected:
        raise RuntimeError("Unexpected dependency targets or package version.")
    print("Dependency depth, cycles, duplicates and locked package checks passed.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--binary", type=Path, default=BINARY, help="Path to the release executable.")
    parser.add_argument("--project", type=Path, help="Also read a real Unity project.")
    parser.add_argument("--lookup", metavar="TERM", help="Also time an API query using the project's Hub Editor.")
    parser.add_argument("--package-lookup", nargs=2, metavar=("ID", "TERM"),
                        help="Also time a search of an installed package manual.")
    parser.add_argument("--runs", type=int, default=5, help="Timed runs per tool and case (default 5).")
    parser.add_argument("--files", type=int, default=2500, help="Additional synthetic files under Assets.")
    args = parser.parse_args()
    if (args.lookup or args.package_lookup) and not args.project:
        parser.error("Documentation searches require --project.")
    if args.runs < 1 or args.files < 1:
        parser.error("--runs and --files must be positive.")
    if not args.binary.is_file():
        parser.error("Build the release executable first or supply --binary.")
    binary = args.binary.resolve()
    print(f"Median milliseconds including startup and output, {args.runs} runs after one warm-up per tool.")
    print(f"Synthetic fixture with 10 fixed and {args.files} generated files under Assets.")
    print(f"{'Case':<32} {'Python':>10} {'Rust':>10} {'Python/Rust':>11}")
    try:
        with tempfile.TemporaryDirectory(prefix="UnityExpertCore-") as directory:
            project = Path(directory)
            create_fixture(project, args.files)
            compare(binary, project, args.runs, "Synthetic context", "project-context")
            compare(binary, project, args.runs, "Synthetic package selection", "project-context",
                    "--package", "com.example.local", "--package", "com.example.unknown")
            compare(binary, project, args.runs, "Synthetic profile", "design-profile")
            compare(binary, project, args.runs, "Synthetic scene", "design-profile", "--scene", SCENE)
        with tempfile.TemporaryDirectory(prefix="UnityExpertGraph-") as directory:
            project = Path(directory)
            create_fixture(project, 0)
            verify_graph(binary, project)
        if args.project:
            compare(binary, args.project, args.runs, "Project context", "project-context")
            compare(binary, args.project, args.runs, "Project profile", "design-profile")
            if args.lookup:
                compare(binary, args.project, args.runs, "Editor XML lookup", "lookup", args.lookup)
            if args.package_lookup:
                package, term = args.package_lookup
                compare(binary, args.project, args.runs, "Package manual lookup", "lookup",
                        term, "--package", package)
    except RuntimeError as error:
        print(error, file=sys.stderr)
        return 1
    except OSError:
        print("Unable to create or clean up the temporary project.", file=sys.stderr)
        return 1
    print("All measured results matched the Python reference.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
