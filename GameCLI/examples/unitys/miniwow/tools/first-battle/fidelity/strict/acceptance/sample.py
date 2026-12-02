"""Decode continuous time samples from the supplied source or a separately captured Unity video."""
from pathlib import Path
from io import BytesIO
import argparse
import subprocess
from tempfile import TemporaryDirectory
from PIL import Image, ImageDraw
import imageio_ffmpeg

def sheet(video, start, duration, hz, lane, output, columns=6):
    filters = []
    if lane:
        top, height = (0.135,0.238) if '参考视频' in video.name else (.078,.265)
        filters.append(f"crop=iw:ih*{height}:0:ih*{top+(lane-1)*height}")
    filters.extend([f"fps={hz}", "scale=240:-2"])
    with TemporaryDirectory() as temp:
        subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(),"-hide_banner","-loglevel","error","-ss",str(start),"-t",str(duration),
                        "-i",str(video),"-vf",",".join(filters),"-q:v","2",str(Path(temp)/"%04d.jpg")],check=True)
        records=sorted(Path(temp).glob("*.jpg"))
        if not records:raise RuntimeError("No frames in interval")
        with Image.open(records[0]) as first:width,height=first.size
        out=Image.new("RGB",(width*columns,(height+18)*((len(records)+columns-1)//columns)),"#202020")
        draw=ImageDraw.Draw(out)
        for i,file in enumerate(records):
            x=i%columns*width
            y=i//columns*(height+18)
            with Image.open(file) as frame:out.paste(frame,(x,y+18))
            draw.text((x+2,y+1),f"{start+i/hz:06.3f}s",fill="white")
        out.save(output,quality=91)
if __name__=="__main__":
    p=argparse.ArgumentParser()
    p.add_argument("video",type=Path);p.add_argument("start",type=float);p.add_argument("duration",type=float)
    p.add_argument("hz",type=float);p.add_argument("lane",type=int,choices=[0,1,2,3]);p.add_argument("output",type=Path)
    args=p.parse_args()
    sheet(args.video,args.start,args.duration,args.hz,args.lane,args.output)

