"""Gravemaw, the Withering King: an original roaming titan of dead wood and black stone, plus his blight thorns."""
from wildlib import *
from mathutils.bvhtree import BVHTree

STONE,STONE2=hexc('#4b4d57'),hexc('#868893')
BARK,BARK2=hexc('#7b6049'),hexc('#ab8c6d')
BONE,BONE2=hexc('#ddd2b6'),hexc('#8f8268')
TEAL,TEAL2=hexc('#35f7d2'),hexc('#0f9c8c')
MOSS=hexc('#82924a')
rnd=random.Random(41)

def skin(p,n,c):
    """Bark grain, pale weathering and moss on upward faces."""
    k=noise.noise(Vector((p.x*2.2,p.y*.55,p.z*2.2)))
    c=mix(c,scale(c,.6),max(0,k)*1.3); c=mix(c,scale(c,1.4),max(0,-k)*.9)
    if n.y>.45 and noise.noise(p*.9+Vector((7,3,1)))>.02: c=mix(c,MOSS,min(.8,(n.y-.45)*2))
    return c
def tree_of(g):
    return BVHTree.FromPolygons([Vector(v) for v in g.v],[list(f) for f in g.f])
def crack(g,bv,pts,r=.075,fork=True):
    """Glowing fissure hugging the surface between the given points."""
    out=[]
    for a,b in zip(pts[:-1],pts[1:]):
        a,b=Vector(a),Vector(b); n=max(2,int((b-a).length/.38))
        for i in range(n):
            q=a.lerp(b,i/n)+Vector([rnd.uniform(-.16,.16) for _ in range(3)]); h=bv.find_nearest(q)
            if h[0] is not None: out.append(h[0])
    if len(out)<3: return
    R=[r*(.35+.75*math.sin(math.pi*(i+.6)/(len(out)+.2))) for i in range(len(out))]
    g.tube(out,R,lambda p,n:TEAL,seg=5,m=2)
    if fork:
        for i in range(2,len(out)-1,3):
            d=Vector([rnd.uniform(-1,1) for _ in range(3)]).normalized(); br=[out[i]]
            for k in (1,2):
                h=bv.find_nearest(out[i]+d*.38*k); br.append(h[0])
            g.tube(br,[r*.7,r*.45,r*.12],TEAL2,seg=4,m=2)
def shard(g,c,r,stretch,seed,tilt=None,col=STONE2):
    g.blob(c,(r*stretch[0],r*stretch[1],r*stretch[2]),lambda p,n:scale(mix(STONE,col,.5+.5*n.y),.85+.3*noise.noise(p*3)),sub=1,rough=.32,freq=2.1,seed=seed,smooth=False,tilt=tilt)
def branch(g,p,d,L,r,depth,col0=BARK2,col1=BARK,up=.25):
    pts=[Vector(p)]; d=Vector(d).normalized(); rs=[r]
    for i in range(4):
        d=(d+Vector([rnd.uniform(-.28,.28) for _ in range(3)])+Vector((0,up*.4,0))).normalized(); pts.append(pts[-1]+d*L/4); rs.append(r*(1-(i+1)/4.4))
        if depth and i in(1,2): branch(g,pts[-1],(d+Vector([rnd.uniform(-1,1) for _ in range(3)])*.9),L*.55,rs[-1]*.75,depth-1,col0,col1,up)
    g.tube(pts,rs,lambda q,n:mix(col0,col1,.5+.5*noise.noise(q*2)),seg=6)

def wing_panel(name,pivot,parent,side,L,W,lean,spot,seed):
    """One ragged moth-wing cloak panel hanging from the shoulders, with an eyespot and torn hem."""
    g=Geo(); pv=Vector(pivot); NX,NY=20,32; r=random.Random(seed); idx={}
    hem=[1-.24*abs(math.sin(i*1.1+seed))-.14*r.random() for i in range(NX+1)]
    def col(u,v):
        c=mix(hexc('#8b7458'),hexc('#3f352f'),v*.9); c=mix(c,hexc('#c7ae83'),.55*max(0,math.sin(v*21+math.sin(u*9)*1.1))**6)
        if abs((u*6)%1-.5)>.43: c=mix(c,hexc('#2b231f'),.6)
        if v>.86: c=mix(c,hexc('#171416'),(v-.86)*6)
        return c
    def at(u,v,hm=1.):
        vv=v*(1-(1-hm)*v**5); w=W*(.42+.72*math.sin(min(1,.25+vv*.95)*math.pi*.62)); x=side*(u-.12)*w
        return pv+Vector((x,-vv*L,-lean*vv*L-.32*math.sin(u*math.pi*3+seed)*vv-.55*math.sin(u*math.pi)*(1-vv*.5)))
    for j in range(NY+1):
        for i in range(NX+1): idx[i,j]=len(g.v); g.v.append(tuple(at(i/NX,j/NY,hem[i])))
    bands=[(0,'#0b1212'),(.17,'#0b1212'),(.19,'#35f7d2'),(.40,'#0f9c8c'),(.42,'#1a1719'),(.60,'#1a1719'),(.62,'#e2cf9f'),(.80,'#c9ae78'),(.82,'#1a1719'),(1.,'#1a1719')]; S=28   # smooth eyespot, both faces
    for off in(-.05,.05):
        rows=[]
        for R_,cc in bands:
            row=[]
            for k in range(S):
                a=k/S*math.tau; row.append(len(g.v)); g.v.append(tuple(at(spot[0]+math.cos(a)*R_*1.05/W,spot[1]+math.sin(a)*R_*1.15/L)+Vector((0,0,off))))
            rows.append((row,hexc(cc)))
        for (a,ca),(b,cb) in zip(rows[:-1],rows[1:]):
            for k in range(S): m=(k+1)%S; g._face([a[k],a[m],b[m],b[k]],[(*ca,spot[1]*.75)]*2+[(*cb,spot[1]*.75)]*2,[Vector((0,0,1 if off>0 else -1))]*4,None,1)
    holes={(r.randrange(1,NX-1),r.randrange(17,NY-1)) for _ in range(30)}
    for j in range(NY):
        for i in range(NX):
            if (i,j) in holes: continue
            q=[idx[i,j],idx[i+1,j],idx[i+1,j+1],idx[i,j+1]]; uv=[(i/NX,j/NY),((i+1)/NX,j/NY),((i+1)/NX,(j+1)/NY),(i/NX,(j+1)/NY)]
            P=[Vector(g.v[k]) for k in q]; n=(P[1]-P[0]).cross(P[3]-P[0]).normalized(); n=n if n.z<0 else -n
            g._face(q,[(*col(*t),t[1]*.75) for t in uv],[n]*4,None,1)
    return g.build(name,pivot,parent)

def gravemaw():
    reset(); root=empty('Gravemaw')
    # ---- pelvis with root skirt
    def pel(g):
        for i in range(17):
            a=i/17*math.tau; d=Vector((math.sin(a),0,math.cos(a)*.75)); p=Vector((0,7.0,0))+d*1.55; L=rnd.uniform(1.3,2.7)
            g.tube([p+Vector((0,.35,0)),p+d*.30+Vector((0,-L*.45,0)),p+d*.18+Vector((rnd.uniform(-.2,.2),-L,0))],[.24,.17,.03],lambda q,n:mix(BARK,BARK2,.5+.5*noise.noise(q*2)),seg=6)
    organic('Pelvis',[('b',(0,7.35,0),(1.75,1.0,1.25),BARK),('b',(0,8.2,.05),(1.35,1.0,1.0),BARK)],pivot=(0,7.3,0),parent=root,voxel=.15,smooth=4,tris=900,color=skin,extras=pel)
    # ---- torso: hollow ribcage around the heart
    tp=(0,8.0,0)
    def tor(g):
        bv=tree_of(g)
        for s in(-1,1):
            for i in range(5):                                                                             # bone ribs curling round the heart
                y=11.55-i*.62; w=1.95-.16*abs(i-1.2)
                g.tube([(s*w,y+.28,.55),(s*(w-.05),y+.12,1.50),(s*(w*.66),y-.06,2.18),(s*.42,y-.22,2.36)],[.20,.19,.15,.045],lambda p,n:mix(BONE2,BONE,.55+.45*n.y),seg=8)
            crack(g,bv,[(s*.9,8.6,1.6),(s*1.5,9.6,1.7),(s*2.4,10.6,1.2),(s*2.6,12.0,.8)])
            crack(g,bv,[(s*.5,12.9,-1.6),(s*1.5,11.6,-2.3),(s*1.3,9.8,-1.9),(s*.6,8.6,-1.2)])
            for i in range(6): a=.4+i*.5; shard(g,(s*(1.2+.38*i),12.75-.10*i*i*.35,-1.0-.12*i),.62+.1*rnd.random(),(1,1.25,.9),i*3.1+s,Matrix.Rotation(-s*.35*i*.4,3,'Z'))
        for i in range(6):                                                                                  # thorn ridge along the spine
            y=8.6+i*.82; z=-1.15-1.45*math.sin((i+.6)/6*math.pi*.72); L=.9+.55*math.sin(i/5*math.pi)
            g.tube([(0,y,z+.3),(0,y+.25,z-L*.55),(0,y+L*.65,z-L)],[.34,.21,.02],lambda p,n:mix(STONE,BONE2,.35+.3*n.y),seg=7)
        for i in range(10):                                                                                 # dead fungus shelves
            s=rnd.choice((-1,1)); h=bv.find_nearest(Vector((s*rnd.uniform(1.6,2.6),rnd.uniform(9,12),rnd.uniform(-1.6,.6)))); g.blob(h[0],(.34,.09,.34),hexc('#a08c6c'),sub=2)
    prims=[('b',(0,10.7,-.45),(2.45,2.05,1.45),BARK),('b',(0,12.0,-.85),(2.35,1.25,1.35),STONE),('l',(0,8.0,0),(0,9.4,0),1.15,1.35,BARK),('l',(-2.0,11.9,-.2),(-3.1,12.1,-.1),1.05,.95,STONE),('l',(2.0,11.9,-.2),(3.1,12.1,-.1),1.05,.95,STONE),('l',(0,12.2,-.2),(0,12.9,.75),1.0,.72,BARK)]+[('l',(s*.9,8.6,.85),(s*2.0,11.4,.75),.42,.55,BARK) for s in(-1,1)]
    organic('Chest',prims,pivot=tp,parent=root,voxel=.15,smooth=4,tris=4200,color=skin,extras=tor)
    # ---- heart and the stone seal that covers it until the five Blooms wake
    hp=(0,10.35,1.55); g=Geo(); g.blob(hp,(.78,.95,.62),lambda p,n:mix(TEAL2,TEAL,.5+.5*noise.noise(p*2.4)),sub=3,rough=.13,freq=2.2,m=2)
    for i in range(7):
        a=i/7*math.tau; d=Vector((math.sin(a),math.cos(a),-.15)); g.tube([Vector(hp)+d*.6,Vector(hp)+d*1.15+Vector((0,0,-.1)),Vector(hp)+d*1.8+Vector((0,0,-.65))],[.16,.10,.05],TEAL2,seg=6,m=2)
    g.build('Heart',hp,root)
    g=Geo()
    for i,(x,y) in enumerate([(0,.75),(-.62,.35),(.62,.35),(-.55,-.45),(.55,-.45),(0,-.05),(0,-.95)]): shard(g,(hp[0]+x,hp[1]+y,2.42-.12*abs(x)),.62,(1.05,1.05,.42),i*2.3)
    g.build('Seal',(0,10.35,2.3),root)
    # ---- head: a great stag skull with a hinged jaw
    hd=(0,12.9,.75)
    def hcol(p,n,c):
        k=noise.noise(Vector((p.x*3,p.y*3,p.z*1.2))); c=mix(c,BONE2,max(0,k)*1.3); 
        if n.y<-.3: c=mix(c,scale(BONE2,.6),.7)
        return c
    def hex_(g):
        for s in(-1,1):
            g.blob((s*.56,13.62,2.02),(.30,.27,.30),hexc('#0d0f12'),sub=2); g.blob((s*.60,13.62,2.17),(.15,.15,.15),TEAL,sub=2,m=2)
            g.leaf((s*.26,14.02,2.28),(s*.98,13.86,1.86),.42,(0,1,.4),BONE,BONE2,segs=3,m=0); g.blob((s*.17,12.86,3.86),(.10,.15,.10),hexc('#0d0f12'),sub=1)
            for i in range(6): z=2.55+i*.22; g.tube([(s*(.50-.045*i),12.90,z),(s*(.50-.045*i),12.52-.05*(i%2),z+.03)],[.085,.012],BONE,seg=5)
            for i in range(5): a=i*.42; g.tube([(s*.75,13.1-.12*i,1.0-.1*i),(s*(1.15+.1*i),12.75-.2*i,.8),(s*(1.05+.12*i),12.0-.34*i,.95)],[.12,.09,.015],lambda p,n:mix(BARK,MOSS,.4),seg=5)
        g.tube([(-.05,14.2,2.0),(.08,14.0,2.5),(-.06,13.75,2.95),(.05,13.4,3.4)],[.02,.05,.045,.01],TEAL,seg=5,m=2)
        def antler(s,broken):
            base=[Vector((s*.34,13.85,1.2)),Vector((s*1.35,14.95,.75)),Vector((s*2.35,15.85,.35)),Vector((s*2.85,17.0,.35)),Vector((s*2.65,18.2,.75))]
            if broken: base=base[:3]+[Vector((s*2.62,16.35,.32))]
            n=len(base); c=lambda p,nn:mix(BONE2,BARK2,.45+.5*noise.noise(p*2.2))
            g.tube(base,[.34,.28,.23,.17,.03][:n] if not broken else [.34,.28,.23,.21],c,seg=8)
            tines=[(1,(.35,1.5,.75),.17),(2,(.95,1.0,.45),.15),(2,(-.25,1.35,.85),.14),(3,(.95,.85,.2),.12)] if not broken else [(1,(.3,1.25,.8),.17),(2,(.9,.55,.5),.14)]
            for k,d,r in tines:
                b=base[k]; d=Vector((s*d[0],d[1],d[2])); g.tube([b,b+d*.5+Vector((s*.12,-.06,.1)),b+d],[r,r*.75,.015],c,seg=6)
            if broken: g.blob(base[-1],(.17,.10,.17),TEAL2,sub=1,m=2)
            for i in range(3): p=base[1].lerp(base[2],i/2.2); g.tube([p,p+Vector((s*.05,-.6-.3*i,.05)),p+Vector((s*.12,-1.3-.45*i,.0))],[.035,.03,.008],MOSS,seg=4)
        antler(-1,False); antler(1,True)
    organic('Head',[('b',(0,13.55,1.35),(.86,.80,.92),BONE),('l',(0,13.45,1.9),(0,13.02,3.6),.62,.31,BONE),('b',(0,13.0,3.68),(.33,.24,.26),BONE),*[('b',(s*.62,13.35,1.75),(.33,.30,.52),BONE) for s in(-1,1)],('l',(0,12.9,.75),(0,13.4,1.0),.62,.62,BARK)],pivot=hd,parent=root,voxel=.085,smooth=3,tris=2600,color=hcol,extras=hex_)
    def jex(g):
        for s in(-1,1):
            for i in range(6): z=2.45+i*.21; g.tube([(s*(.42-.04*i),12.50,z),(s*(.43-.04*i),12.84,z+.02)],[.075,.01],BONE,seg=5)
        for i in range(9): x=-.42+i*.105; g.tube([(x,12.28,1.9+.12*(i%3)),(x*1.1,11.75-.2*(i%3),1.95),(x*.9,11.2-.35*(i%2),2.0)],[.07,.05,.008],lambda p,n:mix(BARK,MOSS,.55),seg=4)
    jaw=organic('Jaw',[('l',(-.42,12.62,1.35),(-.14,12.36,3.35),.24,.15,BONE2),('l',(.42,12.62,1.35),(.14,12.36,3.35),.24,.15,BONE2),('b',(0,12.36,3.35),(.24,.14,.22),BONE)],pivot=(0,12.85,1.3),parent=root,voxel=.075,smooth=2,tris=800,color=hcol,extras=jex)
    # ---- arms: left is clawed roots, right is a boulder fist
    for s,n in((-1,'L'),(1,'R')):
        sh=(s*3.1,12.0,-.1); el=(s*4.15,8.75,-.25); wr=(s*4.35,5.5,.75); big=1.18 if s>0 else 1.
        def ua(g,s=s,sh=sh,el=el):
            bv=tree_of(g); crack(g,bv,[(s*3.9,12.2,.8),(s*4.4,10.8,.7),(s*4.6,9.3,.5)])
            for i in range(9):
                a=i/9*math.tau; shard(g,(s*3.45+math.sin(a)*.75,12.75+.45*math.cos(a*2)+.15*rnd.random(),-.1+math.cos(a)*.95),.62+.25*rnd.random(),(1,.85,1),i*1.9+s*5)
            if s<0:
                for d in((-.7,1.1,-.3),(-.2,1.3,.35),(-1.1,.7,.1)): branch(g,(s*3.6,13.0,-.1),d,2.1,.20,1)
            else:
                for i in range(5): a=i*1.25; b=Vector((s*3.6+math.sin(a)*.6,13.1,math.cos(a)*.7)); g.tube([b,b+Vector((s*.25+math.sin(a)*.3,.75,math.cos(a)*.3)),b+Vector((s*.75+math.sin(a)*.4,1.45,math.cos(a)*.35))],[.27,.17,.015],lambda p,n:mix(STONE,BONE2,.4),seg=6)
        up=organic('UpperArm'+n,[('b',sh,(1.15*big,1.1*big,1.1*big),STONE),('l',sh,el,.92*big,.66*big,BARK),('b',el,(.74*big,.70*big,.72*big),BARK)],pivot=sh,parent=root,voxel=.13,smooth=4,tris=1500,color=skin,extras=ua)
        def fa(g,s=s,el=el,wr=wr):
            bv=tree_of(g); crack(g,bv,[(s*4.6,8.3,.6),(s*4.7,7.2,.9),(s*4.5,5.9,1.4)])
            if s<0:
                for f,(dx,dz) in enumerate(((-.75,.35),(-.35,.95),(.20,1.05),(.70,.6),(.55,-.35))):              # root claws
                    b=Vector((wr[0]+dx*.65,4.75,wr[2]+dz*.55)); g.tube([b,b+Vector((dx*.65,-.85,dz*.7)),b+Vector((dx*.75,-1.75,dz*.75+.15)),b+Vector((dx*.35,-2.65,dz*.35+.3))],[.33,.25,.17,.015],lambda p,nn:mix(BARK,STONE,max(0,min(1,(4.4-p.y)/1.6))),seg=7)
                for i in range(7): a=i*.9; g.tube([(wr[0]+math.sin(a)*.5,7.2,wr[2]-.4+math.cos(a)*.5),(wr[0]+math.sin(a+.7)*.72,6.1,wr[2]+math.cos(a+.7)*.7),(wr[0]+math.sin(a+1.3)*.55,4.9,wr[2]+math.cos(a+1.3)*.55)],[.10,.15,.08],BARK2,seg=5)
            else:
                for i in range(15): d=Vector([rnd.uniform(-1,1) for _ in range(3)]).normalized(); shard(g,Vector((wr[0],4.3,wr[2]+.15))+Vector((d.x*1.05,d.y*.95,d.z*1.05)),.55+.25*rnd.random(),(1,1,1),i*2.7)
                bv2=tree_of(g); crack(g,bv2,[(s*3.6,5.1,2.3),(s*4.4,4.4,2.6),(s*5.2,3.7,2.1)],r=.11)
        hand=[('b',(wr[0],4.95,wr[2]+.1),(.78,.62,.72),BARK)] if s<0 else [('b',(wr[0],4.3,wr[2]+.15),(1.35,1.2,1.3),STONE)]
        organic('Forearm'+n,[('l',el,wr,.68*big,.60*big,BARK),('l',(el[0],7.6,.05),wr,.74*big,.72*big,BARK),*hand],pivot=el,parent=root,voxel=.13,smooth=3,tris=1700,color=skin,extras=fa)
    # ---- legs
    for s,n in((-1,'L'),(1,'R')):
        hj=(s*1.15,7.1,0); kn=(s*1.65,4.0,.55); an=(s*1.75,1.0,-.15)
        def th(g,s=s):
            bv=tree_of(g); crack(g,bv,[(s*1.7,6.6,1.0),(s*2.2,5.4,1.2),(s*1.9,4.3,1.3)])
            for i in range(4): shard(g,(s*(1.65+.2*math.sin(i*2)),4.0+.30*i-.35,1.15+.05*i),.45,(1.1,1,.6),i+s*9)
        t=organic('Thigh'+n,[('l',hj,kn,1.12,.76,BARK),('b',kn,(.80,.74,.80),STONE)],pivot=hj,parent=root,voxel=.13,smooth=4,tris=1100,color=skin,extras=th)
        def sn(g,s=s,an=an):
            bv=tree_of(g); crack(g,bv,[(s*2.1,3.4,1.0),(s*2.3,2.3,.8),(s*2.2,1.2,.7)])
            for i in range(9):                                                                               # root toes
                a=-1.9+i*.475; d=Vector((math.sin(a),0,math.cos(a))); b=Vector((an[0],.62,.1))+d*.55; L=1.55 if abs(a)<1 else 1.0
                g.tube([b,b+d*L*.55+Vector((0,-.26,0)),b+d*L+Vector((0,-.56,0))],[.40,.27,.05],lambda p,nn:mix(STONE,BARK2,.35+.3*nn.y),seg=7)
        organic('Shin'+n,[('l',kn,an,.76,.62,BARK),('l',(s*1.7,3.2,.05),(s*1.75,1.9,-.1),.80,.72,BARK),('b',(s*1.75,.55,.10),(.98,.55,1.10),STONE)],pivot=kn,parent=root,voxel=.13,smooth=3,tris=1200,color=skin,extras=sn)
    # ---- cloak
    for s,n in((-1,'L'),(1,'R')):
        wing_panel('CloakOuter'+n,(s*1.35,12.9,-1.55),root,s,10.6,4.3,.13,(.62,.42),3+s)
        wing_panel('CloakInner'+n,(s*.10,12.6,-2.05),root,s,9.2,2.9,.10,(.50,.62),11+s)

def thorn():
    reset(); root=empty('BlightThorn'); g=Geo(); r=random.Random(5)
    for i in range(9):
        a=i*2.4; k=0 if i==0 else .35+.1*i; H=3.6 if i==0 else r.uniform(1.3,2.7); d=Vector((math.sin(a),0,math.cos(a))); b=d*k*.8; ln=.15 if i==0 else .55
        pts=[b+Vector((0,-.6,0)),b+d*ln*H*.15+Vector((0,H*.35,0)),b+d*ln*H*.42+Vector((0,H*.72,0)),b+d*ln*H*.58+Vector((0,H,0))]
        g.tube(pts,[.34*H/3,.25*H/3,.14*H/3,.01],lambda p,n:scale(mix(STONE,BARK,.5+.6*noise.noise(p*2)),1.1),seg=7)
        g.tube([pts[2]+d*.02,pts[2].lerp(pts[3],.5),pts[3]+Vector((0,.06,0))],[.15*H/3,.09*H/3,.012],TEAL,seg=6,m=2)
        for j in range(3): p=pts[1].lerp(pts[2],j/3); e=Vector((math.cos(a+j*2.1),.5,math.sin(a+j*2.1))); g.tube([p,p+e*.32],[.07,.006],STONE2,seg=5)
    g.build('Thorns',(0,0,0),root)

def run(out):
    gravemaw(); export(out+'/Gravemaw.fbx'); thorn(); export(out+'/BlightThorn.fbx')
