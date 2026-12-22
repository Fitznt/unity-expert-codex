"""Print local Unity checks by curriculum ID, German topic or English search words."""

import argparse
from pathlib import Path
import re
import sys


REFERENCES = Path(__file__).resolve().parents[1] / "references"


def german_titles():
    register = (REFERENCES / "CURRICULUM.md").read_text(encoding="utf-8-sig")
    return {int(number): title for number, title in re.findall(r"^(\d+)\. (.+)$", register, re.M)}


def topics():
    for guide in sorted(REFERENCES.glob("checks-*.md")):
        for line in guide.read_text(encoding="utf-8-sig").splitlines():
            if not re.match(r"^\|\s*\d+\s*\|", line):
                continue
            number, title, decision, test = [part.strip() for part in line.strip("| ").split("|")]
            yield int(number), title, decision, test


def observations():
    record = (REFERENCES / "observations.md").read_text(encoding="utf-8-sig")
    by_topic = {}
    for row in record.splitlines():
        if not re.match(r"^\|\s*\d", row):
            continue
        ids, probe, result = [cell.strip() for cell in row.strip("| ").split("|")]
        for number in ids.split(","):
            by_topic.setdefault(int(number), []).append((probe, result))
    return by_topic


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("terms", nargs="+", help="One numeric ID or search words, e.g. shared component")
    parser.add_argument("--limit", type=int, default=5)
    args = parser.parse_args()
    if args.limit < 1:
        parser.error("Use a positive result limit.")
    query = " ".join(args.terms).casefold().strip()
    if not query:
        parser.error("Use an ID or a nonempty phrase.")
    hits = []
    titles = german_titles()
    for number, title, decision, test in topics():
        label = title if title == titles[number] else f"{title} / {titles[number]}"
        if query.isdecimal():
            if number != int(query):
                continue
            rank = (False, False)
        else:
            body = " ".join((label, decision, test)).casefold()
            if not all(word in body for word in query.split()):
                continue
            rank = (query not in label.casefold(), query not in body)
        hits.append((rank, number, label, decision, test))
    records = observations()
    printed = set()
    for _, number, title, decision, test in sorted(hits)[:args.limit]:
        print(f"{number} · {title}\n  {decision}\n  Check: {test}")
        for probe, result in records.get(number, []):
            if probe not in printed:
                print(f"  Related lab ({probe}, see observations.md): {result}")
                printed.add(probe)
    if not hits:
        print("No matching local check. Try fewer words or an API lookup.", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
