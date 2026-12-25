from wildlib import *
BARK=hexc('#6b4a34'); 
def bark(c0,c1): return lambda p,n: mix(c0,c1,.5+.5*noise.noise(Vector((p.x*3,p.y*.8,p.z*3)))+.12*n.y)
def canopy_col(lo,hi,cy,ry,wind):
    def f(p,n):
        t=(p.y-cy)/(ry*2)+.5; c=mix(lo,hi,t*.75+.25*(n.y*.5+.5)+.10*noise.noise(p*.9)); return (*c,wind)
    return f
def puffs(g,blobs,lo,hi,leaves,rnd,size,wind=.5,sub=2,droop=0.,core=.93):
    if not blobs: return
    ymin=min(b[0][1]-b[1][1] for b in blobs); ymax=max(b[0][1]+b[1][1] for b in blobs); cy=(ymin+ymax)/2; ry=(ymax-ymin)/2
    cen=Vector((sum(b[0][0] for b in blobs)/len(blobs),cy-ry*.25,sum(b[0][2] for b in blobs)/len(blobs)))
    cf=canopy_col(lo,hi,cy,ry,wind)
    for i,(c,r) in enumerate(blobs): g.blob(c,tuple(x*core for x in r),lambda p,n:(*scale(cf(p,n),.80),wind),sub=sub,rough=.16,freq=1.8,seed=i*3.1+rnd.random(),m=1)
    mr=sum(b[1][0]**2 for b in blobs)/len(blobs)
    for c,r in blobs:
        for _ in range(int(leaves*max(.6,min(2.6,r[0]**2/mr))*1.35)):
            z=rnd.uniform(-.75,1); a=rnd.random()*math.tau; q=math.sqrt(1-z*z); d=Vector((q*math.cos(a),z,q*math.sin(a))); p=Vector(c)+Vector((d.x*r[0],d.y*r[1],d.z*r[2]))*rnd.uniform(.90,1.04)
            if any(((p-Vector(c2)).x/r2[0])**2+((p-Vector(c2)).y/r2[1])**2+((p-Vector(c2)).z/r2[2])**2<.72 for c2,r2 in blobs if c2!=c): continue
            tg=d.cross(Vector((rnd.gauss(0,1),rnd.gauss(0,1),rnd.gauss(0,1)))).normalized(); L=size*rnd.uniform(.7,1.3)
            t=(tg+d*.55+Vector((0,-droop,0))).normalized(); base=p-t*L*.5
            nn=(d*.6+(p-cen).normalized()*.6+Vector((0,.15,0))).normalized(); cc=cf(p,nn); cc=scale(cc,rnd.uniform(.88,1.14))
            g.leaf(base,p+t*L*.5,L*.62,d,scale(cc,.9),scale(cc,1.08),segs=2,m=1,wind=(wind,wind*1.3),normal=nn)
def trunk(g,pts,rad,c0,c1,roots=5,rr=1.,rnd=None,seg=9):
    g.tube(pts,rad,bark(c0,c1),seg=seg,wind=[0]*len(pts))
    for i in range(roots):
        a=i/roots*math.tau+(rnd.random()*.5 if rnd else 0); d=Vector((math.cos(a),0,math.sin(a))); b=Vector(pts[0]); r=rad[0]
        g.tube([b+d*r*.45+Vector((0,r*1.6,0)),b+d*r*1.25*rr+Vector((0,r*.45,0)),b+d*r*2.3*rr+Vector((0,-r*.35,0))],[r*.42,r*.34,r*.10],bark(c0,c1),seg=6)
def tree(name,fn):
    reset(); root=empty(name)
    for lod in(0,1):
        g=Geo(); fn(g,lod,random.Random(name)); g.build('%s_LOD%d'%(name,lod),(0,0,0),root)
def broad(h,spread,lo,hi,bk0,bk1,leaves=95,size=.62,tr=.42,flat=.8,n=7):
    def f(g,lod,rnd):
        lean=Vector((rnd.uniform(-.5,.5),0,rnd.uniform(-.5,.5))); top=Vector((0,h*.62,0))+lean
        trunk(g,[(0,-.3,0),(lean.x*.2,h*.2,lean.z*.2),(lean.x*.6,h*.42,lean.z*.6),tuple(top)],[tr,tr*.72,tr*.6,tr*.35],bk0,bk1,roots=5 if lod==0 else 0,rnd=rnd,seg=9 if lod==0 else 5)
        bl=[((top.x,h*.80,top.z),(spread*.62,spread*.55*flat+.4,spread*.62))]
        for i in range(n):
            a=i/n*math.tau+rnd.uniform(-.25,.25); d=spread*rnd.uniform(.52,.72); y=h*rnd.uniform(.58,.76); c=(top.x+math.cos(a)*d,y,top.z+math.sin(a)*d); r=spread*rnd.uniform(.36,.48); bl.append((c,(r,r*flat,r)))
            if lod==0: g.tube([(lean.x*.5,h*.38+.03*i*h*.3,lean.z*.5),((c[0]+lean.x*.5)*.5,h*.52,(c[2]+lean.z*.5)*.5),(c[0],y-r*.2,c[2])],[tr*.34,tr*.24,tr*.1],bark(bk0,bk1),seg=5)
        puffs(g,bl,lo,hi,leaves if lod==0 else 0,rnd,size,sub=3 if lod==0 else 2,core=.93 if lod==0 else 1.02)
    return f
def pine(h,w,lo,hi,snow):
    def f(g,lod,rnd):
        trunk(g,[(0,-.3,0),(0,h*.5,0),(0,h*.97,0)],[h*.034,h*.022,.03],hexc('#4b3528'),hexc('#6e5240'),roots=4 if lod==0 else 0,rnd=rnd,seg=7 if lod==0 else 4)
        tiers=8
        for t in range(tiers):
            u=t/(tiers-1); y=h*(.17+.74*u); R=w*(1-u)**.85+.35; n=(13-t if lod==0 else 7)
            g.limb((0,y-h*.03,0),(0,y+h*.13,0),R*(.62 if lod==0 else .95),.05,lambda p,nn:(*mix(scale(lo,.75),hi if snow<.5 else mix(hi,(1,1,1),.6),(p.y-y)/(h*.13)),.15),seg=8 if lod==0 else 7,caps=False,m=1)
            if lod: continue
            for ring in(0,1):
                for i in range(n):
                    a=(i+.5*(t%2)+.5*ring)/n*math.tau+rnd.uniform(-.1,.1); d=Vector((math.cos(a),0,math.sin(a))); L=R*rnd.uniform(.9,1.12)*(1-.25*ring); yb=y+h*(.035+.045*ring)
                    c0=mix(lo,hi,.25+.5*u); c1=mix(hi,(.97,.99,1.),snow*rnd.uniform(.6,1.))
                    g.leaf(d*L*.12+Vector((0,yb,0)),d*L+Vector((0,yb-L*.42,0)),R*.62,(0,1,0),c0,c1,segs=3,bend=.12,m=1,wind=(0,.35),normal=(d*.75+Vector((0,.75,0))),shape=lambda x:.35+.75*math.sin(x*2.75) if x<.97 else .06)
        g.leaf((0,h*.93,0),(0,h*1.06,0),.3,(0,0,1),hi,mix(hi,(1,1,1),snow),segs=2,wind=(.2,.4),normal=(0,1,0))
    return f
def willow(g,lod,rnd):
    h=11.; b0,b1=hexc('#4d4638'),hexc('#6d6550'); lo,hi=hexc('#4f6b3a'),hexc('#a3b765')
    trunk(g,[(0,-.3,0),(.35,2.4,.1),(.1,4.8,-.2),(.3,6.6,0)],[.72,.5,.42,.3],b0,b1,roots=6 if lod==0 else 0,rr=1.2,rnd=rnd,seg=9 if lod==0 else 5)
    bl=[((.2,8.3,0),(2.7,1.7,2.7))]+[((math.cos(a)*2.3,7.6,math.sin(a)*2.3),(1.7,1.25,1.7)) for a in[i/6*math.tau for i in range(6)]]
    puffs(g,bl,lo,hi,60 if lod==0 else 0,rnd,.6,sub=2 if lod==0 else 1,droop=.8)
    for i in range(64 if lod==0 else 18):
        a=rnd.random()*math.tau; r=rnd.uniform(2.2,4.1); p=Vector((math.cos(a)*r,7.7-.25*(r-2.2),math.sin(a)*r)); L=rnd.uniform(3.,5.6); o=Vector((math.cos(a),0,math.sin(a)))
        g.leaf(p,p+o*.5+Vector((0,-L,0)),.42 if lod==0 else 1.1,o,mix(lo,hi,.55),mix(hi,(.9,.95,.6),.25),segs=4,m=1,wind=(.2,1.),normal=(o+Vector((0,.5,0))),shape=lambda x:.6+.5*math.sin(x*3.) if x<.97 else .1)
def dead(g,lod,rnd):
    b0,b1=hexc('#5c5550'),hexc('#8b8278'); trunk(g,[(0,-.3,0),(.3,2.4,.2),(-.1,4.7,.1),(.5,6.8,-.2),(.4,8.6,0)],[.5,.36,.28,.16,.03],b0,b1,rnd=rnd,roots=5 if lod==0 else 0,seg=8 if lod==0 else 5)
    for i in range(8):
        a=i*2.4; y=3.+i*.62; d=Vector((math.cos(a),.55,math.sin(a))); L=2.7-i*.2; p=Vector((.1,y,.1)); q=p+d*L*.55; e=q+Vector((d.x*.6-.3*d.z,.75,d.z*.6+.3*d.x))*L*.5
        g.tube([p,q,e],[.15,.09,.015],bark(b0,b1),seg=5 if lod==0 else 3)
        if lod==0: g.tube([q,q+Vector((d.z,.5,-d.x))*L*.35],[.06,.01],bark(b0,b1),seg=4); g.blob(q+Vector((0,-.1,0)),(.18,.10,.18),hexc('#7d9350'),sub=1)
def elder():
    """The Elder Tree: 46 m landmark at the heart of the island."""
    reset(); root=empty('ElderTree'); g=Geo(); rnd=random.Random(11); b0,b1=hexc('#5a4334'),hexc('#8a6a4c')
    pts=[(0,-1.5,0),(.4,5,.3),(-.5,12,.2),(.3,19,-.4),(0,26,0)]; g.tube(pts,[5.0,3.4,2.9,2.5,1.5],bark(b0,b1),seg=18)
    for i in range(11):
        a=i/11*math.tau+rnd.uniform(-.15,.15); d=Vector((math.cos(a),0,math.sin(a))); s=Vector((-d.z,0,d.x))*rnd.uniform(-2,2)
        g.tube([d*2.2+Vector((0,7.5,0)),d*4.2+Vector((0,2.9,0)),d*7.5+s*.6+Vector((0,1.0,0)),d*12.5+s*1.5+Vector((0,-1.0,0))],[1.1,1.15,.8,.25],bark(b0,b1),seg=9)
    bl=[((0,37,0),(8.5,6.2,8.5))]
    for lvl,(n,rad,y,r) in enumerate(((9,14.5,26,5.6),(8,10.5,32,5.6),(5,5.,40.5,4.6))):
        for i in range(n):
            a=i/n*math.tau+lvl*.4; c=(math.cos(a)*rad*rnd.uniform(.9,1.1),y+rnd.uniform(-1.3,1.3),math.sin(a)*rad*rnd.uniform(.9,1.1)); rr=r*rnd.uniform(.85,1.15); bl.append((c,(rr,rr*.72,rr)))
            if lvl<2: g.tube([(c[0]*.06,15+lvl*5,c[2]*.06),(c[0]*.5,20+lvl*5.5,c[2]*.5),(c[0]*.95,y,c[2]*.95)],[1.15,.7,.22],bark(b0,b1),seg=8)
    puffs(g,bl,hexc('#2c6b45'),hexc('#a8e06a'),330,rnd,1.25,wind=.35,sub=3)
    for i in range(46):
        c,r=rnd.choice(bl[1:]); p=Vector(c)+Vector((rnd.uniform(-.6,.6)*r[0],-r[1]*.85,rnd.uniform(-.6,.6)*r[2])); L=rnd.uniform(2,6)
        g.tube([p,p+Vector((0,-L,0))],[.04,.03],hexc('#5e8f4a'),seg=4,m=1,wind=.8); g.blob(p+Vector((0,-L-.25,0)),(.24,.34,.24),(1.,.86,.45),sub=1,m=2)
    g.build('ElderTree_Mesh',(0,0,0),root)
def bush(name,lo,hi,berries=None,fl=None):
    def f(g,lod,rnd):
        bl=[((0,.72,0),(1.05,.85,1.05))]+[((math.cos(a)*.85,.52,math.sin(a)*.85),(.68,.58,.68)) for a in(.3,1.7,2.9,4.1,5.4)]
        puffs(g,bl,lo,hi,60 if lod==0 else 0,rnd,.36,wind=.25,sub=2 if lod==0 else 1)
        if lod==0 and(berries or fl):
            for _ in range(22):
                a=rnd.random()*math.tau; z=rnd.uniform(.1,.9); q=math.sqrt(1-z*z); d=Vector((q*math.cos(a),z,q*math.sin(a))); c,r=rnd.choice(bl); p=Vector(c)+Vector((d.x*r[0],d.y*r[1],d.z*r[2]))*1.06
                if berries: g.blob(p,.075,berries,sub=1)
                else:
                    for k in range(5):
                        t=k/5*math.tau; s=d.cross(Vector((0,1,.2))).normalized(); u=d.cross(s); e=(s*math.cos(t)+u*math.sin(t))
                        g.leaf(p,p+e*.15+d*.05,.13,d,mix(fl,(1,1,.8),.5),fl,segs=1,m=1,wind=(.25,.25),normal=d)
    tree(name,f)
def rock(name,size,c0,c1,seed,moss=None,snow=False):
    def f(g,lod,rnd):
        def col(p,n):
            c=mix(c0,c1,.5+.6*noise.noise(p*1.3+Vector((seed,0,0)))+.25*n.y)
            if moss and n.y>.55: c=mix(c,moss,(n.y-.55)*2.4)
            return c
        for i in range(3 if lod==0 else 2):
            k=1-.34*i; a=i*2.2+seed; c=(math.cos(a)*size*.62*(i>0),size*.38*k,math.sin(a)*size*.62*(i>0)); g.blob(c,(size*k*1.05,size*k*.82,size*k*.92),col,sub=3 if lod==0 else 1,rough=.30,freq=1.25,seed=seed+i*7,smooth=False)
    tree(name,f)
def flower(name,kind,c0,c1,stem='#4c8f3c'):
    reset(); g=Geo(); rnd=random.Random(name); st=hexc(stem)
    for i in range(5):
        a=i*2.4; r=.05+.11*i; x,z=math.cos(a)*r,math.sin(a)*r; h=rnd.uniform(.42,.78); lx,lz=math.cos(a)*.10,math.sin(a)*.10; top=Vector((x+lx,h,z+lz))
        g.tube([(x,-.05,z),(x+lx*.3,h*.5,z+lz*.3),top],[.016,.013,.011],st,seg=4,m=1,wind=[0,.4,1.]); 
        for s in(-1,1): g.leaf((x,.02,z),(x+math.cos(a+s)*.22,.26,z+math.sin(a+s)*.22),.07,(0,1,0),scale(st,.8),st,segs=2,bend=-.2,wind=(0,.4),normal=(0,1,0))
        W=(1.,1.)
        if kind=='daisy':
            for k in range(10): t=k/10*math.tau; d=Vector((math.cos(t),.15,math.sin(t))); g.leaf(top+d*.03,top+d*.17,.065,(0,1,0),c0,c1,segs=1,wind=W,normal=(0,1,0),shape=lambda x:.5+.5*x)
            g.blob(top+Vector((0,.02,0)),(.05,.03,.05),(*hexc('#ffc933'),1.),sub=1,m=1)
        elif kind=='tulip':
            for k in range(6): t=k/6*math.tau; d=Vector((math.cos(t),0,math.sin(t))); g.leaf(top+d*.03,top+d*.075+Vector((0,.21,0)),.12,d,c0,c1,segs=2,wind=W,normal=d+Vector((0,.6,0)))
        elif kind=='spike':
            for k in range(16): t=k*2.4; y=k*.021; d=Vector((math.cos(t),.5,math.sin(t))); q=top+Vector((0,y-.12,0)); g.leaf(q,q+d*.075*(1.25-k/18),.06,(0,1,0),c0,c1,segs=1,wind=W,normal=d,shape=lambda x:.6+.4*x)
        elif kind=='poppy':
            for k in range(5): t=k/5*math.tau; d=Vector((math.cos(t),0,math.sin(t))); g.leaf(top,top+d*.16+Vector((0,.09,0)),.20,(0,1,0),c0,c1,segs=2,wind=W,normal=(d*.3+Vector((0,1,0))),shape=lambda x:.35+.75*x)
            g.blob(top+Vector((0,.035,0)),.035,(.08,.05,.09,1.),sub=1,m=1)
        elif kind=='glow':
            for k in range(6): t=k/6*math.tau; d=Vector((math.cos(t),0,math.sin(t))); g.leaf(top,top+d*.12+Vector((0,-.10,0)),.12,d,c0,c1,segs=2,wind=W,normal=(d+Vector((0,.5,0))))
            g.blob(top+Vector((0,-.08,0)),.045,c1,sub=1,m=2)
    g.build(name)
def grass(name,n,h,c0,c1,w=.10,spread=.42):
    reset(); g=Geo(); rnd=random.Random(name)
    for i in range(n):
        a=rnd.random()*math.tau; r=spread*math.sqrt(rnd.random()); p=Vector((math.cos(a)*r,-.04,math.sin(a)*r)); L=h*rnd.uniform(.6,1.15); o=Vector((math.cos(a+rnd.uniform(-1,1)),0,math.sin(a+rnd.uniform(-1,1))))
        k=rnd.uniform(.9,1.1); g.leaf(p,p+o*L*.42+Vector((0,L,0)),w,o,scale(c0,k),scale(c1,k),segs=2,bend=.0,wind=(0,1.),normal=(0,1,0),shape=lambda x:1-.92*x)
    g.build(name)
def misc(out):
    def E(n): export(out+'/%s.fbx'%n)
    # fern
    reset(); g=Geo()
    for i in range(9):
        a=i/9*math.tau; d=Vector((math.cos(a),0,math.sin(a))); s=Vector((-d.z,0,d.x)); P=[d*(.95*t)+Vector((0,.62*math.sin(t*2.3),0)) for t in[k/7 for k in range(8)]]
        g.tube(P,[.018-.002*k for k in range(8)],hexc('#4f7a35'),seg=3,m=1,wind=.7)
        for k in range(1,8):
            for q in(-1,1): L=.30*math.sin(k/8*3.0)+.05; g.leaf(P[k],P[k]+s*q*L+d*L*.35+Vector((0,-.04,0)),.13,(0,1,0),hexc('#3f7d3a'),hexc('#86c050'),segs=2,wind=(.1*k,.1*k),normal=(0,1,0))
    g.build('Fern'); E('Fern')
    # reeds / cattail
    reset(); g=Geo(); rnd=random.Random(5)
    for i in range(16):
        a=rnd.random()*math.tau; r=.5*math.sqrt(rnd.random()); p=Vector((math.cos(a)*r,-.3,math.sin(a)*r)); h=rnd.uniform(1.6,2.7); t=p+Vector((rnd.uniform(-.2,.2),h,rnd.uniform(-.2,.2)))
        if i%3==0: g.tube([p,(p+t)/2,t],[.02,.017,.012],hexc('#7d8a45'),seg=4,m=1,wind=[0,.3,.7]); g.limb(t-Vector((0,.42,0)),t-Vector((0,.06,0)),.055,.05,(*hexc('#6b3f22'),.65),seg=7,m=1)
        else: g.leaf(p,t+Vector((rnd.uniform(-.4,.4),0,rnd.uniform(-.4,.4))),.075,(math.cos(a),0,math.sin(a)),hexc('#4d6b30'),hexc('#a8b85c'),segs=3,wind=(0,.9),normal=(0,1,0),shape=lambda x:1-.9*x*x)
    g.build('Reeds'); E('Reeds')
    # mushrooms
    def shroom(g,p,h,r,cap,spot,glow=False):
        p=Vector(p); g.tube([p-Vector((0,.05*h,0)),p+Vector((.04*h,h*.5,0)),p+Vector((0,h,0))],[r*.30,r*.20,r*.22],hexc('#efe3cc'),seg=9)
        prof=[(1.,0.),(.96,.18),(.78,.42),(.48,.60),(.18,.68),(.001,.70)]; seg=16; b=len(g.v); top=p+Vector((0,h*.94,0))
        for rr,y in prof:
            for i in range(seg): t=i/seg*math.tau; g.v.append(tuple(top+Vector((math.cos(t)*r*rr,y*r,math.sin(t)*r*rr))))
        for k in range(len(prof)-1):
            for i in range(seg):
                j=(i+1)%seg; q=[b+k*seg+i,b+k*seg+j,b+(k+1)*seg+j,b+(k+1)*seg+i]; ns=[(Vector(g.v[x])-top+Vector((0,r*.25,0))).normalized() for x in q]; g._face(q,[(*mix(scale(cap,.72),cap,(g.v[x][1]-top.y)/(r*.5)),0) for x in q],ns,None,0)
        q=[b+i for i in range(seg)]; g._face(q,[(*(hexc('#f7d9a8') if not glow else hexc('#7df5e0')),0)]*seg,[Vector((0,-1,0))]*seg,None,2 if glow else 0)
        for i in range(9): t=i*2.4; u=.25+.065*i; yy=(1-u*u)**.5*.68; g.blob(top+Vector((math.cos(t)*u*r,yy*r,math.sin(t)*u*r)),(r*.10,r*.05,r*.10),spot,sub=1,m=2 if glow else 0)
    reset(); g=Geo(); [shroom(g,p,h,r,hexc('#d6352b'),(1,.97,.9)) for p,h,r in(((0,0,0),.55,.30),((.34,0,.12),.34,.19),((-.22,0,.30),.24,.14))]; g.build('Mushroom'); E('Mushroom')
    reset(); g=Geo(); [shroom(g,p,h,r,c,hexc('#a8fff0'),True) for p,h,r,c in(((0,0,0),6.2,3.1,hexc('#4a4f9c')),((3.0,0,1.4),3.7,1.8,hexc('#6a4fa8')),((-1.9,0,2.3),2.3,1.2,hexc('#3f6fa8')))]; g.build('GiantMushroom'); E('GiantMushroom')
    # lily pad + lotus
    reset(); g=Geo(); b=len(g.v); g.v.append((0,.03,0)); n=26
    for i in range(n+1): t=.22+i/n*(math.tau-.44); r=1.45*(1+.03*math.sin(t*9)); g.v+= [(math.cos(t)*r*.92,.03,math.sin(t)*r*.92),(math.cos(t)*r,.11,math.sin(t)*r)]
    for i in range(n):
        a=b+1+i*2; g._face([b,a,a+2],[(*hexc('#79b84e'),0),(*hexc('#3f8f45'),0),(*hexc('#3f8f45'),0)],[Vector((0,1,0))]*3,None,1); g._face([a,a+1,a+3,a+2],[(*hexc('#3f8f45'),0),(*hexc('#a35a58'),0),(*hexc('#a35a58'),0),(*hexc('#3f8f45'),0)],[Vector((0,1,0))]*4,None,1)
    g.build('LilyPad'); E('LilyPad')
    reset(); g=Geo()
    for ring,(m,L,y,w) in enumerate(((9,.52,.16,.24),(8,.42,.32,.22),(6,.28,.40,.17))):
        for i in range(m): t=(i+.5*ring)/m*math.tau; d=Vector((math.cos(t),0,math.sin(t))); g.leaf((0,.06,0),d*L+Vector((0,.06+y,0)),w,d*.3+Vector((0,1,0)),hexc('#ffd9ec'),hexc('#ff6fb0'),segs=3,bend=-.15,cup=.25,normal=(d*.4+Vector((0,1,0))))
    g.blob((0,.20,0),(.10,.08,.10),hexc('#ffd84a'),sub=2,m=2); g.build('Lotus'); E('Lotus')
    # logs, stump
    reset(); g=Geo(); g.tube([(-2.4,.42,0),(-.8,.46,.12),(.8,.44,-.05),(2.3,.36,.1)],[.44,.42,.40,.36],bark(BARK,hexc('#8a674a')),seg=11)
    for x in(-2.41,2.31): g.limb((x-.01,.40,0.),(x+.01,.40,0.),.30,.30,hexc('#d9b482'),seg=11)
    for x in(-1.6,-.4,.7,1.5): g.blob((x,.80,.05),(.42,.12,.30),hexc('#6fa046'),sub=2,rough=.2)
    g.tube([(.9,.6,.2),(1.3,1.25,.55)],[.13,.05],bark(BARK,hexc('#8a674a')),seg=6); g.build('Log'); E('Log')
    # crystal cluster
    reset(); g=Geo(); rnd=random.Random(9)
    for i in range(9):
        a=i*2.4; t=.08+.05*i; d=Vector((math.sin(t)*math.cos(a),math.cos(t),math.sin(t)*math.sin(a))); L=2.6-.2*i; b=Vector((math.cos(a)*.10*i,-.2,math.sin(a)*.10*i)); r=.30-.018*i; c0,c1=hexc('#4f8fd8'),hexc('#c9f4ff')
        g.limb(b,b+d*L*.8,r*.8,r,lambda p,n:mix(c0,c1,p.y/2.4+.2*n.x),seg=6,m=2); g.limb(b+d*L*.8,b+d*L,r,.01,c1,seg=6,m=2,caps=False)
    g.build('Crystal'); E('Crystal')
    # ruins
    st0,st1=hexc('#8d8a80'),hexc('#bdb8a6'); moss=hexc('#7a9a4e')
    def stone(p,n):
        c=mix(st0,st1,.5+.7*noise.noise(p*1.1)); return mix(c,moss,max(0,n.y-.5)*1.3*(noise.noise(p*.8)>-.1))
    def block(g,c,s,rot=0.,m=0,col=stone):
        c=Vector(c); R=Matrix.Rotation(rot,3,'Y'); vs=[c+R@Vector((x*s[0]/2,y*s[1]/2,z*s[2]/2)) for x in(-1,1) for y in(-1,1) for z in(-1,1)]; b=len(g.v)
        vs=[v+Vector((noise.noise(v*2.),noise.noise(v*2.+Vector((9,0,0))),noise.noise(v*2.+Vector((0,9,0)))))*.07*min(1,min(s)) for v in vs]; g.v+=[tuple(v) for v in vs]
        for q in((0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)):
            ctr=sum((vs[k] for k in q),Vector())/4; n=(vs[q[1]]-vs[q[0]]).cross(vs[q[2]]-vs[q[0]]).normalized(); n=n if n.dot(ctr-c)>0 else -n; g._face([b+k for k in q],[g.col(col,vs[k],n) for k in q],[n]*4,None,m)
    reset(); g=Geo()
    for s in(-1,1):
        for k in range(6): block(g,(s*3.6,.55+k*1.08,0),(1.55-.04*k,1.05,1.55-.04*k),.05*math.sin(k*3+s))
    for i in range(9): t=math.pi*(i+.5)/9; block(g,(math.cos(t)*3.6,6.7+math.sin(t)*2.9,0),(1.35,1.15,1.45),0.)
    block(g,(5.6,.35,1.6),(1.4,.9,1.1),.7); block(g,(-5.2,.3,-1.7),(1.2,.8,1.),1.9); g.build('RuinArch'); E('RuinArch')
    reset(); g=Geo(); [g.tube([(0,k*1.02-.2,0),(0,k*1.02+.80,0)],[.62-.02*k,.60-.02*k],stone,seg=12) for k in range(5)]; block(g,(0,.1,0),(1.9,.6,1.9)); block(g,(.05,5.05,0),(1.6,.42,1.6),.1); g.build('RuinPillar'); E('RuinPillar')
    reset(); g=Geo(); g.blob((0,1.7,0),(.85,2.1,.42),stone,sub=3,rough=.14,freq=1.3,seed=4,smooth=False)
    for i in range(16): t=i/16*math.tau; t2=(i+1)/16*math.tau; f=lambda a:(math.cos(a)*.34,2.1+math.sin(a)*.34,.46); g.limb(f(t),f(t2),.035,.035,hexc('#8cf7d9'),seg=5,m=2)
    g.limb((0,1.0,.45),(0,1.75,.47),.035,.035,hexc('#8cf7d9'),seg=5,m=2); g.build('RuneStone'); E('RuneStone')
    # ancient bloom: base + hinged petals + glowing heart
    reset(); root=empty('AncientBloom'); g=Geo(); sg=hexc('#3f7a4a')
    g.tube([(0,-1,0),(.25,1.6,.1),(-.1,3.6,-.1),(0,5.2,0)],[.95,.62,.5,.72],lambda p,n:mix(sg,hexc('#7fbf62'),p.y/6+.2*n.y),seg=12)
    for i in range(8):
        a=i/8*math.tau; d=Vector((math.cos(a),0,math.sin(a))); g.leaf(d*.6+Vector((0,.1,0)),d*(4.6 if i%2 else 3.6)+Vector((0,1.1 if i%2 else 2.1,0)),1.9,(0,1,0),scale(sg,.8),hexc('#8fd06a'),segs=6,bend=.35,cup=.18,wind=(0,.15),normal=(0,1,0))
        g.tube([d*1.2+Vector((0,.2,0)),d*3.2+Vector((0,.5,0)),d*5.5+Vector((0,-.4,0))],[.26,.2,.05],bark(hexc('#5b4a3a'),hexc('#7d6a50')),seg=6)
    g.build('Base',(0,0,0),root)
    g=Geo(); g.blob((0,5.75,0),(.72,.62,.72),(1,1,1),sub=3,m=2); [g.tube([(math.cos(a)*.35,6.,math.sin(a)*.35),(math.cos(a)*.7,7.1,math.sin(a)*.7)],[.045,.03],(1,1,1),seg=5,m=2) or g.blob((math.cos(a)*.7,7.15,math.sin(a)*.7),.12,(1,1,1),sub=1,m=2) for a in[i/7*math.tau for i in range(7)]]; g.build('Heart',(0,5.6,0),root)
    for i in range(12):
        inner=i>=7; a=(i/7 if not inner else (i-7+.5)/5)*math.tau; d=Vector((math.cos(a),0,math.sin(a))); pv=d*(.45 if inner else .62)+Vector((0,5.25,0)); L=2.6 if inner else 3.5
        g=Geo(); g.leaf(pv,pv+Vector((0,L,0))+d*.25,1.7 if inner else 2.05,-d,(.62,.62,.62),(1,1,1),segs=7,bend=-.10,cup=.28,m=1,wind=(0,.06),normal=(d*.5+Vector((0,.8,0))),shape=lambda x:.30+.80*math.sin(min(1,x*1.02)*2.75)); g.build('Petal%d'%i,tuple(pv),root)
    E('AncientBloom')
    # nectar blossom (refuel flower)
    reset(); g=Geo(); g.tube([(0,-.2,0),(.12,.9,0),(0,1.7,0)],[.10,.08,.09],hexc('#4c8f3c'),seg=7,m=1,wind=[0,.05,.1])
    for i in range(8): a=i/8*math.tau; d=Vector((math.cos(a),0,math.sin(a))); g.leaf(d*.08+Vector((0,1.68,0)),d*1.0+Vector((0,2.05,0)),.62,(0,1,0),hexc('#ffe9a8'),hexc('#ff9ecb'),segs=4,bend=.2,cup=.15,wind=(.1,.15),normal=(d*.3+Vector((0,1,0))))
    for a in(.5,2.6,4.7): g.leaf((0,.1,0),(math.cos(a)*1.0,.55,math.sin(a)*1.0),.42,(0,1,0),hexc('#3f7a3a'),hexc('#7cc25a'),segs=3,bend=.3,wind=(0,.1),normal=(0,1,0))
    g.blob((0,1.86,0),(.24,.16,.24),hexc('#ffd84a'),sub=2,m=2); g.build('NectarBlossom'); E('NectarBlossom')
    # wind ring
    reset(); g=Geo(); R=3.6; P=[(math.cos(k/40*math.tau)*R,math.sin(k/40*math.tau)*R,0) for k in range(41)]
    g.tube(P,[.085]*41,(1,1,1),seg=6,m=2)
    for i in range(24): a=i/24*math.tau; d=Vector((math.cos(a),math.sin(a),0)); t=Vector((-d.y,d.x,0)); g.leaf(d*R,d*(R+.28)+t*.62,.24,(0,0,1),(.9,.9,.9),(1,1,1),segs=2,m=2)
    g.build('WindRing'); E('WindRing')
    # fruit
    def crown(g,y,r):
        for i in range(6): a=i/6*math.tau; g.leaf((0,y,0),(math.cos(a)*r,y-.02,math.sin(a)*r),r*.55,(0,1,0),hexc('#2f8f3c'),hexc('#8ad24f'),segs=2,bend=.2,m=1,normal=(0,1,0))
        g.tube([(0,y,0),(.05,y+.18,.02)],[.03,.02],hexc('#4d7a30'),seg=5,m=1)
    reset(); g=Geo(); 
    for k,(y,r,n) in enumerate(((-.36,.12,5),(-.24,.25,9),(-.08,.33,12),(.10,.35,12),(.25,.27,9))):
        for i in range(n): a=(i+.5*(k%2))/n*math.tau; g.blob((math.cos(a)*r,y,math.sin(a)*r),.115,lambda p,nn:mix(hexc('#b8123f'),hexc('#ff4d6d'),nn.y*.5+.5),sub=1)
    g.blob((0,-.02,0),(.28,.36,.28),hexc('#a50f37'),sub=2); crown(g,.34,.34); g.build('WildBerry'); E('WildBerry')
    reset(); g=Geo()
    for c,r in(((0,.10,0),.29),((-.27,-.14,.12),.26),((.26,-.12,.10),.25),((0,-.20,-.25),.25)): g.blob(c,r,lambda p,nn:mix(hexc('#2a3fb5'),hexc('#7fa8ff'),nn.y*.5+.5),sub=2); g.blob(Vector(c)+Vector((0,r*.96,0)),(r*.28,.02,r*.28),hexc('#1c2470'),sub=1)
    crown(g,.36,.30); g.build('Dewberry'); E('Dewberry')
    reset(); g=Geo(); g.blob((0,0,0),.40,hexc('#ffc21f'),sub=3,m=2)
    for i in range(14): y=1-2*(i+.5)/14; q=math.sqrt(1-y*y); a=i*2.4; d=Vector((q*math.cos(a),y,q*math.sin(a))); g.limb(d*.34,d*.68,.09,.005,hexc('#ffe88a'),seg=5,m=2,caps=False)
    crown(g,.42,.36); g.build('SunBerry'); E('SunBerry')
    reset(); g=Geo(); g.blob((0,0,0),(.36,.40,.36),hexc('#7df0ff'),sub=3,m=2)
    for i in range(6): a=i/6*math.tau; d=Vector((math.cos(a),0,math.sin(a))); g.leaf(d*.2+Vector((0,-.42,0)),d*.42+Vector((0,.45,0)),.34,d,hexc('#4a3f9c'),hexc('#b9a4ff'),segs=3,bend=.1,normal=d)
    crown(g,.42,.28); g.build('MoonBerry'); E('MoonBerry')
    # wisp collectible + petal spark
    reset(); g=Geo(); g.blob((0,0,0),.24,(1,1,1),sub=2,m=2)
    for i in range(5): a=i/5*math.tau; d=Vector((math.cos(a),math.sin(a),0)); g.leaf(d*.2,d*.75,.42,(0,0,1),(1,1,1),(.85,.85,.85),segs=3,m=2,cup=.2,normal=(0,0,1))
    g.build('Spark'); E('Spark')
def trees(out):
    def T(n,f): tree(n,f); export(out+'/%s.fbx'%n)
    T('Oak',broad(12.5,5.4,hexc('#2f6b35'),hexc('#9ccc4f'),BARK,hexc('#8a674a'))); T('OakB',broad(9.5,4.3,hexc('#357a3c'),hexc('#b5d65a'),BARK,hexc('#8a674a'),n=6)); T('Birch',broad(12,3.2,hexc('#5b8f3a'),hexc('#d3e070'),hexc('#d9d5cb'),hexc('#f7f4ec'),tr=.26,flat=1.15,n=6,size=.5))
    T('Cherry',broad(9.5,4.9,hexc('#c9588f'),hexc('#ffd3e6'),hexc('#4a3035'),hexc('#6d4a4c'),flat=.66,size=.5,leaves=110)); T('CherryB',broad(7.5,3.9,hexc('#a868c4'),hexc('#f0d0ff'),hexc('#4a3035'),hexc('#6d4a4c'),flat=.7,size=.48,n=6))
    T('Maple',broad(12,5.,hexc('#a8261c'),hexc('#ff9b2f'),hexc('#4e3a30'),hexc('#76594a'),size=.66)); T('MapleB',broad(10,4.2,hexc('#c4611a'),hexc('#ffd84f'),hexc('#4e3a30'),hexc('#76594a'),n=6))
def trees2(out):
    def T(n,f): tree(n,f); export(out+'/%s.fbx'%n)
    T('Pine',pine(14,3.6,hexc('#1f4f3a'),hexc('#5a9a55'),0.)); T('SnowPine',pine(15,3.7,hexc('#23505a'),hexc('#5f95a0'),.9)); T('SnowPineB',pine(10,2.8,hexc('#23505a'),hexc('#6aa0a8'),1.)); T('Willow',willow); T('DeadTree',dead); elder(); export(out+'/ElderTree.fbx')
def small(out):
    def E(n): export(out+'/%s.fbx'%n)
    bush('BerryBush',hexc('#2a6b38'),hexc('#8cc653'),berries=hexc('#ff2f5b')); E('BerryBush'); bush('BlossomBush',hexc('#3f7a4a'),hexc('#a8d67a'),fl=hexc('#ff8fc7')); E('BlossomBush'); bush('EmberBush',hexc('#8c3a1c'),hexc('#f0a03c'),berries=hexc('#ffdb4d')); E('EmberBush'); bush('FrostBush',hexc('#5a8f9c'),hexc('#eefaff'),berries=hexc('#5aa8ff')); E('FrostBush'); bush('MarshBush',hexc('#3a4f35'),hexc('#8a9c55'),berries=hexc('#9d6bff')); E('MarshBush')
    g0,g1=hexc('#6f7278'),hexc('#aeb0ae'); rock('RockA',1.7,g0,g1,1.3,hexc('#7a9a4e')); E('RockA'); rock('RockB',2.9,g0,g1,4.1,hexc('#7a9a4e')); E('RockB'); rock('RockSnow',2.6,hexc('#6d7a8c'),hexc('#a8b5c4'),2.2,(.97,.99,1.)); E('RockSnow'); rock('RockEmber',2.3,hexc('#7a5a4c'),hexc('#b58a70'),6.2,hexc('#c98a3a')); E('RockEmber')
    for n,k,a,b in(('Daisy','daisy','#fff3d6','#ffffff'),('Tulip','tulip','#ffb347','#ff4f79'),('Lavender','spike','#7a4fd0','#c9a4ff'),('Poppy','poppy','#c81e2c','#ff5a3c'),('Bluebell','spike','#2f62d8','#8fc4ff'),('GlowBell','glow','#3fb8c9','#a8fff0'),('Marigold','poppy','#e07a10','#ffcf3f'),('FrostBloom','daisy','#a8dcff','#f4fcff')): flower(n,k,hexc(a),hexc(b)); E(n)
    for n,a,b in(('GrassMeadow','#3f7a2c','#a9d255'),('GrassBlossom','#4d8a45','#c0e08a'),('GrassEmber','#8a5a24','#e8b04a'),('GrassFrost','#7fa3a8','#e8f6fa'),('GrassMarsh','#3f5230','#8f9c50')): grass(n,15,.62 if n!='GrassMarsh' else .85,hexc(a),hexc(b)); E(n)
