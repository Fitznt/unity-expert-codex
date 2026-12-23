"""Find sourced design examples locally by title or English and German keywords."""

import argparse
from datetime import date
import json
from pathlib import Path
import re
import sys
import unicodedata


REFERENCES = Path(__file__).resolve().parents[1] / "references"
PROFILE = Path("Design/game-profile.json")


def normalize(text):
    # Support both "Menü" and "Menue", plus titles with punctuation.
    text = unicodedata.normalize("NFC", text).lower().replace("ß", "ss")
    text = text.replace("ä", "ae").replace("ö", "oe").replace("ü", "ue").replace("é", "e")
    return " ".join(re.findall(r"[^\W_]+", text))


def catalog():
    for path in sorted((REFERENCES / "games").glob("*.json")):
        yield from json.loads(path.read_text(encoding="utf-8-sig"))


def read_profile(path):
    if path is None:
        return {}
    with path.open(encoding="utf-8-sig", newline="") as file:
        data = file.read(65537)
    if len(data) > 65536:
        raise ValueError("Keep the design profile under 64K characters.")
    profile = json.loads(data)
    if not isinstance(profile, dict):
        raise ValueError("Expected a design profile object.")
    for key in ("prefer_tags", "exclude_games", "exclude_tags"):
        items = profile.get(key, [])
        if not isinstance(items, list) or not all(isinstance(s, str) and normalize(s) for s in items):
            raise ValueError(f"{key} must be an array of nonempty strings.")
    return profile


def with_project_cards(cards, profile):
    seen = set()
    for card in cards:
        seen.add(normalize(card["game"]))
        yield card
    records = profile.get("project_games", [])
    if not isinstance(records, list):
        raise ValueError("project_games must be an array.")
    for entry in records:
        fields = ("game", "observation", "principle", "adapt", "avoid", "test", "checked", "source")
        if not isinstance(entry, dict) or not all(isinstance(entry.get(k), str) and entry[k].strip() for k in fields):
            raise ValueError("Supply all game reference fields.")
        name = normalize(entry["game"])
        tags = entry.get("tags")
        url = entry["source"]
        host = re.split(r"[/#?]", url[8:], maxsplit=1)[0]
        if (not name or not isinstance(tags, list) or len(tags) < 2 or
                not all(isinstance(t, str) and normalize(t) for t in tags) or
                len({normalize(t) for t in tags}) != len(tags) or
                not re.fullmatch(r"[0-9]{4}-[0-9]{2}-[0-9]{2}", entry["checked"]) or
                date.fromisoformat(entry["checked"]).isoformat() != entry["checked"] or
                not url.startswith("https://") or "." not in host or re.search(r"\s", url) or
                any(not re.fullmatch(r"[a-zA-Z0-9](?:[a-zA-Z0-9-]*[a-zA-Z0-9])?", label)
                    for label in host.split("."))):
            raise ValueError("Expected bilingual tags, HTTPS source and check date.")
        if name in seen:
            raise ValueError("Duplicate project or built-in game title. Specify the edition.")
        seen.add(name)
        yield dict(entry, project_reference=True)


def allowed_cards(cards, profile):
    excluded = {normalize(s) for s in profile.get("exclude_games", [])}
    blocked = {normalize(s) for s in profile.get("exclude_tags", [])}
    for card in with_project_cards(cards, profile):
        if normalize(card["game"]) not in excluded and not any(normalize(t) in blocked for t in card["tags"]):
            yield card


def search(cards, query, game, profile):
    """Match whole tags and rank by distinct query terms. Preferences only break ties."""
    terms = normalize(query)
    preferred = {normalize(s) for s in profile.get("prefer_tags", [])}
    ranked = []
    for card in allowed_cards(cards, profile):
        title = normalize(card["game"])
        if game and title != normalize(game):
            continue
        tags = {normalize(t): t for t in card["tags"]}
        matched = [tag for tag in tags if not game and f" {tag} " in f" {terms} "]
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


def review(cards, query, profile, limit):
    if profile is not None:
        profile = {k: v for k, v in profile.items() if k != "project_games"}
    cases = json.loads((REFERENCES / "design-cases.json").read_text(encoding="utf-8-sig"))
    if not query.strip():
        return {case["id"]: case["question"] for case in cases}
    terms = normalize(query)
    if not terms:
        raise ValueError("Supply a meaningful query or omit it.")
    preferred = {normalize(s) for s in (profile or {}).get("prefer_tags", [])}
    allowed = {c["game"]: c for c in allowed_cards(cards, profile or {})}
    ranked = []
    for case in cases:
        exact = normalize(case["id"]) == terms
        matched = [t for t in case["terms"] if f" {normalize(t)} " in f" {terms} "]
        if not exact and not matched:
            continue
        phrases = [normalize(t).split() for t in matched]
        covered = {word for phrase in phrases for word in phrase}
        rank = (not exact, -len(covered), -max(map(len, phrases), default=0), case["id"])
        examples = []
        for item in case["examples"]:
            card = allowed.get(item["game"])
            if card:
                fit = preferred.intersection(normalize(t) for t in card["tags"])
                example = dict(item, **{k: card[k] for k in ("observation", "source", "checked")})
                examples.append((-len(fit), example))
        result = {k: v for k, v in case.items() if k != "terms"}
        result["examples"] = [v for _, v in sorted(examples, key=lambda row: row[0])]
        result["matched_terms"] = matched
        ranked.append((rank, result))
    matches = [row for _, row in sorted(ranked, key=lambda row: row[0])[:limit]]
    output = {"profile": profile, "matches": matches}
    if not matches:
        output["note"] = "No local design case. Try another term or research the decision if allowed."
    return output


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("keywords", nargs="*", help="Use a few whole tags such as 'inventar farben'.")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--game", help="Require an exact title, ignoring case and punctuation.")
    mode.add_argument("--list", action="store_true", help="List all local titles and tags.")
    mode.add_argument("--design", action="store_true", help="Find a design problem or list available cases.")
    context = parser.add_mutually_exclusive_group()
    context.add_argument("--project", type=Path, help="Look for Design/game-profile.json in this project.")
    context.add_argument("--profile", type=Path, help="Read a specific design brief as JSON.")
    parser.add_argument("--limit", type=int)
    args = parser.parse_args()
    if args.limit is None:
        args.limit = 2 if args.design else 3
    if args.limit < 1:
        parser.error("--limit must be positive.")
    if args.keywords and (args.list or args.game is not None):
        parser.error("Use keywords, --game or --list separately.")
    if not (args.list or args.design or normalize(args.game or " ".join(args.keywords))):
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
            print(json.dumps({row["game"]: row["tags"] for row in allowed_cards(cards, profile)}, indent=2))
            return 0
        if args.design:
            result = review(cards, " ".join(args.keywords), profile if path else None, args.limit)
            print(json.dumps(result, indent=2))
            return 0
        matches = search(cards, " ".join(args.keywords), args.game, profile)
    except (OSError, ValueError, RuntimeError) as error:
        parser.error(str(error))
    profile.pop("project_games", None)
    output = {"profile": profile if path else None, "matches": matches[:args.limit]}
    if not matches:
        output["note"] = "No local match after exclusions. Check title and scope, then research if allowed."
    print(json.dumps(output, indent=2, ensure_ascii=True))
    return 0


if __name__ == "__main__":
    sys.exit(main())
