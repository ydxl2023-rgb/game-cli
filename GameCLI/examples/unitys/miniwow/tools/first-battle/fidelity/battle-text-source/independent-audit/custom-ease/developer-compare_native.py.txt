"""Compare actual Unity-sampled channels against decoded original transition values."""
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent


def ease(track, t):
    if track['ease'] == 5:
        return 1 - (1 - t) ** 2
    assert track['ease'] == 31
    curve = track['customEase']
    p0, p1, p2, p3 = curve[0]['point'], curve[0]['control1'], curve[0]['control2'], curve[1]['point']
    points = []
    for index in range(201):
        a = index / 200
        b = 1 - a
        points.append(tuple(b**3*p0[c] + 3*b*b*a*p1[c] + 3*b*a*a*p2[c] + a**3*p3[c] for c in range(2)))
    points[0], points[-1] = (0, 0), (1, 1)
    points.sort()
    low, high, current = 0, 200, 0
    while low != high:
        current = low + (high - low) // 2
        if t == points[current][0]:
            break
        if t > points[current][0]:
            if low == current:
                current = high
                break
            low = current
        else:
            if high == current:
                current = low
                break
            high = current
    x0, y0 = points[current]
    x1, y1 = points[current + 1] if current < 200 else (1, 1)
    if x1 == x0:
        return y0
    return y0 + (t - x0) * (y1 - y0) / (x1 - x0)


def expected(tracks, time, kind, coordinate=None):
    active = [track for track in tracks if track['kind'] == kind and track['time'] <= time + 1e-8]
    track = active[-1]
    def read(value):
        return value if coordinate is None else value[coordinate]
    if 'value' in track:
        return read(track['value'])
    t = max(0, min(1, (time - track['time']) / track['duration']))
    return read(track['from']) + (read(track['to']) - read(track['from'])) * ease(track, t)


def main():
    originals = json.loads((HERE / 'source.json').read_text(encoding='utf8'))['components']
    actual = json.loads((HERE / 'native-audit.json').read_text(encoding='utf8'))
    result = []
    for row in actual:
        original = next(item for item in originals if item['name'] == row['name'])
        tracks = original['transitions'][0]['items']
        maxima = dict(x=0, y=0, scale=0, alpha=0)
        for sample in row['samples']:
            t = sample['time']
            maxima['x'] = max(maxima['x'], abs(sample['xy'][0] - expected(tracks,t,0,'x') * 1.5))
            maxima['y'] = max(maxima['y'], abs(sample['xy'][1] + expected(tracks,t,0,'y') * 1.5))
            for c in range(2):
                maxima['scale'] = max(maxima['scale'], abs(sample['scale'][c] - expected(tracks,t,2,c)))
            maxima['alpha'] = max(maxima['alpha'], abs(sample['alpha'] - expected(tracks,t,4)))
        assert max(maxima.values()) < .001, (row['name'],maxima)
        for measured in row['sizes']:
            expected_width = (23 * len(measured['value']) - 4 * (len(measured['value'])-1) + 4) * 1.5
            assert measured['size'] == [expected_width,51], measured
        result.append({'name':row['name'],'actualSamples':len(row['samples']),'maximumAbsoluteChannelError':maxima,
                       'sizes':row['sizes']})
    report = {'status':'passed-native-channel-and-size-audit-only',
              'inputSha256':hashlib.sha256((HERE / 'native-audit.json').read_bytes()).hexdigest(),
              'components':result, 'limits':'This does not prove runtime layout, clock, glyph rendering, or source video equality.'}
    (HERE / 'native-comparison.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
    print(json.dumps(report))


if __name__ == '__main__':
    main()
