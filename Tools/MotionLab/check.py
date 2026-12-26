"""Recompute the Sengine 1.16 release comparisons from the measurement archive."""
import argparse
import csv
import io
import math
import statistics
import zipfile


def require(value, label):
    if not value:
        raise ValueError(label)


def rows(z, path):
    with z.open(path + '.csv') as stream:
        return list(csv.DictReader(io.TextIOWrapper(stream, encoding='utf-8')))


def number(row, field):
    value = float(row[field])
    require(math.isfinite(value), field)
    return value


def check(z):
    all_frames = rows(z, 'floor')
    breaking = rows(z, 'breaking')
    totals = {'90_28': 770, '85_08': 1016, '85_05': 1634, '85_04': 2555}
    require(len(breaking) == 8 and len(all_frames) == 23892, 'Breaking counts')
    for rig in 'MF':
        for clip, n in totals.items():
            summary, = [r for r in breaking if r['rig'] == rig and r['clip'] == clip]
            frames = [r for r in all_frames if r['rig'] == rig and r['clip'] == clip]
            require(int(summary['native']) == n and int(summary['dense']) == len(frames), clip)
            require([int(r['sample']) for r in frames] == list(range(2*n-1)), clip)
            low = min(number(r, k) for r in frames for k in r if k.endswith('_mm'))
            require(low > 0 and abs(low-number(summary, 'floor_min_mm')) < .001, clip)
            require(number(summary, 'peak_wrist_deg') < 90 and number(summary, 'flex_mae_deg') < 1, clip)
            print(rig, clip, 'floor minimum', low, 'mm')
    hands = rows(z, 'support')
    require(len(hands) == 4, 'support count')
    for r in hands:
        require(number(r, 'final_planar_mm') < .5 < number(r, 'initial_planar_mm'), 'planar travel')
        require(number(r, 'final_gap_mm') < number(r, 'initial_gap_mm'), 'hand gap')

    scores, swings = rows(z, 'fit'), rows(z, 'swings')
    require(len(scores) == 150 and len(swings) == 52, 'tennis counts')
    for rig in 'MF':
        group = [r for r in scores if r['rig'] == rig]
        require({int(r['window']) for r in group} == set(range(75)), 'holdout')
        require(len({r['recording'] for r in group}) == 17, 'recordings')
        for metric in ('deg', 'body_pct', 'wrist_pct'):
            a, b = [[number(r, key+'_'+metric) for r in group] for key in ('baseline', 'custom')]
            require(statistics.mean(b) < statistics.mean(a), metric)
            print(rig, metric, round(statistics.mean(a), 3), '->', round(statistics.mean(b), 3),
                  'improved', sum(x > y for x, y in zip(a, b)), 'of', len(a))
        tests = {int(r['version']): r for r in swings if r['rig'] == rig}
        require(set(tests) == set(range(26)), 'swing settings')
        for r in tests.values():
            require(number(r, 'foot_mm') < .01 and number(r, 'anchor_mm') < .01, 'anchor')
            require(number(r, 'grip_min_mm') > 0 and number(r, 'floor_mm') > 0, 'surface')
            require(number(r, 'touch_points') > 0, 'empty grip')
        for offset in range(2):
            v = [number(tests[i+offset], 'upward_mps') for i in (0, 2, 4)]
            require(v[1] > v[0] > 0 > v[2], 'stroke direction')
            require(number(tests[6+offset], 'forward_mps') < number(tests[offset], 'forward_mps'), 'volley')
    trunk = rows(z, 'trunk')
    require(len(trunk) == 1444, 'trunk count')
    for mode in ('Ascend', 'Descend'):
        for version in ('1.15', '1.16'):
            group = [r for r in trunk if r['mode'] == mode and r['version'] == version]
            require([int(r['frame']) for r in group] == list(range(361)), mode)
            low = min(number(r, 'nearest_mm') for r in group)
            peak = max(number(r, 'step_deg') for r in group)
            print(mode, version, low, 'mm', peak, 'deg')
            if version == '1.16':
                require(low > 0 and peak < 18, mode)
    status = z.read('ImportAudit.status').decode().splitlines()
    require(len(status) == 9 and all(s.endswith(' 0') for s in status), 'Unity tests')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('archive')
    with zipfile.ZipFile(parser.parse_args().archive) as archive:
        check(archive)
