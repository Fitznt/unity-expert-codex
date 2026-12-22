"""Find sourced design examples locally by title or English and German keywords."""

import argparse
import json
from pathlib import Path
import re
import sys
import unicodedata


REFERENCES = Path(__file__).resolve().parents[1] / "references"
PROFILE = Path("Design/game-profile.json")


def normalize(text):
    # Support both "Menü" and "Menue", plus titles with punctuation.
    text = unicodedata.normalize("NFC", text).casefold()
    text = text.replace("ä", "ae").replace("ö", "oe").replace("ü", "ue")
    return " ".join(re.findall(r"[^\W_]+", text))


def catalog():
    for path in sorted((REFERENCES / "games").glob("*.json")):
        yield from json.loads(path.read_text(encoding="utf-8-sig"))


def read_profile(path):
    if path is None:
        return {}
    with path.open(encoding="utf-8-sig") as file:
        data = file.read(65537)
    if len(data) > 65536:
        raise ValueError("Keep the design profile under 64K characters.")
    profile = json.loads(data)
    if not isinstance(profile, dict):
        raise ValueError("Expected a design profile object.")
    for key in ("prefer_tags", "exclude_games"):
        items = profile.get(key, [])
        if not isinstance(items, list) or not all(isinstance(s, str) and normalize(s) for s in items):
            raise ValueError(f"{key} must be an array of nonempty strings.")
    return profile


def search(cards, query, game, profile):
    """Match whole tags and rank by distinct query terms. Preferences only break ties."""
    terms = normalize(query)
    excluded = {normalize(s) for s in profile.get("exclude_games", [])}
    preferred = {normalize(s) for s in profile.get("prefer_tags", [])}
    ranked = []
    for card in cards:
        title = normalize(card["game"])
        if title in excluded or (game and title != normalize(game)):
            continue
        tags = {normalize(t): t for t in card["tags"]}
        matched = [tag for tag in tags if f" {tag} " in f" {terms} "]
        exact = bool(game) or title == terms
        if not exact and not matched:
            continue
        covered = {word for tag in matched for word in tag.split()}
        fit = sorted(preferred.intersection(tags))
        rank = (not exact, -len(covered), -len(fit), title)
        entry = dict(card, matched_tags=[tags[t] for t in matched],
                     preferred_tags=[tags[t] for t in fit])
        ranked.append((rank, entry))
    return [entry for _, entry in sorted(ranked, key=lambda row: row[0])]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("keywords", nargs="*", help="Use a few whole tags such as 'inventar farben'.")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--game", help="Require an exact title, ignoring case and punctuation.")
    mode.add_argument("--list", action="store_true", help="List all local titles and tags.")
    context = parser.add_mutually_exclusive_group()
    context.add_argument("--project", type=Path, help="Look for Design/game-profile.json in this project.")
    context.add_argument("--profile", type=Path, help="Read a specific design brief as JSON.")
    parser.add_argument("--limit", type=int, default=3)
    args = parser.parse_args()
    if args.limit < 1:
        parser.error("--limit must be positive.")
    if args.keywords and (args.list or args.game is not None):
        parser.error("Use keywords, --game or --list separately.")
    if not (args.list or normalize(args.game or " ".join(args.keywords))):
        parser.error("Provide keywords, an exact --game title or --list.")
    try:
        path = args.profile
        if args.project:
            project = args.project.resolve()
            if not (project / "Assets").is_dir():
                parser.error("--project requires a Unity project with an Assets folder.")
            candidate = project / PROFILE
            if candidate.resolve() != candidate:
                parser.error("For a linked design brief use --profile explicitly.")
            path = candidate if candidate.exists() else None
        profile = read_profile(path)
        cards = list(catalog())
        if not cards:
            parser.error("No local reference files found. Check the skill installation.")
        if args.list:
            print(json.dumps({row["game"]: row["tags"] for row in cards}, indent=2, ensure_ascii=True))
            return 0
        matches = search(cards, " ".join(args.keywords), args.game, profile)
    except (OSError, ValueError, RuntimeError) as error:
        parser.error(str(error))
    output = {"profile": profile if path else None, "matches": matches[:args.limit]}
    if not matches:
        output["note"] = "No local match after exclusions. Check title and scope, then research if allowed."
    print(json.dumps(output, indent=2, ensure_ascii=True))
    return 0


if __name__ == "__main__":
    sys.exit(main())
