"""Offline replay of retained originals plus isolated failure injection. No editor calls."""
import csv
import json
from pathlib import Path
from statistics import median
import sys
import time
from unittest.mock import patch, Mock
import media

sys.path.insert(0,str(media.TOOLS/'mainline-chapters-01-10/route'))
import route
from runner import movement

def replay():
    movies = media.TOOLS/'mainline-chapters-11-14/results/movies.csv'
    with movies.open(encoding='utf-8-sig') as f:
        records = list(csv.DictReader(f))
    metrics = []
    for record in records:
        manifest = media.CACHE/record['manifest']
        meta, _ = media.read_segment(route.read(manifest))
        assert meta['sha256'] == record['sha256']
        timing = manifest.with_name(manifest.name.replace('-manifest.json','-capture-time.json'))
        metrics.append(dict(meta, **route.read(timing)))
    for key in ('delay','frames','maxFrameInterval','maxPtsError','sealingAndValidationSeconds'):
        values = [r[key] for r in metrics]
        print(key,len(values),sum(values),median(values),max(values))
    for task, name in [(60330,'task-60330'), (60431,'task-60431-part-02'), (60437,'task-60437')]:
        start = time.monotonic()
        record, = [r for r in records if r['manifest'].endswith('/'+name+'-manifest.json')]
        manifest = media.CACHE/record['manifest']
        folder = manifest.parent
        raw = route.read(manifest)
        meta, pts = media.read_segment(raw)
        meta['clip'] = name
        assert meta['sha256'] == record['sha256']
        validated, _ = media.wr.validate_video(Path(meta['video']))
        assert validated['frames'] == len(pts)
        diff = movement(raw, [])
        old = route.read(media.CACHE/record['pts'])
        assert not diff['changed'] and diff['maxChangedPixels'] == old['maxChangedPixels']
        pointer, = old['pointers']
        stamp = (pointer['stamp'] - 621355968000000000)/10000000
        index = media.locate(stamp,stamp,[(meta,pts)])
        nearest, = index['intervals'][0]['nearest']
        assert not index['gaps'] and nearest['frame'] == pointer['videoFrame']
        before, = [route.read(p) for p in folder.glob(f'*-before-hand-{task}.json')]
        after, = [route.read(p) for p in folder.glob(f'*-collected-{task}.json')]
        assert route.task(before,task)['status']=='Completed' and route.task(after,task)['status']=='Claimed'
        assert task not in before['save']['receipts'] and after['save']['receipts'].count(task)==1
        expected = {str(v['Id']):v['Num'] for v in route.TASKS[str(task)]['Rewards']}
        assert expected == {k:after['save']['items'].get(k,0)-before['save']['items'].get(k,0)
                            for k in expected}
        print(task, meta['sha256'],len(pts),diff['maxChangedPixels'],nearest,expected,
              'seconds',round(time.monotonic()-start,3))
        yield meta, pts

def isolated(base):
    first = media.reserve(base, 'recordings')
    media.publish(first/'existing.json',dict(old=True))
    old = media.wr.sha(first/'existing.json')
    session = media.Media(None, base)
    assert session.root != first
    def fake(*args):
        recorder = Mock(selection={'resolutionChanges':False}, problem=None)
        recorder.process.pid = 0
        recorder.process.poll.return_value = None
        return recorder
    key = 'NUL/prize:012?*'
    with patch.object(media.wr,'start_capture',side_effect=fake), patch.object(
            media,'seal',side_effect=RuntimeError('injected corrupt video')):
        try:
            for i in range(2):
                with session.segment(key):
                    if i:
                        raise KeyboardInterrupt()
        except KeyboardInterrupt:
            pass
        finally:
            try:
                session.close()
            except RuntimeError as e:
                assert 'injected corrupt video' in str(e)
    report = route.read(session.root/'video-index.json')
    assert len(report['errors'])==1 and not report['clips']
    assert [e['label'] for e in report['events']]==[key,key]
    assert report['events'][-1]['exception']=='KeyboardInterrupt'
    assert all(e['review']=='missing' for e in report['events'])
    assert media.wr.sha(first/'existing.json')==old
    failed = media.Media(None,base)
    with patch.object(media.wr,'start_capture',side_effect=fake), patch.object(
            media,'seal',side_effect=RuntimeError('dead process')):
        try:
            with failed.lock, failed.segment(key):
                failed.active[0].process.poll.return_value=1
                failed.check()
        except RuntimeError as e:
            assert 'unexpectedly stopped' in str(e)
        else:
            raise AssertionError('Unexpected exit did not block input')
        finally:
            try:
                failed.close()
            except RuntimeError as e:
                assert 'dead process' in str(e)
    print('isolated',base,'duplicate, cancel, exit and corrupt video protected')

if __name__=='__main__':
    assert __debug__
    base = media.reserve(media.CACHE, 'media-replay')
    isolated(base)
    clips = list(replay())
    for a,b in zip(clips,clips[1:]):
        event = media.locate(a[0]['last']-.4,b[0]['first']+.4,[a,b])
        assert len(event['intervals'])==2 and event['review']=='missing'
        print('gap',event['gaps'])
    print('offline only',base)
