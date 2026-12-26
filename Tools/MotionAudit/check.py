"""Recompute the reported comparisons and check release regression limits."""
import argparse
import csv
import io
import math
import statistics
import zipfile
from collections import Counter


def check(ok, label):
    if not ok:
        raise ValueError(label)


def rows(z, path):
    with z.open(path + '.csv') as stream:
        return list(csv.DictReader(io.TextIOWrapper(stream, encoding='utf-8')))


def comparison(rs, key, count):
    values = []
    for version in ('1.14', '1.15'):
        a = [float(r[key]) for r in rs if r['version'] == version]
        check(len(a) == count and all(math.isfinite(x) for x in a), key)
        values.append(statistics.mean(a))
    print(key, ' -> '.join(f'{v:.3f}' for v in values))
    check(values[1] < values[0], key)


def validate(z):
    forehand = rows(z, 'forehand')
    check(len({r['recording'] for r in forehand}) == 18, 'recordings')
    for key in ('elbow_right_mae_deg', 'mean_leg_pct', 'wrist_right_leg_pct'):
        comparison(forehand, key, 284)
    comparison(rows(z, 'cycling'), 'knee_curve_mae_deg', 36)
    style = rows(z, 'styles')
    check(len(style) == 108, 'style coverage')
    for rig in ('Male', 'Female'):
        sample = {r['style']: float(r['elbow_right_mae_deg']) for r in style
                  if r['recording'] == '16' and r['rig'] == rig}
        check(sample['compact'] < sample['baseline'] < sample['latest'], 'compact stroke')
    drives = [r for r in rows(z, 'drive') if r['version'] == '1.15']
    check(len(drives) == 2, 'drive coverage')
    for r in drives:
        check(float(r['face_tilt_deg']) < 8 and float(r['upward_mps']) > 2
              and float(r['forward_mps']) > 7 and float(r['plant_drift_mm']) < .5, 'drive')
    scores = rows(z, 'current/scores')
    check(len(scores) == 48 and len({r['action'] for r in scores}) == 24, 'actions')
    for r in scores:
        check(float(r['peak_local_step_deg']) < 12 and float(r['peak_reach_mm']) <= 1, r['action'])
    contacts = [r for r in rows(z, 'current/contact') if r['side'] != 'floor']
    check(len(contacts) == 1098, 'grip coverage')
    for r in contacts:
        check(float(r['anchor_mm']) < .1 and int(r['inside']) == 0
              and int(r['touch']) > 0, 'grip ' + r['action'])
    cases = rows(z, 'current/extended')
    check(Counter(r['category'] for r in cases) ==
          dict(Stunt=6, Face=20, Restriction=18, Prop=504, Pet=200, Wild=71), 'cases')
    check(sum(int(r['samples']) for r in cases) == 116379, 'sample count')
    for r in cases:
        check(0 <= float(r['peak_step_deg']) < 50 and float(r['max_anchor_mm']) < .1, r['take'])
    floor = [float(r['min_mm']) for r in rows(z, 'floor') if r['version'] == '1.15']
    check(len(floor) == 2166 and min(floor) >= 0, 'stunt floor')
    whole = rows(z, 'whole-body')
    check(len(whole) == 28 and sum(int(r['frames']) for r in whole) == 112074, 'capture coverage')
    check(all(float(r['mean_mm']) < 100 for r in whole), 'retargeting')
    check(len(rows(z, 'contact-solver')) == 142, 'wildlife')
    tests = rows(z, 'import')
    check(len(tests) == 9 and all(r['exit_code'] == '0' for r in tests), 'import')
    print('PASS 48 human action runs, 819 additional cases, 28 transfer runs, 9 import suites')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('archive', help='Sengine-Motion-Audit-Measurements.zip')
    with zipfile.ZipFile(parser.parse_args().archive) as archive:
        validate(archive)
