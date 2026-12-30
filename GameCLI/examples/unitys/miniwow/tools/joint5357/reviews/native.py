from frames import *
for i,k in [(48,341),(28,249),(64,374),(64,272),(6,392)]:
 f=root/M[i]['run']/'capture'
 subprocess.check_call([imageio_ffmpeg.get_ffmpeg_exe(),'-loglevel','error','-i',str(f/'capture.mp4'),'-vf',f'select=eq(n\\,{k})','-frames:v','1','-y',f'reviews/{i}-{k}.png'])
