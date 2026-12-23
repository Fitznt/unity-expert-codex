"""Compare every embedded design case and game with the installed Python data."""
import argparse
import json
from pathlib import Path
import subprocess
import sys
import tempfile

from check_design import check, games, SCRIPTS
from compare_core import BINARY


def output(command, valid=True):
    process = subprocess.run(command, capture_output=True, timeout=15)
    if not valid:
        check(process.returncode and not process.stdout and b"Traceback" not in process.stderr, command)
        return None
    check(process.returncode == 0, process.stderr)
    return json.loads(process.stdout)


def verify(binary):
    cards = list(games.catalog())
    index = games.review(cards, "", None, 2)
    check(output([binary, "design"]) == index, "Design case index")
    check(output([binary, "games"]) == {c["game"]: c["tags"] for c in cards}, "Game index")
    for title in index:
        check(output([binary, "design", title]) == games.review(cards, title, None, 2), title)
    for card in cards:
        title = card["game"]
        expected = games.search(cards, "", title, {})
        check(output([binary, "games", "--game", title])["matches"] == expected, title)

    with tempfile.TemporaryDirectory(prefix="UnityExpertBrief-") as directory:
        root = Path(directory)
        (root / "Assets").mkdir()
        path = root / games.PROFILE
        path.parent.mkdir()
        python = [sys.executable, "-B", SCRIPTS / "game_references.py"]

        def compare(native, fallback, valid=True):
            flags = ["--project", root]
            answer = output([binary, *native, *flags], valid)
            check(answer == output([*python, *fallback, *flags], valid), native)
            return answer

        # Test-only entry, never presented as a verified game.
        entry = dict.fromkeys(("observation", "principle", "adapt", "avoid", "test"), "Fixture")
        entry.update(game="Test Orbit", tags=["orbital", "umlaufbahn"], checked="2026-01-01",
                     source="https://example.invalid/fixture")
        profile = {"project_games": [entry], "exclude_games": ["Persona-5"],
                   "exclude_tags": ["handoff"], "prefer_tags": ["controller"]}
        path.write_text(json.dumps(profile), encoding="utf-8-sig")
        before = path.read_bytes()
        titles = compare(["games"], ["--list"])
        check("Test Orbit" in titles and "Persona 5" not in titles and "Overcooked! 2" not in titles, "Index")
        game = compare(["games", "Umlaufbahn"], ["umlaufbahn"])
        check(game["matches"][0]["project_reference"] and "project_games" not in game["profile"], "Project card")
        check(not compare(["games", "--game", "Persona 5"], ["--game", "Persona 5"])["matches"], "Exclusion")
        for title in ("Pokemon Pokopia", "Poke\u0301mon Pokopia"):
            result = compare(["games", "--game", title], ["--game", title])
            check(result["matches"][0]["game"] == "Pokémon Pokopia", "Title normalization")
        for query in ("Koop Leerlauf", "Menü Farben", "inventory focus", "movement", "fictitiousterm"):
            case = compare(["design", query], ["--design", query])
            check("Test Orbit" not in str(case), "Unrelated project notes in design response")
        check(before == path.read_bytes(), "Read-only query changed the brief")
        localized = dict(entry, game="Ōkami Test")
        local_profile = {"project_games": [localized], "exclude_games": ["Poke\u0301mon Pokopia"]}
        path.write_text(json.dumps(local_profile), encoding="utf-8")
        local_title = ["--game", "O\u0304kami Test"]
        check(compare(["games", *local_title], local_title)["matches"][0]["game"] == "Ōkami Test", "NFC")
        check("Pokémon Pokopia" not in compare(["games"], ["--list"]), "Normalized exclusion")
        for invalid in ({"project_games": [dict(entry, game="Persona 5")]}, {"project_games": [None]},
                        {"project_games": [localized, dict(entry, game="O\u0304kami Test")]},
                        {"project_games": [dict(entry, game="Poke\u0301mon Pokopia")]},
                        {"project_games": [dict(entry, source="https://localhost?x=.org")]},
                        {"project_games": [dict(entry, checked="2025-02-29")]},
                        {"project_games": [dict(entry, tags=["menü", "menue"])]},
                        {"project_games": [dict(entry, source="file:local")]}, {"exclude_tags": "wrong"}):
            path.write_text(json.dumps(invalid), encoding="utf-8")
            compare(["games", "inventory"], ["inventory"], False)
    print(f"Rust and Python agree on {len(cards)} game records, {len(index)} cases and project filters.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--binary", type=Path, default=BINARY)
    verify(parser.parse_args().binary.resolve())
