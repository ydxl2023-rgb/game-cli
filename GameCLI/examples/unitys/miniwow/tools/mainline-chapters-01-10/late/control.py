"""R3 operator choice of visible buttons on a navigation timeout, inside the original protected session."""
import json,time,traceback

def choose(r,error):
    if not str(error).startswith('Timed out:') or getattr(r,'capture_failure',False):
        return False
    r.note('unavailable-control',traceback.format_exc())
    source=r.observe()
    identity=source['tracked']
    key=lambda s: (s['tracked'],s['status'],tuple(s['save']['receipts']))
    for _ in range(12):
        current=r.note('actual-ui',r.observe())
        filename=r.output/f'control-{r.sequence:04}'
        r.cli('screenshot','--dst',str(filename)+'.png')
        request=filename.with_suffix('.txt')
        print('Operator',request,current['tracked'],current['status'],flush=True)
        limit=time.monotonic()+180
        while not request.exists() and time.monotonic()<limit:
            time.sleep(.4)
        if not request.exists():
            return False
        command=request.read_text(encoding='utf-8-sig').strip()
        if command=='stop':
            return False
        if command=='continue':
            # Never restart a blocked step merely because a control was missing.
            return key(r.observe())!=key(source)
        if command=='observe':
            continue
        tokens=command.split()
        if not tokens or len(tokens)>2:
            return False
        name=tokens[0]
        if not any(b['interactable'] and b['name']==name for b in current['buttons']):
            return False
        value=int(tokens[1]) if len(tokens)>1 else 0
        def pointer(send):
            return json.loads(r.call('Chapter076Observer','Pointer',name,value,send))
        if not pointer(False):
            r.note('blocked-ray',dict(name=name))
            continue
        with r.video(filename.name+'-manual'):
            r.note('operator-before',r.observe())
            if not pointer(False):
                return False
            mark=r.note('operator-click',pointer(True))
            assert mark and mark['accepted'] and mark['stamp']>2**53
            r.marks.append(mark)
            time.sleep(1.5)
            r.note('operator-after',r.observe())
    return False
