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
            if c[:3] not in [(64,131,67),(80,147,75),(45,89,50)]:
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
images.extend([target(89),Image.open(src/'Rig28.png').convert('RGBA')])
assert images[8].tobytes()==images[9].tobytes()
for four in (True,False):
    cols=3 if four else 5
    width=cols*396+52
    page=Image.new('RGB',(width,1192),ink)
    draw=ImageDraw.Draw(page)
    label(32,24,'PRO PIXEL FOOTBALL   /   GATE 01B',2,mint)
    label(width-32,24,'Proposal, needs review.',2,yellow,'right')
    label(32,66,'Four facings' if four else 'Eight facings',4)
    label(width-32,85,'96 x 96   /   1x + 4x',2,muted,'right')
    order=[8,9,4,6,0,2] if four else [8,4,5,6,7,9,0,1,2,3]
    titles=['Back','Back right','Right','Front right','Front','Front left','Left','Back left','28   Original','28   Blender']
    for j,i in enumerate(order):
        x=32+j%cols*396; y=130+j//cols*528
        tile=Image.new('RGB',(96,96),'#508347')
        tile.paste(images[i],mask=images[i].getchannel('A'))
        page.paste(tile,(x,y))
        page.paste(tile.resize((384,384),Image.Resampling.NEAREST),(x,y+104))
        label(x+109,y+37,('24   ' if i<8 else '')+titles[i],2,mint if i>=8 else white)
    page.save(src/('Four-facings.png' if four else 'No24-Contact.png'))
