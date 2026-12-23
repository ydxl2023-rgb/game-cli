from pathlib import Path
import sys,shutil,subprocess as sp
b=Path(__file__).resolve().parent
d=Path('D:/mwp123a')
stage=sys.argv[1]
assert stage in ('A1','A3','A6')
out=d/('V'+stage[1:])
if not out.exists():
    shutil.copytree(d/stage,out,ignore=shutil.ignore_patterns('bundles','sandbox','log.txt'))
assert not (out/'done').exists()
ffmpeg=Path('../../../.codex/skills/analyze-video/bin/ffmpeg.exe').resolve(strict=True)
source=(b/'PlayerRecording.cs.inc').read_text().replace('FFMPEG_PATH',ffmpeg.as_posix())
probe=(b/'AuditProbe.cs').read_text().replace('    private void Act(string cmd)',source+'\n    private void Act(string cmd)').replace('next = start;', 'next = start; StartCoroutine(RecordGame());')
probe=probe.replace('            case "filters":',(b/'scroll.cs.inc').read_text()+'            case "filters":')
assert 'StartCoroutine(RecordGame());' in probe
(out/'video.cs').write_text(probe)
rsp=(d/'A2/game.rsp').read_text().replace(str(d/'A2/Audit_Data'),str(out/'Audit_Data')).replace('"Assets/Scripts/AuditProbe.cs"',str(out/'video.cs'))
if stage=='A1':
    import video_base
    rsp=video_base.restore_sources(b,d,out,rsp)
assert str(out/'Audit_Data') in rsp
(out/'video.rsp').write_text(rsp)
ed=Path('D:/Program Files/Unity 2022.3.61f1/Editor/Data')
with (b/(stage+'-video.log')).open('w') as log:
    sp.run([ed/'NetCoreRuntime/dotnet.exe',ed/'DotNetSdkRoslyn/csc.dll','@'+str(out/'video.rsp')],cwd=d/'client',stdout=log,stderr=sp.STDOUT,check=True)
(out/'done').touch()
