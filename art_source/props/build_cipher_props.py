"""
암호 맞추기 손 소품 두 개를 만든다 (③, 2026-12-18).
  Prop_CipherGrid   : 구멍 뚫린 격자판 (두꺼운 종이, 18×24cm, 6×8칸 중 몇 칸이 뚫림)
  Prop_CipherLetter : 반으로 접힌 암호문 편지 (15×20cm, 줄글 자국)
색은 흰·회색·흙색만 쓴다 (정보 색 예약 원칙). 손에 쥐면 종이 면이 손바닥 앞(-Y)을 본다.
실행: python build_cipher_props.py <출력 폴더>   (bpy 모듈 또는 blender -b -P ... -- <출력 폴더>)
"""
import os
import sys

import bpy
import bmesh

HOLES = {(1, 1), (4, 1), (2, 3), (4, 3), (1, 5), (3, 5), (2, 6), (4, 6)}   # 뚫린 칸 (열, 행)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def material(name, rgb, rough=0.9):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    m.diffuse_color = (*rgb, 1.0)
    return m


def grid_card():
    """세운 종이(XZ 평면, 두께 Y). 구멍 칸은 면을 만들지 않는다."""
    cols, rows, w, h, t = 6, 8, 0.18, 0.24, 0.003
    cw, ch = w / cols, h / rows
    bm = bmesh.new()
    for c in range(cols):
        for r in range(rows):
            if (c, r) in HOLES:
                continue
            x0, z0 = -w / 2 + c * cw, -h / 2 + r * ch
            for y in (-t / 2, t / 2):
                vs = [bm.verts.new((x0, y, z0)), bm.verts.new((x0 + cw, y, z0)),
                      bm.verts.new((x0 + cw, y, z0 + ch)), bm.verts.new((x0, y, z0 + ch))]
                bm.faces.new(vs if y < 0 else list(reversed(vs)))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    me = bpy.data.meshes.new("Prop_CipherGrid")
    bm.to_mesh(me)
    ob = bpy.data.objects.new("Prop_CipherGrid", me)
    bpy.context.scene.collection.objects.link(ob)
    ob.data.materials.append(material("Paper_Card", (0.80, 0.76, 0.66)))
    return ob


def folded_letter():
    """반쯤 펼친 편지: 두 장이 접힌 선(가운데 가로)에서 20도 꺾인다. 줄글 자국은 얇은 회색 띠."""
    w, h = 0.15, 0.20
    bm = bmesh.new()
    import math
    a = math.radians(20)
    # 아래 반 (세움), 위 반 (뒤로 꺾임)
    lower = [(-w / 2, 0, -h / 2), (w / 2, 0, -h / 2), (w / 2, 0, 0), (-w / 2, 0, 0)]
    top = [(-w / 2, 0, 0), (w / 2, 0, 0),
           (w / 2, math.sin(a) * h / 2, math.cos(a) * h / 2), (-w / 2, math.sin(a) * h / 2, math.cos(a) * h / 2)]
    for quad in (lower, top):
        f = bm.faces.new([bm.verts.new(v) for v in quad])
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.0015)
    me = bpy.data.meshes.new("Prop_CipherLetter")
    bm.to_mesh(me)
    paper = bpy.data.objects.new("Prop_CipherLetter", me)
    bpy.context.scene.collection.objects.link(paper)
    paper.data.materials.append(material("Paper_Letter", (0.88, 0.86, 0.80)))
    # 줄글 자국 (아래 반 앞면, 5줄)
    ink = material("Ink_Gray", (0.30, 0.29, 0.28))
    lines = bmesh.new()
    for i in range(5):
        z = -h / 2 + 0.02 + i * 0.016
        x1 = w / 2 - 0.02 - (0.03 if i == 4 else 0)
        vs = [lines.verts.new(v) for v in ((-w / 2 + 0.02, -0.0012, z), (x1, -0.0012, z),
                                            (x1, -0.0012, z + 0.005), (-w / 2 + 0.02, -0.0012, z + 0.005))]
        lines.faces.new(vs)
    me2 = bpy.data.meshes.new("Ink")
    lines.to_mesh(me2)
    ob2 = bpy.data.objects.new("Ink", me2)
    bpy.context.scene.collection.objects.link(ob2)
    ob2.data.materials.append(ink)
    bpy.ops.object.select_all(action='DESELECT')
    paper.select_set(True)
    ob2.select_set(True)
    bpy.context.view_layer.objects.active = paper
    bpy.ops.object.join()
    return paper


def export(ob, path):
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'},
                             apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    out = args[0] if args else os.path.dirname(os.path.abspath(__file__))
    os.makedirs(out, exist_ok=True)
    for name, fn in (("Prop_CipherGrid", grid_card), ("Prop_CipherLetter", folded_letter)):
        reset()
        ob = fn()
        export(ob, os.path.join(out, f"{name}.fbx"))
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, f"{name}.blend"))
        print("EXPORTED", name)
