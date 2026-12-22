"""Read the Unity version and package snapshot. Requires Python 3.8+."""

import argparse
import json
import re
import sys
from pathlib import Path


VERSION = re.compile(r"[0-9]+\.[0-9]+\.[0-9]+(?:[-+][0-9A-Za-z.+-]+)?")
PACKAGE_ID = re.compile(r"[a-zA-Z0-9][a-zA-Z0-9._-]*")
KNOWN_SOURCES = {"registry", "builtin", "git", "local", "local-tarball", "embedded"}


def read_dependencies(path):
    try:
        with path.open(encoding="utf-8-sig") as stream:
            document = json.load(stream)
    except FileNotFoundError:
        return None
    except (OSError, ValueError):
        raise ValueError(f"Could not read {path.name} as JSON.") from None
    dependencies = document.get("dependencies") if isinstance(document, dict) else None
    if not isinstance(dependencies, dict):
        raise ValueError(f"Missing dependencies object in {path.name}.")
    if any(not PACKAGE_ID.fullmatch(key) for key in dependencies):
        raise ValueError(f"Invalid package identifier in {path.name}.")
    return dependencies


def safe_version(value):
    # File and Git dependencies may contain usernames, private URLs or absolute paths.
    if isinstance(value, str) and VERSION.fullmatch(value):
        return value
    return None


def snapshot(project, selection):
    version_file = project / "ProjectSettings" / "ProjectVersion.txt"
    try:
        settings = version_file.read_text(encoding="utf-8-sig")
    except (OSError, UnicodeError):
        raise ValueError("Could not read ProjectSettings/ProjectVersion.txt.") from None
    editor = re.search(r"^m_EditorVersion:\s*([0-9][a-zA-Z0-9.\-]*)\s*$", settings, re.M)
    if not editor:
        raise ValueError("Missing m_EditorVersion in ProjectVersion.txt.")

    manifest = read_dependencies(project / "Packages" / "manifest.json")
    locked = read_dependencies(project / "Packages" / "packages-lock.json")
    names = set(manifest or {}) | set(locked or {})
    rows = {}
    for name in sorted(set(selection) if selection else names):
        row = {}
        if manifest is not None and name in manifest:
            row["requested_version"] = safe_version(manifest[name])
        if locked is not None and name in locked:
            entry = locked[name]
            if not isinstance(entry, dict):
                raise ValueError("Invalid package entry in packages-lock.json.")
            source = entry.get("source")
            row["source"] = source if isinstance(source, str) and source in KNOWN_SOURCES else "unknown"
            row["state"] = "locked"
            row["resolved_version"] = safe_version(entry.get("version"))
        elif "requested_version" in row:
            row["state"] = "requested_only"
        else:
            row["state"] = "not_listed" if locked is not None else "unknown"
        rows[name] = row
    return {
        "editor_version": editor.group(1),
        "manifest_available": manifest is not None,
        "lock_available": locked is not None,
        "packages": rows,
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("project", nargs="?", type=Path, default=Path.cwd(),
                        help="Unity project directory (default: current directory)")
    group = parser.add_mutually_exclusive_group()
    group.add_argument("--package", action="append", metavar="ID",
                       help="Show this exact package ID. Repeat to inspect several packages.")
    group.add_argument("--list", action="store_true", help="List all package IDs (default).")
    args = parser.parse_args()
    if any(not PACKAGE_ID.fullmatch(name) for name in args.package or []):
        parser.error("--package requires a package ID.")
    try:
        report = snapshot(args.project, args.package)
    except ValueError as error:
        print(str(error), file=sys.stderr)
        return 1
    print(json.dumps(report, indent=2))
    return 0


if __name__ == "__main__":
    sys.exit(main())
