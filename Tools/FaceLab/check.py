"""Check the Sengine facial comparison archive using only the Python standard library."""
import argparse
import csv
import io
import math
import statistics
import zipfile


def require(ok, label):
    if not ok:
        raise ValueError(label)


def rows(z, path):
    with z.open(path+'.csv') as stream:
        return list(csv.DictReader(io.TextIOWrapper(stream, encoding='utf-8')))


def check(z):
    catalog = rows(z, 'catalog')
    count = 0
    for r in catalog:
        require(int(r['start_frame']) == count and int(r['fps']) == 24, 'timeline')
        count += int(r['frames'])
    require(count == 3882, 'missing animation frames')
    require(len({r['expression'] for r in catalog if r['mode'] == 'Solo'}) == 69, 'presets')
    tests = z.read('ImportRelease.status').decode().splitlines()
    require(len(tests) == 10 and all(line.endswith(' 0') for line in tests), 'Unity checks')
    measures = rows(z, 'summary')
    comparison = rows(z, 'dialogue')
    for rig in 'MF':
        values = []
        for version in ('1.16', '1.17'):
            group = [r for r in measures if r['version'] == version and r['rig'] == rig]
            all_row, = [r for r in group if r['direction'] == 'all']
            subset = [r for r in group if r['direction'] != 'all']
            n = sum(int(r['count']) for r in subset)
            require(n == 720 and len(subset) == 8, 'clip count')
            mae = sum(float(r['mae_mm'])*int(r['count']) for r in subset)/n
            require(math.isclose(mae, float(all_row['mae_mm']), abs_tol=2e-5), 'transfer mean')
            values.append(mae)
        require(values[1] < values[0], 'tracking')
        print(rig, 'tracking MAE', *[round(v, 4) for v in values])
        subset = [r for r in comparison if r['rig'] == rig]
        require(len(subset) == 7, 'dialogue count')
        large, small = [[float(r[k]) for r in subset] for k in ('large_mm', 'dialogue_mm')]
        require(statistics.mean(small) < statistics.mean(large), 'dialogue')
        print(rig, 'expression means', round(statistics.mean(large), 3),
              round(statistics.mean(small), 3), 'improved', sum(a > b for a, b in zip(large, small)), 'of 7')
    tongue = rows(z, 'tongue')
    require(len(tongue) == 8 and all(int(r['samples']) == 61 for r in tongue), 'tongue poses')
    require(all(int(r['final_inside']) == 0 for r in tongue), 'tooth overlap')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('archive')
    with zipfile.ZipFile(parser.parse_args().archive) as archive:
        check(archive)
