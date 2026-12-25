"""Turns the game's FBX models into ready-to-open .blend files with colours set up.
blender -b --factory-startup -P make_blends.py -- <all | part/parts | Name,Name>   e.g. 0/3"""
import bpy, sys, os, math
from mathutils import Vector
H=os.path.dirname(os.path.abspath(__file__)); A=os.path.join(H,'..','WingsOfTheWild','Assets','Wild'); M=os.path.normpath(os.path.join(A,'Models')); T=os.path.normpath(os.path.join(A,'Textures')); OUT=os.path.join(H,'Blend'); os.makedirs(OUT,exist_ok=True)
names=sorted(f[:-4] for f in os.listdir(M) if f.endswith('.fbx'))
def fresh():
    bpy.ops.wm.read_factory_settings(use_empty=False)
    for o in list(bpy.data.objects):
        if o.type!='LIGHT': bpy.data.objects.remove(o)
        else: o.data.type='SUN'; o.data.energy=3
    for s in bpy.data.screens:
        for a in s.areas:
            for sp in a.spaces:
                if sp.type=='VIEW_3D': sp.shading.type='MATERIAL'; sp.clip_end=2000
def material(kind):
    m=bpy.data.materials.get('Game_'+kind)
    if m: return m
    m=bpy.data.materials.new('Game_'+kind); m.use_nodes=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value=.8
    if kind=='Wing':
        t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(os.path.join(T,'Wing_Monarch.png')); t.image.pack(); nt.links.new(t.outputs[0],b.inputs['Base Color'])
    else:
        c=nt.nodes.new('ShaderNodeVertexColor'); g=nt.nodes.new('ShaderNodeGamma'); g.inputs[1].default_value=2.2; nt.links.new(c.outputs[0],g.inputs[0]); nt.links.new(g.outputs[0],b.inputs['Base Color'])
        if kind=='Glow': nt.links.new(g.outputs[0],b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value=1
    return m
def load(n):
    old=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(M,n+'.fbx')); new=[o for o in bpy.data.objects if o not in old]
    for o in new:
        if o.type=='MESH':
            for s in o.material_slots: s.material=material(s.material.name.split('.')[0])
            if '_LOD1' in o.name or (n=='Butterfly' and o.name.startswith('Tail')): o.hide_set(True); o.hide_render=True
    return new
def save(n): bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,n+'.blend')); print('SAVED',n)
a=sys.argv[-1]
if a=='all':
    fresh(); x=0
    for n in names:
        new=load(n); bpy.context.view_layer.update(); P=[o.matrix_world@Vector(c) for o in new if o.type=='MESH' and not o.hide_render for c in o.bound_box]; lo=min(p.x for p in P); hi=max(p.x for p in P)
        for o in new:
            if o.parent is None: o.location.x+=x-lo
        x+=hi-lo+1.5
    save('_AllModels')
elif '/' not in a:
    for n in a.split(','): fresh(); load(n); save(n)
else:
    i,k=map(int,a.split('/'))
    for n in names[i::k]: fresh(); load(n); save(n)
