"""Compare two or more opaque, display-space sRGB swatches using WCAG 2.2 ratios."""

import argparse
from itertools import combinations
import json
from pathlib import Path
import re


def luminance(color):
    # https://www.w3.org/TR/WCAG22/#dfn-relative-luminance
    if not isinstance(color, str) or not re.fullmatch(r"#[a-fA-F0-9]{6}", color):
        raise ValueError("Supply each opaque sRGB swatch as #RRGGBB.")
    channels = [v / 255 for v in bytes.fromhex(color[1:])]
    r, g, b = [v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in channels]
    return .2126 * r + .7152 * g + .0722 * b


def compare(palette):
    if not isinstance(palette, dict) or not 2 <= len(palette) <= 16:
        raise ValueError("Expected 2 to 16 palette entries with color roles.")
    levels = {role: luminance(value) for role, value in palette.items()}
    for a, b in combinations(levels, 2):
        dark, light = sorted([levels[a], levels[b]])
        ratio = (light + .05) / (dark + .05)
        yield {"pair": [a, b], "ratio": round(ratio, 4),
               "at_least_3": ratio >= 3, "at_least_4_5": ratio >= 4.5}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("colors", nargs="*", help="Quote each color, for example '#10243C' '#68E7E1'.")
    parser.add_argument("--profile", type=Path, help="Use the palette object of a design brief instead.")
    args = parser.parse_args()
    if args.colors and args.profile:
        parser.error("Use --profile or individual colors separately.")
    try:
        if args.profile:
            with args.profile.open(encoding="utf-8-sig") as file:
                profile = json.loads(file.read(65537))
            palette = profile.get("palette") if isinstance(profile, dict) else None
        else:
            palette = {str(i): color for i, color in enumerate(args.colors, 1)}
        print(json.dumps({"srgb": palette, "pairs": list(compare(palette))}, ensure_ascii=True))
    except (OSError, ValueError, RecursionError) as error:
        parser.error(str(error))


if __name__ == "__main__":
    main()
