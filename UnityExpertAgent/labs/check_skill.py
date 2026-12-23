"""Verify offline coverage and local links without launching an Editor."""

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SKILL = ROOT / "skills/unity-expert"
sys.dont_write_bytecode = True
sys.path.insert(0, str(SKILL / "scripts"))
import topic
import check_design
import check_balance


def verify():
    license_text = (ROOT.parent / "LICENSE").read_text(encoding="utf-8")
    for path in (SKILL / "LICENSE", ROOT / "editor-package/LICENSE.md"):
        if path.read_text(encoding="utf-8") != license_text:
            raise ValueError(f"{path} differs from the repository license.")
    for path in (ROOT.parent / "README.md", SKILL / "SKILL.md", ROOT / "editor-package/package.json"):
        if "https://github.com/Fitznt/unity-expert-codex" not in path.read_text(encoding="utf-8"):
            raise ValueError(f"{path} is missing the original project link.")
    register = (topic.REFERENCES / "CURRICULUM.md").read_text(encoding="utf-8-sig")
    numbers = [int(value) for value in re.findall(r"^(\d+)\. ", register, re.M)]
    if numbers != list(range(1, 501)):
        raise ValueError("Check the 500 curriculum numbers and their order.")
    rows = list(topic.topics())
    if [row[0] for row in rows] != numbers or any(not all(row) for row in rows):
        raise ValueError("Each topic needs one title, decision and proposed test in ID order.")
    observed = topic.observations()
    if set(observed).difference(numbers):
        raise ValueError("A lab references an unknown topic.")
    probes = {name for records in observed.values() for name, result in records}
    sources = (ROOT / "labs/archetypes/Assets/Editor").glob("*.cs")
    emitted = set()
    for source in sources:
        emitted.update(re.findall(r"UNITY_EXPERT_([A-Z_]+)_PASS", source.read_text(encoding="utf-8")))
    if probes != emitted - {"SUITE"}:
        raise ValueError(f"Check the lab result names: {probes ^ (emitted - {'SUITE'})}")

    entry = SKILL / "SKILL.md"
    pending = [entry]
    visited = set()
    while pending:
        page = pending.pop()
        if page in visited:
            continue
        visited.add(page)
        body = page.read_text(encoding="utf-8-sig")
        for link in re.findall(r"\]\(([^)]+)\)", body):
            if link.startswith(("https://", "http://", "#")):
                continue
            target = (page.parent / link.split("#")[0]).resolve()
            if SKILL not in target.parents or not target.is_file():
                raise ValueError(f"{page.name} has an unresolved local link to {link}")
            if target.suffix == ".md":
                pending.append(target)
    orphans = set(topic.REFERENCES.glob("*.md")) - visited
    if orphans:
        raise ValueError(f"Guides unreachable from SKILL.md: {orphans}")
    check_design.verify()
    check_balance.verify()
    print(f"{len(rows)} checks, {len(visited) - 1} reachable references, "
          f"{len(probes)} recorded probes linked to {len(observed)} topic IDs.")


if __name__ == "__main__":
    verify()
