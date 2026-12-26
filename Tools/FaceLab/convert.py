"""Turn one performer's 68-point 3D OpenFace export into normalized facial measurements."""
import argparse
import csv
import json
import math
import statistics
import sys


def dot(a, b):
    return sum(x*y for x, y in zip(a, b))


def sub(a, b):
    return [x-y for x, y in zip(a, b)]


def unit(a):
    length = math.sqrt(dot(a, a))
    if length < 1e-7 or not math.isfinite(length):
        raise ValueError('Degenerate eye or nose axes')
    return [x/length for x in a]


def measure(p):
    def midpoint(a, b):
        return [(x+y)/2 for x, y in zip(p[a], p[b])]
    left, right = midpoint(36, 39), midpoint(42, 45)
    eye = sub(right, left)
    center = [(x+y)/2 for x, y in zip(left, right)]
    horizontal = unit(eye)
    nose = sub(p[27], p[33])
    vertical = unit(sub(nose, [dot(nose, horizontal)*v for v in horizontal]))
    scale = 64 / math.sqrt(dot(eye, eye))
    x, y = [[scale*dot(sub(v, center), axis) for v in p] for axis in (horizontal, vertical)]
    lip = (y[62]+y[66])/2
    return [y[21], y[22], y[18], y[25], (y[37]+y[38]-y[40]-y[41])/2,
            (y[43]+y[44]-y[46]-y[47])/2, x[54]-x[48], y[48]-lip, y[54]-lip,
            max(0, y[62]-y[66]), x[35]-x[31]]


def frames(path, threshold):
    result = []
    with open(path, newline='', encoding='utf-8-sig') as file:
        reader = csv.DictReader(file, skipinitialspace=True)
        for row in reader:
            if float(row.get('success', 1)) < .5 or float(row.get('confidence', 1)) < threshold:
                continue
            t = float(row['timestamp'])
            if not math.isfinite(t) or (result and t <= result[-1][0]):
                raise ValueError('Provide a single track in strictly increasing time order')
            p = [[float(row[f'{axis}_{i}']) for axis in 'XYZ'] for i in range(68)]
            if not all(math.isfinite(x) for v in p for x in v):
                raise ValueError('Non-finite landmarks')
            result.append((t, measure(p)))
    if len(result) < 2:
        raise ValueError('Need at least two valid frames')
    return result


def convert(take, rest, threshold=.90):
    reference = frames(rest, threshold)
    base = [statistics.median(c) for c in zip(*(v for _, v in reference))]
    base[9] = 0  # Absolute, nonnegative separation of the inner lips.
    track = frames(take, threshold)
    return {'samples': [{'t': t-track[0][0], 'v': [round(d, 5) for d in sub(v, base)]}
                        for t, v in track]}


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('take', help='One OpenFace CSV with timestamps in seconds')
    parser.add_argument('rest', help='A separate relaxed face recording from the same performer')
    parser.add_argument('--confidence', type=float, default=.90)
    args = parser.parse_args()
    try:
        print(json.dumps(convert(args.take, args.rest, args.confidence), allow_nan=False))
    except (ValueError, KeyError, TypeError, OSError) as exc:
        sys.exit(f'Cannot convert face data ({exc})')
