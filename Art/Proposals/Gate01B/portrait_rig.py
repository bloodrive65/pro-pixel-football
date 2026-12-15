"""Blender 5.3 background bake. Proposal, needs review. No Unity dependencies."""
import bpy, sys, math, ast, struct, zlib, json, zipfile
from pathlib import Path
from mathutils import Vector as V, Matrix
from mathutils.bvhtree import BVHTree
from math import sin, cos, pi

ROOT=Path(sys.argv[sys.argv.index('--')+1]).resolve()
OUT=ROOT/'Art/LocalBakes/Gate01B'
OUT.mkdir(exist_ok=True,parents=True)
LABEL='Proposal, needs review.'
font=ast.parse((ROOT/'Art/Character-Standard/bake.py').read_text(encoding='utf8'))
digits=next(ast.literal_eval(n.value.func.value).split() for n in font.body
            if isinstance(n,ast.Assign) and getattr(n.targets[0],'id','')=='digits')
assert len(digits)==10 and all(len(i)==15 for i in digits)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene['review']=LABEL
scene.render.resolution_x=scene.render.resolution_y=96
scene.render.resolution_percentage=100
scene.render.film_transparent=True
scene.render.image_settings.color_mode='RGBA'
scene.view_settings.view_transform='Standard'
scene.render.engine='BLENDER_WORKBENCH'
scene.display.render_aa='OFF'
scene.display.shading.light='FLAT'
scene.display.shading.color_type='MATERIAL'
scene.display.shading.show_specular_highlight=False
prefs=bpy.context.preferences.filepaths
prefs.save_version=0

# Read the approved native painting as data. Each solid has a front and back
# silhouette, a hand-tuned lateral depth and one rigid parent on the skeleton.
C=cos(math.radians(22)); S=sin(math.radians(22))
src=bpy.data.images.load(str(ROOT/'Art/Character-Standard/No-28-Native.png'))
assert tuple(src.size)==(172,88)
rgba=src.pixels[:]
keys='408343 50934b 362238 503145 078988 f8edce ed7838 199994 086f73 ce7850 241c2c ac563e d2d5c9 afbabc e08570 ace1cf df8b59 dbd1b6 b9ac95 ece0c4 242535 383b50 2d5932 994721 71351f c96b36'.split()
colors={chr(65+i):bytes.fromhex(h) for i,h in enumerate(keys)}
def sample(x,t):
    i=((87-t)*172+127+x)*4
    rgb=bytes(round(q*255) for q in rgba[i:i+3])
    return next(k for k in colors if colors[k]==rgb)
paint={(x,t):sample(x,t) for x in range(-26,27) for t in range(6,75)}
paint={p:k for p,k in paint.items() if k not in 'ABW'}
assert len(paint)>1600
materials={}
for k,col in colors.items():
    m=bpy.data.materials.new(k+' | '+col.hex())
    m.diffuse_color=tuple(((v/255+.055)/1.055)**2.4 for v in col)+(1,)
    materials[k]=m
def add(data,name):
    ob=bpy.data.objects.new(name,data)
    scene.collection.objects.link(ob)
    return ob
rig=add(bpy.data.armatures.new('Shared humanoid'),'PPF | Shared humanoid')
bpy.context.view_layer.objects.active=rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
def bone(name,h,t,parent=None):
    b=rig.data.edit_bones.new(name)
    b.head=h; b.tail=t
    if parent: b.parent=rig.data.edit_bones[parent]
    return name
bone('root',(0,0,0),(0,0,5))
bone('pelvis',(0,0,26),(0,0,32),'root')
bone('spine',(0,0,32),(0,0,46),'pelvis')
bone('chest',(0,0,46),(0,0,53),'spine')
bone('neck',(0,0,53),(0,0,58),'chest')
bone('head',(0,0,58),(0,0,77),'neck')
arms={}; legs={}
for s,tag in [(-1,'R'),(1,'L')]:
    a=(s*17,0,45); e=(s*21,-1,36); w=(s*19,-5,30)
    tip=(s*16,-8,25)
    arms[tag]=(a,e,w,tip)
    bone('clavicle.'+tag,(0,0,49),a,'chest')
    bone('upper.'+tag,a,e,'clavicle.'+tag)
    bone('forearm.'+tag,e,w,'upper.'+tag)
    bone('hand.'+tag,w,tip,'forearm.'+tag)
    hip=(s*8,0,29); knee=(s*11,-2-s*2,16); foot=(s*12,0,4)
    legs[tag]=(hip,knee,foot)
    bone('thigh.'+tag,hip,knee,'pelvis')
    bone('shin.'+tag,knee,foot,'thigh.'+tag)
    bone('foot.'+tag,foot,(s*13,-7,2),'shin.'+tag)
sockets={'ball':('hand.R',(-13.1,-6.5,30.5)),'camera':('clavicle.R',(-16,0,56)),
         'boom_pole':('hand.L',arms['L'][3]),'clipboard':('hand.L',arms['L'][2]),
         'flag':('pelvis',(14,0,30))}
for key,(parent,p) in sockets.items(): bone('socket.'+key,p,V(p)+V((0,0,2)),parent)
bpy.ops.object.mode_set(mode='OBJECT')
rig.data.display_type='STICK'
rig.hide_render=True
pieces=[]

def section(x,t):
    a=abs(x)
    side='.R' if x<0 else '.L'
    if t<=26: return 'head'
    if t<=31 and a<=6: return 'neck'
    if t<34: return 'chest'
    if a>= (15 if t<40 else 14) and t<=53:
        if t<41: return 'upper'+side
        if t<46: return 'forearm'+side
        return 'hand'+side
    if t<52: return 'spine'
    if t<=56: return 'pelvis'
    if t<=61: return 'thigh'+side
    if t<=69: return 'shin'+side
    return 'foot'+side

def profile(x,t):
    a=abs(x)
    part=section(x,t).split('.')[0]
    # Maximum half depth and fore/aft offset. Front rest pose remains registered.
    if part=='head': return (max(3,11-max(0,a-6)*1.35),0)
    if part=='neck': return (6,0)
    if part=='chest': return (max(4,9-max(0,a-12)*.48),0)
    if part=='upper': return (5,-1)
    if part=='forearm': return (4,-3)
    if part=='hand': return (3.6,-7)
    if part=='foot': return (8,-1.5-(3 if x>0 else -3))
    if part=='shin': return (5,3 if x<0 else -3)
    if part=='thigh': return (5,2 if x<0 else -2)
    return (max(4,8-max(0,a-9)*.75),0)

def pigment(x,t,rear,side,kit):
    c=paint[x,t]; a=abs(x)
    if t<=26 and rear:
        if t<=21:
            return 'G' if a<=1 else 'F' if a==2 else 'I' if a>=10 or t>=19 else 'H' if x>5 and t<=11 else 'E'
        return 'F' if t<=23 and a<7 else 'I' if t<25 else 'L'
    if rear and 27<=t<=31 and a<=6: return 'I' if t<=29 else 'E'
    if side:
        if t<=26:
            return 'E' if t<16 else 'I' if t<23 else 'N'
        if t<34: return 'I' if t>30 else 'E'
        if 34<=t<=51 and a<14: return 'I'
        if c in 'JQL': return 'L' if t in [40,41,45] else 'J'
        if t>=70: return 'U'
    if c=='P':
        if kit==28: return c
        return 'E'
    return c

# A true volumetric pixel grid. f and b are distances along the two opposing
# camera planes. Each cell is a prism, with internal faces culled per bone.
def pos(x,f,b,shift):
    return (x,(b-f)/(2*S)+shift,(75-(f+b)/2-shift*S)/C)
def flank(part,x,y,z):
    # Painted lateral surfaces in bone-local coordinates, shared by every angle.
    t=int(75-z*C)
    if part=='head':
        if t<=9: return 'H' if y<0 else 'E'
        if t<=11: return 'H' if y<1 else 'E'
        if t<=14: return 'E' if y<5 else 'I'
        if t<=20 and y<-4:
            if t<=16: return 'C'
            if t<=18: return 'K' if y<-7 else 'F'
            return 'J'
        if t>=20 and y<-2: return 'N' if t in (20,21,24,25) or y<-8 else 'L'
        if t>=23: return 'I'
        if (y+1)**2+(t-18)**2<5: return 'I'
        return 'E' if y<3 else 'I'
    if part=='neck': return 'L'
    if part=='chest': return 'H' if t<=30 and y<1 else 'E'
    if part=='spine': return 'I' if t>=42 or y>0 else 'E'
    if part.startswith('upper'):
        if t<34: return 'E'
        if t<=35: return 'G'
        if t==36: return 'F'
        return 'J' if t<=39 else 'L'
    if part.startswith('forearm'):
        if t>=44 and y<-3: return 'F'
        return 'Q' if t in (40,41) and y<-2 else 'J' if t<=42 else 'L'
    if part.startswith('hand'):
        return 'H' if t<=45 and y<-7 else 'E' if t<48 else 'I'
    if part=='pelvis' or part.startswith('thigh'):
        if t<=53: return 'S'
        if -1.5<=y<=1 and t<60: return 'G'
        return 'S' if t>=60 or y>3 else 'R'
    if part.startswith('shin'):
        return 'G' if t<=62 else 'F' if t<=64 else 'E' if t<=68 and y<2 else 'I'
    ankle=4 if part.endswith('R') else -4
    return 'F' if y<ankle-7 and t>=70 else 'V' if t<=71 and y<ankle else 'U'

def build(kit):
    cells={}
    for (x,f),c in paint.items():
        part=section(x,f)
        depth,shift=profile(x,f)
        for b in range(f-9,f+10):
            toe=part.startswith('foot') and b<f and abs(x)<=15
            if (x,b) not in paint and not toe: continue
            if abs(b-f)>2*S*(depth if toe else min(depth,profile(x,b)[0])): continue
            cells[x,f,b]=(part,shift)
    # Extend cage rods toward the nose, within the source's front-view bars.
    for x in range(-9,10):
        for f in range(21,26):
            if paint.get((x,f)) not in ('M','N'): continue
            if f!=24 or abs(x)>7: continue
            for b in range(f-8,f-6): cells[x,f,b]=('head',0)
            if abs(x)==7:
                for b in range(f-6,f+1): cells[x,f,b]=('head',0)
    if kit==24:
        # Curl the same glove around the outside of the ball. The extension
        # shares the hand's parent and remains attached when the wrist moves.
        for x in range(-19,-14):
            for f in range(47,53):
                for b in range(f-4,f+1):
                    if (x,f) in paint and (x<-16 or 48<=f<=51):
                        cells[x,f,b]=('hand.R',-7)
    # Mesh per anatomical segment. Explicit cap colors wrap around the model.
    geo={}
    for (x,f,b),(part,shift) in cells.items():
        vs,fs,inks,cache=geo.setdefault(part,([],[],[],{}))
        def vert(v):
            if v not in cache:
                cache[v]=len(vs); vs.append(pos(*v,shift))
            return cache[v]
        for axis,direction in [(0,-1),(0,1),(1,-1),(1,1),(2,-1),(2,1)]:
            p=[x,f,b]; p[axis]+=direction
            if cells.get(tuple(p))==(part,shift): continue
            p=[x,f,b]; p[axis]+=int(direction>0)
            face=[]
            for i,j in [(0,0),(1,0),(1,1),(0,1)]:
                q=p[:]; q[(axis+1)%3]+=i; q[(axis+2)%3]+=j
                face.append(vert(tuple(q)))
            fs.append(face if direction>0 else face[::-1])
            rear=axis==1
            if axis==0: rear=b>=f
            t=b if rear else f
            ink=pigment(x,t,rear,axis==0,kit) if (x,t) in paint else 'U'
            if part.startswith('foot') and rear and t>=70: ink='U'
            if axis==0:
                center=sum((V(vs[i]) for i in face),V((0,0,0)))/4
                ink=flank(part,*center)
            if part=='head' and f>=21 and f-b>=8: ink=paint[x,f]
            if part=='hand.R' and kit==24 and f-b>=3:
                ink='H' if f in (48,50) and x>=-18 else 'I' if f>50 else 'E'
            if part in ('spine','chest') and axis and kit==24:
                u=(x if not rear else -x)+7
                if 0<=u<14 and 34<=t<49 and u%8<6:
                    if digits[2 if u<8 else 4][((t-34)//3)*3+(u%8)//2]=='1': ink='P'
            inks.append(ink)
    for part,(vs,fs,inks,_) in geo.items():
        data=bpy.data.meshes.new(part)
        data.from_pydata(vs,[],fs)
        for m in materials.values(): data.materials.append(m)
        data.polygons.foreach_set('material_index',[ord(k)-65 for k in inks])
        data.update()
        ob=add(data,part+' | '+str(kit))
        ob.parent=rig; ob.parent_type='BONE'; ob.parent_bone=part
        bn=rig.data.bones[part]
        ob.matrix_parent_inverse=(bn.matrix_local @ Matrix.Translation((0,bn.length,0))).inverted()
        ob['role']='handR' if part=='hand.R' else 'body'
        pieces.append(ob)
    bpy.context.view_layer.update()

def football():
    # The hand cups the outer lower edge. Laces are small color patches on the ball.
    vs=[]; fs=[]; inks=[]
    p=V(sockets['ball'][1])
    for z in range(-7,8):
        r=5.2*math.sqrt(1-(z/7.1)**2)
        for i in range(16):
            a=i*pi/8
            vs.append(p+V((r*cos(a)+.22*z,r*sin(a)-.16*z,z)))
            if z==-7: continue
            j=(z+6)*16+i; k=(z+6)*16+(i+1)%16
            fs.append((j,k,k+16,j+16))
            ink='F' if z in (-4,5) else 'Y' if i<7 or z<-4 else 'Z' if i<11 else 'X'
            if i in (11,12,13) and z in (-2,0,2): ink='F'
            inks.append(ink)
    for q in [0,224]: fs.append(tuple(range(q,q+16))); inks.append('Y')
    data=bpy.data.meshes.new('Football')
    data.from_pydata(vs,[],fs)
    for m in materials.values():data.materials.append(m)
    data.polygons.foreach_set('material_index',[ord(k)-65 for k in inks])
    data.update()
    ob=add(data,'Football | Right')
    ob.parent=rig; ob.parent_type='BONE'; ob.parent_bone='socket.ball'
    bn=rig.data.bones[ob.parent_bone]
    ob.matrix_parent_inverse=(bn.matrix_local @ Matrix.Translation((0,bn.length,0))).inverted()
    ob['role']='ball'; pieces.append(ob)
    bpy.context.view_layer.update()
cam=add(bpy.data.cameras.new('96px orthographic'),'Field camera')
cam.data.type='ORTHO'; cam.data.ortho_scale=96
cam.data.clip_end=600
scene.camera=cam
def aim(degrees):
    angle=math.radians(degrees); elev=math.radians(22)
    normal=V((sin(angle)*cos(elev),-cos(angle)*cos(elev),sin(elev)))
    cam.location=V((0,0,(83-48)/C))+normal*200
    cam.rotation_euler=(-normal).to_track_quat('-Z','Y').to_euler()
    bpy.context.view_layer.update()
aim(0)
rig.select_set(False)


def geometry(rows):
    vs=[]; fs=[]; info=[]
    for ob in rows:
        i=len(vs)
        vs.extend(ob.matrix_world@v.co for v in ob.data.vertices)
        for p in ob.data.polygons:
            fs.append(tuple(i+j for j in p.vertices))
            info.append((chr(65+p.material_index),ob['role'],ob.parent_bone))
    return BVHTree.FromPolygons(vs,fs),info,vs
def png(w,h,rgba):
    def chunk(key,data):
        return struct.pack('>I',len(data))+key+data+struct.pack('>I',zlib.crc32(key+data))
    raw=b''.join(b'\0'+rgba[i:i+4*w] for i in range(0,len(rgba),4*w))
    return b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',w,h,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(raw,9))+chunk(b'IEND',b'')

def render(facing,angle):
    aim(angle)
    inv=cam.matrix_world.inverted()
    def proj(p):
        v=inv@p
        return (round(48+v.x,3),round(48-v.y,3))
    pivot=proj(rig.matrix_world@rig.pose.bones['root'].head)
    assert pivot==(48,83),pivot
    assert all(1<x<95 and 1<y<95 for x,y in map(proj,points))
    pixels={}; ids={}
    # A single orthographic ray through each pixel center. No AA, dithering or filtering.
    m=cam.matrix_world; rot=m.to_3x3(); ray=rot@V((0,0,-1))
    for y in range(96):
        for x in range(96):
            hit,n,idx,dist=tree.ray_cast(m@V((x-47.5,47.5-y,0)),ray)
            if hit is None: continue
            mat,role,bone=info[idx]
            if abs(ray.x)>.5 and role!='ball':
                local=rig.data.bones[bone].matrix_local @ rig.pose.bones[bone].matrix.inverted() @ hit
                if abs(ray.x)>.90 or bone.startswith(('foot','shin','thigh')) or bone=='pelvis':
                    mat=flank(bone,*local)
                if bone=='head':
                    t=int(75-local.z*C)
                    if abs(ray.x)>.90 and t<=8: mat='G' if t<7 else 'F'
                    if abs(local.x)>8 and t<16: mat='E' if t<14 else 'I'
                    if abs(local.x)>8 and t>=16 and abs(ray.x)<.90: mat=flank(bone,*local)
                    if local.y < -11 and t>=15: mat='N'
            pixels[x,y]=colors[mat]+bytes([255])
            ids[x,y]=role
    def neighbors(x,y):
        return [(x+i,y+j) for i in (-1,0,1) for j in (-1,0,1) if i or j]
    isolated=[p for p in pixels if not any(q in pixels for q in neighbors(*p))]
    for p in isolated: del pixels[p],ids[p]
    count=len(pixels)
    assert count>500 and all(0<x<95 and 0<y<95 for x,y in pixels)
    connected={next(iter(pixels))}; todo=list(connected)
    while todo:
        for q in neighbors(*todo.pop()):
            if q in pixels and q not in connected: connected.add(q); todo.append(q)
    assert len(connected)==count,(facing,'detached',count-len(connected),list(set(pixels)-connected)[:10])
    assert all(c[:3] in colors.values() for c in pixels.values())
    pairs=sum(ids.get(q)=='handR' for p in pixels if ids[p]=='ball' for q in neighbors(*p))
    visible={id:list(ids.values()).count(id) for id in ('ball','handR')}
    if min(visible.values())>0: assert pairs>0,(facing,'gap',visible)
    raw=b''.join(pixels.get((x,y),bytes(4)) for y in range(96) for x in range(96))
    (OUT/(facing+'.png')).write_bytes(png(96,96,raw))
    row=dict(facing=facing,pivot=pivot,solid=count,mesh_contacts=contacts,visible=visible,
             adjacent_pairs=pairs,removed=len(isolated),bleed=False,connected=True)
    print(row)
    return row,raw


build(28)
tree,info,points=geometry(pieces)
contacts=0
refrow,reference=render('Rig28',0)
target=b''.join(colors[paint[x-48,y-8]]+bytes([255]) if (x-48,y-8) in paint else bytes(4)
                for y in range(96) for x in range(96))
assert reference==target,'Rest pose projection differs from source art'
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'No28.blend'),compress=True)
for o in pieces: bpy.data.objects.remove(o,do_unlink=True)
pieces.clear()
build(24)
football()
tree,info,points=geometry(pieces)
def part(role): return geometry([o for o in pieces if o['role']==role])[0]
contacts=len(part('handR').overlap(part('ball')))
assert contacts>0,'Hand misses football'
aim(0)
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'No24.blend'),compress=True)
rows=[]; frames=[]
for i,d in enumerate('N NE E SE S SW W NW'.split()):
    row,buf=render(d,180+i*45)
    rows.append(row); frames.append(buf)
atlas=b''.join(f[y*384:(y+1)*384] for y in range(96) for f in frames)
assert all(b''.join(atlas[y*3072+i*384:y*3072+(i+1)*384] for y in range(96))==buf for i,buf in enumerate(frames))
(OUT/'strip.png').write_bytes(png(768,96,atlas))
(OUT/'checks.json').write_text(json.dumps(dict(status=LABEL,blender=bpy.app.version_string,frames=rows,
    reference_solid=len(paint),reference_mismatches=0,atlas_roundtrip=True),indent=2),newline='\n')
with zipfile.ZipFile(OUT/'frames.zip','w',zipfile.ZIP_DEFLATED) as z:
    for name in [r['facing']+'.png' for r in rows]+['strip.png','checks.json','Rig28.png']: z.write(OUT/name,name)
print('GATE01_OK',LABEL)
