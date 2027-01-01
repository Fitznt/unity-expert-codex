"""Verify a 7.5-second Camera Lab run at 20 Hz physics and 60 simulated fps."""

import argparse
import csv
import math
from pathlib import Path


HEADER = ["frame", "fixed_step", "physics_x", "off_x", "on_x"]
TOLERANCE = 0.0001  # metres, for Unity's single-precision positions


def check(stream):
    rows = csv.reader(stream, strict=True)
    if next(rows, None) != HEADER:
        raise ValueError(f"Expected CSV header {','.join(HEADER)}")

    previous = None
    last_jump = None
    samples = holds = jumps = 0
    for row in rows:
        samples += 1
        try:
            frame, step, physics, off, on = row
            frame, step = int(frame), int(step)
            physics, off, on = float(physics), float(off), float(on)
        except ValueError as error:
            raise ValueError(f"Line {rows.line_num} needs two integers and three positions") from error

        if not all(map(math.isfinite, (physics, off, on))):
            raise ValueError(f"Frame {frame} contains a non-finite position")
        if abs(off - physics) > TOLERANCE:
            raise ValueError(f"Frame {frame} has None out of sync with physics")
        if not -TOLERANCE <= physics - on <= 0.6 + TOLERANCE:
            raise ValueError(f"Frame {frame} has Interpolate outside the last physics step")

        # Compare successive samples so the capture may start at any tick or phase.
        if previous is not None:
            old_frame, old_step, old_physics, old_off, old_on = previous
            ticks = step - old_step
            if frame != old_frame + 1 or ticks not in (0, 1):
                raise ValueError(f"Frame {frame} breaks the frame or fixed-step sequence")
            if ticks:
                if last_jump is not None and frame - last_jump != 3:
                    raise ValueError(f"Frame {frame} breaks the three-frame physics cadence")
                last_jump = frame
                jumps += 1
            else:
                holds += 1
            for label, delta, expected in (
                ("physics", physics - old_physics, 0.6 * ticks),
                ("None", off - old_off, 0.6 * ticks),
                ("Interpolate", on - old_on, 0.2),
            ):
                if abs(delta - expected) > TOLERANCE:
                    raise ValueError(f"Frame {frame} moved {label} by {delta:g} m, expected {expected:g} m")
        previous = frame, step, physics, off, on

    if (samples, holds, jumps) != (451, 300, 150):
        raise ValueError(f"Expected 451 samples, 300 holds and 150 jumps. Got {samples}, {holds}, {jumps}.")
    print("PASS | 451 samples | None: 300 holds, 150 jumps of 0.6 m | Interpolate: 450 steps of 0.2 m")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("csv_file", type=Path)
    args = parser.parse_args()
    try:
        with args.csv_file.open(encoding="utf-8-sig", newline="") as stream:
            check(stream)
    except (OSError, ValueError, csv.Error) as error:
        parser.exit(1, f"FAIL | {error}\n")
