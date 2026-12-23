"""Exercise the local design tools on temporary fixtures. No network or Unity needed."""

from datetime import date
import json
from pathlib import Path
import subprocess
import sys
import tempfile
from urllib.parse import urlparse


SCRIPTS = Path(__file__).resolve().parents[1] / "skills/unity-expert/scripts"
sys.dont_write_bytecode = True
if str(SCRIPTS) not in sys.path:
    sys.path.insert(0, str(SCRIPTS))
import design_profile
import game_references as games
import palette


def check(condition, message):
    if not condition:
        raise ValueError(message)


def verify_catalog():
    titles = set()
    cards = list(games.catalog())
    fields = {"game", "tags", "observation", "principle", "adapt", "avoid", "test", "source", "checked"}
    for record in cards:
        check(set(record) == fields, f"Unexpected fields in {record.get('game')}")
        for key in fields - {"tags"}:
            check(isinstance(record[key], str) and record[key].strip(), f"Empty {key}")
        name = games.normalize(record["game"])
        check(name and name not in titles, f"Duplicate or empty title {name}")
        titles.add(name)
        tags = record["tags"]
        check(isinstance(tags, list) and len(set(tags)) == len(tags) >= 2 and
              all(tag.strip() == tag.lower() and games.normalize(tag) for tag in tags),
              f"Review tags for {name}")
        url = urlparse(record["source"])
        check(url.scheme == "https" and url.netloc and (url.path.strip("/") or url.query or
              name.replace(" ", "") in url.netloc.replace("-", "")), f"Review source for {name}")
        check(date.fromisoformat(record["checked"]).isoformat() == record["checked"], f"Check date for {name}")
        check(games.search(cards, "", record["game"], {})[0]["game"] == record["game"], name)
    check(cards, "Missing game references.")

    def first(query, **profile):
        matches = games.search(cards, query, None, profile)
        check(matches, f"No hit for {query}")
        return matches[0]["game"]

    check(first("Menü Farben") == first("menue farben") == "Persona 5", "German tags")
    check(first("combat telegraph") == "Into the Breach", "Combat tags")
    check(first("erkundung zeitschleife") == "Outer Wilds", "Exploration tags")
    check(first("inventory", prefer_tags=["kapazität"]) == "Resident Evil Requiem", "Tag tiebreaker")
    check(first("inventar farben", prefer_tags=["kapazität"]) == "Persona 5", "Primary tag coverage")
    check(not games.search(cards, "", "Persona 5000", {}), "Unknown sequel returned an older title")
    check(not games.search(cards, "inventarisch", None, {"prefer_tags": ["inventory"]}), "False match")
    check(not games.search(cards, "", "Persona 5", {"exclude_games": ["PERSONA-5"]}), "Excluded title")
    return len(cards)


def verify_cases():
    cards = list(games.catalog())
    records = {row["game"]: row for row in cards}
    cases = json.loads((games.REFERENCES / "design-cases.json").read_text(encoding="utf-8-sig"))
    index = games.review(cards, "", None, 2)
    check(len(index) == len(cases) >= 30, "Duplicate or missing design cases")
    for row in cases:
        for field in ("id", "diagnose", "question", "prototype", "test"):
            check(row[field].strip(), f"Missing {field}")
        check(len(set(row["terms"])) == len(row["terms"]) >= 2, row["id"])
        hit = games.review(cards, row["id"], None, 1)["matches"][0]
        check(hit["id"] == row["id"], row["id"])
        check(len({ref["game"] for ref in hit["examples"]}) == 2, row["id"])
        for ref in hit["examples"]:
            check(ref["transfer"].strip() and ref["source"] == records[ref["game"]]["source"], row["id"])
    probes = [
        ("Die Spieler warten im Koop aufeinander", "cooperation"),
        ("Der Sprung ist schwammig", "movement"),
        ("Players get lost at the first fork", "navigation"),
        ("Menue Farben Kontrast", "visual-identity"),
        ("unfair boss telegraph", "combat-read"),
        ("Grind nach dem Neustart", "progression"),
        ("Bad luck with loot drops", "loot"),
        ("Mein Roguelite gibt pro erfolgreichem Lauf 7 Prozent Chance. Ist eine Garantie im 25. Lauf sinnvoll?", "loot"),
        ("Kein Fund nach 25 Siegen, Dropchance oder Garantie ändern?", "loot"),
        ("Spieler verlieren beim Sortieren den Fokus im Inventar", "inventory"),
        ("How do I keep a stronger player from waiting in co-op?", "cooperation"),
        ("Wie zeige ich Gefahr ohne Farbe und ohne Ton?", "accessibility"),
        ("Players keep getting lost on the way back", "navigation"),
        ("Rätsel ohne Spoiler", "puzzle"),
        ("Stau und Durchsatz in der Fabrik", "production"),
        ("dialogue choices", "narrative"),
        ("gamepad inventar fokus", "inventory"),
        ("Wie verhindern wir einen Softlock bei den Kosten?", "economy"),
    ]
    for query, want in probes:
        check(games.review(cards, query, None, 1)["matches"][0]["id"] == want, query)
    check(not games.review(cards, "fictitiousterm", None, 2)["matches"], "Invented match")
    print(f"{len(cases)} design cases and {len(probes)} symptom queries passed.")


def verify_project(root):
    assets = root / "Assets"
    assets.mkdir()
    (root / "Design").mkdir()
    brief = root / games.PROFILE
    brief.write_text(json.dumps({"exclude_games": ["Persona 5"], "theme": "Sunken garden"}))
    for index in (1, 2):
        guid = str(index) * 32
        (assets / f"{index}.unity").write_text(f"%YAML 1.1\nCamera:\n  m_Ref: {{guid: {guid}}}\n")
        (assets / f"{index}.mat.meta").write_text("guid: " + guid)
        (assets / f"{index}.mat").write_text("  - _BaseColor: {r: 1.5, g: 0.1, b: 0.2, a: 1}\n")
    (assets / "scene.uxml").write_text("<UXML/>")
    (assets / "input.inputactions").write_text(json.dumps({"maps": [
        {"name": "UI", "bindings": [{"action": "Choose", "path": "<Gamepad>/buttonSouth"}]}]}))
    before = {p: p.read_bytes() for p in root.rglob("*") if p.is_file()}
    sample = design_profile.profile(root, Path("Assets/2.unity"))
    check(sample["material_sample"] == [{"asset": "Assets/2.mat",
          "serialized_rgba": {"_BaseColor": [1.5, 0.1, 0.2, 1.0]}}], "Scene bleed or clamped HDR")
    info = sample["project_inventory"]
    check(info["counts"][".uxml"] == 1 and
          info["input_assets"][0]["declared"]["device_layouts"] == ["Gamepad"], "Asset counts")
    try:
        design_profile.profile(root, Path("../outside.unity"))
    except ValueError:
        pass
    else:
        raise ValueError("A scene outside Assets was accepted.")
    output = subprocess.check_output([sys.executable, "-B", str(SCRIPTS / "game_references.py"),
                                      "inventar", "--project", str(root)])
    result = json.loads(output)
    check(result["profile"]["theme"] == "Sunken garden" and result["matches"] and
          all(hit["game"] != "Persona 5" for hit in result["matches"]), "Project exclusions")
    check(before == {p: p.read_bytes() for p in root.rglob("*") if p.is_file()}, "Project was modified")
    brief.write_text('{"prefer_tags":"inventory"}')
    try:
        games.read_profile(brief)
    except ValueError:
        pass
    else:
        raise ValueError("Malformed preferences accepted.")


def verify():
    count = verify_catalog()
    verify_cases()
    with tempfile.TemporaryDirectory() as folder:
        verify_project(Path(folder))
    example = games.read_profile(games.REFERENCES / "design-profile.example.json")
    check(list(palette.compare(example["palette"])), "No palette pairs")
    pairs = list(palette.compare({"ink": "#000000", "paper": "#FFFFFF", "gray": "#777777"}))
    check(pairs[0]["ratio"] == 21 and pairs[2]["at_least_3"] and not pairs[2]["at_least_4_5"],
          "Unexpected sRGB ratios")
    print(f"{count} game records. Title, tag, preference, project, scene and palette checks passed.")


if __name__ == "__main__":
    verify()
