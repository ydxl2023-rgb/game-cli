from pathlib import Path
import csv,sys,json
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here.parent/'continuous-01-14'))
from report import BASE,read,lines,checked_restore
from preflight_chain import roundtrip
def write(name,rows):
    with (here/name).open('w',encoding='utf-8-sig',newline='') as f:
        writer=csv.writer(f)
        writer.writerows(rows)
rows=[['run','step','event','gold','diamonds','score','143wallet','armor','ring','60016','60003','dailyTasks','boxes','trialTasks','80006','itemDelta']]
events=[['run','id','type','member','clip','startPts','endPts','gapCount']]
for run in sorted((BASE/'Continuous').glob('quality-*/*')):
    if not (run/'duration.json').is_file():continue
    checked_restore(run)
    for rec in lines(run/'transactions.jsonl'):
        file=Path(rec['path'])
        tasks,h=roundtrip(read(file))
        forge=h['blacksmith']
        daily=h['daily']
        rows.append([run.parent.name,file.stem,rec['label'],*[h['items'].get(k,0) for k in ('70001','70008','20005')],
            h['heroGoldById'].get('143'),*[forge[key].get('143',{}).get('id') for key in ('armor','rings')],
            *[forge['income'].get(k,0) for k in ('60016','60003')],daily['tasks'],daily['stages'],
            list((h.get('growthTrial') or {}).get('tasks',{})),daily['progress'].get('80006',0),json.dumps(rec['balances'],sort_keys=True)])
    for index in run.glob('recordings-*/video-index.json'):
        for event in read(index)['events']:
            for seg in event['intervals'] or [{}]:
                d=event.get('data') or {}
                events.append([run.parent.name,event['id'],event['label'],d.get('member',''),seg.get('clip'),
                    seg.get('startPts'),seg.get('endPts'),len(event['gaps'])])
write('ledger.csv',rows)
write('timeline.csv',events)
