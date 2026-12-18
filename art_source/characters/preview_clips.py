"""동작 검수: 강태오 모델에 동작을 넣고 핵심 프레임을 렌더해 한 장에 모은다."""
import math
import os
import sys

import bpy
from mathutils import Euler

sys.path.insert(0, "/home/claude/chargen")
import anim_clips as ac
import build_character as bc

OUT = "/home/claude/chargen/out/clips"
os.makedirs(OUT, exist_ok=True)
names = sys.argv[1].split(",") if len(sys.argv) > 1 else list(ac.CLIPS)


def setup_render():
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'MATERIAL'
    scene.render.resolution_x, scene.render.resolution_y = 260, 380
    cd = bpy.data.cameras.new("Cam")
    cd.type = 'ORTHO'
    cd.ortho_scale = 2.2
    cam = bpy.data.objects.new("Cam", cd)
    scene.collection.objects.link(cam)
    scene.camera = cam
    return scene, cam


for name in names:
    arm, mesh = bc.build_character("Kang")
    scene, cam = setup_render()
    ac.apply_clip(arm, name)
    loop, keys = ac.CLIPS[name]
    frames = [k[0] for k in keys]
    if loop:
        frames = frames[:-1]
    for f in frames:
        scene.frame_set(f)
        for view, loc, rot in (("side", (-5, 0, 0.85), (90, 0, -90)), ("front", (0, -5, 0.85), (90, 0, 0)),
                               ("persp", (-3.2, -3.2, 2.4), (65, 0, -45))):
            cam.location = loc
            cam.rotation_euler = Euler([math.radians(a) for a in rot])
            scene.render.filepath = f"{OUT}/{name}_{f:03d}_{view}.png"
            bpy.ops.render.render(write_still=True)
    print("PREVIEW", name, frames)
