from PIL import Image,ImageDraw,ImageFont,ImageColor
import random
from pathlib import Path
N=Image.Resampling.NEAREST
def col(c):return ImageColor.getrgb('#'+c)
W='f8edce';K='242535';T='078988';D='086f73';O='ed7838';Y='ffca63';gray='afbabc'
skins=['edaa71 cd7853 f6bd84','ce7850 ac563e df8b59','915139 713729 aa6745','b86847 934837 d88252','77402d 572938 96563b','dc8854 bb603c e9a066','9d563e 79372f b7694d','f0b080 cb7b52 fbc394','cc7752 a8543b dc8753','8e5034 6a352c a45f3c','e49c68 bf6842 edae7b','ab5c3e 893b30 bd7346']
digits='111101101101111 010110010010111 111001111100111 111001111001111 101101111001001 111100111001111 111100111101111 111001010010010 111101111101111 111101111001111'.split()
def symbol(d,x,y,num,c,scale=1):
 for j,ch in enumerate(str(num)):
  for n,p in enumerate(digits[int(ch)]):
   if p=='1':
    u=x+(j*4+n%3)*scale;v=y+n//3*scale;d.rectangle((u,v,u+scale-1,v+scale-1),col(c))
from PIL import ImageOps
source=Image.open(Path(__file__).with_name('No-28-Balanced.png')).convert('RGB').resize((172,88),N)
def redraw(red,n,v,build,arm,hair,step):
 face,sh,lit='001001 001002 001003'.split()
 j,m,h,accent,num,helm,low,light,mask,bar,pant,pdark,phigh,sock=(
 ('c51c29','94182b','e13237','f8b84c','ffe6be','c61b27','93142a','da3037','153569','385587','bc1928','8d1828','db3035','253356') if red else
 ('e9e8df','b1b4b9','f8f6e8','373749','383849','737984','474d5b','9096a0','2d303c','515561','464b5a','303543','626777','ecece2'))
 stripe=W if red else K
 glove={17:'8b1827',24:K,94:'213054',64:W,34:'8e1726',76:K,43:W,31:K,21:'162755',15:'353642'}.get(n,m)
 s=Image.new('RGBA',(87,90));d=ImageDraw.Draw(s)
 def r(a,y,b,z,c):d.rectangle((43+a,y,43+b,z),col(c))
 def band(w,y,z,c):r(-w,y,w,z,c)
 def sy(a,y,b,z,c):r(a,y,b,z,c);r(-b,y,-a,z,c)
 def ln(a,y,b,z,c,t):d.line((43+a,y,43+b,z),col(c),t)
 def nofont(x,y):
  for k,c in enumerate(str(n)):
   for idx,p in enumerate(digits[int(c)]):
    if p=='1':
     xx=x+8*k+idx%3*2;yy=y+idx//3*2
     r(xx,yy,xx+1,yy+1,num)
 if v in ['F','B']:
  # Preserve No. 28's color clusters; project helmet, trunk and legs separately.
  for y in range(6,75):
   pal=dict(zip(map(col,['078988','086f73','199994','ed7838','ce7850','ac563e','df8b59','dbd1b6','b9ac95','ece0c4','afbabc','d2d5c9','ace1cf']),map(col,[helm if y<26 else sock if y>61 else j,low if y<26 else m,light if y<26 else h,accent,face,sh,lit,pant,pdark,phigh,mask,bar,j])))
   for x in range(-25,26):
    c=source.getpixel((127+x,y))
    if c in map(col,['408343','50934b','2d5932']):continue
    if arm and ((abs(x)>14 and 37<=y<54) or (abs(x)>=13 and 46<=y<54)):continue
    s.putpixel((43+x,y),pal.get(c,c))
  band(8,34,47,j);
  sy(15,34,20,35,accent);sy(15,36,20,36,W if red else K)
  sy(13,38,14,40,m);sy(10,46,11,48,m)
  band(10,52,53,pdark);band(2,52,53,gray)
  if arm:
   for a in [-1,1]:
    def q(x,y,u,z,c):r(min(a*x,a*u),y,max(a*x,a*u),z,c)
    q(16,37,20,43,face);q(18,39,22,45,face);q(17,39,19,41,lit);q(19,43,22,44,sh)
    q(20,45,24,51,face);q(21,46,22,48,lit);q(20,51,24,52,W if n==64 else m)
    q(20,53,25,56,glove);q(21,57,24,58,glove);q(19,53,20,55,glove)
    q(22,54,24,54,bar);q(23,58,24,58,sh)
  else:
   sy(14,47,18,51,glove);sy(15,51,18,52,glove);sy(16,48,18,48,bar if glove==K else h)
   if n in [94,76]:sy(17,41,23,43,K);sy(20,42,22,42,'454456')
  if v=='B':
   band(10,13,23,helm);band(8,22,26,low);band(2,10,23,stripe);band(1,10,23,accent if red else '1c1c28')
   band(6,24,25,W);band(4,24,24,gray);band(5,26,28,sh);band(7,29,32,j);band(5,31,31,num)
   if hair:
    for k in [-10,-7,-4,-1,2,5,8,10]:
     r(k-1,23,k+1,31+abs(k)%5,'241d29');r(k,25,k,29+abs(k)%5,'49313a')
  else:
   band(8,15,15,low);band(2,7,14,stripe);band(1,7,14,accent if red else '222431')
   if hair:sy(11,18,13,29,'271e2c');sy(14,23,15,31,'33242a')
   if n in [94,76]:
    band(8,16,20,'202337');r(-7,17,-3,17,'435374');r(-6,18,-5,18,'435374')
   if n==73:band(6,21,25,'3c2428');band(2,22,23,W)
   band(10,21,21,bar);band(9,25,25,mask);sy(6,21,6,25,mask)
   if build:sy(3,21,3,25,bar)
  if n==76:r(4,52,6,63,W);r(4,60,6,61,gray)
  dest=Image.new('RGBA',s.size)
  for y,z,t,u,width in [(6,27,5,33,99),(27,53,33,61,103+build*8),(53,75,61,84,101+build*7)]:
   if y==6:
    for a,b,c,e in [(6,15,5,20),(15,27,20,33)]:
     dest.alpha_composite(s.crop((0,a,87,b)).resize((width,e-c),N),((87-width)//2,c))
   else:dest.alpha_composite(s.crop((0,y,87,z)).resize((width,u-t),N),((87-width)//2,t))
  neck=Image.new('RGBA',dest.size)
  nd=ImageDraw.Draw(neck)
  nd.rectangle((33,29,53,34),col(sh))
  nd.rectangle((35,31,51,34),col(face))
  neck.alpha_composite(dest)
  return neck
 # Side pose from above: back cleat, far arm and exposed crown
 for side in [1,-1]:
  x=side*(8 if step else 4);end=side*(12 if step else 5)
  ln(3*side,60,x,69,pdark,11);ln(x,68,end,78,sock,7)
  ln(side*3,61,x,67,pant,9);r(x-4,66,x+4,69,pant);r(x-3,66,x+1,67,phigh)
  r(end-3,76,end+3,78,m);r(end-4,78,end+4,83,K);r(end+3,80,end+8,83,K)
  r(end+4,83,end+8,83,W);r(end,79,end+3,80,'42475b')
 r(-11,55,7,63,pant);r(-10,59,-6,66,phigh);r(-9,59,-8,68,accent);r(-11,56,7,58,pdark)
 r(-11,35,8,55,m);r(-8,35,10,49,j);r(-6,45,9,53,j);r(8,40,11,47,h)
 r(5,43,7,51,num);r(8,43,9,44,num);r(2,52,6,53,m)
 r(-11,38,-5,46,face);r(-14,42,-9,48,face);r(-13,43,-10,45,lit);r(-14,47,-11,49,sh)
 if arm:
  r(-14,49,-8,54,face);r(-13,51,-11,53,lit);r(-13,55,-8,57,W);r(-13,58,-6,62,glove);r(-12,63,-8,64,glove);r(-10,59,-7,60,bar)
 else:
  ln(-11,49,-4,55,sh,7);ln(-9,49,-4,53,face,5);r(-7,51,-4,55,W);r(-4,52,2,57,glove);r(-2,53,1,54,bar);r(-1,58,2,58,glove)
 if n in [21,42,38]:r(-14,46,-9,48,K);r(-14,46,-12,46,bar)
 r(-12,33,0,40,j);r(-10,32,1,37,h);r(-9,34,2,38,j);r(-13,36,-11,40,j);r(-13,39,0,40,accent);r(-12,41,0,42,m)
 pass
 if n in [27,54,51]:
  for x in [-13,-10,-8]:r(x,25,x+1,34+x%3,'332432')
 r(-6,5,6,6,light);r(-10,7,9,9,light);r(-12,10,11,13,helm);r(-14,14,12,22,helm)
 r(-13,22,0,26,low);r(-9,26,-2,29,low);r(-12,17,-2,23,helm)
 r(-9,9,9,10,stripe);r(-12,11,-8,12,stripe);r(9,11,11,12,stripe);r(-12,14,-8,15,light)
 r(1,17,13,20,K);r(1,20,11,27,face);r(4,20,9,21,W);r(7,20,9,22,K)
 r(8,23,12,24,lit);r(5,25,10,27,sh);r(6,26,9,26,W);r(-6,20,-4,22,low)
 if n in [31,51]:r(1,18,12,22,'21253a');r(5,19,10,19,'49485f')
 r(-2,23,15,24,bar);ln(-3,23,5,31,mask,2);r(14,23,15,30,mask);r(4,30,14,31,bar);r(8,24,9,30,mask);r(3,30,6,32,W)
 if n in [33,21,54]:r(4,27,14,27,bar)
 # The neck sits behind the jaw and the shoulder, not under the cage.
 base=Image.new('RGBA',s.size)
 bd=ImageDraw.Draw(base)
 bd.rectangle((35,26,44,34),col(sh))
 bd.rectangle((40,27,45,33),col(face))
 bd.rectangle((43,30,45,32),col(sh))
 bd.rectangle((43,33,47,36),col(m))
 bd.rectangle((46,34,49,36),col(j))
 base.alpha_composite(s)
 s=base
 if v=='L':
  s=ImageOps.mirror(s);d=ImageDraw.Draw(s)
  r(2,34,8,38,j);pass
 return s

# Flat indexed artwork. The first palette entries are runtime uniform materials.
import gzip,base64
pal=[(0,0,0,0)]+[col(h)+(255,) for h in '001001 001002 001003 c51c29 94182b e13237 f8b84c ffe6be c61b27 93142a da3037 bc1928 8d1828 db3035 253356 f8edce'.split()]
data=bytearray()
for build in (-1,0,1):
 for variant,n in enumerate([17,64,94,54,73,76]):
  for v in 'BFRL':
   for step in range(2):
    im=redraw(True,n,v,build,variant%2,variant==3,step)
    for pixel in im.getdata():
     if pixel not in pal:pal.append(pixel)
     data.append(pal.index(pixel))
print(base64.b64encode(gzip.compress(bytes([len(pal)])+bytes(q for p in pal for q in p)+data,mtime=0)).decode())
