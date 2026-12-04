"""Build a labelled side-by-side sheet from two independently decoded videos."""
import argparse
import json
from pathlib import Path
import subprocess
import tempfile
from PIL import Image, ImageDraw, ImageFont
import imageio_ffmpeg

def grab(video, t, target):
    subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-loglevel","error","-ss",str(t),"-i",str(video),
                    "-frames:v","1","-vf","scale=216:-2","-y",str(target)], check=True)
    with Image.open(target) as im:
        return im.convert("RGB")

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("original", type=Path)
    parser.add_argument("actual", type=Path)
    parser.add_argument("pairs", type=Path, help="JSON rows with label, reference and unity seconds")
    parser.add_argument("out", type=Path)
    args = parser.parse_args()
    rows = json.loads(args.pairs.read_text(encoding="utf8"))
    with tempfile.TemporaryDirectory() as folder:
        pages = []
        font = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 14)
        for start in range(0, len(rows), 4):
            group = rows[start:start+4]
            page = Image.new("RGB",(len(group)*450,535),"#282828")
            drawer = ImageDraw.Draw(page)
            for i,row in enumerate(group):
                for j,(video,key,name) in enumerate(((args.original,"reference","原片"),(args.actual,"unity","Unity"))):
                    t=row[key]
                    frame=grab(video,t,Path(folder)/"frame.jpg")
                    x=i*450+j*221
                    page.paste(frame,(x,50+(480-frame.height)//2))
                    drawer.text((x,0),row["label"],font=font,fill="white")
                    drawer.text((x,24),f"{name} {t:06.2f}s",font=font,fill="#dddddd")
            pages.append(page)
        sheet=Image.new("RGB",(max(p.width for p in pages),535*len(pages)),"#282828")
        for i,page in enumerate(pages):
            sheet.paste(page,(0,i*535))
        sheet.save(args.out, quality=92)
if __name__=="__main__":
    main()

