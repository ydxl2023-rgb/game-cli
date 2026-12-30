from frames import *
for i,t in [(62,19.958),(57,8.839),(48,14.212),(65,19.2),(7,5.8),(64,14.59)]:
 f=root/M[i]['run']/'capture'
 ts=[float(x.split()[0]) for x in (f/'video-timestamps.tsv').read_text().splitlines()]
 k=bisect.bisect_left(ts,t)
 picks=list(range(k-6,k+12)) if i not in [7,65] else [k+j for j in range(-21,119,8)]
 w=172;ht=382
 filt='+'.join('eq(n\\,%s)'%n for n in picks)
 data=subprocess.check_output([imageio_ffmpeg.get_ffmpeg_exe(),'-v','error','-threads','3','-i',str(f/'capture.mp4'),'-vf','select='+filt+',scale=172:382:force_original_aspect_ratio=decrease,pad=172:382:(ow-iw)/2:0','-fps_mode','passthrough','-pix_fmt','rgb24','-f','rawvideo','-'])
 b=w*ht*3;out=Image.new('RGB',(w*len(picks),ht+18))
 for n,k in enumerate(picks):
  out.paste(Image.frombytes('RGB',(w,ht),data[n*b:(n+1)*b]),(w*n,18));ImageDraw.Draw(out).text((w*n,1),f'{i} / {k} / {ts[k]:.3f}')
 out.save('reviews/x%s.jpg'%i,quality=93)
