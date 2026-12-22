"""Read a bounded sample of authored Unity assets. Requires Python 3.8+."""

import argparse
import json
import math
import os
from pathlib import Path
import re
import sys


GUID = re.compile(r"\bguid:\s*([0-9a-f]{32})\b", re.I)
COLOR = re.compile(
    r"^\s*-\s+([\w.]+):\s*\{r:\s*([\d.eE+-]+),\s*g:\s*([\d.eE+-]+),"
    r"\s*b:\s*([\d.eE+-]+),\s*a:\s*([\d.eE+-]+)\s*\}",
    re.M,
)
DEVICE = re.compile(r"^<([\w-]+)>/[\w/{}.*-]+$")
MAX_FILES = 50000
MAX_MATERIALS = 2048
SAMPLE = 8


def inventory(assets, notes):
    files = {suffix: [] for suffix in (".unity", ".uxml", ".uss", ".tss", ".inputactions", ".mat")}
    count = 0
    for folder, dirs, names in os.walk(assets, onerror=lambda _: notes.add("Unreadable asset directory.")):
        base = Path(folder)
        # Skip links and Windows junctions, including junctions that loop back into Assets.
        dirs[:] = sorted(d for d in dirs if not (base / d).is_symlink() and (base / d).resolve() == base / d)
        for name in sorted(names):
            count += 1
            if count > MAX_FILES:
                notes.add(f"Inventory stopped after {MAX_FILES} files.")
                return files
            path = base / name
            suffix = path.suffix.lower()
            if suffix in files and not path.is_symlink():
                files[suffix].append(path)
    return files


def read_text(path, limit, notes):
    try:
        if path.is_symlink() or path.stat().st_size > limit:
            notes.add("Skipped oversized or linked files.")
            return ""
        with path.open("rb") as stream:
            data = stream.read(limit + 1)
        if len(data) > limit or b"\0" in data:
            notes.add("Skipped oversized or binary files.")
            return ""
        return data.decode("utf-8-sig")
    except (OSError, UnicodeError):
        notes.add("Skipped unreadable, missing or non-UTF-8 files.")
        return ""


def input_summary(path, notes):
    try:
        data = json.loads(read_text(path, 2 * 1024 * 1024, notes))
        devices = set()
        samples = {}
        alternatives = {}
        parts = []
        maps = []
        for entry in data["maps"]:
            name = entry["name"]
            if not isinstance(name, str) or not re.fullmatch(r"[\w .()-]{1,80}", name):
                continue
            maps.append(name)
            for binding in entry["bindings"]:
                control = binding["path"]
                match = DEVICE.fullmatch(control)
                if match:
                    devices.add(match.group(1))
                    action = binding["action"]
                    if not isinstance(action, str) or not re.fullmatch(r"[\w .()-]{1,80}", action):
                        continue
                    key = f"{name}/{action}"
                    if binding.get("isPartOfComposite") is True:
                        if len(parts) < SAMPLE:
                            part = binding.get("name")
                            if not isinstance(part, str) or not re.fullmatch(r"[\w .()-]{1,80}", part):
                                part = None
                            parts.append({"action": key, "part": part, "path": control[:100]})
                        continue
                    if key in samples:
                        if control[:100] != samples[key]:
                            others = alternatives.setdefault(key, [])
                            if len(others) < SAMPLE and control[:100] not in others:
                                others.append(control[:100])
                    elif len(samples) < SAMPLE:
                        samples[key] = control[:100]
        return {"maps": maps[:SAMPLE], "device_layouts": sorted(devices)[:16],
                "binding_sample": samples, "binding_alternatives": alternatives, "composite_part_sample": parts}
    except (ValueError, KeyError, TypeError, RecursionError):
        notes.add("One or more Input Actions assets could not be parsed.")
        return None


def material_colors(path, notes):
    text = read_text(path, 512 * 1024, notes)
    colors = {}
    for match in COLOR.finditer(text):
        key = match.group(1)
        if not re.search(r"color|tint|emission", key, re.I):
            continue
        try:
            rgba = [float(value) for value in match.groups()[1:]]
        except ValueError:
            continue
        if all(math.isfinite(value) for value in rgba):
            colors[key] = rgba
        if len(colors) == 5:
            break
    return colors


def profile(project, selected):
    project = project.resolve()
    assets = project / "Assets"
    if not assets.is_dir() or assets.resolve() != assets:
        raise ValueError("Expected a Unity project with a local Assets directory.")
    notes = set()
    files = inventory(assets, notes)

    def relative(path):
        return path.relative_to(project).as_posix()

    if selected:
        if selected.anchor or ".." in selected.parts or selected.suffix.lower() != ".unity":
            raise ValueError("Use a relative scene path such as Assets/Scenes/Main.unity.")
        scene = project / selected if selected.parts[0] == "Assets" else assets / selected
        if scene.resolve() != scene or not scene.is_file():
            raise ValueError("Scene missing or linked outside the local asset tree.")
        scenes = [scene]
    else:
        scenes = files[".unity"][:SAMPLE]

    scene_details = []
    referenced = set()
    for scene in scenes:
        text = read_text(scene, 8 * 1024 * 1024, notes)
        row = {"asset": relative(scene)}
        if not re.search(r"^(?:%YAML|--- !u!)", text, re.M):
            row["status"] = "unavailable_as_unity_text"
        else:
            referenced.update(guid.lower() for guid in GUID.findall(text))
            row["serialized_components"] = {
                kind: text.count("\n" + kind + ":") for kind in ("Camera", "Light", "Canvas", "RectTransform")
            }
        scene_details.append(row)

    materials = []
    if selected and not referenced:
        candidates = []
    else:
        candidates = files[".mat"]
    if len(candidates) > MAX_MATERIALS:
        notes.add(f"Material search limited to {MAX_MATERIALS} assets.")
    for path in candidates[:MAX_MATERIALS]:
        if selected:
            meta = read_text(path.with_name(path.name + ".meta"), 65536, notes)
            match = GUID.search(meta)
            if not match or match.group(1).lower() not in referenced:
                continue
        colors = material_colors(path, notes)
        if colors:
            materials.append({"asset": relative(path), "serialized_rgba": colors})
        if len(materials) == SAMPLE:
            break
    return {
        "scene_sample": scene_details,
        "material_scope": "direct_scene_asset_guids" if selected else "project_assets",
        "material_sample": materials,
        "project_inventory": {
            "counts": {suffix: len(paths) for suffix, paths in files.items()},
            "ui_asset_sample": [relative(p) for p in (files[".uxml"] + files[".uss"] + files[".tss"])[:SAMPLE]],
            "input_assets": [
                {"asset": relative(p), "declared": input_summary(p, notes)}
                for p in files[".inputactions"][:SAMPLE]
            ],
        },
        "notes": sorted(notes),
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("project", type=Path)
    parser.add_argument("--scene", type=Path, help="Limit scene and material samples to Assets/Scenes/Example.unity")
    args = parser.parse_args()
    try:
        result = profile(args.project, args.scene)
    except ValueError as error:
        print(error, file=sys.stderr)
        return 1
    except (OSError, RuntimeError):
        print("Unable to resolve the local asset tree.", file=sys.stderr)
        return 1
    print(json.dumps(result, ensure_ascii=True, separators=(",", ":")))
    return 0


if __name__ == "__main__":
    sys.exit(main())
