"""
한국사 첩보 게임 — 동물 3D 모델 + 동작 생성기 (Blender 4.2 이상 / 5.x)

사람(build_character.py)과 달리 네 발 동물은 Unity Humanoid를 쓸 수 없으므로 Generic 뼈대로 만든다.
모델과 동작을 FBX 하나에 담는다(동작마다 테이크 하나). Unity에서는 Generic으로 가져온다.

지금 동물: GuardDog(경비견) — 적 유닛 문서의 360도 시야 적. 1909 하얼빈 총영사관 뒷마당, MVP 경비견.
  [대용·창작] 품종은 정하지 않은 중형 경비견. 황갈색 털에 등·주둥이·귀가 짙은 색, 붉은 갈색 목줄.

동작 (테이크 이름 = Unity 클립 이름)
  Dog_Idle  대기 (숨쉬기, 꼬리 천천히)      Dog_Walk  걷기 (네 박자, 제자리)
  Dog_Run   달리기 (대각선 두 발씩, 제자리) Dog_Bark  짖기 (경보)
  Dog_Sniff 냄새 맡기 (의심·수색)           Dog_Lie   엎드려 눕기 (기절·포박 상태 대용)

쓰는 법:  python build_animal.py GuardDog <FBX 경로> [<blend 경로>]
좌표: Blender Z 위, 동물은 -Y 방향을 본다(정면). 단위 m.
"""

import math
import sys

import bpy
from mathutils import Quaternion, Vector

import os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_character as bc   # 재질·스킨 메시·웨이트·도우미를 함께 쓴다

FPS = 30

ANIMALS = {
    "GuardDog": {
        "display": "경비견",
        "colors": {"coat": (0.62, 0.45, 0.27), "dark": (0.16, 0.12, 0.10), "nose": (0.05, 0.04, 0.04),
                   "paw": (0.70, 0.56, 0.38), "collar": (0.55, 0.16, 0.10)},
    },
}

# ─────────────────────────────────────────────────────────────
# 뼈대 (이름, 머리, 꼬리, 부모). 왼쪽 = +X
# ─────────────────────────────────────────────────────────────

def dog_bones():
    L = []
    def add(n, h, t, p):
        L.append((n, Vector(h), Vector(t), p))
    add("Hips", (0, 0.24, 0.56), (0, 0.08, 0.57), None)
    add("Spine", (0, 0.08, 0.57), (0, -0.10, 0.58), "Hips")
    add("Chest", (0, -0.10, 0.58), (0, -0.27, 0.60), "Spine")
    add("Neck", (0, -0.27, 0.60), (0, -0.38, 0.76), "Chest")
    add("Head", (0, -0.38, 0.76), (0, -0.62, 0.73), "Neck")
    add("Jaw", (0, -0.45, 0.715), (0, -0.61, 0.695), "Head")
    add("Tail1", (0, 0.27, 0.57), (0, 0.41, 0.53), "Hips")
    add("Tail2", (0, 0.41, 0.53), (0, 0.53, 0.43), "Tail1")
    for side, s in (("L", 1), ("R", -1)):
        add(f"Front{side}_Upper", (0.085 * s, -0.24, 0.52), (0.085 * s, -0.23, 0.30), "Chest")
        add(f"Front{side}_Lower", (0.085 * s, -0.23, 0.30), (0.085 * s, -0.24, 0.06), f"Front{side}_Upper")
        add(f"Front{side}_Paw", (0.085 * s, -0.24, 0.06), (0.085 * s, -0.31, 0.02), f"Front{side}_Lower")
        add(f"Back{side}_Thigh", (0.085 * s, 0.22, 0.52), (0.085 * s, 0.15, 0.31), "Hips")
        add(f"Back{side}_Shin", (0.085 * s, 0.15, 0.31), (0.085 * s, 0.25, 0.16), f"Back{side}_Thigh")
        add(f"Back{side}_Hock", (0.085 * s, 0.25, 0.16), (0.085 * s, 0.24, 0.05), f"Back{side}_Shin")
        add(f"Back{side}_Paw", (0.085 * s, 0.24, 0.05), (0.085 * s, 0.17, 0.02), f"Back{side}_Hock")
    return L


def build_armature(name):
    arm = bpy.data.armatures.new(name)
    ob = bc.link(bpy.data.objects.new(name, arm))
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm.edit_bones
    for n, h, t, p in dog_bones():
        b = eb.new(n)
        b.head, b.tail, b.roll = h, t, 0.0
        if p:
            b.parent = eb[p]
            b.use_connect = (b.head - eb[p].tail).length < 1e-4
    bpy.ops.object.mode_set(mode='OBJECT')
    return ob

# ─────────────────────────────────────────────────────────────
# 몸
# ─────────────────────────────────────────────────────────────

def build_body():
    V, E, R = [], [], []
    def v(co, r):
        V.append(co); R.append(r); return len(V) - 1
    def chain(*ids):
        for a, b in zip(ids, ids[1:]):
            E.append((a, b))
    tail_tip = v((0, 0.54, 0.42), 0.018)
    tail_mid = v((0, 0.41, 0.53), 0.03)
    rump = v((0, 0.22, 0.56), (0.115, 0.125))
    mid = v((0, 0.04, 0.56), (0.11, 0.125))
    chest = v((0, -0.20, 0.58), (0.125, 0.155))
    neck = v((0, -0.33, 0.69), 0.07)
    skull = v((0, -0.43, 0.78), (0.075, 0.085))
    muzzle = v((0, -0.54, 0.745), (0.045, 0.05))
    nose = v((0, -0.62, 0.735), (0.028, 0.03))
    chain(tail_tip, tail_mid, rump, mid, chest, neck, skull, muzzle, nose)
    for s in (1, -1):
        ear_b = v((0.045 * s, -0.42, 0.84), 0.022)
        ear_t = v((0.06 * s, -0.41, 0.92), 0.008)
        chain(skull, ear_b, ear_t)
        sh = v((0.085 * s, -0.23, 0.50), 0.05)
        el = v((0.085 * s, -0.23, 0.30), 0.04)
        wr = v((0.085 * s, -0.24, 0.07), 0.026)
        pf = v((0.085 * s, -0.30, 0.025), (0.03, 0.022))
        chain(chest, sh, el, wr, pf)
        hp = v((0.085 * s, 0.21, 0.50), 0.065)
        kn = v((0.085 * s, 0.15, 0.31), 0.045)
        hk = v((0.085 * s, 0.25, 0.16), 0.028)
        an = v((0.085 * s, 0.24, 0.06), 0.025)
        pb = v((0.085 * s, 0.18, 0.025), (0.03, 0.022))
        chain(rump, hp, kn, hk, an, pb)
    ob = bc.skin_object("Body", V, E, R, root=rump, subdiv=0)
    bc.shade_smooth(ob)
    return ob


def assign_materials(ob, mats):
    me = ob.data
    names = ["coat", "dark", "nose", "paw"]
    for n in names:
        me.materials.append(mats[n])
    for p in me.polygons:
        c = p.center
        if c.y < -0.60:
            part = "nose"
        elif c.z > 0.83 or c.y < -0.50:
            part = "dark"                       # 귀·주둥이
        elif c.z < 0.08:
            part = "paw"
        elif c.z > 0.61 and -0.25 < c.y < 0.30:
            part = "dark"                       # 등 (안장 무늬)
        else:
            part = "coat"
        p.material_index = names.index(part)


def build_collar(mats):
    bpy.ops.mesh.primitive_torus_add(major_radius=0.072, minor_radius=0.012, location=(0, -0.325, 0.68))
    c = bpy.context.active_object
    c.rotation_euler = (math.radians(-55), 0, 0)
    bpy.ops.object.transform_apply(rotation=True)
    c.data.materials.append(mats["collar"])
    bc.shade_smooth(c)
    return c


def build_animal(key):
    cfg = ANIMALS[key]
    bc.reset_scene()
    mats = {n: bc.make_material(f"{key}_{n}", rgb) for n, rgb in cfg["colors"].items()}
    body = build_body()
    assign_materials(body, mats)
    bc.subdivide(body, 1)
    collar = build_collar(mats)
    arm = build_armature(key + "_Armature")
    bc.auto_weights(body, arm, max_influences=2)
    bc.auto_weights(collar, arm, rigid="Neck")
    mesh = bc.join([body, collar], key + "_Mesh")
    bc.bind(mesh, arm)
    arm.name = key
    return arm, mesh

# ─────────────────────────────────────────────────────────────
# 동작 — 각도 (x, y, z)도, 쉬는 자세의 세계 축 기준 (build_character/anim_clips와 같은 방식)
#  x: 앞뒤 (아래로 뻗은 다리에 +x = 뒤로, -x = 앞으로 / 앞으로 뻗은 목·꼬리에 +x = 아래로)
#  z: 좌우 (꼬리 흔들기, 고개 돌리기)
#  "hips": 몸 이동 (dx, dy, dz) m
# ─────────────────────────────────────────────────────────────

LEGS = ("FrontL", "FrontR", "BackL", "BackR")


def leg_pose(leg, swing, lift):
    """swing: 다리 전체 앞뒤(도, +뒤), lift: 들어 올리며 굽히는 정도(도)"""
    if leg.startswith("Front"):
        return {f"{leg}_Upper": (swing - lift * 0.3, 0, 0), f"{leg}_Lower": (lift, 0, 0),
                f"{leg}_Paw": (-lift * 0.4 - swing * 0.5, 0, 0)}
    return {f"{leg}_Thigh": (swing - lift * 0.6, 0, 0), f"{leg}_Shin": (lift * 0.8, 0, 0),
            f"{leg}_Hock": (-lift * 0.5, 0, 0), f"{leg}_Paw": (-swing * 0.5, 0, 0)}


def gait(frame, period, phases, amp, lift_amp, stance=0.6):
    out = {}
    for leg, ph0 in phases.items():
        ph = (frame / period + ph0) % 1.0
        if ph < stance:                      # 발이 땅에 닿아 앞 → 뒤
            swing = -amp + 2 * amp * ph / stance
            lift = 0.0
        else:                                # 들어서 뒤 → 앞
            u = (ph - stance) / (1 - stance)
            swing = amp - 2 * amp * u
            lift = lift_amp * math.sin(math.pi * u)
        out.update(leg_pose(leg, swing, lift))
    return out


def clip_idle():
    keys = []
    for f in range(0, 61, 6):
        t = f / 60 * 2 * math.pi
        pose = {"Chest": (math.sin(t) * 1.5, 0, 0), "Neck": (0, 0, math.sin(t * 0.5) * 8),
                "Tail1": (15, 0, math.sin(t * 2) * 15), "Tail2": (0, 0, math.sin(t * 2) * 10),
                "hips": (0, 0, 0)}
        keys.append((f, pose))
    return keys


def clip_walk():
    ph = {"BackL": 0.0, "FrontL": 0.25, "BackR": 0.5, "FrontR": 0.75}
    keys = []
    for f in range(0, 33, 2):
        t = f / 32 * 2 * math.pi
        pose = gait(f, 32, ph, 20, 45)
        pose.update({"Neck": (math.sin(t * 2) * 3, 0, 0), "Tail1": (20, 0, math.sin(t) * 10),
                     "hips": (0, 0, abs(math.sin(t)) * 0.008)})
        keys.append((f, pose))
    return keys


def clip_run():
    ph = {"FrontL": 0.0, "BackR": 0.0, "FrontR": 0.5, "BackL": 0.5}
    keys = []
    for f in range(0, 17, 1):
        t = f / 16 * 2 * math.pi
        pose = gait(f, 16, ph, 32, 60, stance=0.5)
        pose.update({"Spine": (math.sin(t * 2) * 3, 0, 0), "Neck": (8, 0, 0), "Head": (-6, 0, 0),
                     "Tail1": (25, 0, 0), "hips": (0, 0, 0.02 * abs(math.sin(t)))})
        keys.append((f, pose))
    return keys


def clip_bark():
    keys = []
    # 0 다물기 → 4 크게 벌리며 고개 들기 → 8 다물기 (두 번 짖고 쉼)
    seq = [(0, 0, 0), (4, 1, 1), (8, 0, 0), (12, 1, 1), (16, 0, 0), (30, 0, 0)]
    for f, open_, up in seq:
        keys.append((f, {"Neck": (-12 * up, 0, 0), "Head": (-8 * up, 0, 0), "Jaw": (35 * open_, 0, 0),
                         "Chest": (-4 * up, 0, 0), "Tail1": (40, 0, 0),
                         **leg_pose("FrontL", -6, 0), **leg_pose("FrontR", -6, 0),
                         "hips": (0, 0.01 * up, -0.01)}))
    return keys


def clip_sniff():
    keys = []
    for f in range(0, 49, 6):
        t = f / 48 * 2 * math.pi
        keys.append((f, {"Neck": (55, 0, math.sin(t) * 18), "Head": (20, 0, 0), "Chest": (6, 0, 0),
                         "Tail1": (0, 0, math.sin(t * 2) * 6),
                         **leg_pose("FrontL", -10, 0), **leg_pose("FrontR", -10, 0),
                         "hips": (0, 0, -0.01)}))
    return keys


def clip_lie():
    # 엎드려 앞발을 앞으로 뻗고 뒷다리를 접은 자세. 몸이 내려간다.
    base = {"FrontL_Upper": (-80, 0, 0), "FrontL_Lower": (-5, 0, 0), "FrontL_Paw": (0, 0, 0),
            "FrontR_Upper": (-80, 0, 0), "FrontR_Lower": (-5, 0, 0), "FrontR_Paw": (0, 0, 0),
            "BackL_Thigh": (-75, 0, 0), "BackL_Shin": (150, 0, 0), "BackL_Hock": (-70, 0, 0), "BackL_Paw": (0, 0, 0),
            "BackR_Thigh": (-75, 0, 0), "BackR_Shin": (150, 0, 0), "BackR_Hock": (-70, 0, 0), "BackR_Paw": (0, 0, 0),
            "Neck": (35, 0, 0), "Head": (15, 0, 0), "Tail1": (-10, 0, 25), "Tail2": (0, 0, 30),
            "hips": (0, 0, -0.38)}
    keys = []
    for f, br in ((0, 0), (30, 1), (60, 0)):
        p = dict(base)
        p["Chest"] = (-1.5 * br, 0, 0)
        keys.append((f, p))
    return keys


CLIPS = {"Dog_Idle": clip_idle, "Dog_Walk": clip_walk, "Dog_Run": clip_run,
         "Dog_Bark": clip_bark, "Dog_Sniff": clip_sniff, "Dog_Lie": clip_lie}


def world_rot(arm, bone_name, xyz):
    m = arm.data.bones[bone_name].matrix_local.to_3x3().inverted()
    q = Quaternion()
    for axis, ang in (((1, 0, 0), xyz[0]), ((0, 1, 0), xyz[1]), ((0, 0, 1), xyz[2])):
        if ang:
            q = Quaternion(m @ Vector(axis), math.radians(ang)) @ q
    return q


def apply_clip(arm, name):
    keys = CLIPS[name]()
    if arm.animation_data is None:
        arm.animation_data_create()
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    arm.animation_data.action = act
    hips_m = arm.data.bones["Hips"].matrix_local.to_3x3().inverted()
    names = [b.name for b in arm.data.bones]
    prev = {}
    for frame, pose in keys:
        for bname in names:
            pb = arm.pose.bones[bname]
            pb.rotation_mode = 'QUATERNION'
            q = world_rot(arm, bname, pose.get(bname, (0, 0, 0)))
            if bname in prev:
                q.make_compatible(prev[bname])
            prev[bname] = q
            pb.rotation_quaternion = q
            pb.keyframe_insert("rotation_quaternion", frame=frame)
            pb.location = hips_m @ Vector(pose.get("hips", (0, 0, 0))) if bname == "Hips" else Vector((0, 0, 0))
            pb.keyframe_insert("location", frame=frame)
    return act


def export_fbx(arm, mesh, path):
    for n in CLIPS:
        apply_clip(arm, n)
    arm.animation_data.action = None
    for pb in arm.pose.bones:
        pb.rotation_quaternion = Quaternion()
        pb.location = (0, 0, 0)
    bpy.context.scene.render.fps = FPS
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'ARMATURE', 'MESH'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', use_armature_deform_only=True, add_leaf_bones=False,
        primary_bone_axis='Y', secondary_bone_axis='X', mesh_smooth_type='FACE',
        bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True,
        bake_anim_step=1.0, bake_anim_simplify_factor=0.0,
    )


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    key = args[0] if args else "GuardDog"
    arm, mesh = build_animal(key)
    if len(args) > 1:
        export_fbx(arm, mesh, args[1])
    if len(args) > 2:
        bpy.ops.wm.save_as_mainfile(filepath=args[2])
