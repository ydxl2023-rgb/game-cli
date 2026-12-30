import sys
from PIL import Image
tiles=[]
for a in sys.argv[2:]:
 i,*s=a.split(':'); im=Image.open('reviews/'+i+'.jpg'); N=im.width//172
 for n in ([int(x)%N for x in s[0].split(',')] if s else range(N)):
  tiles.append(im.crop((172*n,0,172*n+172,400)))
w=int(sys.argv[1]); out=Image.new('RGB',(172*w,400*((len(tiles)+w-1)//w)))
for n,t in enumerate(tiles):out.paste(t,(172*(n%w),400*(n//w)))
out.thumbnail((1440,1450))
out.save('reviews/grid.jpg',quality=94)
