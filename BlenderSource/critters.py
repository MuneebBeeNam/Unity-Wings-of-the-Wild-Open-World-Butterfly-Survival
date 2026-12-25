from wildlib import *
import numpy as np

# ---------------- butterfly ----------------
FORE = [(0,.10),(.18,.42),(.50,.86),(.95,1.22),(1.45,1.40),(1.82,1.38),(1.98,1.18),(1.95,.88),(1.84,.62),(1.76,.38),(1.58,.16),(1.30,.02),(.95,-.06),(.5,-.08),(.15,-.04)]
HIND = [(0,.04),(.30,.10),(.75,.06),(1.15,-.02),(1.42,-.22),(1.50,-.50),(1.42,-.78),(1.24,-1.00),(1.02,-1.16),(.78,-1.24),(.55,-1.18),(.36,-.98),(.20,-.66),(.06,-.28)]
TAIL = [(0,.04),(.30,.10),(.75,.06),(1.15,-.02),(1.42,-.22),(1.48,-.48),(1.38,-.74),(1.22,-.95),(1.14,-1.12),(1.16,-1.40),(1.22,-1.70),(1.16,-1.86),(1.02,-1.82),(.98,-1.55),(.92,-1.26),(.74,-1.18),(.52,-1.08),(.34,-.90),(.18,-.62),(.06,-.28)]
def catmull(pts, n=4):
    out=[]; N=len(pts)
    for i in range(N):
        p=[Vector((*pts[(i+k)%N],0)) for k in (-1,0,1,2)]
        for j in range(n):
            t=j/n; out.append(tuple((.5*((2*p[1])+(p[2]-p[0])*t+(2*p[0]-5*p[1]+4*p[2]-p[3])*t*t+(-p[0]+3*p[1]-3*p[2]+p[3])*t**3)).xy))
    return out
UVW = lambda x, z: ((x+.05)/2.15, (z+1.95)/3.5)       # one atlas: fore + hind share the planar map

def wing(name, outline, side, piv, parent, uvoff):
    g=Geo(); pts=catmull(outline,3); hub=(.12,.02)
    rings=[.0,.35,.7,1.]
    idx=[]
    for r in rings:
        row=[]
        for (x,z) in pts:
            px=hub[0]+(x-hub[0])*r; pz=hub[1]+(z-hub[1])*r
            y=.10*math.sin(min(1,px/1.9)*math.pi)*.8-.03*r*r+.012*math.sin(math.atan2(pz,px+.01)*14)*r
            row.append(len(g.v)); g.v.append((side*px,y,pz))
        idx.append(row)
    N=len(pts)
    for a in range(len(rings)-1):
        for i in range(N):
            j=(i+1)%N; q=[idx[a][i],idx[a][j],idx[a+1][j],idx[a+1][i]]
            if a==0: q=[idx[0][0],idx[1][j],idx[1][i]]
            uv=[]
            for k in q:
                u,v=UVW(abs(g.v[k][0]),g.v[k][2]); uv.append((u*.5+uvoff,v))
            g._face(q,[(1,1,1,min(1,abs(g.v[k][0])/2)) for k in q],[Vector((0,1,0))]*len(q),uv,0)
    # NB: vertices are relative to the pivot
    g.v=[(p[0]+piv[0],p[1]+piv[1],p[2]+piv[2]) for p in g.v]
    return g.build(name,piv,parent,mats=('Wing',))

def butterfly():
    reset(); root=empty('Butterfly')
    dk=hexc('#241d2b'); fz=hexc('#4a3a4d'); br=hexc('#7a5a3c')
    def ex(g):
        for s in (-1,1):
            g.blob((s*.12,.07,.50),(.085,.095,.085),hexc('#0c0a14'),sub=2)
            g.blob((s*.145,.11,.545),(.022,.022,.02),(1,1,1),sub=1)
            pts=[(s*.05,.14,.52),(s*.12,.32,.68),(s*.22,.46,.84),(s*.32,.55,.94)]
            g.tube(pts,[.014,.012,.010,.010],dk,seg=6); g.blob(pts[-1],(.036,.036,.05),hexc('#ffb84d'),sub=1)
            for z,l in((.12,.20),(.0,.24),(-.12,.22)):
                g.tube([(s*.10,-.12,z),(s*.24,-.20,z+.03),(s*.20,-.20-l,z-.05)],[.014,.011,.007],dk,seg=5)
        g.tube([(0,.0,.58),(0,-.09,.66),(0,-.14,.62),(0,-.10,.585)],[.012,.011,.010,.006],br,seg=5)   # curled proboscis
        rnd=random.Random(3)                                                                             # fuzzy ruff
        for i in range(90):
            a=rnd.random()*math.tau; z=rnd.uniform(-.16,.30); d=Vector((math.cos(a),math.sin(a),0)); p=Vector((d.x*.17,d.y*.18,z))
            g.leaf(p,p+d*.09+Vector((0,0,-.05)),.03,(0,0,1),fz,br,segs=1,m=0,normal=d)
    def col(p,n,c):
        if p.z<-.25: return mix(c,hexc('#c98a3f'),.55 if (p.z*9)%1<.28 else 0)
        return c
    organic('Body',[('b',(0,.02,.06),(.19,.20,.30),fz),('b',(0,.05,.44),(.15,.15,.15),dk),('l',(0,-.01,-.16),(0,-.10,-1.02),.14,.055,dk)],parent=root,voxel=.03,smooth=4,tris=1500,color=col,extras=ex)
    for s,n in((-1,'L'),(1,'R')):
        wing('Fore'+n,FORE,s,(s*.10,.09,.12),root,0.)
        wing('Hind'+n,HIND,s,(s*.09,.06,-.04),root,.5)
        wing('Tail'+n,TAIL,s,(s*.09,.06,-.04),root,.5)

def wing_textures(outdir):
    S=1024; yy,xx=np.mgrid[0:S,0:S].astype(np.float32); V=(yy+.5)/S; Uu=(xx+.5)/S
    hind=Uu>=.5; lu=np.where(hind,(Uu-.5)*2,Uu*2); X=lu*2.15-.05; Z=V*3.5-1.95
    def poly_d(pts):
        d=np.full(X.shape,9e9,np.float32); ins=np.zeros(X.shape,bool); N=len(pts)
        for i in range(N):
            ax,az=pts[i]; bx,bz=pts[(i+1)%N]; ex,ez=bx-ax,bz-az; L=max(1e-9,ex*ex+ez*ez)
            t=np.clip(((X-ax)*ex+(Z-az)*ez)/L,0,1); d=np.minimum(d,np.hypot(X-ax-ex*t,Z-az-ez*t))
            c=((az>Z)!=(bz>Z)); xi=ex*(Z-az)/(ez if abs(ez)>1e-9 else 1e-9)+ax; ins^=c&(X<xi)
        return np.where(ins,d,-d)
    def seg_d(pts):
        d=np.full(X.shape,9e9,np.float32)
        for (ax,az),(bx,bz) in zip(pts[:-1],pts[1:]):
            ex,ez=bx-ax,bz-az; t=np.clip(((X-ax)*ex+(Z-az)*ez)/(ex*ex+ez*ez+1e-9),0,1); d=np.minimum(d,np.hypot(X-ax-ex*t,Z-az-ez*t))
        return d
    F=catmull(FORE,6); H=catmull(HIND,6); T=catmull(TAIL,6)
    ed=np.where(hind,np.maximum(poly_d(H),poly_d(T)),poly_d(F))
    vf=[[(.05,.05),(.7,.62),(1.75,1.34)],[(.05,.05),(.75,.55),(1.95,1.0)],[(.05,.03),(.8,.42),(1.84,.66)],[(.05,.02),(.75,.25),(1.72,.34)],[(.05,.0),(.7,.08),(1.45,.08)],[(.75,.60),(.92,.40),(.80,.22)]]
    vh=[[(.05,.0),(.6,-.04),(1.40,-.22)],[(.05,-.02),(.62,-.22),(1.48,-.55)],[(.05,-.04),(.60,-.38),(1.30,-.95)],[(.05,-.06),(.48,-.50),(.98,-1.18)],[(.05,-.08),(.33,-.52),(.62,-1.18)],[(.62,-.10),(.70,-.32),(.52,-.5)]]
    vd=np.where(hind,np.min([seg_d(v) for v in vh],0),np.min([seg_d(v) for v in vf],0))
    R=np.hypot(X,Z); ang=np.arctan2(Z,X+.001)
    ss=lambda a,b,x:np.clip((x-a)/(b-a),0,1)**2*(3-2*np.clip((x-a)/(b-a),0,1))
    nz=np.sin(X*37+np.sin(Z*23)*2)*np.sin(Z*41+np.sin(X*19)*2)
    TH={'Monarch':('#ff6b00','#ffc53d','#fff6e0','#1a1118',.17,.028),'Morpho':('#0a6cff','#38e8ff','#d9fbff','#0a1024',.20,.012),'Emerald':('#0fae74','#c8f7a0','#fff3a0','#0b1f1a',.13,.022),
        'Empress':('#d81545','#ff8fb0','#ffe25a','#220914',.15,.020),'Frostwing':('#8fd3ff','#ffffff','#ffffff','#33507a',.11,.014),'Emberwing':('#ff3d14','#ffd23d','#fff0b0','#2a0a06',.21,.030),'Lunar':('#7b5cff','#7cf5e6','#fdfcff','#140d33',.16,.016),
        'Dawnbreaker':('#1fbfa8','#fff2b8','#ffffff','#1c1a22',.19,.026)}
    for name,(p,s,a,dk,bord,vein) in TH.items():
        p,s,a,dk=[np.array(hexc(c),np.float32) for c in (p,s,a,dk)]
        t=ss(.15,1.7,R)[...,None]; c=s*(1-t)+p*t
        c=c*(1+.07*nz[...,None])*(1-.18*ss(.9,2.1,R)[...,None])
        if name in('Emerald','Lunar'):  c=c*(1-.55*(ss(.25,.6,np.sin(R*9))*ss(.3,.5,R))[...,None]*.5)
        if name=='Emberwing': f=ss(.1,.6,np.sin(ang*16+R*6)*.5+R*.45)[...,None]*.45; c=c*(1-f)+s*f
        if name=='Frostwing': f=(ss(.55,.95,np.abs(np.sin(ang*11))*np.abs(np.sin(R*10))))[...,None]*.6; c=c*(1-f)+a*f
        b=bord*(1+.25*np.sin(ang*22)); 
        tip=np.where(hind,0,ss(1.35,1.75,X)*ss(.75,1.05,Z)) if name in('Monarch','Morpho','Empress') else 0
        k=np.maximum(1-ss(b*.75,b,ed),tip)[...,None]; c=c*(1-k)+dk*k
        k=(1-ss(vein*.6,vein*1.25,vd))[...,None]; c=c*(1-k)+dk*k
        rows=[(FORE,.075,.030,False),(HIND,.075,.032,True)]
        for ol,ins,rad,isH in rows:
            pts=catmull(ol,8); acc=0
            for i in range(len(pts)):
                x0,z0=pts[i]; x1,z1=pts[(i+1)%len(pts)]; acc+=math.hypot(x1-x0,z1-z0)
                if acc>.17 and (x0>1.05 or (isH and z0<-.55)):
                    acc=0; nx,nz_=z1-z0,-(x1-x0); L=math.hypot(nx,nz_) or 1; cx,cz=.4,(.4 if not isH else -.4)
                    if (cx-x0)*nx+(cz-z0)*nz_<0: nx,nz_=-nx,-nz_
                    for q,rr in((ins,rad),(ins*2.0,rad*.62)):
                        d=np.hypot(X-x0-nx/L*q,Z-z0-nz_/L*q); k=((1-ss(rr*.8,rr*1.1,d))*(hind==isH))[...,None]; c=c*(1-k)+a*k
        if name in('Emerald','Empress','Emberwing','Lunar'):                                             # eyespots
            for cx,cz,rr,isH in((1.02,-.62,.19,True),(1.42,.92,.13,False)):
                d=np.hypot(X-cx,Z-cz); m=(hind==isH)
                for r,cc in((rr,dk),(rr*.76,a),(rr*.52,p*.7),(rr*.28,dk)):
                    k=((1-ss(r*.9,r,d))*m)[...,None]; c=c*(1-k)+cc*k
                d=np.hypot(X-cx+.03,Z-cz-.03); k=((1-ss(rr*.1,rr*.14,d))*m)[...,None]; c=c*(1-k)+k
        img=bpy.data.images.new(name,S,S,alpha=False); out=np.ones((S,S,4),np.float32); out[...,:3]=np.clip(c,0,1)
        img.colorspace_settings.name='sRGB'; img.pixels.foreach_set(out.ravel()); img.filepath_raw=os.path.join(outdir,'Wing_%s.png'%name); img.file_format='PNG'; img.save(); print('EXPORTED wing texture',name)

# ---------------- quadrupeds ----------------
def quad(name, fur, light, dark, kind):
    reset(); root=empty(name); lyn=kind=='lynx'
    k=1.08 if lyn else 1.
    def body_col(p,n,c):
        if n.y<-.35 and p.y<.95: c=mix(c,light,.75)
        if lyn and n.y>-.3:
            s=noise.noise(Vector((p.x*5.5,p.y*6,p.z*4.5))); 
            if s>.24: c=mix(c,dark,.6)
        else: c=mix(c,scale(fur,.72),max(0,n.y)*.35)
        return c
    organic('Body',[('b',(0,1.02,.42),(.34,.40,.48),fur),('b',(0,1.05,-.15),(.30,.33,.52),fur),('b',(0,1.04,-.62),(.31,.36,.36),fur),('l',(0,1.12,.66),(0,1.42,.96),.27,.21,fur),('b',(0,.98,.78),(.22,.30,.20),light),('b',(0,1.20,.92),(.17,.20,.14),light)],parent=root,voxel=.055,smooth=6,tris=1700,color=body_col)
    hp=(0,1.42,.92)
    def head_ex(g):
        for s in(-1,1):
            g.blob((s*.135,1.63,1.325),(.060,.066,.045),hexc('#f7b32b') if lyn else hexc('#e8a020'),sub=2); g.blob((s*.140,1.63,1.362),(.030,.050,.02),(.02,.02,.03),sub=1); g.blob((s*.128,1.655,1.378),(.013,.013,.01),(1,1,1),sub=1)
            g.leaf((s*.17,1.74,1.07),(s*.25,2.06,1.045),.17,(0,0,1),mix(light,(.8,.5,.45),.5),dark,segs=3,m=0,normal=(0,0,1))
            for w in range(3): g.tube([(s*.07,1.47,1.62-.1*lyn),(s*.34,1.47+.05*(w-1),1.60-.1*lyn)],[.005,.002],(.95,.95,.92),seg=3)
            if lyn:
                g.leaf((s*.245,2.02,1.01),(s*.29,2.36,.97),.06,(0,0,1),dark,dark,segs=2,m=0)
                for i in range(7): a=-.5+i*.17; g.leaf((s*.24,1.52,1.10),(s*(.40+.02*i),1.44-a*.28-.10,1.02),.11,(0,0,1),fur,light,segs=2,m=0)
        zz=1.60 if lyn else 1.80
        g.blob((0,1.50 if lyn else 1.475,zz),(.062,.045,.04),(.06,.04,.05),sub=2)
    sn=[('l',(0,1.52,1.28),(0,1.47,1.52),.17,.115,light)] if lyn else [('l',(0,1.52,1.26),(0,1.45,1.72),.165,.065,fur),('l',(0,1.45,1.30),(0,1.41,1.66),.12,.05,light)]
    organic('Head',[('b',(0,1.60,1.12),(.29,.265,.28),fur),*sn,*[('b',(s*.16,1.50,1.22),(.13,.11,.13),light) for s in(-1,1)],*[('l',(s*.165,1.74,1.03),(s*.245,2.08,1.00),.115,.025,dark if not lyn else fur) for s in(-1,1)]],pivot=hp,parent=root,voxel=.036,smooth=3,tris=1500,extras=head_ex)
    if lyn: organic('Tail',[('l',(0,1.18,-.86),(0,1.22,-1.18),.11,.10,fur),('b',(0,1.23,-1.24),(.10,.10,.10),dark)],pivot=(0,1.16,-.86),parent=root,voxel=.04,smooth=3,tris=260)
    else: organic('Tail',[('l',(0,1.12,-.86),(0,1.06,-1.20),.09,.19,fur),('l',(0,1.06,-1.20),(0,1.12,-1.62),.20,.19,fur),('l',(0,1.12,-1.62),(0,1.24,-2.02),.18,.03,light)],pivot=(0,1.12,-.86),parent=root,voxel=.045,smooth=5,tris=520)
    for s,sn_ in((-1,'L'),(1,'R')):
        w=1.25 if lyn else 1.
        def lc(p,n,c): return mix(dark if not lyn else light,c,(p.y-.22)/.32)
        organic('LegF'+sn_,[('l',(s*.20,.98,.50),(s*.21,.52,.46),.155,.085*w,fur),('l',(s*.21,.52,.46),(s*.21,.11,.50),.078*w,.058*w,fur),('b',(s*.21,.065,.56),(.078*w,.062,.115*w),fur)],pivot=(s*.20,.95,.50),parent=root,voxel=.036,smooth=3,tris=420,color=lc)
        organic('LegB'+sn_,[('l',(s*.19,1.0,-.64),(s*.22,.60,-.54),.205,.105,fur),('l',(s*.22,.60,-.54),(s*.22,.36,-.80),.095,.062*w,fur),('l',(s*.22,.36,-.80),(s*.22,.10,-.72),.062*w,.055*w,fur),('b',(s*.22,.065,-.65),(.080*w,.062,.12*w),fur)],pivot=(s*.19,.98,-.64),parent=root,voxel=.036,smooth=3,tris=480,color=lc)

def frog():
    reset(); root=empty('Frog'); g1,g2,be=hexc('#4f9d3a'),hexc('#2f6e2c'),hexc('#e6edb8')
    def fc(p,n,c):
        if n.y<-.15 or(p.y<.42 and abs(p.x)<.7): return mix(c,be,.8)
        return mix(c,g2,.75) if noise.noise(p*3.1)>.18 and n.y>0 else c
    def ex(g):
        for s in(-1,1):
            g.blob((s*.40,1.20,.55),(.155,.165,.135),hexc('#f6c21c'),sub=3); g.blob((s*.425,1.21,.655),(.095,.045,.045),(.02,.02,.02),sub=2); g.blob((s*.40,1.27,.67),(.024,.024,.02),(1,1,1),sub=1); g.blob((s*.09,.93,1.03),(.018,.016,.02),g2,sub=1)
        g.tube([(-.62,.70,.62),(-.40,.70,.92),(0,.73,1.045),(.40,.70,.92),(.62,.70,.62)],[.012,.016,.018,.016,.012],scale(g2,.55),seg=5)
    pr=[('b',(0,.62,-.05),(.82,.56,.92),g1),('b',(0,.80,.48),(.66,.40,.56),g1)]+[('b',(s*.40,1.12,.50),(.21,.21,.20),g1) for s in(-1,1)]
    for s in(-1,1): pr+=[('l',(s*.62,.52,-.45),(s*.98,.46,.12),.30,.21,g1),('l',(s*.98,.40,.12),(s*.86,.14,-.52),.17,.11,g1),('l',(s*.86,.09,-.5),(s*1.12,.06,.12),.09,.06,g1),('l',(s*.52,.52,.50),(s*.72,.26,.62),.155,.10,g1),('l',(s*.72,.26,.62),(s*.66,.07,.86),.09,.07,g1)]+[('l',(s*.66,.06,.84),(s*(.66+a),.045,1.05),.045,.04,g1) for a in(-.14,.02,.18)]+[('l',(s*1.10,.05,.10),(s*(1.12+a),.045,.36),.045,.04,g1) for a in(-.12,.04,.20)]
    organic('Body',pr,parent=root,voxel=.055,smooth=3,tris=3600,color=fc,extras=ex)
    organic('Throat',[('b',(0,.50,.72),(.40,.26,.30),be)],pivot=(0,.55,.62),parent=root,voxel=.06,smooth=1,tris=300)
    g=Geo(); g.tube([(0,0,0),(0,0,.5),(0,0,1)],[.10,.08,.12],hexc('#ff5d8f'),seg=10); g.blob((0,0,1),(.18,.14,.02),hexc('#ff3b76'),sub=2); t=g.build('Tongue',(0,0,0),root); t.location=U((0,.74,.95))

def raptor(name, back, wingc, light, owl):
    reset(); root=empty(name); beak=hexc('#f2b233'); dk=scale(wingc,.5)
    def bc(p,n,c):
        if n.y<.1: c=mix(c,light,.8); c=mix(c,back,.7) if math.sin(p.z*26+math.sin(p.x*22))>.55 and p.z<.55 else c
        return c
    def ex(g):
        for s in(-1,1):
            if owl: g.blob((s*.155,.19,1.06),(.105,.11,.05),hexc('#ffb21a'),sub=2,m=2); g.blob((s*.155,.19,1.10),(.055,.06,.03),(.01,.01,.02),sub=2); g.leaf((s*.17,.40,.86),(s*.32,.66,.78),.13,(0,0,1),back,dk,segs=2,m=0)
            else: g.blob((s*.155,.16,.98),(.05,.05,.05),hexc('#ffcf33'),sub=2); g.blob((s*.178,.165,.995),(.026,.030,.028),(.01,.01,.02),sub=1); g.leaf((s*.10,.235,.90),(s*.17,.21,1.10),.07,(0,1,0),dk,dk,segs=2,m=0)
            for a in(-.10,0,.10): g.tube([(s*.17,-.30,-.05),(s*.17+a,-.44,.08),(s*.17+a*1.6,-.55,.02)],[.035,.026,.008],beak,seg=6)
        z=1.10 if owl else 1.06
        g.tube([(0,.12,z-.04),(0,.10,z+.10),(0,-.01,z+.17),(0,-.10,z+.13)],[.075,.062,.034,.008],beak if not owl else hexc('#3b3440'),seg=8)
        for i in range(7):
            a=(i-3)*.13; g.leaf((a*.3,.02,-.75),(math.sin(a)*1.0,.0+.02*abs(i-3),-.75-math.cos(a)*.95),.24,(0,1,0),wingc,dk,segs=3,m=0,shape=lambda x:.55+.45*math.sin(x*2.4) if x<.98 else .45)
    head=[('b',(0,.16,.86),(.34,.34,.28),back),('b',(0,.15,1.0),(.27,.25,.12),light)] if owl else [('b',(0,.12,.84),(.22,.21,.25),back),('b',(0,.03,.90),(.16,.12,.17),light)]
    organic('Body',[('b',(0,-.02,.18),(.36 if owl else .32,.32,.58),back),('l',(0,-.02,-.2),(0,.02,-.92),.27,.09,back),*head,*[('l',(s*.17,-.18,.0),(s*.17,-.34,-.05),.12,.05,light) for s in(-1,1)]],parent=root,voxel=.045,smooth=3,tris=1900,color=bc,extras=ex)
    for s,n in((-1,'L'),(1,'R')):
        inner=Geo(); inner.tube([(s*.22,.10,.28),(s*.75,.15,.40),(s*1.25,.13,.34)],[.13,.09,.065],wingc,seg=8)
        for i in range(9):
            x=.26+i*.122; inner.leaf((s*x,.12,.36),(s*(x+.05),.06,-.52+.04*i*(1-i/12)),.25,(0,1,0),wingc,dk,segs=3,m=0,shape=lambda x:.6+.4*math.sin(x*2.6))
            inner.leaf((s*x,.155,.40),(s*(x+.03),.13,-.06),.22,(0,1,0),back,wingc,segs=2,m=0,shape=lambda x:.7+.3*math.sin(x*2.6))
        w=inner.build('Wing'+n,(s*.22,.10,.28),root); outer=Geo(); outer.tube([(s*1.25,.13,.34),(s*1.75,.12,.22)],[.065,.025],wingc,seg=7)
        for i in range(9):
            a=math.radians(8+i*(9.5)); L=1.02-.02*(i-5)**2*.5; bp=(s*(1.27+.055*i),.12,.32-.012*i)
            outer.leaf(bp,(s*(bp[0]*s+math.sin(a)*L),.09+.01*i,bp[2]-math.cos(a)*L),.19,(0,1,0),wingc,scale(dk,.8),segs=3,m=0,shape=lambda x:.65+.35*math.sin(x*2.5) if x<.97 else .35)
        outer.build('Tip'+n,(s*1.25,.13,.34),w)

def run(out,tex):
    butterfly(); export(out+'/Butterfly.fbx')
    quad('Fox',hexc('#e0601a'),hexc('#fdf3e3'),hexc('#2a1c1a'),'fox'); export(out+'/Fox.fbx')
    quad('Lynx',hexc('#c99a5b'),hexc('#f6ead2'),hexc('#3a2a20'),'lynx'); export(out+'/Lynx.fbx')
    quad('SnowLynx',hexc('#c8d2dc'),hexc('#ffffff'),hexc('#4b5566'),'lynx'); export(out+'/SnowLynx.fbx')
    frog(); export(out+'/Frog.fbx')
    raptor('Hawk',hexc('#6d4a30'),hexc('#8a6240'),hexc('#f0dfc0'),False); export(out+'/Hawk.fbx')
    raptor('Owl',hexc('#5a5470'),hexc('#77708f'),hexc('#d9d2e6'),True); export(out+'/Owl.fbx')
