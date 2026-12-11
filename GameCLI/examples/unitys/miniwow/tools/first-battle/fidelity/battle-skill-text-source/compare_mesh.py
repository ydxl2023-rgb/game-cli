"""Compare actual native dynamic-title meshes with the inspected original DynamicFont contract."""
from pathlib import Path
import hashlib
import json
import sys

CASE = Path(sys.argv[1]).resolve()
paths = list(CASE.glob('*title-captures.json'))
assert len(paths) == 1, paths
records = json.loads(paths[0].read_text(encoding='utf8'))
results = []
for record in records:
    x, y, width, height = record['rect']
    scale = record['scale']
    size = record['size']
    assert width == round(sum(glyph['advance'] for glyph in record['glyphs']) / (1.5 * scale) + 4) * 1.5
    assert height == round(round(size * 1.25) / (1.5 * scale) + 4) * 1.5
    expected = []
    for offset_x, offset_y, tint in [(-3,0,[0,0,0,255]),(3,0,[0,0,0,255]),
                                      (0,-3,[0,0,0,255]),(0,3,[0,0,0,255]),
                                      (0,0,[79,236,24,255] if record['value']=='连击率提升' else [255,255,255,255])]:
        cursor = x + 3 + offset_x
        baseline = y + height - 3 - size / scale + offset_y
        for glyph in record['glyphs']:
            left, bottom, right, top = glyph['bounds']
            positions = [(cursor+left/scale,baseline+bottom/scale),
                         (cursor+left/scale,baseline+top/scale),
                         (cursor+right/scale,baseline+top/scale),
                         (cursor+right/scale,baseline+bottom/scale)]
            expected += [[*point,*uv,*tint] for point,uv in zip(positions,glyph['uv'])]
            cursor += glyph['advance']/scale
    assert len(expected) == len(record['mesh']),record['value']
    error = max(abs(left-right) for a,b in zip(expected,record['mesh']) for left,right in zip(a,b))
    assert error < .0001,(record['value'],error)
    results.append({'value':record['value'],'vertices':len(expected),'maxPositionUVColorError':error,
                    'size':[width,height],'rasterSize':size,'capturedFrame':record['frame']})
report = {'status':'passed-native-mesh-versus-public-font-contract-only',
          'actualSha256':hashlib.sha256(paths[0].read_bytes()).hexdigest(),'titles':results,
          'limits':'No claim of original engine-version, shader, antialias or video pixel identity.'}
(CASE/'title-mesh-comparison.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
print(json.dumps(report,ensure_ascii=False))
