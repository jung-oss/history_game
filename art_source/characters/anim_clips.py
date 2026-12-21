"""
한국사 첩보 게임 — 능력·상태 애니메이션 (공통 Humanoid 뼈대용)

build_character.py와 같은 뼈대에 키프레임을 넣어 동작 하나당 FBX 하나로 내보낸다.
Unity에서는 Humanoid로 가져오므로, 나중에 Tripo 등으로 바꾼 모델에도 그대로 쓰인다.

각도 표기: (x, y, z) 도, "쉬는 자세(T자)의 세계 축" 기준 회전
  x: 앞뒤로 숙이기  (위로 선 뼈에 +x = 앞으로 숙임 / 아래로 뻗은 다리에 -x = 앞으로 들기)
  y: 팔 올리고 내리기 (왼팔 +y = 내림, 오른팔 -y = 내림)
  z: 몸 비틀기·팔 앞뒤 (왼팔 -z = 앞으로, 오른팔 +z = 앞으로)
"hips": 엉덩이 이동 (dx, dy, dz) m  — dy +는 뒤로, dz -는 아래로

쓰는 법:  python anim_clips.py <출력 폴더>   (또는 blender --background --python anim_clips.py -- <출력 폴더>)
"""

import math
import os
import sys

import bpy
from mathutils import Quaternion, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_character as bc

FPS = 30

def aim(*d):
    """뼈가 가리킬 세계 방향 (쉬는 자세 축 기준 x 왼쪽+, y 뒤+, z 위+). 부모 자세에 맞춰 자동으로 회전을 구한다."""
    return ("aim", Vector(d).normalized())


ARMS_DOWN = {"LeftUpperArm": (0, 72, 0), "RightUpperArm": (0, -72, 0),
             "LeftLowerArm": (0, 0, -8), "RightLowerArm": (0, 0, 8)}


def legs(lt, ls, rt, rs, lspread=0, rspread=0):
    """허벅지·정강이 앞뒤 각도로 다리 자세. 발은 바닥과 평행하게 맞춘다."""
    return {
        "LeftUpperLeg": (lt, -lspread, 0), "LeftLowerLeg": (ls, 0, 0), "LeftFoot": (-(lt + ls), 0, 0),
        "RightUpperLeg": (rt, rspread, 0), "RightLowerLeg": (rs, 0, 0), "RightFoot": (-(rt + rs), 0, 0),
    }


def yaw_aim(d, deg):
    """aim(...) 방향을 세계 z축으로 deg도 돌린다 (엉덩이를 z로 돌린 자세에 팔다리 방향을 맞출 때)."""
    _, v = d
    r = math.radians(deg)
    return ("aim", Vector((v.x * math.cos(r) - v.y * math.sin(r), v.x * math.sin(r) + v.y * math.cos(r), v.z)))


def P(*dicts, hips=(0, 0, 0)):
    out = {}
    for d in dicts:
        out.update(d)
    out["hips"] = hips
    return out


# ─────────────────────────────────────────────────────────────
# 동작 정의: 이름 → (반복 여부, [(프레임, 자세)])
# ─────────────────────────────────────────────────────────────

# 포복: 엉덩이(뿌리 뼈)를 앞으로 90도 → 몸 전체가 엎드린다. 몸통은 엉덩이 기준으로 조금 젖혀 가슴을 든다.
#  Hips 아래 뼈의 각도는 부모를 따라가므로 Spine (-x)이 "고개 쪽으로 젖힘"이 된다.
#  팔다리는 aim(세계 방향)으로 바닥 위 위치를 정한다. 세계: x 왼쪽+, y 뒤+, z 위+.
PRONE_HIPS = (0, 0, -0.80)
PRONE_TORSO = {"Hips": (90, 0, 0), "Spine": (-12, 0, 0), "Chest": (-8, 0, 0), "Neck": (-15, 0, 0), "Head": (-25, 0, 0),
               "LeftUpperArm": aim(0.30, -0.30, -0.90), "LeftLowerArm": aim(-0.25, -0.97, 0.0),
               "RightUpperArm": aim(-0.30, -0.30, -0.90), "RightLowerArm": aim(0.25, -0.97, 0.0)}
PRONE_TORSO_MOVE = dict(PRONE_TORSO, Spine=(-8, 0, 0), Chest=(-5, 0, 0))
PRONE_LEGS_FLAT = {"LeftUpperLeg": aim(0.08, 1, -0.02), "LeftLowerLeg": aim(0.06, 1, 0.0), "LeftFoot": aim(0, 0.6, -0.8),
                   "RightUpperLeg": aim(-0.08, 1, -0.02), "RightLowerLeg": aim(-0.06, 1, 0.0), "RightFoot": aim(0, 0.6, -0.8)}


def crawl_arms(left_forward):
    """left_forward: True 왼팔꿈치가 앞, False 오른팔꿈치가 앞, None 가운데."""
    fwd = ((0.25, -0.75, -0.62), (-0.15, -0.99, 0.0))      # 팔꿈치를 멀리 앞으로
    back = ((0.30, 0.15, -0.94), (-0.20, -0.98, 0.0))       # 팔꿈치가 어깨 밑, 손은 가슴 앞
    mid = ((0.30, -0.30, -0.90), (-0.25, -0.97, 0.0))
    L = fwd if left_forward is True else back if left_forward is False else mid
    R = back if left_forward is True else fwd if left_forward is False else mid
    m = lambda v: (-v[0], v[1], v[2])
    return {"LeftUpperArm": aim(*L[0]), "LeftLowerArm": aim(*L[1]),
            "RightUpperArm": aim(*m(R[0])), "RightLowerArm": aim(*m(R[1]))}


def crawl_legs(left_up):
    """left_up: True 왼무릎을 옆으로 당김, False 오른무릎, None 둘 다 반쯤."""
    up = ((0.62, 0.78, -0.03), (-0.35, 0.94, 0.0))          # 허벅지 옆으로, 정강이는 뒤로
    flat = ((0.08, 1, -0.02), (0.06, 1, 0.0))
    half = ((0.35, 0.94, -0.03), (-0.12, 0.99, 0.0))
    L = up if left_up is True else flat if left_up is False else half
    R = flat if left_up is True else up if left_up is False else half
    m = lambda v: (-v[0], v[1], v[2])
    return {"LeftUpperLeg": aim(*L[0]), "LeftLowerLeg": aim(*L[1]), "LeftFoot": aim(0, 0.6, -0.8),
            "RightUpperLeg": aim(*m(R[0])), "RightLowerLeg": aim(*m(R[1])), "RightFoot": aim(0, 0.6, -0.8)}


KNEEL_LEGS = {"LeftUpperLeg": (-80, -6, 0), "LeftLowerLeg": (80, 0, 0), "LeftFoot": (0, 0, 0),
              "RightUpperLeg": (-10, 6, 0), "RightLowerLeg": (100, 0, 0), "RightFoot": (40, 0, 0)}
KNEEL_HIPS = (0, 0.12, -0.41)

FIREMAN_UPPER = {"Spine": (14, 0, 0), "Chest": (5, 0, 0), "Neck": (-8, 0, 0), "Head": (-6, 0, 0),
                 "RightShoulder": (0, 0, 0), "LeftShoulder": (0, 0, 0),
                 "RightUpperArm": aim(-0.35, -0.45, -0.82), "RightLowerArm": aim(0.75, 0.10, 0.65),
                 "LeftUpperArm": aim(0.30, -0.35, -0.89), "LeftLowerArm": aim(0.10, -0.75, -0.65)}

BEHIND_BACK = {"LeftUpperArm": aim(0.30, 0.42, -0.86), "RightUpperArm": aim(-0.30, 0.42, -0.86),
               "LeftLowerArm": aim(-0.95, 0.28, 0.12), "RightLowerArm": aim(0.95, 0.28, 0.12),
               "LeftShoulder": (0, 0, 8), "RightShoulder": (0, 0, -8)}

TIED_SIDE = {"Hips": (0, 0, 90), "Spine": (10, 0, 0), "Head": (18, 0, 0),
             "LeftShoulder": (0, 0, 8), "RightShoulder": (0, 0, -8),
             **{k: yaw_aim(BEHIND_BACK[k], 90) for k in ("LeftUpperArm", "RightUpperArm", "LeftLowerArm", "RightLowerArm")}}

# 적 업힘: 적 오브젝트는 Z축 90도로 돌아(머리가 업는 사람 왼쪽) 자기 왼쪽 옆구리가 세계 아래를 본다.
#  엉덩이를 z로 90도 돌려 배가 아래(업는 사람 어깨)를 보게 한 뒤, 몸을 엉덩이에서 접어 상체·다리를 양쪽으로 늘어뜨린다.
#  손목은 묶인 채 아래로 늘어진다. 세계 아래 = 이 자세의 +x.
CARRIED_FOLD = {"Hips": (0, 0, 90), "Spine": (55, 0, 0), "Chest": (25, 0, 0), "Neck": (15, 0, 0), "Head": (20, 0, 0),
                "LeftUpperArm": aim(0.92, 0.10, -0.35), "LeftLowerArm": aim(0.95, -0.25, 0.15),
                "RightUpperArm": aim(0.92, -0.10, -0.35), "RightLowerArm": aim(0.95, 0.25, 0.15)}

CLIPS = {
    # 포복 대기 (반복) — 엎드려 팔꿈치로 상체를 받치고 고개를 든다.
    #  Crouch 파라미터 그대로 씀(이름은 Crouch_*로 둠). 엉덩이를 앞으로 90도 눕히고 높이를 바닥까지 내린다.
    "Crouch_Idle": (True, [
        (0, P(PRONE_TORSO, PRONE_LEGS_FLAT, hips=PRONE_HIPS)),
        (30, P(PRONE_TORSO, {"Chest": (-6, 0, 0)}, PRONE_LEGS_FLAT, hips=(0, 0, PRONE_HIPS[2] + 0.01))),
        (60, P(PRONE_TORSO, PRONE_LEGS_FLAT, hips=PRONE_HIPS)),
    ]),

    # 포복 이동 (반복, 제자리) — 왼팔꿈치 앞 + 오른무릎 당김 ↔ 오른팔꿈치 앞 + 왼무릎 당김
    "Crouch_Walk": (True, [
        (0, P(PRONE_TORSO_MOVE, crawl_arms(True), crawl_legs(False), {"Spine": (-8, 0, 6)}, hips=PRONE_HIPS)),
        (8, P(PRONE_TORSO_MOVE, crawl_arms(None), crawl_legs(None), hips=(0, 0, PRONE_HIPS[2] + 0.015))),
        (16, P(PRONE_TORSO_MOVE, crawl_arms(False), crawl_legs(True), {"Spine": (-8, 0, -6)}, hips=PRONE_HIPS)),
        (24, P(PRONE_TORSO_MOVE, crawl_arms(None), crawl_legs(None), hips=(0, 0, PRONE_HIPS[2] + 0.015))),
        (32, P(PRONE_TORSO_MOVE, crawl_arms(True), crawl_legs(False), {"Spine": (-8, 0, 6)}, hips=PRONE_HIPS)),
    ]),

    # 던지기 (돌·연막) — 오른손 어깨 위로 던짐, 16프레임에 손을 놓음
    "Throw": (False, [
        (0, P(ARMS_DOWN)),
        (10, P({"Spine": (-5, 0, -25), "Chest": (0, 0, -10), "Head": (0, 0, 20),
                "RightUpperArm": (0, 55, -45), "RightLowerArm": (0, 95, 0),
                "LeftUpperArm": (0, 20, -55), "LeftLowerArm": (0, 0, -20)},
               legs(-18, 10, 12, 8), hips=(0, 0.03, -0.02))),
        (16, P({"Spine": (12, 0, 25), "Chest": (5, 0, 10), "Head": (-5, 0, -15),
                "RightUpperArm": (0, 35, 55), "RightLowerArm": (0, 20, 0),
                "LeftUpperArm": (0, 60, 20), "LeftLowerArm": (0, 0, -30)},
               legs(-25, 15, 15, 10), hips=(0, -0.03, -0.04))),
        (22, P({"Spine": (22, 0, 20), "Chest": (6, 0, 6),
                "RightUpperArm": (0, -35, 60), "RightLowerArm": (0, 0, 20),
                "LeftUpperArm": (0, 68, 25)},
               legs(-25, 18, 15, 12), hips=(0, -0.04, -0.05))),
        (34, P(ARMS_DOWN)),
    ]),

    # 뒤에서 내려치기 (기절)
    "Strike": (False, [
        (0, P(ARMS_DOWN)),
        (8, P({"Spine": (-8, 0, -10), "RightUpperArm": (0, 80, -10), "RightLowerArm": (0, 60, 0),
               "LeftUpperArm": (0, 40, -40), "LeftLowerArm": (0, 0, -40)},
              legs(-15, 10, 10, 5), hips=(0, 0.02, -0.02))),
        (13, P({"Spine": (30, 0, 15), "Chest": (8, 0, 5), "Head": (10, 0, 0),
                "RightUpperArm": (0, -25, 55), "RightLowerArm": (0, 0, 10),
                "LeftUpperArm": (0, 45, -50), "LeftLowerArm": (0, 0, -35)},
               legs(-35, 30, 15, 10), hips=(0, -0.05, -0.08))),
        (18, P({"Spine": (25, 0, 10), "RightUpperArm": (0, -45, 50), "LeftUpperArm": (0, 50, -40)},
               legs(-30, 28, 12, 10), hips=(0, -0.04, -0.07))),
        (30, P(ARMS_DOWN)),
    ]),

    # 무릎 꿇고 손 작업 (포박·구출·뒤지기·적이 동료 풀기) — 반복
    "Kneel_Work": (True, [
        (0, P(KNEEL_LEGS, {"Spine": (35, 0, 0), "Chest": (15, 0, 0), "Head": (15, 0, 0),
                           "LeftUpperArm": (0, 50, -45), "LeftLowerArm": (0, 0, -30),
                           "RightUpperArm": (0, -50, 45), "RightLowerArm": (0, 0, 55)}, hips=KNEEL_HIPS)),
        (12, P(KNEEL_LEGS, {"Spine": (37, 0, 3), "Chest": (15, 0, 0), "Head": (17, 0, 0),
                            "LeftUpperArm": (0, 48, -48), "LeftLowerArm": (0, 0, -55),
                            "RightUpperArm": (0, -52, 42), "RightLowerArm": (0, 0, 30)}, hips=KNEEL_HIPS)),
        (24, P(KNEEL_LEGS, {"Spine": (35, 0, 0), "Chest": (15, 0, 0), "Head": (15, 0, 0),
                            "LeftUpperArm": (0, 50, -45), "LeftLowerArm": (0, 0, -30),
                            "RightUpperArm": (0, -50, 45), "RightLowerArm": (0, 0, 55)}, hips=KNEEL_HIPS)),
        (36, P(KNEEL_LEGS, {"Spine": (37, 0, -3), "Chest": (15, 0, 0), "Head": (17, 0, 0),
                            "LeftUpperArm": (0, 52, -42), "LeftLowerArm": (0, 0, -55),
                            "RightUpperArm": (0, -48, 48), "RightLowerArm": (0, 0, 30)}, hips=KNEEL_HIPS)),
        (48, P(KNEEL_LEGS, {"Spine": (35, 0, 0), "Chest": (15, 0, 0), "Head": (15, 0, 0),
                            "LeftUpperArm": (0, 50, -45), "LeftLowerArm": (0, 0, -30),
                            "RightUpperArm": (0, -50, 45), "RightLowerArm": (0, 0, 55)}, hips=KNEEL_HIPS)),
    ]),

    # 허리 숙여 자물쇠 따기 — 반복
    "Lockpick": (True, [
        (0, P(legs(-25, 45, -25, 45), {"Spine": (30, 0, 0), "Chest": (10, 0, 0), "Head": (10, 0, 0),
                                        "LeftUpperArm": aim(0.25, -0.62, -0.74), "LeftLowerArm": aim(-0.35, -0.93, 0.05),
                                        "RightUpperArm": aim(-0.25, -0.62, -0.74), "RightLowerArm": aim(0.35, -0.93, 0.05)},
              hips=(0, 0.04, -0.07))),
        (10, P(legs(-25, 45, -25, 45), {"Spine": (31, 0, 0), "Chest": (10, 0, 0), "Head": (12, 0, 0),
                                         "LeftUpperArm": aim(0.25, -0.62, -0.74), "LeftLowerArm": aim(-0.35, -0.93, 0.05),
                                         "RightUpperArm": aim(-0.25, -0.62, -0.74), "RightLowerArm": aim(0.30, -0.92, 0.25),
                                         "RightHand": (0, 0, 25)}, hips=(0, 0.04, -0.07))),
        (20, P(legs(-25, 45, -25, 45), {"Spine": (30, 0, 0), "Chest": (10, 0, 0), "Head": (10, 0, 0),
                                         "LeftUpperArm": aim(0.25, -0.62, -0.74), "LeftLowerArm": aim(-0.35, -0.93, 0.05),
                                         "RightUpperArm": aim(-0.25, -0.62, -0.74), "RightLowerArm": aim(0.35, -0.93, 0.05)},
               hips=(0, 0.04, -0.07))),
        (30, P(legs(-25, 45, -25, 45), {"Spine": (31, 0, 0), "Chest": (10, 0, 0), "Head": (12, 0, 0),
                                         "LeftUpperArm": aim(0.25, -0.62, -0.74), "LeftLowerArm": aim(-0.35, -0.93, 0.05),
                                         "RightUpperArm": aim(-0.25, -0.62, -0.74), "RightLowerArm": aim(0.40, -0.90, -0.15),
                                         "RightHand": (0, 0, -25)}, hips=(0, 0.04, -0.07))),
        (40, P(legs(-25, 45, -25, 45), {"Spine": (30, 0, 0), "Chest": (10, 0, 0), "Head": (10, 0, 0),
                                         "LeftUpperArm": aim(0.25, -0.62, -0.74), "LeftLowerArm": aim(-0.35, -0.93, 0.05),
                                         "RightUpperArm": aim(-0.25, -0.62, -0.74), "RightLowerArm": aim(0.35, -0.93, 0.05)},
               hips=(0, 0.04, -0.07))),
    ]),

    # 허리 숙여 줍기·내려놓기 (업기, 내려놓기, 문서 줍기·은닉)
    "PickUp": (False, [
        (0, P(ARMS_DOWN)),
        (12, P(legs(-60, 90, -60, 90, 6, 6), {"Spine": (50, 0, 0), "Chest": (15, 0, 0), "Head": (5, 0, 0),
                                               "LeftUpperArm": (0, 70, -30), "LeftLowerArm": (0, 0, -15),
                                               "RightUpperArm": (0, -70, 30), "RightLowerArm": (0, 0, 15)},
               hips=(0, 0.15, -0.26))),
        (18, P(legs(-60, 90, -60, 90, 6, 6), {"Spine": (50, 0, 0), "Chest": (15, 0, 0), "Head": (5, 0, 0),
                                               "LeftUpperArm": (0, 72, -25), "LeftLowerArm": (0, 0, -30),
                                               "RightUpperArm": (0, -72, 25), "RightLowerArm": (0, 0, 30)},
               hips=(0, 0.15, -0.26))),
        (32, P(ARMS_DOWN)),
    ]),

    # 업고 있을 때 상체 (상체 마스크 레이어에서 씀) — 반복. 소방관식 업기:
    #  업힌 사람이 두 어깨에 가로로 걸침(머리는 왼쪽, 다리는 오른쪽).
    #  오른팔은 앞으로 뻗어 오른쪽 어깨 위 다리를 감싸 잡고, 왼손은 왼쪽 앞으로 늘어진 팔을 잡는다. 허리를 조금 숙인다.
    "Carry_Upper": (True, [
        (0, P(FIREMAN_UPPER)),
        (30, P(FIREMAN_UPPER, {"Spine": (16, 0, 0), "Chest": (6, 0, 0)})),
        (60, P(FIREMAN_UPPER)),
    ]),

    # 변장: 옷매무새 고치기
    "Disguise": (False, [
        (0, P(ARMS_DOWN)),
        (10, P({"Spine": (10, 0, 0), "Head": (20, 0, 0),
                "LeftUpperArm": (0, 62, -40), "LeftLowerArm": (0, 0, -110),
                "RightUpperArm": (0, -62, 40), "RightLowerArm": (0, 0, 110)})),
        (18, P({"Spine": (8, 0, 10), "Head": (15, 0, 0),
                "LeftUpperArm": (0, 66, -30), "LeftLowerArm": (0, 0, -80),
                "RightUpperArm": (0, -66, 30), "RightLowerArm": (0, 0, 80)})),
        (26, P({"Spine": (6, 0, -5), "Head": (5, 0, 0),
                "LeftUpperArm": (0, 72, -15), "LeftLowerArm": (0, 0, -30),
                "RightUpperArm": (0, -72, 15), "RightLowerArm": (0, 0, 30)})),
        (34, P(ARMS_DOWN)),
    ]),

    # 밀정 머뭇거림 (②의 LiaisonCandidate.Hesitated, 기본 1.5초 = 45프레임):
    #  움찔 뒤로 → 고개를 갸웃하며 오른손으로 뒤통수를 긁음 → 원래대로. 진짜 연락원은 이 동작을 하지 않는다.
    "Hesitate": (False, [
        (0, P(ARMS_DOWN)),
        (5, P(ARMS_DOWN, {"Spine": (-6, 0, 0), "Head": (-6, 0, 0)})),
        (14, P(ARMS_DOWN, {"Spine": (2, 0, 4), "Neck": (0, 6, 0), "Head": (6, 12, -8),
                           "RightUpperArm": aim(-0.78, 0.20, 0.58), "RightLowerArm": aim(0.92, 0.25, -0.15),
                           "RightHand": aim(0.6, 0.5, 0.6)})),
        (20, P(ARMS_DOWN, {"Spine": (2, 0, 4), "Neck": (0, 6, 0), "Head": (8, 14, -10),
                           "RightUpperArm": aim(-0.76, 0.26, 0.60), "RightLowerArm": aim(0.88, 0.35, -0.05),
                           "RightHand": aim(0.5, 0.6, 0.7)})),
        (26, P(ARMS_DOWN, {"Spine": (2, 0, 4), "Neck": (0, 6, 0), "Head": (6, 12, -8),
                           "RightUpperArm": aim(-0.78, 0.20, 0.58), "RightLowerArm": aim(0.92, 0.25, -0.15),
                           "RightHand": aim(0.6, 0.5, 0.6)})),
        (32, P(ARMS_DOWN, {"Spine": (2, 0, 4), "Neck": (0, 6, 0), "Head": (8, 14, -10),
                           "RightUpperArm": aim(-0.76, 0.26, 0.60), "RightLowerArm": aim(0.88, 0.35, -0.05),
                           "RightHand": aim(0.5, 0.6, 0.7)})),
        (45, P(ARMS_DOWN)),
    ]),

    # 몸수색 — 경비 쪽 (②의 EnemyController.IsFrisking 동안 반복, 2초 한 바퀴):
    #  가슴 → 허리 → 다리 순서로 두 손으로 더듬어 내려갔다가 다시 가슴
    "Frisk": (True, [
        (0, P({"Spine": (12, 0, 0), "Head": (8, 0, 0),
               "LeftUpperArm": aim(0.25, -0.55, -0.80), "LeftLowerArm": aim(-0.25, -0.95, 0.15),
               "RightUpperArm": aim(-0.25, -0.55, -0.80), "RightLowerArm": aim(0.25, -0.95, 0.15)})),
        (15, P({"Spine": (28, 0, 0), "Head": (14, 0, 0),
                "LeftUpperArm": aim(0.22, -0.40, -0.89), "LeftLowerArm": aim(-0.20, -0.85, -0.45),
                "RightUpperArm": aim(-0.22, -0.40, -0.89), "RightLowerArm": aim(0.20, -0.85, -0.45)},
               legs(-10, 15, -10, 15), hips=(0, 0.03, -0.03))),
        (30, P({"Spine": (50, 0, 0), "Chest": (10, 0, 0), "Head": (18, 0, 0),
                "LeftUpperArm": aim(0.20, -0.30, -0.93), "LeftLowerArm": aim(-0.05, -0.35, -0.94),
                "RightUpperArm": aim(-0.20, -0.30, -0.93), "RightLowerArm": aim(0.05, -0.35, -0.94)},
               legs(-25, 40, -25, 40), hips=(0, 0.06, -0.12))),
        (45, P({"Spine": (28, 0, 0), "Head": (14, 0, 0),
                "LeftUpperArm": aim(0.22, -0.40, -0.89), "LeftLowerArm": aim(-0.20, -0.85, -0.45),
                "RightUpperArm": aim(-0.22, -0.40, -0.89), "RightLowerArm": aim(0.20, -0.85, -0.45)},
               legs(-10, 15, -10, 15), hips=(0, 0.03, -0.03))),
        (60, P({"Spine": (12, 0, 0), "Head": (8, 0, 0),
                "LeftUpperArm": aim(0.25, -0.55, -0.80), "LeftLowerArm": aim(-0.25, -0.95, 0.15),
                "RightUpperArm": aim(-0.25, -0.55, -0.80), "RightLowerArm": aim(0.25, -0.95, 0.15)})),
    ]),

    # 몸수색 — 검사받는 요원 (FriskStarted ~ FriskEnded 동안 반복): 두 손을 머리 옆으로 들고 서 있음
    "Frisked": (True, [
        (0, P({"Head": (4, 0, 0),
               "LeftUpperArm": aim(0.80, 0.05, 0.60), "LeftLowerArm": aim(0.10, 0.05, 0.99),
               "RightUpperArm": aim(-0.80, 0.05, 0.60), "RightLowerArm": aim(-0.10, 0.05, 0.99)})),
        (30, P({"Head": (6, 4, 0), "Spine": (-2, 0, 0),
                "LeftUpperArm": aim(0.80, 0.07, 0.58), "LeftLowerArm": aim(0.12, 0.06, 0.99),
                "RightUpperArm": aim(-0.80, 0.07, 0.58), "RightLowerArm": aim(-0.12, 0.06, 0.99)})),
        (60, P({"Head": (4, 0, 0),
                "LeftUpperArm": aim(0.80, 0.05, 0.60), "LeftLowerArm": aim(0.10, 0.05, 0.99),
                "RightUpperArm": aim(-0.80, 0.05, 0.60), "RightLowerArm": aim(-0.10, 0.05, 0.99)})),
    ]),

    # 진짜 연락원 답례 (Spoke 반응 Countersign, 1.2초): 고개를 두 번 끄덕이며 오른손을 가슴 앞으로 — 표지를 보이는 몸짓
    "Countersign": (False, [
        (0, P(ARMS_DOWN)),
        (8, P(ARMS_DOWN, {"Head": (14, 0, 0),
                          "RightUpperArm": aim(-0.30, -0.45, -0.84), "RightLowerArm": aim(0.55, -0.75, 0.35)})),
        (14, P(ARMS_DOWN, {"Head": (0, 0, 0),
                           "RightUpperArm": aim(-0.30, -0.45, -0.84), "RightLowerArm": aim(0.55, -0.75, 0.35)})),
        (20, P(ARMS_DOWN, {"Head": (12, 0, 0),
                           "RightUpperArm": aim(-0.30, -0.45, -0.84), "RightLowerArm": aim(0.55, -0.75, 0.35)})),
        (26, P(ARMS_DOWN, {"Head": (2, 0, 0),
                           "RightUpperArm": aim(-0.30, -0.45, -0.84), "RightLowerArm": aim(0.55, -0.75, 0.35)})),
        (36, P(ARMS_DOWN)),
    ]),

    # 틀린 암구호 "무슨 말이오?" (Spoke 반응 Puzzled, 1.2초): 어깨를 으쓱하며 두 손바닥을 앞으로, 고개 갸웃
    #  진짜·밀정 모두 이 동작 하나만 쓴다 (겉으로 구분되면 안 됨)
    "Puzzled": (False, [
        (0, P(ARMS_DOWN)),
        (9, P({"Head": (-4, 10, 0), "Neck": (0, 4, 0),
               "LeftShoulder": (0, 0, 10), "RightShoulder": (0, 0, -10),
               "LeftUpperArm": aim(0.35, -0.15, -0.92), "LeftLowerArm": aim(0.55, -0.80, 0.20),
               "RightUpperArm": aim(-0.35, -0.15, -0.92), "RightLowerArm": aim(-0.55, -0.80, 0.20)})),
        (22, P({"Head": (-4, 10, 0), "Neck": (0, 4, 0),
                "LeftShoulder": (0, 0, 8), "RightShoulder": (0, 0, -8),
                "LeftUpperArm": aim(0.35, -0.15, -0.92), "LeftLowerArm": aim(0.55, -0.80, 0.20),
                "RightUpperArm": aim(-0.35, -0.15, -0.92), "RightLowerArm": aim(-0.55, -0.80, 0.20)})),
        (36, P(ARMS_DOWN)),
    ]),

    # ── 이동 지점 동작 (연결 규칙 2절 번호표, ②의 TraversalKind). 모두 제자리 동작 —
    #    몸을 옮기는 것(올라가기·넘어가기)은 ②의 이동 규칙이 하고, 동작은 그동안의 몸 자세만 보여 준다.
    #    7 개구멍은 포복(Crouch_Walk)을 그대로 쓴다.

    # 1 낮은 담 넘기 (0.8초): 두 손 짚고 다리를 옆으로 모아 넘긴다
    "Vault_Low": (False, [
        (0, P(ARMS_DOWN, legs(-15, 20, -15, 20), hips=(0, 0, -0.04))),
        (6, P({"Spine": (30, 0, 0), "Head": (-10, 0, 0),
               "LeftUpperArm": aim(0.25, -0.45, -0.86), "LeftLowerArm": aim(0.1, -0.3, -0.95),
               "RightUpperArm": aim(-0.25, -0.45, -0.86), "RightLowerArm": aim(-0.1, -0.3, -0.95)},
              legs(-40, 50, -20, 30), hips=(0, 0, -0.06))),
        (12, P({"Spine": (25, 0, 25), "Head": (-10, 0, -10),
                "LeftUpperArm": aim(0.25, -0.35, -0.90), "LeftLowerArm": aim(0.1, -0.2, -0.97),
                "RightUpperArm": aim(-0.30, -0.30, -0.90), "RightLowerArm": aim(-0.1, -0.2, -0.97)},
               legs(-85, 80, -80, 85, lspread=10, rspread=-10), hips=(0, 0, 0.12))),
        (18, P(ARMS_DOWN, {"Spine": (10, 0, 5)}, legs(-35, 30, -10, 15), hips=(0, 0, -0.03))),
        (24, P(ARMS_DOWN)),
    ]),

    # 2 높은 담 오르기 (1.6초): 뛰어 손 걸기 → 매달려 끌어올림 → 무릎 올려 담 위로 → 웅크림
    "Climb_High": (False, [
        (0, P(ARMS_DOWN)),
        (8, P({"Spine": (15, 0, 0),
               "LeftUpperArm": aim(0.15, -0.25, 0.96), "LeftLowerArm": aim(0.05, -0.2, 0.98),
               "RightUpperArm": aim(-0.15, -0.25, 0.96), "RightLowerArm": aim(-0.05, -0.2, 0.98)},
              legs(-30, 50, -30, 50), hips=(0, 0, -0.12))),
        (16, P({"Head": (-15, 0, 0),
                "LeftUpperArm": aim(0.15, -0.15, 0.98), "LeftLowerArm": aim(0.05, -0.1, 0.99),
                "RightUpperArm": aim(-0.15, -0.15, 0.98), "RightLowerArm": aim(-0.05, -0.1, 0.99)},
               legs(-10, 15, -5, 10))),
        (26, P({"Spine": (20, 0, 0), "Head": (-10, 0, 0),
                "LeftUpperArm": aim(0.35, -0.55, -0.20), "LeftLowerArm": aim(0.0, -0.45, 0.89),
                "RightUpperArm": aim(-0.35, -0.55, -0.20), "RightLowerArm": aim(0.0, -0.45, 0.89)},
               legs(-80, 90, -15, 25))),
        (36, P({"Spine": (35, 0, 0), "Head": (-15, 0, 0),
                "LeftUpperArm": aim(0.25, -0.40, -0.88), "LeftLowerArm": aim(0.05, -0.2, -0.98),
                "RightUpperArm": aim(-0.25, -0.40, -0.88), "RightLowerArm": aim(-0.05, -0.2, -0.98)},
               legs(-70, 110, -60, 100), hips=(0, 0, -0.25))),
        (48, P(ARMS_DOWN)),
    ]),

    # 3 창문 드나들기 (1.2초): 창틀 짚고 몸 숙여 한 다리씩 넘긴다
    "Window": (False, [
        (0, P(ARMS_DOWN)),
        (8, P({"Spine": (35, 0, 0), "Head": (-10, 0, 0),
               "LeftUpperArm": aim(0.25, -0.80, -0.55), "LeftLowerArm": aim(0.05, -0.35, -0.94),
               "RightUpperArm": aim(-0.25, -0.80, -0.55), "RightLowerArm": aim(-0.05, -0.35, -0.94)},
              legs(-10, 15, -10, 15))),
        (16, P({"Spine": (50, 0, 0), "Head": (-15, 0, 0),
                "LeftUpperArm": aim(0.25, -0.70, -0.66), "LeftLowerArm": aim(0.05, -0.3, -0.95),
                "RightUpperArm": aim(-0.25, -0.70, -0.66), "RightLowerArm": aim(-0.05, -0.3, -0.95)},
               legs(-95, 100, -5, 10, lspread=15))),
        (26, P({"Spine": (40, 0, 0), "Head": (-10, 0, 0),
                "LeftUpperArm": aim(0.25, -0.60, -0.76), "LeftLowerArm": aim(0.05, -0.3, -0.95),
                "RightUpperArm": aim(-0.25, -0.60, -0.76), "RightLowerArm": aim(-0.05, -0.3, -0.95)},
               legs(-20, 30, -95, 100, rspread=-15))),
        (36, P(ARMS_DOWN)),
    ]),

    # 4 사다리 오르내리기 (반복 1초): 팔·다리를 번갈아 올림 (내려갈 때는 거꾸로 재생)
    "Ladder": (True, [
        (0, P({"Spine": (5, 0, 0),
               "LeftUpperArm": aim(0.15, -0.30, 0.94), "LeftLowerArm": aim(0.0, -0.35, 0.94),
               "RightUpperArm": aim(-0.15, -0.55, 0.10), "RightLowerArm": aim(0.0, -0.35, 0.94)},
              legs(-5, 10, -60, 80))),
        (15, P({"Spine": (5, 0, 0),
                "LeftUpperArm": aim(0.15, -0.55, 0.10), "LeftLowerArm": aim(0.0, -0.35, 0.94),
                "RightUpperArm": aim(-0.15, -0.30, 0.94), "RightLowerArm": aim(0.0, -0.35, 0.94)},
               legs(-60, 80, -5, 10))),
        (30, P({"Spine": (5, 0, 0),
                "LeftUpperArm": aim(0.15, -0.30, 0.94), "LeftLowerArm": aim(0.0, -0.35, 0.94),
                "RightUpperArm": aim(-0.15, -0.55, 0.10), "RightLowerArm": aim(0.0, -0.35, 0.94)},
               legs(-5, 10, -60, 80))),
    ]),

    # 5 트러스 매달리기 (반복 1.2초): 두 손으로 매달려 옆으로 손을 옮김, 다리는 늘어뜨림
    "Hang_Truss": (True, [
        (0, P({"Head": (-10, 0, 0),
               "LeftUpperArm": aim(0.20, -0.05, 0.98), "LeftLowerArm": aim(0.10, -0.05, 0.99),
               "RightUpperArm": aim(-0.20, -0.05, 0.98), "RightLowerArm": aim(-0.10, -0.05, 0.99)},
              legs(-15, 20, -10, 15))),
        (18, P({"Head": (-10, 0, 0), "Spine": (0, 4, 0),
                "LeftUpperArm": aim(0.40, -0.05, 0.92), "LeftLowerArm": aim(0.25, -0.05, 0.97),
                "RightUpperArm": aim(-0.05, -0.05, 0.99), "RightLowerArm": aim(0.05, -0.05, 0.99)},
               legs(-20, 25, -5, 10))),
        (36, P({"Head": (-10, 0, 0),
                "LeftUpperArm": aim(0.20, -0.05, 0.98), "LeftLowerArm": aim(0.10, -0.05, 0.99),
                "RightUpperArm": aim(-0.20, -0.05, 0.98), "RightLowerArm": aim(-0.10, -0.05, 0.99)},
               legs(-15, 20, -10, 15))),
    ]),

    # 6 밧줄 오르내리기 (반복 1초): 손을 번갈아 위로, 무릎을 굽혀 밧줄을 감음
    "Rope": (True, [
        (0, P({"Head": (-10, 0, 0),
               "LeftUpperArm": aim(0.05, -0.25, 0.97), "LeftLowerArm": aim(-0.05, -0.15, 0.99),
               "RightUpperArm": aim(-0.10, -0.45, 0.35), "RightLowerArm": aim(0.05, -0.2, 0.98)},
              legs(-50, 70, -40, 60))),
        (15, P({"Head": (-10, 0, 0),
                "LeftUpperArm": aim(0.10, -0.45, 0.35), "LeftLowerArm": aim(-0.05, -0.2, 0.98),
                "RightUpperArm": aim(-0.05, -0.25, 0.97), "RightLowerArm": aim(0.05, -0.15, 0.99)},
               legs(-40, 60, -50, 70))),
        (30, P({"Head": (-10, 0, 0),
                "LeftUpperArm": aim(0.05, -0.25, 0.97), "LeftLowerArm": aim(-0.05, -0.15, 0.99),
                "RightUpperArm": aim(-0.10, -0.45, 0.35), "RightLowerArm": aim(0.05, -0.2, 0.98)},
               legs(-50, 70, -40, 60))),
    ]),

    # 받쳐 올리기 — 받쳐 주는 쪽 (ChannelAnim.Boost, 반복 1초): 한쪽 무릎 꿇고 두 손 깍지 = 발판, 위를 올려다봄
    "Boost_Give": (True, [
        (0, P(KNEEL_LEGS, {"Spine": (22, 0, 0), "Head": (-12, 0, 0),
                     "LeftUpperArm": aim(0.20, -0.40, -0.89), "LeftLowerArm": aim(-0.35, -0.93, 0.05),
                     "RightUpperArm": aim(-0.20, -0.40, -0.89), "RightLowerArm": aim(0.35, -0.93, 0.05)}, hips=KNEEL_HIPS)),
        (15, P(KNEEL_LEGS, {"Spine": (18, 0, 0), "Head": (-18, 0, 0),
                     "LeftUpperArm": aim(0.20, -0.40, -0.89), "LeftLowerArm": aim(-0.35, -0.93, 0.05),
                     "RightUpperArm": aim(-0.20, -0.40, -0.89), "RightLowerArm": aim(0.35, -0.93, 0.05)},
               hips=(KNEEL_HIPS[0], KNEEL_HIPS[1], KNEEL_HIPS[2] + 0.02))),
        (30, P(KNEEL_LEGS, {"Spine": (22, 0, 0), "Head": (-12, 0, 0),
                     "LeftUpperArm": aim(0.20, -0.40, -0.89), "LeftLowerArm": aim(-0.35, -0.93, 0.05),
                     "RightUpperArm": aim(-0.20, -0.40, -0.89), "RightLowerArm": aim(0.35, -0.93, 0.05)}, hips=KNEEL_HIPS)),
    ]),

    # 밧줄 던져 걸기 (ChannelAnim.RopeThrow, 2초 한 번): 머리 위로 두 바퀴 돌려 던지고 두 번 당겨 확인
    "Rope_Throw": (False, [
        (0, P(ARMS_DOWN)),
        (8, P(ARMS_DOWN, {"Head": (-10, 0, 0),
                          "RightUpperArm": aim(-0.25, 0.00, 0.97), "RightLowerArm": aim(-0.60, 0.00, 0.80)})),
        (14, P(ARMS_DOWN, {"Head": (-10, 0, 0),
                           "RightUpperArm": aim(-0.25, 0.00, 0.97), "RightLowerArm": aim(0.40, -0.50, 0.77)})),
        (20, P(ARMS_DOWN, {"Head": (-10, 0, 0),
                           "RightUpperArm": aim(-0.25, 0.00, 0.97), "RightLowerArm": aim(-0.40, 0.50, 0.77)})),
        (26, P(ARMS_DOWN, {"Head": (-10, 0, 0),
                           "RightUpperArm": aim(-0.25, 0.00, 0.97), "RightLowerArm": aim(0.40, -0.50, 0.77)})),
        (34, P({"Spine": (15, 0, -10), "Head": (-15, 0, 0),
                "LeftUpperArm": aim(0.30, 0.10, -0.95), "LeftLowerArm": aim(0.20, -0.20, -0.96),
                "RightUpperArm": aim(-0.10, -0.70, 0.70), "RightLowerArm": aim(-0.05, -0.80, 0.60)},
               legs(-20, 10, 10, 15))),
        (42, P({"Spine": (-8, 0, 0), "Head": (-20, 0, 0),
                "LeftUpperArm": aim(0.15, -0.60, 0.78), "LeftLowerArm": aim(0.00, -0.30, 0.95),
                "RightUpperArm": aim(-0.15, -0.60, 0.78), "RightLowerArm": aim(0.00, -0.30, 0.95)})),
        (48, P({"Spine": (-15, 0, 0), "Head": (-20, 0, 0),
                "LeftUpperArm": aim(0.15, -0.65, 0.45), "LeftLowerArm": aim(0.00, -0.30, 0.95),
                "RightUpperArm": aim(-0.15, -0.65, 0.45), "RightLowerArm": aim(0.00, -0.30, 0.95)},
               legs(-15, 20, 5, 10))),
        (54, P({"Spine": (-8, 0, 0), "Head": (-20, 0, 0),
                "LeftUpperArm": aim(0.15, -0.60, 0.78), "LeftLowerArm": aim(0.00, -0.30, 0.95),
                "RightUpperArm": aim(-0.15, -0.60, 0.78), "RightLowerArm": aim(0.00, -0.30, 0.95)})),
        (60, P(ARMS_DOWN)),
    ]),

    # 철교 등불 보초 — 등불 들어 비추기 (EnemyController.SweepStarted, 4초 한 번):
    #  왼손 등불을 앞으로 높이 들고 몸을 천천히 돌리는 동안 유지 → 내림 (몸 돌리기는 ②가 함)
    "Lantern_Sweep": (False, [
        (0, P(ARMS_DOWN)),
        (15, P(ARMS_DOWN, {"Head": (-5, 0, 0), "Spine": (-3, 0, 0),
                           "LeftUpperArm": aim(0.25, -0.75, 0.60), "LeftLowerArm": aim(0.10, -0.85, 0.50)})),
        (60, P(ARMS_DOWN, {"Head": (-8, 0, 6), "Spine": (-3, 0, 4),
                           "LeftUpperArm": aim(0.25, -0.75, 0.60), "LeftLowerArm": aim(0.10, -0.85, 0.50)})),
        (105, P(ARMS_DOWN, {"Head": (-5, 0, -4), "Spine": (-3, 0, -3),
                            "LeftUpperArm": aim(0.25, -0.75, 0.60), "LeftLowerArm": aim(0.10, -0.85, 0.50)})),
        (120, P(ARMS_DOWN)),
    ]),

    # 위조 통행증 내밀기
    "ShowPass": (False, [
        (0, P(ARMS_DOWN)),
        (9, P(ARMS_DOWN, {"Spine": (8, 0, 0), "Head": (5, 0, 0),
                          "RightUpperArm": (0, -15, 78), "RightLowerArm": (0, 0, 12)})),
        (30, P(ARMS_DOWN, {"Spine": (8, 0, 0), "Head": (8, 0, 0),
                           "RightUpperArm": (0, -13, 80), "RightLowerArm": (0, 0, 10)})),
        (40, P(ARMS_DOWN)),
    ]),

    # 영웅이 붙잡힘: 무릎 꿇고 손이 뒤로 묶임 — 반복
    "Bound_Kneel": (True, [
        (0, P(BEHIND_BACK, {"LeftUpperLeg": (-5, -4, 0), "LeftLowerLeg": (95, 0, 0), "LeftFoot": (50, 0, 0),
                            "RightUpperLeg": (-5, 4, 0), "RightLowerLeg": (95, 0, 0), "RightFoot": (50, 0, 0),
                            "Spine": (8, 0, 0), "Head": (20, 0, 0)}, hips=(0, 0.03, -0.41))),
        (30, P(BEHIND_BACK, {"LeftUpperLeg": (-5, -4, 0), "LeftLowerLeg": (95, 0, 0), "LeftFoot": (50, 0, 0),
                             "RightUpperLeg": (-5, 4, 0), "RightLowerLeg": (95, 0, 0), "RightFoot": (50, 0, 0),
                             "Spine": (11, 0, 0), "Head": (25, 0, 6)}, hips=(0, 0.03, -0.415))),
        (60, P(BEHIND_BACK, {"LeftUpperLeg": (-5, -4, 0), "LeftLowerLeg": (95, 0, 0), "LeftFoot": (50, 0, 0),
                             "RightUpperLeg": (-5, 4, 0), "RightLowerLeg": (95, 0, 0), "RightFoot": (50, 0, 0),
                             "Spine": (8, 0, 0), "Head": (20, 0, 0)}, hips=(0, 0.03, -0.41))),
    ]),

    # 적 기절: 늘어진 자세 (적 오브젝트가 통째로 눕는다) — 반복
    "Enemy_Unconscious": (True, [
        (0, P({"LeftUpperArm": (0, 62, 0), "RightUpperArm": (0, -62, 0),
               "LeftLowerArm": (0, 0, -15), "RightLowerArm": (0, 0, 15),
               "Head": (10, 0, 25), "Spine": (-4, 0, 0)},
              legs(-8, 12, 4, 8, 8, 8))),
        (60, P({"LeftUpperArm": (0, 62, 0), "RightUpperArm": (0, -62, 0),
                "LeftLowerArm": (0, 0, -15), "RightLowerArm": (0, 0, 15),
                "Head": (10, 0, 25), "Spine": (-4, 0, 0), "Chest": (2, 0, 0)},
               legs(-8, 12, 4, 8, 8, 8))),
        (120, P({"LeftUpperArm": (0, 62, 0), "RightUpperArm": (0, -62, 0),
                 "LeftLowerArm": (0, 0, -15), "RightLowerArm": (0, 0, 15),
                 "Head": (10, 0, 25), "Spine": (-4, 0, 0)},
                legs(-8, 12, 4, 8, 8, 8))),
    ]),

    # 적 포박: 손목은 등 뒤로, 발목도 모아 묶고 무릎을 조금 굽혀 옆으로 누움 — 반복 (가끔 꿈틀)
    #  적 오브젝트는 엎드린 방향으로 눕는다(X축 90도). 엉덩이를 z로 90도 돌려 오른쪽 옆구리가 바닥에 닿게 하고,
    #  옆으로 누워 두꺼워진 만큼(어깨 폭 절반 - 엎드린 두께) 등 쪽(+y = 세계 위)으로 띄운다.
    "Enemy_TiedUp": (True, [
        (0, P(TIED_SIDE, legs(-30, 55, -30, 55, -4, -4), hips=(0, 0.08, 0))),
        (40, P(TIED_SIDE, {"Spine": (16, 0, 4), "Head": (25, 0, 8)}, legs(-42, 75, -42, 75, -4, -4), hips=(0, 0.08, 0))),
        (80, P(TIED_SIDE, legs(-30, 55, -30, 55, -4, -4), hips=(0, 0.08, 0))),
    ]),

    # 적이 업힘: 소방관식 — 배가 어깨에 얹히고 상체·다리가 양쪽으로 늘어짐 (발목 묶임) — 반복
    "Enemy_Carried": (True, [
        (0, P(CARRIED_FOLD, legs(-85, 25, -85, 25, -3, -3))),
        (30, P(CARRIED_FOLD, {"Spine": (58, 0, 0), "Head": (25, 0, 0)}, legs(-88, 30, -88, 30, -3, -3))),
        (60, P(CARRIED_FOLD, legs(-85, 25, -85, 25, -3, -3))),
    ]),
}

ALL_BONES = [b[0] for b in bc.bone_layout()]


def world_rot(arm, bone_name, xyz):
    m = arm.data.bones[bone_name].matrix_local.to_3x3().inverted()
    q = Quaternion()
    for axis, ang in (((1, 0, 0), xyz[0]), ((0, 1, 0), xyz[1]), ((0, 0, 1), xyz[2])):
        if ang:
            q = Quaternion(m @ Vector(axis), math.radians(ang)) @ q
    return q


def aim_rotation(arm, pb, direction):
    """부모가 지금 자세일 때, 이 뼈가 direction을 가리키도록 하는 로컬 회전."""
    bone = pb.bone
    if bone.parent:
        parent_rot = arm.pose.bones[bone.parent.name].matrix.to_quaternion()
        rest_rel = (bone.parent.matrix_local.inverted() @ bone.matrix_local).to_quaternion()
    else:
        parent_rot = Quaternion()
        rest_rel = bone.matrix_local.to_quaternion()
    base = parent_rot @ rest_rel                       # q = 단위일 때의 세계 회전
    y0 = base @ Vector((0, 1, 0))
    r = y0.rotation_difference(direction)
    return base.inverted() @ r @ base


def apply_clip(arm, name):
    """arm에 동작을 키프레임으로 넣고 Action을 돌려준다."""
    loop, keys = CLIPS[name]
    if arm.animation_data is None:
        arm.animation_data_create()
    act = bpy.data.actions.new(name)
    arm.animation_data.action = act
    hips_m = arm.data.bones["Hips"].matrix_local.to_3x3().inverted()
    prev = {}
    scene = bpy.context.scene
    scene.render.fps = FPS
    scene.frame_start = keys[0][0]
    scene.frame_end = keys[-1][0]
    for frame, pose in keys:
        for bname in ALL_BONES:                       # 먼저 각도로 정한 뼈를 놓고
            pb = arm.pose.bones[bname]
            pb.rotation_mode = 'QUATERNION'
            v = pose.get(bname, (0, 0, 0))
            if not (isinstance(v, tuple) and len(v) == 2 and v[0] == "aim"):
                pb.rotation_quaternion = world_rot(arm, bname, v)
        pb_h = arm.pose.bones["Hips"]
        pb_h.location = hips_m @ Vector(pose.get("hips", (0, 0, 0)))
        bpy.context.view_layer.update()
        for bname in ALL_BONES:                       # 방향으로 정한 뼈는 부모 자세를 보고 계산
            v = pose.get(bname)
            if isinstance(v, tuple) and len(v) == 2 and v[0] == "aim":
                arm.pose.bones[bname].rotation_quaternion = aim_rotation(arm, arm.pose.bones[bname], v[1])
                bpy.context.view_layer.update()
        for bname in ALL_BONES:
            pb = arm.pose.bones[bname]
            q = pb.rotation_quaternion.copy()
            if bname in prev:
                q.make_compatible(prev[bname])
            prev[bname] = q
            pb.rotation_quaternion = q
            pb.keyframe_insert("rotation_quaternion", frame=frame)
            if bname == "Hips":
                pb.location = hips_m @ Vector(pose.get("hips", (0, 0, 0)))
                pb.keyframe_insert("location", frame=frame)
            else:
                pb.location = (0, 0, 0)
    return act


def export_clip(name, out_dir):
    bc.reset_scene()
    arm = bc.build_armature("Rig", 1.0)
    apply_clip(arm, name)
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    path = os.path.join(out_dir, f"HG@{name}.fbx")
    # 유니티에서 테이크 이름이 동작 이름이 되도록
    bpy.context.scene.name = name
    if arm.animation_data and arm.animation_data.action:
        arm.animation_data.action.name = name
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'ARMATURE'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
        primary_bone_axis='Y', secondary_bone_axis='X',
        bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True,
        bake_anim_step=1.0, bake_anim_simplify_factor=0.0,
    )
    return path


if __name__ == "__main__":
    if "--" in sys.argv:
        args = sys.argv[sys.argv.index("--") + 1:]
    elif sys.argv and sys.argv[0].endswith(".py"):
        args = sys.argv[1:]
    else:
        args = []
    out = args[0] if args else os.path.join(os.path.dirname(os.path.abspath(__file__)), "clips")
    os.makedirs(out, exist_ok=True)
    for n in CLIPS:
        print("EXPORTED", export_clip(n, out))
