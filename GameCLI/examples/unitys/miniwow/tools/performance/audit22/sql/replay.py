"""Validate adjacent archived checkpoints and replay the exact data boundaries offline."""
import csv, datetime, json, os, subprocess, sys, tempfile, time
from pathlib import Path
import run
from run import ROOT, HERE, CLIENT, TOOLS, EDITOR, require, history, save_db, digest

# Target child digests are fixed. Antecedents are taken only from the immediately preceding journal entry.
CASES = {
    'grant41': ('4c08a5a33954609420b5a51ac28805526a3ca82ec39de87ba260bd81773211fe',63826),
    'grant113': ('ea390ec42be64b77cbab2098abed56ba29c181f1d21092b44cb5ff49087ed304',64220),
    'battle1': ('b1d4a8a6abfd592c56e7c179ce7997dc2a313a81c926637a689cc2a186990759',0),
    'equipment20': ('f41c3962b2d65a3d4a27c709ed74d19077a886e1e85f9f5e2dbf0337972f13fc',0),
    'joint20': ('df3002a8ab68421e73b1d4fb0c1f8bce6f32ef90e6328be0ec2964e75dd97ef5',0),
    'manor41': ('d6a17bc64c9a7fe849925c1d4153208052aa1338fcd70b63f15f3a4b732d9186',0),
    'sign41': ('f9eb3523aa1fc3c888e1e672e687edd046eaa162d292ea1d50be90f23d76ebf3',0)
}

STAGES = [
    ('openSchemaLegacy','var source = JObject.Parse(village);'),
    ('parseJObject','var next = source.ToObject<HomeVillageSave>();'),
    ('toModel','string expected = JsonConvert.SerializeObject(next);'),
    ('serializeExpected','Freeze(sql, null, next);'),
    ('freezeReports','WriteFields(sql, null, next);'),
    ('writeFields','var loaded = ReadVillage(sql);'),
    ('readVillage','RestoreReports(sql, loaded);'),
    ('restoreReports','if (!JToken.DeepEquals(JToken.Parse(expected)'),
    ('roundTripVillage','if (tasks != null)'),
    ('readTaskJson','WriteTasks(sql, null, issued);'),
    ('writeTasks','if (!JToken.DeepEquals(JToken.FromObject(issued)'),
    ('compareTasksCommit','Validate(staged);'),
    ('validatePublish','var opened = SqlDatabase.Open(path, options);'),
    ('openValidate','database = opened;'),
    ('loadVillageTasks',None)
]

def instrument(source):
    # The sandbox is still read exclusively from MINIWOW_SAVE_DIR. Each repetition uses a fresh restored directory.
    frozen='private static readonly string sandbox = Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR");'
    require(source.count(frozen)==1,'Isolation mechanism changed')
    source=source.replace(frozen,'private static string sandbox { get { return Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR"); } }')
    head,body=source.split('private static void Import(')
    for index,(_,line) in enumerate(STAGES[:-1],1):
        part=body if index<=11 else head
        require(part.count(line)==1,line)
        part=part.replace(line, f'ReplayLedger.Mark({index}); '+line)
        if index<=11: body=part
        else: head=part
    return head+'private static void Import('+body

def pair(records, expected):
    for a,b in zip(records,records[1:]):
        if b['sha256'] != expected or a['journal'] != b['journal'] or a['sha256']!=b['parent']:continue
        if a['chapter']!=b['chapter']:continue
        for r in [a,b]:
            require((ROOT/r['source']).resolve().is_relative_to(history.CONTINUOUS.resolve()),'Unexpected source')
        before,after=history.read(a),history.read(b)
        require(before.keys()==after.keys(),'Ambiguous DTO changes')
        require(json.loads((ROOT/a['source']).read_bytes())[history.OPENING]==json.loads((ROOT/b['source']).read_bytes())[history.OPENING],'Opening changed')
        changes=sorted(k for k in before if before[k]!=after[k])
        if changes:
            if "explore" in changes:
                require(before["explore"].keys()==after["explore"].keys(), "Explore keys changed")
                diff=[k for k in before["explore"] if before["explore"][k]!=after["explore"][k]]
                require(diff==["dispatches"], "Unexpected exploration changes")
            return a,b,changes
    raise ValueError(expected)

def invoke(exe,root,log,*args):
    env=os.environ.copy()
    package=next((CLIENT/'Library/PackageCache').glob('com.unity.nuget.newtonsoft-json@*/Runtime'))
    env.update(MINIWOW_SAVE_DIR=str(root), MONO_PATH=os.pathsep.join(map(str,(run.WORK,package,EDITOR/'Managed/UnityEngine',EDITOR/'Managed'))),
               PATH=str(run.WORK)+os.pathsep+env['PATH'])
    with log.open('xb') as out:
        result=subprocess.run([sys.executable,'-B',TOOLS/'mono64.py',EDITOR/'MonoBleedingEdge',exe,*args],cwd=root,env=env,
                              timeout=360,stdout=out,stderr=subprocess.STDOUT)
    text=log.read_text(encoding='utf-8').lstrip('\ufeff')
    if result.returncode:
        print(text[-1700:])
        result.check_returncode()
    return list(csv.reader(text.splitlines()))

def profile(exe,key,data,repeats,config,samples,stages):
    a,b,changes=data
    root=run.WORK/key
    out=run.OUT
    meta=dict(parent=a,child=b,changes=changes,repeats=repeats)
    save_db.stage(ROOT/a['source'],root,a['sha256'])
    save_db.stage(ROOT/b['source'],root/'child',b['sha256'])
    (root/'audit-only').touch(exist_ok=False)
    print(key,changes,datetime.datetime.now(),flush=True)
    imported=invoke(exe,root,out/f'{key}-import.log','import')
    for row in imported:
        if row[0]=='stage':
            i,ticks,hz,allocated=map(int,row[1:])
            stages.append(dict(key=key,index=i,name=STAGES[i-1][0],us=ticks*1e6/hz,bytes=allocated))
        if row[0]=='staged':
            q,w,ticks,hz=map(int,row[1:])
            meta['importCounters']=dict(queries=q,writes=w,commit_us=ticks*1e6/hz)
    db=root/'miniwow.db'
    meta['initial_size']=db.stat().st_size
    meta['initial_hash']=digest(db)
    backup=save_db.backup(db,root/'a',root/'b')
    require(backup['isolated'],'Import not isolated')
    meta['backup']=backup
    for index in range(repeats):
        save_db.restore(Path(backup['primary']),Path(backup['mirror']),backup['sha256'],root/f'copy{index}')
    rows=invoke(exe,root,out/f'{key}-replay.log',key,config,str(repeats),str(CASES[key][1]),'|'.join(changes))
    require([int(r[2]) for r in rows if r[0]=='verified']==list(range(repeats)),'Invalid comparison count')
    meta['verified']=[]
    for index in range(repeats):
        filename=root/f'copy{index}/miniwow.db'
        result=save_db.describe(filename)
        require(result['isolated'] and result['integrity']=='ok','Post-check failed')
        with save_db.reader(filename) as conn:
            opening=conn.execute('SELECT opening FROM profile').fetchone()[0]
            require(opening==json.loads((ROOT/b['source']).read_bytes())[history.OPENING],'Opening mismatch')
        meta['verified'].append(dict(index=index,sha=digest(filename),size=filename.stat().st_size,**result))
    require(digest(db)==meta['initial_hash'],'Input DB changed')
    require(all(digest(ROOT/r['source'])==r['sha256'] for r in [a,b]),'Historical source changed')
    (out/f'{key}.json').write_text(json.dumps(meta,indent=1),encoding='utf-8')
    for row in rows:
        if row[0]!='sample':continue
        sample=dict(chapter=a['chapter'],name=row[1],**dict(zip(['i','ticks','freq','bytes','gc','queries','writes','commit_ticks','unix_ms'],map(int,row[2:]),strict=True)))
        if sample['i']>= (0 if '.' in sample['name'] and sample['name'].split('.')[1] not in ['Grant','Duplicate','SaveDelta','SaveTasks'] else 2):
            samples.append(sample)

if __name__=='__main__':
    reps=int(sys.argv[1])
    require(3<=reps<=64,'Warm up two independent transactions, then sample')
    run.WORK=Path(tempfile.mkdtemp(prefix='ledger-replay-',dir=ROOT.anchor))
    run.OUT=HERE/('replay-'+datetime.datetime.now().strftime('%Y%m%d-%H%M%S'))
    print(run.WORK,run.OUT,flush=True)
    run.OUT.mkdir(exist_ok=False)
    config=CLIENT/'Assets/Data/Jsons'
    configs={str(p.relative_to(CLIENT)):digest(p) for p in config.rglob('*.bytes')}
    (run.OUT/'inputs.json').write_text(json.dumps(dict(config=configs,script=digest(HERE/'replay.py')),indent=1))
    records=list(history.records())
    selected = sys.argv[2:] or list(CASES)
    cases={key:pair(records,CASES[key][0]) for key in selected}
    exe=run.compile_ledger(HERE/'ReplayLedger.cs',instrument)
    samples,stages=[],[]
    from observe import watch
    with watch(run.OUT/"host.csv",run.WORK.drive):
        for key,data in cases.items():
            profile(exe,key,data,reps,config,samples,stages)
    require(all(digest(CLIENT/p)==h for p,h in configs.items()),'Config changed')
    run.csvout('samples.csv',samples)
    run.csvout('summary.csv',run.summarize(samples))
    run.csvout('stages.csv',stages)
