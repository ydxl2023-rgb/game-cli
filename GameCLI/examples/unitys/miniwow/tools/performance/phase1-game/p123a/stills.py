from pathlib import Path
import subprocess as sp
base=Path(__file__).parent/'media'
ff=Path('../../../.codex/skills/analyze-video/bin/ffmpeg.exe').resolve(strict=True)
for tag in ['v1','v6']:
    for name,frame in [('hero',322),('deployment',351),('filter',401),('inn',498),('innFilled',501),('hospital',622),('bubble',578),('login',938)]:
        sp.run([ff,'-loglevel','error','-n','-i',base/(tag+'.mp4'),'-vf',f'select=eq(n\\,{frame})','-frames:v','1',base/f'{tag}-{name}-{frame}.png'],check=True)
