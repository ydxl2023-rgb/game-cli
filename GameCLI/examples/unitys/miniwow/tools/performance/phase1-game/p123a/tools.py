from pathlib import Path
import shutil
base=Path(__file__).parent
core=base.parents[1]/'audit22/core'
for file in ['quick.tsv','deal.tsv','report.py','Rewrite.cs','rewrite.csproj','Alloc.c']:
    (base/file).write_text((core/file).read_text(encoding='utf-8-sig').replace('MWPerf22','MWP123a').replace('mwperf22','mwp123a'),encoding='utf8')
for file in ['ui30.tsv','ui100.tsv']:shutil.copy(base/'A2'/file,base)
p=base/'run.py'
s=p.read_text().replace("    if case=='blank': folder.mkdir()",'''    import safety
    assert not any(x.name()=='Audit.exe' for x in psutil.process_iter())
    assert folder.parent.resolve()==folder.parent and D.resolve()==D
    assert scenario.isalnum() and case!='blank'
    assert 'MWPhase123a' in (D/mode/'Audit_Data/app.info').read_text()
    assert (D/mode/'MonoBleedingEdge').is_dir()
    assert 'player-connection' not in (D/mode/'Audit_Data/boot.config').read_text().lower()
    label=tag+('hot' if case=='restart' else '')
    safety.protect(label+'before')
    assert json.loads((safety.here/(label+'before.json')).read_text())['match']
    if False:pass''').replace("    (folder/'steps.tsv').write_text",'''    assert not any(x.split('\\t')[1].strip() in ('collect','snap','attach','detach','skip') for x in steps)
    (folder/'steps.tsv').write_text''').replace("if __name__=='__main__':",'''    assert (folder/'verified.json').is_file()
    assert 'Isolated database ' in (folder/'game.log').read_text(errors='replace')
    safety.protect(label+'after')
    assert json.loads((safety.here/(label+'after.json')).read_text())['match']
if __name__=='__main__':''')
p.write_text(s)
def plan(name,steps):
    (base/(name+'.tsv')).write_text(''.join(x.replace(' ','\t',1)+'\n' for x in steps.split('|')))
plan('paired','1 count|20 wait|6 left|6 stop|2 route Heroes|0.2 check Hero|2 ReqHeroDeploy|0.2 check BattleDeployment|1 filters|1 ReqBattleDeploymentClose|1 ReqHeroClose|1 count')
plan('smoke','1 count|3 left|2 stop|2 route Heroes|0.3 check Hero|2 ReqHeroDeploy|0.3 check BattleDeployment|1 filters|1 ReqBattleDeploymentClose|1 ReqHeroClose|2 InnOpenRequested|1 check Inn|1 ReqInnClose|2 ReqHospitalVisit|1 check Hospital|1 ReqHospitalClose|2 tax|1 taxclose|2 ReqChapterTaskOpen|1 check ChapterTask|1 ReqChapterTaskClose|1 count|5 ReturnToLogin|1 check Login|1 count|65 wait|1 count|10 login|1 home|1 popup|1 signoff|1 popup|1 check Home|1 count')
plan('task','1 status|2 upgrade|2 claim|2 claim|1 status|1 count')
long=base/'long'
long.mkdir()
for name in ['build.py','record.py','analyze.py','thread.ps1','LongTrace.cs']:
    s=(base.parents[1]/'longframe22'/name).read_text(encoding='utf-8-sig').replace('MWPerf22','MWP123a').replace('mwperf22','mwp123a').replace('MWPerfIsolated22','MWPhase123a').replace("base.parent/'audit22/core'","base.parent").replace("'extra'","'A6'").replace('/extra/','/A6/').replace('if not target.exists():shutil.copytree(d/\'A6\',d/\'lf22\')',"""assert not target.exists()
shutil.copytree(d/'A6',d/'lf22',ignore=shutil.ignore_patterns('bundles','sandbox','log.txt'))
shutil.copy(d/'AuditAlloc.dll',d/'lf22')""")
    (long/name).write_text(s,encoding='utf8')
