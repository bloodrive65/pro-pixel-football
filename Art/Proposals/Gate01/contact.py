"""Run with Python + Pillow. Read-only inputs: No. 28 and the project's BoldPixels table."""
from pathlib import Path
from PIL import Image,ImageDraw
import re,json,sys

here=Path(__file__).resolve().parent
root=here.parents[2]
src=Path(sys.argv[1]) if len(sys.argv)>1 else here
font=(root/'Assets/Scripts/UI/Kit/PixFontData.Generated.cs').read_text()
glyphs=re.findall('"([0-9A-F ]+)"',font.split('FontTable Body =')[1].split('});')[0])
ink='#101d2a'; white='#fff5da'; yellow='#ffca55'; mint='#76dbcd'; muted='#bad0d3'
page=Image.new('RGB',(2048,1320),ink)
draw=ImageDraw.Draw(page)
def label(x,y,s,scale=2,color=white,align='left'):
    data=[glyphs[ord(ch)-32].split() for ch in s]
    width=sum(int(g[0]) for g in data)*scale
    if align=='center': x-=width//2
    if align=='right': x-=width
    for advance,w,*rows in data:
        for j,r in enumerate(rows):
            for i in range(int(w)):
                if int(r,16)&(1<<(int(w)-1-i)):
                    a,b=x+i*scale,y+(j-2)*scale
                    draw.rectangle((a,b,a+scale-1,b+scale-1),fill=color)
        x+=int(advance)*scale

ref=Image.open(root/'Art/Character-Standard/No-28-Native.png').convert('RGBA')
def target(origin):
    out=Image.new('RGBA',(96,96))
    for y in range(75):
        for x in range(76):
            c=ref.getpixel((origin+x,y))
            if c[:3] not in [(64,131,67),(80,147,75),(45,89,50)] and c[1]<max(c[0],c[2])*1.6:
                out.putpixel((x+10,y+8),c)
    return out
report=json.loads((src/'checks.json').read_text())
names=['N','NE','E','SE','S','SW','W','NW']
assert [r['facing'] for r in report['frames']]==names
assert len({tuple(r['pivot']) for r in report['frames']})==1
strip=Image.open(src/'strip.png')
images=[Image.open(src/(d+'.png')) for d in names]
for i,im in enumerate(images):
    assert im.size==(96,96) and im.getbbox() and set(im.getchannel('A').tobytes())=={0,255}
    assert im.tobytes()==strip.crop((96*i,0,96*i+96,96)).tobytes()
    row=report['frames'][i]
    assert row['mesh_contacts'] and not row['bleed'] and row['connected']
    assert row['adjacent_pairs'] or min(row['visible'].values())==0
images.extend([target(89),target(4)])
def tile(i,x,y,s):
    base=Image.new('RGB',(96,96),'#508347')
    base.paste(images[i],(0,0),images[i])
    page.paste(base.resize((96*s,96*s),Image.Resampling.NEAREST),(x,y))
label(36,32,'PRO PIXEL FOOTBALL    /    GATE 01',2,mint)
label(36,76,'No. 24   /   One-handed carry',5)
label(2012,78,report['status'],3,yellow,'right')
draw.line((36,147,2012,147),'#355164',2)
label(36,177,'1x    Native pixels',3)
label(36,224,'96 x 96   /   Right hand',2,muted)
label(36,260,'24 degree field camera',2,muted)
for i,d in enumerate(names+['28','28']):
    x=590+i*146
    tile(i,x,168,1)
    label(x+48,278,d,2,mint if i<8 else yellow,'center')
label(36,336,'4x    Pixel inspection',3)
label(2012,338,'No. 28    /    Original reference',2,yellow,'right')
for r,group in enumerate([[0,1,2,3,8],[4,5,6,7,9]]):
    for j,i in enumerate(group):
        x=36+j*398;y=391+r*442
        tile(i,x,y,4)
        label(x+192,y+398,(['North','Northeast','East','Southeast','South','Southwest','West','Northwest','28  /  Helmet','28  /  Face'])[i],3,yellow if j==4 else white,'center')
label(36,1278,'Northwest: the torso hides the right hand and ball.',2,muted)
label(2012,1278,'BLENDER   /   STATIC POSE   /   8 VIEWS',2,mint,'right')
page.save(src/'No24-Contact.png')
