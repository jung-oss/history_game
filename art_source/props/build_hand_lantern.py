"""
손등불 소품 Prop_HandLantern (③, 2026-12-21) — 철교 등불 보초(Enemy_BridgeLantern)가 왼손에 든다.
1920년 무렵 철도·경찰이 쓰던 네모난 석유 손등불을 단순하게 [창작]. 기준점은 손잡이 위 끝 → 손 아래로 매달린다.
색: 테두리 짙은 쇠색, 유리 안은 등불 주황(색 예약표에서 등불·굴뚝에만 쓰는 색).
실행: python build_hand_lantern.py <출력 폴더>
"""
import os
import sys

import bpy


def material(name, rgb, emit=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*rgb, 1.0)
    b.inputs["Roughness"].default_value = 0.6
    if emit > 0:
        b.inputs["Emission Color"].default_value = (*rgb, 1.0)
        b.inputs["Emission Strength"].default_value = emit
    m.diffuse_color = (*rgb, 1.0)
    return m


def box(size, loc, mat):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    o = bpy.context.active_object
    o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    o.data.materials.append(mat)
    return o


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    iron = material("Lantern_Iron", (0.12, 0.12, 0.13))
    glow = material("Lantern_Glow", (1.0, 0.62, 0.25), emit=3.0)
    parts = []
    # 높이 0.26m: 손잡이 끝(0) → 아래로
    parts.append(box((0.11, 0.11, 0.02), (0, 0, -0.245), iron))      # 바닥
    parts.append(box((0.085, 0.085, 0.12), (0, 0, -0.17), glow))      # 유리(불빛)
    for sx in (1, -1):
        for sy in (1, -1):
            parts.append(box((0.012, 0.012, 0.13), (0.048 * sx, 0.048 * sy, -0.17), iron))  # 네 기둥
    bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=0.08, radius2=0.02, depth=0.05, location=(0, 0, -0.085))
    cap = bpy.context.active_object
    cap.rotation_euler[2] = 0.785398
    bpy.ops.object.transform_apply(rotation=True)
    cap.data.materials.append(iron)
    parts.append(cap)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.035, minor_radius=0.005, location=(0, 0, -0.03),
                                     rotation=(1.5708, 0, 0))
    handle = bpy.context.active_object
    handle.data.materials.append(iron)
    parts.append(handle)
    bpy.ops.object.select_all(action='DESELECT')
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    ob = bpy.context.active_object
    ob.name = "Prop_HandLantern"
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')   # 커서(0,0,0) = 손잡이 위 끝
    return ob


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    out = args[0] if args else os.path.dirname(os.path.abspath(__file__))
    os.makedirs(out, exist_ok=True)
    ob = build()
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, "Prop_HandLantern.fbx"), use_selection=True,
                             object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, "Prop_HandLantern.blend"))
    print("EXPORTED Prop_HandLantern")
