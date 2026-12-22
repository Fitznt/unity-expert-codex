"""Find Unity API overloads or package documentation in an existing local installation."""

import argparse
import json
import os
from pathlib import Path
import sys
import xml.etree.ElementTree as ET

sys.dont_write_bytecode = True
from project_context import PACKAGE_ID, snapshot


def managed_directory(version, supplied):
    if supplied:
        managed = supplied.resolve()
        if version not in managed.parts:
            raise ValueError(f"Expected a Hub installation with {version} in the Managed path.")
        return managed
    roots = [
        Path(os.getenv("ProgramFiles", "C:/Program Files")) / "Unity/Hub/Editor",
        Path("/Applications/Unity/Hub/Editor"),
        Path.home() / "Unity/Hub/Editor",
    ]
    for root in roots:
        for suffix in ("Editor/Data/Managed", "Unity.app/Contents/Managed"):
            candidate = root / version / suffix
            if (candidate / "UnityEngine.xml").is_file():
                return candidate
    raise ValueError(f"Cannot locate {version}. Supply its Managed folder with --managed.")


def engine_matches(directory, term):
    for filename in ("UnityEngine.xml", "UnityEditor.xml"):
        source = directory / filename
        if not source.is_file():
            raise ValueError(f"Missing {filename} in the selected Editor.")
        for _, member in ET.iterparse(source, events=("end",)):
            if member.tag != "member":
                continue
            signature = member.get("name", "")
            symbol = signature[2:].partition("(")[0].casefold()
            if term in symbol:
                exact = symbol == term or symbol.endswith("." + term)
                summary = " ".join("".join(member.itertext()).split())
                yield (0 if exact else 1, signature, summary[:700])
            member.clear()


def package_docs(project, package, row):
    version = row.get("resolved_version")
    if not version or row.get("source") not in {"registry", "builtin"}:
        raise ValueError(f"{package} needs a registry or built-in version in packages-lock.json.")
    cache = project / "Library" / "PackageCache"
    matches = []
    for path in cache.glob(package + "@*"):
        metadata = path / "package.json"
        if not metadata.is_file():
            continue
        info = json.loads(metadata.read_text(encoding="utf-8-sig"))
        if info.get("name") == package and info.get("version") == version:
            matches.append(path / "Documentation~")
    if len(matches) != 1 or not matches[0].is_dir():
        raise ValueError(f"Expected one local Documentation~ directory for {package} {version}.")
    return matches[0]


def heading_underline(lines, index):
    return index < len(lines) and set(lines[index].strip()) in ({"="}, {"-"})


def package_matches(directory, term):
    for page in directory.rglob("*.md"):
        best = None
        lines = page.read_text(encoding="utf-8-sig").splitlines()
        for number, line in enumerate(lines, 1):
            position = line.casefold().find(term)
            if position < 0:
                continue
            underlined = heading_underline(lines, number)
            score = 0 if line.lstrip().startswith("#") or underlined else 1
            if best is None or score < best[0]:
                start = max(0, position - 110)
                excerpt = line[start:start + 360]
                if score == 0:
                    first = number + int(underlined)
                    for index in range(first, min(first + 10, len(lines))):
                        following = lines[index].strip()
                        if not following:
                            continue
                        if following.startswith("#") or len(excerpt) >= 360 or heading_underline(lines, index + 1):
                            break
                        excerpt += " " + following[:359 - len(excerpt)]
                best = (score, f"{page.relative_to(directory).as_posix()}:{number}", excerpt.strip())
            if score == 0:
                break
        if best:
            yield best


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("project", type=Path)
    parser.add_argument("term", help="Member name, e.g. Rigidbody.MovePosition, or a package phrase")
    source = parser.add_mutually_exclusive_group()
    source.add_argument("--managed", type=Path, help="Override the Editor's Managed directory")
    source.add_argument("--package", help="Search an installed registry or built-in package manual")
    parser.add_argument("--limit", type=int, default=6)
    args = parser.parse_args()
    term = args.term.strip().casefold()
    if not term or args.limit < 1:
        parser.error("Provide a search term and a positive result limit.")
    if args.package and not PACKAGE_ID.fullmatch(args.package):
        parser.error("Invalid package ID.")
    try:
        project = args.project
        context = snapshot(project, [args.package] if args.package else [])
        version = context["editor_version"]
        if args.package:
            row = context["packages"][args.package]
            directory = package_docs(project, args.package, row)
            results = sorted(package_matches(directory, term))
            label = f"{args.package} {row['resolved_version']} Documentation~"
        else:
            directory = managed_directory(version, args.managed)
            results = sorted(engine_matches(directory, term))
            label = "UnityEngine.xml and UnityEditor.xml"
    except (OSError, ValueError, ET.ParseError) as error:
        print(error, file=sys.stderr)
        return 2
    print(f"Unity {version} | {label} | {len(results)} matches")
    for _, symbol, summary in results[:args.limit]:
        print(f"{symbol}\n  {summary}")
    return 0 if results else 1


if __name__ == "__main__":
    sys.exit(main())
