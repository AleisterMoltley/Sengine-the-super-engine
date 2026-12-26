"""Convert one player's time-aligned right-handed returns to AxisActivity.SwingFit JSON."""
import argparse
import csv
import json
import math
import statistics
import sys

KEYS = (
    ("ready", -88, -70, 45, 115),
    ("load", -59, -38, 50, 120),
    ("drop", -15, -8, 25, 115),
    ("strike", -2, 3, 24, 92),
    ("follow", 10, 18, 25, 120),
    ("finish", 26, 45, 40, 120),
)


def direction(a, b):
    delta = [y - x for x, y in zip(a, b)]
    length = math.sqrt(sum(x * x for x in delta))
    if length <= 1e-8 or not math.isfinite(length):
        raise ValueError("Invalid or coincident arm landmarks")
    return [x / length for x in delta]


def fit(rows):
    by_swing = {}
    for row in rows:
        key, t = row["swing"].strip(), int(row["offset_cs"])
        samples = by_swing.setdefault(key, {})
        if not key or t in samples:
            raise ValueError(f"Missing swing ID or duplicate sample at {key!r} {t}")
        a, b, c = [[float(row[name + "_" + axis]) for axis in "xyz"]
                   for name in ("shoulder", "elbow", "wrist")]
        dot = sum(x*y for x, y in zip(direction(a, b), direction(b, c)))
        angle = math.degrees(math.acos(max(-1, min(1, dot))))
        samples[t] = angle, direction(a, c)
    if not by_swing:
        raise ValueError("No swings")
    for key, samples in by_swing.items():
        missing = set(range(-88, 60)) - samples.keys()
        if missing:
            raise ValueError(f"Missing offset {min(missing)} in swing {key}")
    swings = list(by_swing.values())
    result = {"enabled": True}
    for key, first, last, low, high in KEYS:
        value = statistics.median(s[t][0] for s in swings for t in range(first, last+1))
        result[key] = round(max(low, min(high, value)), 2)
    for key, t in (("takeBack", -40), ("followThrough", 32)):
        result[key] = {axis: round(statistics.median(s[t][1][i] for s in swings), 2)
                       for i, axis in enumerate("xyz")}
    return result


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("input", help="100 Hz CSV, see docs/motion-lab.md")
    args = parser.parse_args()
    try:
        with open(args.input, encoding="utf-8-sig", newline="") as src:
            print(json.dumps(fit(csv.DictReader(src)), allow_nan=False, indent=2))
    except (OSError, KeyError, TypeError, ValueError) as error:
        sys.exit(f"Could not fit swing profile ({error})")
