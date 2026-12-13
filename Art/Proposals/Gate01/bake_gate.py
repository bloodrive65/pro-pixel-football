"""Blender 5.3 background bake. Proposal, needs review. No Unity dependencies."""
import bpy, sys, math, ast, struct, zlib, json, zipfile
from pathlib import Path
from mathutils import Vector as V, Matrix
from mathutils.bvhtree import BVHTree
from math import sin, cos, pi

ROOT=Path(sys.argv[sys.argv.index('--')+1]).resolve()
OUT=ROOT/'Art/LocalBakes/Gate01'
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

# Front looks along -Y. Anatomical right is -X. Geometry is in native pixel units.
ramps={
 'blue':'0d2b59 123c77 195498 306aaa','gold':'db9125 ffbc24 ffce41',
 'pants':'a9a9ac d2cfc6 f5f2e8','white':'e8e6dd fffaf0',
 'skin':'895339 a66b4a c78a60 e3ab7c','ink':'302337','hair':'241f30 422c3e',
 'mouth':'733c3b','ivory':'f8edce','steel':'253654 40567a 798aa0',
 'glove':'112e54 15447b 2464a4','shoe':'242535 383b50 565970',
 'leather':'71351f 994721 bd6233 e18c4d','lace':'ffdfae'}
def rgb(h): return tuple(bytes.fromhex(h))
ramps={k:[rgb(h) for h in s.split()] for k,s in ramps.items()}
palette=set(sum(ramps.values(),[]))
materials={}
for name,colors in ramps.items():
    m=bpy.data.materials.new(name)
    m.diffuse_color=tuple((a/255)**2.2 for a in colors[len(colors)//2])+(1,)
    materials[name]=m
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
    a=(s*17,0,49); e=(s*23,-1,38); w=(s*22,-10,30) if s<0 else (s*19,-8,30)
    tip=(s*19,-15,27) if s<0 else (s*18,-10,26)
    arms[tag]=(a,e,w,tip)
    bone('clavicle.'+tag,(0,0,49),a,'chest')
    bone('upper.'+tag,a,e,'clavicle.'+tag)
    bone('forearm.'+tag,e,w,'upper.'+tag)
    bone('hand.'+tag,w,tip,'forearm.'+tag)
    hip=(s*8,0,29); knee=(s*11,-2-s*2,16); foot=(s*12,-s*4,4)
    legs[tag]=(hip,knee,foot)
    bone('thigh.'+tag,hip,knee,'pelvis')
    bone('shin.'+tag,knee,foot,'thigh.'+tag)
    bone('foot.'+tag,foot,(s*13,-7,2),'shin.'+tag)
sockets={'ball':('hand.R',(-15.7,-12,31)),'camera':('clavicle.R',(-16,0,56)),
         'boom_pole':('hand.L',arms['L'][3]),'clipboard':('hand.L',arms['L'][2]),
         'flag':('pelvis',(14,0,30))}
for key,(parent,p) in sockets.items(): bone('socket.'+key,p,V(p)+V((0,0,2)),parent)
bpy.ops.object.mode_set(mode='OBJECT')
rig.data.display_type='STICK'
rig.hide_render=True
pieces=[]
def mesh(name,b,mat,verts,faces,role='body'):
    data=bpy.data.meshes.new(name)
    data.from_pydata(verts,[],faces); data.update()
    ob=add(data,name)
    ob.data.materials.append(materials[mat])
    ob.parent=rig; ob.parent_type='BONE'; ob.parent_bone=b
    bone_data=rig.data.bones[b]
    ob.matrix_parent_inverse=(bone_data.matrix_local @ Matrix.Translation((0,bone_data.length,0))).inverted()
    ob['role']=role
    pieces.append(ob)
    return ob
def rings(name,b,mat,p,levels,n=12,role='body',axis=None,boxy=False):
    verts=[]; faces=[]
    rot=V((0,0,1)).rotation_difference(V(axis).normalized()) if axis else None
    for z,w,d in levels:
        for i in range(n):
            a=(i+.5)*2*pi/n
            def edge(t): return math.copysign(abs(t)**.55,t) if boxy else t
            v=V((w*edge(cos(a)),d*edge(sin(a)),z))
            verts.append(V(p)+(rot@v if rot else v))
    for row in range(len(levels)-1):
        for i in range(n):
            a=row*n+i; c=row*n+(i+1)%n
            faces.append((a,c,c+n,a+n))
    faces.extend([tuple(reversed(range(n))),tuple(range(len(verts)-n,len(verts)))])
    return mesh(name,b,mat,verts,faces,role)
def box(name,b,mat,p,w,d,h,role='body'):
    return rings(name,b,mat,p,[(-h/2,w/2**.5,d/2**.5),(h/2,w/2**.5,d/2**.5)],4,role)
def oval(name,b,mat,p,w,d,h,role='body',axis=None):
    return rings(name,b,mat,p,[(h*z,w*r,d*r) for z,r in
      [(-1,.17),(-.75,.65),(-.35,.94),(.35,.94),(.75,.65),(1,.17)]],12,role,axis)
def tube(name,b,mat,p,q,r,t=None,role='body'):
    v=V(q)-V(p); t=t or r
    return rings(name,b,mat,p,[(-.7,r*.76,r*.76),(.6,r,r),(v.length-.6,t,t),(v.length+.7,t*.75,t*.75)],10,role,v)

rings('Pads','chest','blue',(0,0,0),[(29,12,8),(38,14,9),(48,17,10),(51,16,9),(54,10,7)],12,boxy=True)
rings('Pants','pelvis','pants',(0,0,0),[(21,12,7),(26,14,8),(31,13,8)],12,boxy=True)
rings('Belt','pelvis','steel',(0,0,0),[(30,13.5,8.6),(32,13.5,8.6)],12,boxy=True)
box('Buckle','pelvis','white',(0,-8.5,31),4,1,2)
oval('Collar','neck','ivory',(0,0,53),9,8,2.5)
oval('Neck','neck','skin',(0,0,55),6,6,5)
for tag,s in [('R',-1),('L',1)]:
    a,e,w,tip=map(V,arms[tag]); hi,k,f=map(V,legs[tag])
    u='upper.'+tag; l='forearm.'+tag; h='hand.'+tag
    tube('Bicep',u,'skin',a,e,4.7,4.1)
    oval('Elbow',l,'skin',e,4,4,4)
    tube('Forearm',l,'skin',e,w,4.1,3.1)
    oval('Shoulder',u,'blue',a,6.6,8,5.4)
    rings('Cuff',u,'gold',(s*18.7,0,0),[(44,5.2,6.4),(46,5.6,6.8)])
    rings('Piping',u,'ivory',(s*18.7,0,0),[(43,5,6.1),(44,5.2,6.4)])
    tube('Tape',l,'ivory',w.lerp(e,.17),w,3.35,3.2)
    oval('Palm',h,'glove',(w+tip)/2,3.9,3.5,4.3,'hand'+tag)
    oval('Fingers',h,'glove',tip,3.6,2.8,2.7,'hand'+tag)
    oval('Thumb',h,'glove',w+V((-s*2.8,-2,0)),2,2.3,2,'hand'+tag)
    tube('Leg','thigh.'+tag,'pants',hi,k,6.8,5.6)
    tube('Stripe','thigh.'+tag,'gold',hi+V((s*6.4,0,0)),k+V((s*5.3,0,0)),1.25)
    tube('Sock','shin.'+tag,'blue',k,f,5,4.1)
    tube('Sock trim','shin.'+tag,'gold',k,k.lerp(f,.2),5.2,5)
    shoe='foot.'+tag
    rings('Cleat',shoe,'shoe',(s*12.8,f.y-2.5,0),[(.7,6.1,8.4),(3,6,8),(6,4.5,5)],12,boxy=True)
    rings('Sole',shoe,'ink',(s*12.8,f.y-2.5,0),[(0,6.2,8.5),(1.4,6.2,8.5)],12,boxy=True)
    box('Toe',shoe,'ivory',(s*13,f.y-10.5,2),6,1.2,1.3)

# Helmet crown, painted stripe, face and cage. The face grid is hand drawn, not team tinted.
oval('Head','head','skin',(0,-1,63),10,10,10)
rings('Shell','head','blue',(0,0,0),[(65,13,12.6),(71,13,13),(76,11,11),(79,7,7),(80,4,4)],16)
for s in (-1,1):
    oval('Ear','head','blue',(s*11,0,63),3,7,6)
    oval('Vent','head','steel',(s*13.7,0,63),.65,2,2)
    box('Bar','head','steel',(s*9,-11,60),1.4,6,6)
    box('Post','head','steel',(s*6,-14,59),1.25,1.5,5)
box('Rear shell','head','blue',(0,6,62),20,9,9)
box('Bumper','head','ivory',(0,11,58),13,1.3,2.1)
for a,b in zip([(-12.6,65),(-13,71),(-11,76),(-7,79),(-4,80),(4,80),(7,79),(11,76),(13,71),(12.6,65),(10.7,61)],
               [(-13,71),(-11,76),(-7,79),(-4,80),(4,80),(7,79),(11,76),(13,71),(12.6,65),(10.7,61),(10.7,59)]):
    mesh('Crown stripe','head','gold',[(x,y*1.015,z+.22) for x,(y,z) in [(-2,a),(2,a),(2,b),(-2,b)]],[(0,1,2,3)])
for z in [57,61]: box('Cage','head','steel',(0,-14,z),19,1.5,1.4)
box('Chin','head','ivory',(0,-10,55.8),10,4,2.6)
face=['ssssssssssssssss','siiiiissssiiiiis','swwiiissssiiiwws','swwiiissssiiiwws',
      'ssssssssssssssss','sssssmmmmmmsssss','ssssiiiiiiiissss','ssssiiwwwwiissss','sssssiiiiiisssss']
for y,row in enumerate(face):
    for x,c in enumerate(row):
        box('Face decal','head',dict(s='skin',i='ink',w='ivory',m='mouth')[c],(x-7.5,-11.2,65-y),1.01,1,1.03)

# 3x5 bitmap from the approved bake script, anchored on the jersey before projection.
for sign in (-1,1):
    for j,d in enumerate('24'):
        for k,bit in enumerate(digits[int(d)]):
            if bit=='1':
                box('24','chest','white',(-sign*(j*8+2*(k%3)-6),sign*9.66,46-2*(k//3)),2.03,1.2,2.04,'number')
ball=V(sockets['ball'][1])
axis=V((.16,-.32,1)).normalized()
bp='socket.ball'
oval('Football',bp,'leather',ball,5.4,5.4,8.5,'ball',axis)
for s in (-1,1):
    p=ball+s*axis*5.1
    rings('Stripe',bp,'lace',p,[(-.55,4.5+s*.38,4.5+s*.38),(.55,4.5-s*.38,4.5-s*.38)],12,'ball',axis)
for dz in (-2,0,2):
    box('Lace',bp,'lace',ball+axis*dz+V((1,-5,0)),3,1,1,'ball')

bpy.context.view_layer.update()
cam=add(bpy.data.cameras.new('96px orthographic'),'Field camera')
cam.data.type='ORTHO'; cam.data.ortho_scale=96
cam.data.clip_end=600
scene.camera=cam
def aim(degrees):
    angle=math.radians(degrees); elev=math.radians(24)
    normal=V((sin(angle)*cos(elev),-cos(angle)*cos(elev),sin(elev)))
    cam.location=V((0,0,38))+normal*200
    cam.rotation_euler=(-normal).to_track_quat('-Z','Y').to_euler()
    bpy.context.view_layer.update()
aim(0)
rig.select_set(False)
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'No24.blend'),compress=True)

def geometry(rows):
    vs=[]; fs=[]; info=[]
    for ob in rows:
        i=len(vs)
        vs.extend(ob.matrix_world@v.co for v in ob.data.vertices)
        for p in ob.data.polygons:
            fs.append(tuple(i+j for j in p.vertices))
            info.append((ob.data.materials[0].name,ob['role']))
    return BVHTree.FromPolygons(vs,fs),info,vs
tree,info,points=geometry([o for o in pieces if o['role']!='number'])
def part(role): return geometry([o for o in pieces if o['role']==role])[0]
contacts=len(part('handR').overlap(part('ball')))
assert contacts>0,'Hand misses football'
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
    assert pivot==(48,round(48+38*cos(math.radians(24)),3)),pivot
    assert all(1<x<95 and 1<y<95 for x,y in map(proj,points))
    pixels={}; ids={}
    # A single orthographic ray through each pixel center. No AA, dithering or filtering.
    m=cam.matrix_world; rot=m.to_3x3(); ray=rot@V((0,0,-1))
    sun=rot@V((-.42,.65,.64)).normalized()
    for y in range(96):
        for x in range(96):
            hit,n,idx,dist=tree.ray_cast(m@V((x-47.5,47.5-y,0)),ray)
            if hit is None: continue
            mat,role=info[idx]
            ramp=ramps[mat]
            light=n.dot(sun)
            level=0 if light<-.07 else 1 if light<.46 else 2 if light<.82 else 3
            color=ramp[min(len(ramp)-1,level if len(ramp)>2 else int(light>.33))]
            pixels[x,y]=bytes(color)+(b'\xff')
            ids[x,y]=role
    def neighbors(x,y):
        return [(x+i,y+j) for i in (-1,0,1) for j in (-1,0,1) if i or j]
    # Stamp the 3x5 font on visible uniform pixels to avoid mirrored/aliased diagonals.
    # Use a consistent two-pixel stem for front/back and one for foreshortened views.
    if facing not in ('E','W'):
        side=1 if facing.startswith('N') else -1
        center=proj(V((0,side*9.66,42)))
        diag=len(facing)==2
        width=11 if diag else 14
        for col in range(width):
            gx=[0,0,1,2,2,3,4,4,5,6,6][col] if diag else col//2
            if gx==3: continue
            x=round(center[0])-width//2+col
            slope=(1 if facing in ('NE','SW') else -1)*round(.36*(col-5)) if diag else 0
            for row in range(10):
                y=round(center[1])-5+row+slope
                if digits[2 if gx<3 else 4][row//2*3+gx%4]=='1' and pixels.get((x,y),b'')[:3] in blue and ids[x,y]=='body':
                    pixels[x,y]=bytes(ramps['white'][-1])+b'\xff'
    isolated=[p for p in pixels if not any(q in pixels for q in neighbors(*p))]
    for p in isolated: del pixels[p],ids[p]
    count=len(pixels)
    assert count>500 and all(0<x<95 and 0<y<95 for x,y in pixels)
    connected={next(iter(pixels))}; todo=list(connected)
    while todo:
        for q in neighbors(*todo.pop()):
            if q in pixels and q not in connected: connected.add(q); todo.append(q)
    assert len(connected)==count,(facing,'detached',count-len(connected))
    assert all(tuple(c[:3]) in palette for c in pixels.values())
    pairs=sum(ids.get(q)=='handR' for p in pixels if ids[p]=='ball' for q in neighbors(*p))
    visible={id:list(ids.values()).count(id) for id in ('ball','handR')}
    if min(visible.values())>0: assert pairs>0,(facing,'gap',visible)
    raw=b''.join(pixels.get((x,y),bytes(4)) for y in range(96) for x in range(96))
    (OUT/(facing+'.png')).write_bytes(png(96,96,raw))
    row=dict(facing=facing,pivot=pivot,solid=count,mesh_contacts=contacts,visible=visible,
             adjacent_pairs=pairs,removed=len(isolated),bleed=False,connected=True)
    print(row)
    return row,raw

blue={bytes(c) for c in ramps['blue']}
rows=[]; frames=[]
for i,d in enumerate('N NE E SE S SW W NW'.split()):
    row,buf=render(d,180+i*45)
    rows.append(row); frames.append(buf)
atlas=b''.join(f[y*384:(y+1)*384] for y in range(96) for f in frames)
assert all(b''.join(atlas[y*3072+i*384:y*3072+(i+1)*384] for y in range(96))==buf for i,buf in enumerate(frames))
(OUT/'strip.png').write_bytes(png(768,96,atlas))
(OUT/'checks.json').write_text(json.dumps(dict(status=LABEL,blender=bpy.app.version_string,frames=rows,atlas_roundtrip=True),indent=2))
with zipfile.ZipFile(OUT/'frames.zip','w',zipfile.ZIP_DEFLATED) as z:
    for name in [r['facing']+'.png' for r in rows]+['strip.png','checks.json']: z.write(OUT/name,name)
print('GATE01_OK',LABEL)
