"""blender -b --factory-startup -P build.py -- <critters|wings|trees|trees2|small|misc|boss>"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode=True
import wildlib, critters, flora, boss
A=os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','WingsOfTheWild','Assets','Wild')); M=os.path.join(A,'Models'); T=os.path.join(A,'Textures')
os.makedirs(M,exist_ok=True); os.makedirs(T,exist_ok=True)
for g in sys.argv[sys.argv.index('--')+1:]:
    if g=='critters': critters.run(M,T)
    elif g=='wings': critters.wing_textures(T)
    elif g=='boss': boss.run(M)
    else: getattr(flora,g)(M)
