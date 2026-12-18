"""Kevin Iglesias 동작을 강태오 뼈대에 옮겨 보는 시험 (Unity Humanoid 리타겟팅 흉내)."""
import math
import sys

import bpy
from mathutils import Euler, Matrix, Quaternion, Vector

sys.path.insert(0, "/home/claude/chargen")
import build_character as bc

KEVIN = "/mnt/user-data/uploads/history_game/Assets/Kevin Iglesias/Human Animations/Animations/Male"
CLIPS = {"run": KEVIN + "/Movement/Run/HumanM@Run01_Forward.fbx", "idle": KEVIN + "/Idles/HumanM@Idle01.fbx"}
OUT = "/home/claude/chargen/out"

MAP = {
    "Hips": "B-hips", "Spine": "B-spine", "Chest": "B-chest", "Neck": "B-neck", "Head": "B-head",
    "LeftShoulder": "B-shoulder.L", "LeftUpperArm": "B-upperArm.L", "LeftLowerArm": "B-forearm.L", "LeftHand": "B-hand.L",
    "RightShoulder": "B-shoulder.R", "RightUpperArm": "B-upperArm.R", "RightLowerArm": "B-forearm.R", "RightHand": "B-hand.R",
    "LeftUpperLeg": "B-thigh.L", "LeftLowerLeg": "B-shin.L", "LeftFoot": "B-foot.L", "LeftToes": "B-toe.L",
    "RightUpperLeg": "B-thigh.R", "RightLowerLeg": "B-shin.R", "RightFoot": "B-foot.R", "RightToes": "B-toe.R",
}


arm, mesh = bc.build_character("Kang")
our_rest = {b.name: b.matrix_local.copy() for b in arm.data.bones}

bpy.ops.import_scene.fbx(filepath=CLIPS[sys.argv[1] if len(sys.argv) > 1 else "run"])
karm = [o for o in bpy.data.objects if o.type == 'ARMATURE' and o != arm][0]
karm.hide_render = True
for o in bpy.data.objects:
    if o.parent == karm:
        o.hide_render = True
bpy.context.view_layer.update()
act = karm.animation_data.action

# Kevin 뼈대의 위·앞·왼쪽을 쉬는 자세에서 직접 재서, 우리 축(위 +Z, 앞 -Y, 왼쪽 +X)으로 바꾸는 행렬
def kpos(name, tail=False):
    b = karm.data.bones[name]
    return (b.tail_local if tail else b.head_local).copy()   # 뼈대 자체 공간 (오브젝트 회전·크기와 무관)
up_k = (kpos("B-neck") - kpos("B-hips")).normalized()
fwd_k = kpos("B-toe.L", True) - kpos("B-foot.L")
fwd_k = (fwd_k - up_k * fwd_k.dot(up_k)).normalized()
left_k = up_k.cross(fwd_k).normalized()
K = Matrix((left_k, fwd_k, up_k)).transposed()          # 열: 왼쪽, 앞, 위
O = Matrix(((1, 0, 0), (0, -1, 0), (0, 0, 1))).transposed()
C3 = O @ K.transposed()
C = C3.to_4x4()
print("AXES", [round(x, 2) for x in up_k], [round(x, 2) for x in fwd_k], [round(x, 2) for x in left_k])
f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])


def kw(mat):
    return C @ mat


def kwp(kpb):
    """포즈 행렬을 B-root 기준으로 바꿔 쉬는 자세와 같은 공간에 놓는다 (루트의 단위 보정 배율 제거)."""
    root_pb = karm.pose.bones["B-root"]
    root_rest = karm.data.bones["B-root"].matrix_local
    return C @ root_rest @ root_pb.matrix.inverted() @ kpb.matrix


def rot_of(m):
    return m.to_3x3().normalized().to_quaternion()


k_rest = {b.name: kw(b.matrix_local) for b in karm.data.bones}
k_hip_h = k_rest["B-hips"].translation.z
our_hip_h = our_rest["Hips"].translation.z

# 뼈 방향 차이(쉬는 자세가 조금 다를 때 맞춤)
align = {}
for ours, theirs in MAP.items():
    ob = arm.data.bones[ours]
    kb = karm.data.bones[theirs]
    od = (ob.tail_local - ob.head_local)
    kd = C3 @ (kb.tail_local - kb.head_local)
    align[ours] = od.normalized().rotation_difference(kd.normalized()) if kd.length > 1e-4 else Quaternion()

order = [b.name for b in arm.data.bones]  # 부모 먼저 (만든 순서)


def apply_frame(f):
    bpy.context.scene.frame_set(f)
    posed = {}
    for name in order:
        bone = arm.data.bones[name]
        pb = arm.pose.bones[name]
        rest = our_rest[name]
        if name in MAP:
            kpb = karm.pose.bones[MAP[name]]
            k_now = rot_of(kwp(kpb))
            k_r = rot_of(k_rest[MAP[name]])
            target = k_now @ k_r.inverted() @ align[name] @ rot_of(rest)
        else:
            parent = bone.parent.name
            rel = our_rest[parent].inverted() @ rest
            target = rot_of(posed[parent] @ rel)
        if bone.parent is None:
            # 엉덩이는 쉬는 자세에서 움직인 만큼만, 키 비율로 줄여서
            d = kwp(kpb).translation - k_rest[MAP[name]].translation
            t = rest.translation + d * (our_hip_h / k_hip_h)
        else:
            parent = bone.parent.name
            t = (posed[parent] @ our_rest[parent].inverted() @ rest).translation
        m = Matrix.LocRotScale(t, target, None)
        pb.matrix = m
        bpy.context.view_layer.update()
        posed[name] = m


# 렌더 준비
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 16
scene.render.resolution_x, scene.render.resolution_y = 360, 520
world = bpy.data.worlds.new("W"); scene.world = world
try:
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.92, 0.92, 0.92, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.6
except Exception:
    pass
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN')); sun.data.energy = 3
sun.rotation_euler = Euler((math.radians(50), 0, math.radians(-30))); scene.collection.objects.link(sun)
cd = bpy.data.cameras.new("Cam"); cd.type = 'ORTHO'; cd.ortho_scale = 2.1
cam = bpy.data.objects.new("Cam", cd); scene.collection.objects.link(cam); scene.camera = cam

clip = sys.argv[1] if len(sys.argv) > 1 else "run"
frames = [f0 + round(i * (f1 - f0) / 4) for i in range(4)]
for i, f in enumerate(frames):
    apply_frame(f)
    hips = arm.pose.bones["Hips"].head
    for view, loc, rot in (("side", (-5, hips.y, 0.9), (90, 0, -90)), ("front", (hips.x, -5, 0.9), (90, 0, 0))):
        cam.location = loc
        cam.rotation_euler = Euler([math.radians(a) for a in rot])
        scene.render.filepath = f"{OUT}/rt_{clip}_{view}_{i}.png"
        bpy.ops.render.render(write_still=True)
print("RT_DONE", frames)
