"""
한국사 첩보 게임 — 인물 3D 모델 생성기 (Blender 4.2 이상 / 5.x)

그림(docs/art/characters/<이름>/)을 보고 정한 설정값으로
  · 몸체(옷 모양을 포함한 한 덩어리 메시)
  · 덧옷(조끼 등)과 모자
  · Unity Humanoid가 자동으로 알아보는 뼈대(T자 자세)
  · 뼈 웨이트, 색 재질
을 만들고 FBX로 내보낸다.

애니메이션은 넣지 않는다. 모든 인물이 같은 뼈 이름·구조를 쓰므로
Unity에서 Humanoid 리타겟팅으로 같은 애니메이션을 함께 쓴다.

쓰는 법
  A) Blender 앱: Scripting 탭에서 이 파일을 열고 맨 아래 CHARACTER 값을 바꾼 뒤 Run Script
  B) 명령줄:  blender --background --python build_character.py -- Kang <FBX 경로> [<blend 경로>]
  C) Python 모듈(bpy):  python build_character.py Kang <FBX 경로> [<blend 경로>]

좌표: Blender Z 위, 인물은 -Y 방향을 본다(정면). 단위 m. 키 약 1.72m.
"""

import math
import sys

import bpy  # bpy를 먼저 불러와야 Python 모듈 실행에서도 bmesh를 쓸 수 있다
import bmesh
from mathutils import Vector

# ─────────────────────────────────────────────────────────────
# 인물 설정 — 새 인물은 여기에 하나 추가한다
# ─────────────────────────────────────────────────────────────

CHARACTERS = {
    # 강태오: 헌팅캡, 갈색 누빔 저고리 + 진갈색 조끼, 베이지 깃,
    #         무릎 아래서 오므린 베이지 통바지, 갈색 각반, 연베이지 신발
    "Kang": {
        "display": "강태오",
        "height": 1.74,          # 기준 키(1.72)에 대한 배율로 쓰인다
        "build": 1.05,           # 어깨·몸통 굵기 배율 (단단한 체격)
        "colors": {
            "skin":   (0.78, 0.58, 0.43),
            "hair":   (0.05, 0.04, 0.035),
            "jacket": (0.36, 0.27, 0.19),   # 누빔 저고리 (소매)
            "vest":   (0.27, 0.20, 0.14),   # 조끼
            "collar": (0.70, 0.60, 0.46),   # 속저고리 깃
            "pants":  (0.69, 0.60, 0.47),   # 통바지
            "wraps":  (0.33, 0.25, 0.18),   # 각반
            "shoes":  (0.72, 0.64, 0.52),
            "cap":    (0.27, 0.21, 0.16),
            "button": (0.12, 0.09, 0.07),
        },
        "pants": "knickerbocker",  # 무릎 아래서 오므린 통바지 + 각반
        "vest": True,
        "hat": "flatcap",
    },
}

# 나머지 인물: 나중에 Tripo 등으로 만든 모델로 바꿀 임시 모델.
# 머리·몸·팔·다리와 뼈대만 맞추고, 화면에서 구별되도록 대표 색(캐릭터 시트 묘사 문서)만 입힌다.
# jacket=윗옷·소매, collar=깃·목둘레, pants=허벅지(바지·치마), wraps=정강이, shoes=신발
def _simple(display, height, build, jacket, pants, wraps, shoes, collar=None, hair=(0.05, 0.04, 0.035),
            skin=(0.80, 0.61, 0.47), pants_shape="straight", hat=None, cap=None,
            band=None, buttons=None, back=None, back_color=None):
    # band: 모자 띠 색 (없으면 모자와 같은 색), buttons: 앞섶 단추 한 줄 색 (없으면 단추 없음)
    # back: 등짐 소품 "bundle"(보따리) / "jige"(지게), back_color: 그 색
    colors = {"skin": skin, "hair": hair, "jacket": jacket, "collar": collar or jacket,
              "pants": pants, "wraps": wraps, "shoes": shoes}
    if cap:
        colors["cap"] = cap
    if band:
        colors["band"] = band
    if buttons:
        colors["button"] = buttons
    if back:
        colors["back"] = back_color or ((0.45, 0.33, 0.20) if back == "jige" else (0.55, 0.42, 0.30))
    return {"display": display, "height": height, "build": build, "colors": colors,
            "pants": pants_shape, "vest": False, "hat": hat, "front_buttons": bool(buttons),
            "back": back}


CHARACTERS.update({
    "Han":      _simple("한유겸", 1.66, 0.92, jacket=(0.86, 0.84, 0.78), pants=(0.84, 0.82, 0.76),
                        wraps=(0.70, 0.68, 0.62), shoes=(0.74, 0.65, 0.45), collar=(0.20, 0.20, 0.22),
                        hair=(0.90, 0.90, 0.88)),
    "Sowol":    _simple("소월", 1.60, 0.86, jacket=(0.72, 0.30, 0.40), pants=(0.20, 0.18, 0.24),
                        wraps=(0.20, 0.18, 0.24), shoes=(0.30, 0.24, 0.24), collar=(0.60, 0.60, 0.62),
                        pants_shape="knickerbocker"),
    "Gisang":   _simple("윤기상", 1.70, 1.06, jacket=(0.20, 0.26, 0.44), pants=(0.22, 0.28, 0.46),
                        wraps=(0.52, 0.50, 0.47), shoes=(0.10, 0.09, 0.09), collar=(0.30, 0.30, 0.32)),
    "Seokju":   _simple("노석주", 1.80, 1.12, jacket=(0.11, 0.11, 0.13), pants=(0.11, 0.11, 0.13),
                        wraps=(0.32, 0.29, 0.22), shoes=(0.07, 0.06, 0.06), collar=(0.62, 0.12, 0.12)),
    "Seojin":   _simple("윤서진", 1.60, 0.86, jacket=(0.90, 0.88, 0.84), pants=(0.15, 0.19, 0.33),
                        wraps=(0.86, 0.84, 0.80), shoes=(0.10, 0.09, 0.09), collar=(0.15, 0.19, 0.33),
                        pants_shape="knickerbocker"),
    "Malsun":   _simple("이말순", 1.52, 0.84, jacket=(0.92, 0.90, 0.86), pants=(0.16, 0.20, 0.36),
                        wraps=(0.16, 0.20, 0.36), shoes=(0.40, 0.30, 0.25), collar=(0.75, 0.15, 0.15),
                        pants_shape="knickerbocker"),
    "Hyeryeon": _simple("문혜련", 1.60, 0.88, jacket=(0.93, 0.93, 0.92), pants=(0.92, 0.92, 0.91),
                        wraps=(0.92, 0.92, 0.91), shoes=(0.12, 0.11, 0.10), collar=(0.30, 0.52, 0.36),
                        pants_shape="knickerbocker"),
    "Doha":     _simple("도하", 1.70, 0.90, jacket=(0.46, 0.46, 0.48), pants=(0.40, 0.40, 0.42),
                        wraps=(0.40, 0.40, 0.42), shoes=(0.62, 0.59, 0.50), collar=(0.82, 0.64, 0.20),
                        hat="flatcap", cap=(0.45, 0.45, 0.47)),
})


# 적: 시험용 임시 모델 (docs/art/characters/<이름>/ 그림의 대표 색). 모자는 납작모자 모양을 색만 바꿔 쓴다.
ENEMIES = {
    "Constable":         _simple("순사", 1.72, 1.02, jacket=(0.13, 0.16, 0.28), pants=(0.13, 0.16, 0.28),
                                 wraps=(0.12, 0.14, 0.24), shoes=(0.07, 0.06, 0.06), collar=(0.13, 0.16, 0.28),
                                 hat="flatcap", cap=(0.12, 0.15, 0.27)),
    "MilitaryPolice":    _simple("헌병", 1.74, 1.08, jacket=(0.72, 0.58, 0.24), pants=(0.70, 0.56, 0.23),
                                 wraps=(0.08, 0.07, 0.06), shoes=(0.07, 0.06, 0.06), collar=(0.65, 0.13, 0.13),
                                 pants_shape="knickerbocker", hat="flatcap", cap=(0.68, 0.55, 0.22)),
    "Spy":               _simple("밀정", 1.70, 0.98, jacket=(0.34, 0.34, 0.35), pants=(0.32, 0.32, 0.33),
                                 wraps=(0.18, 0.18, 0.19), shoes=(0.07, 0.06, 0.06), collar=(0.86, 0.86, 0.84),
                                 pants_shape="knickerbocker", hat="flatcap", cap=(0.08, 0.08, 0.08)),
    "CheckpointOfficer": _simple("검문 장교", 1.73, 1.04, jacket=(0.12, 0.15, 0.30), pants=(0.12, 0.15, 0.30),
                                 wraps=(0.12, 0.15, 0.30), shoes=(0.06, 0.05, 0.05), collar=(0.82, 0.66, 0.25),
                                 hat="flatcap", cap=(0.12, 0.15, 0.30)),
    "Detective":         _simple("고등계 형사", 1.72, 1.0, jacket=(0.31, 0.31, 0.32), pants=(0.30, 0.30, 0.31),
                                 wraps=(0.10, 0.10, 0.10), shoes=(0.07, 0.06, 0.06), collar=(0.88, 0.88, 0.86),
                                 pants_shape="knickerbocker"),
}

# 하얼빈역(1909) 적: 시험용 임시 모델. 색은 [대용·창작] — 1909년 컬러 자료가 없어 제복 체계의 대표 색만 따름.
#  러시아 헌병: 철도 헌병의 짙은 청색 상의 + "헌병 하늘색" 깃·모자 띠, 승마바지와 검은 장화
#  러시아 의장대: 10월 하얼빈이라 회갈색 외투 차림, 붉은 깃(견장 색 대용), 카키 모자, 검은 장화
#  일본 총영사관 경찰: 검은 제복 + 금색 단추 한 줄, 검은 모자에 노란 띠 (순사 Constable의 감색과 구별)
ENEMIES.update({
    "RussianGendarme": _simple("러시아 헌병", 1.76, 1.06, jacket=(0.14, 0.20, 0.38), pants=(0.14, 0.20, 0.38),
                               wraps=(0.06, 0.05, 0.05), shoes=(0.06, 0.05, 0.05), collar=(0.45, 0.70, 0.82),
                               pants_shape="knickerbocker", hat="flatcap", cap=(0.14, 0.20, 0.38),
                               band=(0.45, 0.70, 0.82), buttons=(0.80, 0.80, 0.78)),
    "HonorGuard":      _simple("러시아 의장대", 1.78, 1.08, jacket=(0.44, 0.40, 0.34), pants=(0.44, 0.40, 0.34),
                               wraps=(0.06, 0.05, 0.05), shoes=(0.06, 0.05, 0.05), collar=(0.66, 0.14, 0.13),
                               hat="flatcap", cap=(0.40, 0.42, 0.30), band=(0.66, 0.14, 0.13),
                               buttons=(0.78, 0.66, 0.30)),
    "ConsulatePolice": _simple("총영사관 경찰", 1.70, 1.0, jacket=(0.07, 0.07, 0.08), pants=(0.07, 0.07, 0.08),
                               wraps=(0.07, 0.07, 0.08), shoes=(0.05, 0.04, 0.04), collar=(0.07, 0.07, 0.08),
                               hat="flatcap", cap=(0.07, 0.07, 0.08), band=(0.82, 0.66, 0.24),
                               buttons=(0.82, 0.66, 0.24)),
})
CHARACTERS.update(ENEMIES)

# NPC (협력자·실존 인물): 시험용 임시 모델. 폴더 Assets/_Project/Art/Characters/Npcs/<이름>/
#  뱃사공: 결정 기록(12-15)대로 겨울 압록강 썰매꾼 차림 — 솜 넣은 짙은 갈색 겉옷, 털모자, 각반
#  연락원: 1920 안동 거리의 평범한 조선인 — 흰 바지저고리 위 회색 두루마기 색, 검은 모자
#  안중근: 1909.10 하얼빈 — 짙은 외투와 헌팅캡 [대용·창작: 당일 옷 색은 확인하지 못함]
#  가와카미 총영사: 환영 행사의 서양 정장과 높은 모자 [대용·창작]
#  실존 인물은 얼굴을 닮게 만들지 않는다 (임시 모델은 얼굴 묘사 없음).
NPCS = {
    "Boatman":    _simple("뱃사공", 1.68, 1.10, jacket=(0.30, 0.22, 0.15), pants=(0.36, 0.30, 0.24),
                          wraps=(0.55, 0.50, 0.42), shoes=(0.25, 0.20, 0.16), collar=(0.62, 0.56, 0.46),
                          pants_shape="knickerbocker", hat="furhat", cap=(0.42, 0.32, 0.22)),
    "Contact":    _simple("연락원", 1.69, 0.96, jacket=(0.55, 0.56, 0.57), pants=(0.88, 0.86, 0.80),
                          wraps=(0.82, 0.80, 0.74), shoes=(0.20, 0.18, 0.16), collar=(0.90, 0.89, 0.85),
                          pants_shape="knickerbocker", hat="flatcap", cap=(0.12, 0.12, 0.12)),
    "AnJunggeun": _simple("안중근", 1.70, 1.0, jacket=(0.16, 0.15, 0.15), pants=(0.18, 0.17, 0.17),
                          wraps=(0.18, 0.17, 0.17), shoes=(0.07, 0.06, 0.06), collar=(0.85, 0.84, 0.80),
                          hat="flatcap", cap=(0.22, 0.20, 0.18), buttons=(0.10, 0.09, 0.09)),
    "Kawakami":   _simple("가와카미 총영사", 1.66, 1.02, jacket=(0.06, 0.06, 0.07), pants=(0.30, 0.30, 0.32),
                          wraps=(0.30, 0.30, 0.32), shoes=(0.04, 0.04, 0.04), collar=(0.92, 0.92, 0.90),
                          hat="tophat", cap=(0.05, 0.05, 0.06), buttons=(0.70, 0.62, 0.35)),
}
# 2026-12-18 NPC (결정 기록 12-18 순서). 실존 인물은 사진 없이 기록된 나이·직업에 맞춘 복장·체격으로 [창작].
#  쇼 (1920, 40세, 1880년생): 이륭양행을 운영한 무역 상인 — 겨울 서양식 외투·조끼, 중절모
#  김성백 (1909, 32세): 러시아 국적, 건축 청부업자 — 갈색 서양 정장, 검은 중절모
#  유동하 (1909, 18세): 통역·연락을 맡은 앳된 청년 — 작은 체격, 감색 웃옷, 회색 헌팅캡
#  우덕순 (1909, 1880년생): 블라디보스토크 연초 행상 — 짙은 작업 웃옷, 헌팅캡
#  조도선 (1909, 1879년생): 세탁업·러시아어 통역 — 러시아식 솜외투, 털모자
#  한인 마부 [창작, 협력자]: 짙은 감색 솜옷, 검은 털모자, 각반 — 뱃사공(갈색)과 구별
#  신의주 접선 후보 둘 [창작]: 진짜·밀정이 겉모습으로 드러나지 않게 **같은 옷·같은 키**, 등짐만 다름(보따리 / 지게)
_LIAISON = dict(jacket=(0.46, 0.44, 0.41), pants=(0.80, 0.78, 0.72), wraps=(0.66, 0.64, 0.58),
                shoes=(0.30, 0.25, 0.20), collar=(0.86, 0.85, 0.80), pants_shape="knickerbocker")
NPCS.update({
    "Shaw":         _simple("조지 L. 쇼", 1.76, 1.02, jacket=(0.20, 0.20, 0.22), pants=(0.30, 0.30, 0.32),
                            wraps=(0.30, 0.30, 0.32), shoes=(0.08, 0.06, 0.05), collar=(0.92, 0.92, 0.90),
                            hair=(0.18, 0.13, 0.09), skin=(0.85, 0.68, 0.56), hat="fedora",
                            cap=(0.32, 0.29, 0.25), band=(0.12, 0.10, 0.09), buttons=(0.12, 0.12, 0.12)),
    "KimSeongbaek": _simple("김성백", 1.70, 1.0, jacket=(0.33, 0.24, 0.17), pants=(0.33, 0.24, 0.17),
                            wraps=(0.33, 0.24, 0.17), shoes=(0.07, 0.06, 0.05), collar=(0.90, 0.89, 0.85),
                            hat="fedora", cap=(0.11, 0.10, 0.10), band=(0.30, 0.22, 0.14),
                            buttons=(0.15, 0.11, 0.08)),
    "YuDongha":     _simple("유동하", 1.63, 0.88, jacket=(0.15, 0.17, 0.25), pants=(0.30, 0.30, 0.32),
                            wraps=(0.30, 0.30, 0.32), shoes=(0.08, 0.07, 0.06), collar=(0.90, 0.89, 0.85),
                            hat="flatcap", cap=(0.38, 0.38, 0.39)),
    "UDeoksun":     _simple("우덕순", 1.68, 1.02, jacket=(0.27, 0.26, 0.20), pants=(0.22, 0.21, 0.18),
                            wraps=(0.22, 0.21, 0.18), shoes=(0.10, 0.08, 0.06), collar=(0.70, 0.68, 0.62),
                            hat="flatcap", cap=(0.17, 0.16, 0.14)),
    "JoDoseon":     _simple("조도선", 1.72, 1.04, jacket=(0.30, 0.33, 0.37), pants=(0.20, 0.20, 0.22),
                            wraps=(0.20, 0.20, 0.22), shoes=(0.07, 0.06, 0.05), collar=(0.55, 0.50, 0.42),
                            hat="furhat", cap=(0.27, 0.21, 0.15)),
    "Coachman":     _simple("한인 마부", 1.70, 1.10, jacket=(0.15, 0.16, 0.21), pants=(0.32, 0.28, 0.23),
                            wraps=(0.55, 0.50, 0.42), shoes=(0.20, 0.16, 0.12), collar=(0.62, 0.56, 0.46),
                            pants_shape="knickerbocker", hat="furhat", cap=(0.11, 0.10, 0.10)),
    "LiaisonMerchant": _simple("장사꾼 차림의 사내", 1.68, 1.0, back="bundle", **_LIAISON),
    "LiaisonPorter":   _simple("지게꾼 차림의 사내", 1.68, 1.0, back="jige", **_LIAISON),
})
CHARACTERS.update(NPCS)

BASE_HEIGHT = 1.72

# ─────────────────────────────────────────────────────────────
# 뼈대 — 모든 인물 공통 (Unity Humanoid 자동 매핑 이름)
# (이름, 머리, 꼬리, 부모)  ※ 인물의 왼쪽 = +X
# ─────────────────────────────────────────────────────────────

def bone_layout():
    L = []
    def add(name, head, tail, parent):
        L.append((name, Vector(head), Vector(tail), parent))

    add("Hips",  (0, 0, 0.92), (0, 0, 1.02), None)
    add("Spine", (0, 0, 1.02), (0, 0, 1.18), "Hips")
    add("Chest", (0, 0, 1.18), (0, 0, 1.36), "Spine")
    add("UpperChest", (0, 0, 1.36), (0, 0, 1.44), "Chest")
    add("Neck",  (0, 0, 1.44), (0, 0, 1.52), "UpperChest")
    add("Head",  (0, 0, 1.52), (0, 0, 1.72), "Neck")
    for side, s in (("Left", 1), ("Right", -1)):
        add(f"{side}Shoulder", (0.03 * s, 0, 1.40), (0.16 * s, 0, 1.41), "UpperChest")
        add(f"{side}UpperArm", (0.16 * s, 0, 1.41), (0.45 * s, 0, 1.405), f"{side}Shoulder")
        add(f"{side}LowerArm", (0.45 * s, 0, 1.405), (0.69 * s, 0, 1.40), f"{side}UpperArm")
        add(f"{side}Hand",     (0.69 * s, 0, 1.40), (0.86 * s, 0, 1.40), f"{side}LowerArm")
        add(f"{side}UpperLeg", (0.10 * s, 0, 0.90), (0.10 * s, 0.005, 0.49), "Hips")
        add(f"{side}LowerLeg", (0.10 * s, 0.005, 0.49), (0.10 * s, 0.01, 0.09), f"{side}UpperLeg")
        add(f"{side}Foot",     (0.10 * s, 0.01, 0.09), (0.10 * s, -0.09, 0.035), f"{side}LowerLeg")
        add(f"{side}Toes",     (0.10 * s, -0.09, 0.035), (0.10 * s, -0.16, 0.035), f"{side}Foot")
    return L


# ─────────────────────────────────────────────────────────────
# 도우미
# ─────────────────────────────────────────────────────────────

def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    scene.unit_settings.scale_length = 1.0


def srgb_to_linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def make_material(name, rgb, roughness=0.85):
    """rgb는 그림에서 고른 sRGB 색. Blender에는 선형 값으로 넣는다."""
    rgb = tuple(srgb_to_linear(c) for c in rgb)
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    try:
        m.use_nodes = True
    except Exception:
        pass
    bsdf = m.node_tree.nodes.get("Principled BSDF") if m.node_tree else None
    if bsdf is not None:
        bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
        bsdf.inputs["Roughness"].default_value = roughness
    m.diffuse_color = (*rgb, 1.0)
    return m


def link(ob):
    bpy.context.scene.collection.objects.link(ob)
    return ob


def skin_object(name, verts, edges, radii, root=0, subdiv=1):
    """꼭짓점·선·반지름으로 Skin 모디파이어 메시를 만들고 적용한 결과를 돌려준다."""
    me = bpy.data.meshes.new(name)
    me.from_pydata([Vector(v) for v in verts], edges, [])
    me.update()
    ob = link(bpy.data.objects.new(name, me))

    mod = ob.modifiers.new("Skin", 'SKIN')
    mod.use_smooth_shade = True
    mod.branch_smoothing = 0.6
    if not me.skin_vertices:
        me.skin_vertices.new()
    layer = me.skin_vertices[0].data
    for i, r in enumerate(radii):
        if not isinstance(r, (tuple, list)):
            r = (r, r)
        layer[i].radius = r
        layer[i].use_root = (i == root)

    if subdiv:
        sub = ob.modifiers.new("Subdiv", 'SUBSURF')
        sub.levels = subdiv
        sub.render_levels = subdiv

    apply_modifiers(ob)
    return ob


def apply_modifiers(ob):
    dg = bpy.context.evaluated_depsgraph_get()
    ev = ob.evaluated_get(dg)
    new_me = bpy.data.meshes.new_from_object(ev)
    old = ob.data
    ob.modifiers.clear()
    ob.data = new_me
    new_me.name = old.name
    bpy.data.meshes.remove(old)


def shade_smooth(ob):
    for p in ob.data.polygons:
        p.use_smooth = True


def scale_object(ob, sx, sy, sz):
    for v in ob.data.vertices:
        v.co.x *= sx
        v.co.y *= sy
        v.co.z *= sz


# ─────────────────────────────────────────────────────────────
# 몸체 (옷 모양 포함)
# ─────────────────────────────────────────────────────────────

def build_body(cfg):
    b = cfg.get("build", 1.0)
    V, E, R = [], [], []

    def v(co, r):
        V.append(co)
        R.append(r)
        return len(V) - 1

    def chain(*ids):
        for a, c in zip(ids, ids[1:]):
            E.append((a, c))

    # 몸통·머리
    pelvis = v((0, 0, 0.90), (0.15 * b, 0.10 * b))
    waist = v((0, 0, 1.04), (0.14 * b, 0.092 * b))
    chest = v((0, 0, 1.24), (0.165 * b, 0.105 * b))
    upper = v((0, 0, 1.37), (0.175 * b, 0.10 * b))
    neck = v((0, 0, 1.465), 0.05)
    headb = v((0, -0.012, 1.53), (0.062, 0.068))     # 턱
    headm = v((0, -0.004, 1.615), (0.098, 0.108))
    headt = v((0, 0.004, 1.695), (0.072, 0.078))
    chain(pelvis, waist, chest, upper, neck, headb, headm, headt)

    # 팔 (누빔 저고리 소매가 두툼하다)
    for s in (1, -1):
        sh = v((0.19 * s * b, 0, 1.395), 0.078 * b)
        el = v((0.45 * s, 0, 1.40), 0.058)
        cuff = v((0.665 * s, 0, 1.40), 0.05)
        wr = v((0.695 * s, 0, 1.40), 0.033)
        hd = v((0.775 * s, 0, 1.40), (0.044, 0.02))
        tip = v((0.855 * s, 0, 1.40), (0.034, 0.014))
        chain(upper, sh, el, cuff, wr, hd, tip)

    # 다리
    for s in (1, -1):
        hip = v((0.10 * s, 0, 0.86), 0.105 * b)
        if cfg.get("pants") == "knickerbocker":
            th = v((0.105 * s, 0, 0.70), 0.102)
            bulge = v((0.105 * s, 0.003, 0.56), 0.092)   # 무릎 위로 부풀었다가
            gather = v((0.10 * s, 0.005, 0.47), 0.056)   # 무릎 아래서 오므림
        else:
            th = v((0.10 * s, 0, 0.70), 0.085)
            bulge = v((0.10 * s, 0.003, 0.56), 0.068)
            gather = v((0.10 * s, 0.005, 0.47), 0.058)
        shin = v((0.10 * s, 0.008, 0.30), 0.056)
        ank = v((0.10 * s, 0.01, 0.125), 0.048)
        heel = v((0.10 * s, 0.012, 0.05), (0.052, 0.045))
        toe = v((0.10 * s, -0.135, 0.04), (0.048, 0.032))
        chain(pelvis, hip, th, bulge, gather, shin, ank, heel, toe)

    ob = skin_object("Body", V, E, R, root=pelvis, subdiv=0)
    shade_smooth(ob)
    return ob


def subdivide(ob, levels=1):
    """재질을 나눈 뒤에 부드럽게: 재질 경계가 거친 면의 고리를 따라가므로 깔끔하다."""
    sub = ob.modifiers.new("Subdiv", 'SUBSURF')
    sub.levels = levels
    sub.render_levels = levels
    apply_modifiers(ob)
    shade_smooth(ob)


def assign_body_materials(ob, mats, cfg):
    """면 위치로 부위별 재질을 나눈다."""
    me = ob.data
    names = list(mats.keys())
    for m in mats.values():
        me.materials.append(m)
    idx = {n: i for i, n in enumerate(names)}

    for p in me.polygons:
        c = p.center
        ax = abs(c.x)
        if ax > 0.685:
            part = "skin"                      # 손
        elif c.z > 1.505 and ax < 0.13:
            # 머리: 뒤통수·옆머리 위쪽은 머리카락
            part = "hair" if (c.z > 1.585 and (c.y > -0.035 or ax > 0.075)) else "skin"
        elif c.z > 1.475 and ax < 0.10:
            part = "skin"                      # 목
        elif c.z > 1.40 and ax < 0.10:
            part = "collar"                    # 깃
        elif ax > 0.155 and c.z > 1.30:
            part = "jacket"                    # 소매
        elif c.z > 0.93 and ax < 0.19:
            part = "jacket"                    # 몸통 (조끼에 가려짐)
        elif c.z > 0.47:
            part = "pants"
        elif c.z > 0.125:
            part = "wraps"                     # 정강이: 각반·스타킹·바짓단 (인물마다 색 지정)
        else:
            part = "shoes"
        p.material_index = idx[part]


# ─────────────────────────────────────────────────────────────
# 덧옷·모자
# ─────────────────────────────────────────────────────────────

def build_vest(cfg, mats):
    b = cfg.get("build", 1.0)
    V = [(0, 0, 0.815), (0, 0, 1.00), (0, 0, 1.22), (0, 0, 1.36), (0, 0, 1.415)]
    R = [(0.168 * b, 0.122 * b), (0.158 * b, 0.112 * b), (0.182 * b, 0.122 * b),
         (0.186 * b, 0.112 * b), (0.12 * b, 0.08 * b)]
    E = [(0, 1), (1, 2), (2, 3), (3, 4)]
    ob = skin_object("Vest", V, E, R, root=0, subdiv=2)
    shade_smooth(ob)
    ob.data.materials.append(mats["vest"])

    # 앞섶 단추 세 개
    parts = [ob]
    for z in (1.20, 1.11, 1.02):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=0.012,
                                             location=(0.0, -0.127 * b, z))
        btn = bpy.context.active_object
        btn.scale = (1.4, 0.6, 0.9)
        bpy.ops.object.transform_apply(scale=True)
        btn.data.materials.append(mats["button"])
        parts.append(btn)
    return join(parts, "Vest")


def build_flatcap(mats):
    if "cap" not in mats:
        raise KeyError("flatcap에는 colors['cap']이 필요하다")
    parts = []
    # 크라운: 앞쪽으로 살짝 쏠린 납작한 둥근 모자
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, radius=1.0,
                                         location=(0, -0.012, 1.672))
    crown = bpy.context.active_object
    crown.scale = (0.112, 0.124, 0.062)
    bpy.ops.object.transform_apply(scale=True)
    # 아래 절반을 잘라 머리에 얹힌 모양으로
    bm = bmesh.new()
    bm.from_mesh(crown.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < 1.646], context='VERTS')
    bm.to_mesh(crown.data)
    bm.free()
    sol = crown.modifiers.new("Solid", 'SOLIDIFY')
    sol.thickness = 0.012
    apply_modifiers(crown)
    parts.append(crown)

    # 머리띠 부분
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=1.0, depth=0.03, location=(0, -0.006, 1.645))
    band = bpy.context.active_object
    band.scale = (0.1, 0.11, 1.0)
    bpy.ops.object.transform_apply(scale=True)
    parts.append(band)

    # 앞챙
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=1.0, depth=0.008, location=(0, -0.095, 1.632))
    brim = bpy.context.active_object
    brim.scale = (0.085, 0.06, 1.0)
    brim.rotation_euler = (math.radians(-12), 0, 0)
    bpy.ops.object.transform_apply(scale=True, rotation=True)
    bm = bmesh.new()
    bm.from_mesh(brim.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.y > -0.075], context='VERTS')
    bm.to_mesh(brim.data)
    bm.free()
    parts.append(brim)

    for p in parts:
        p.data.materials.clear()
        p.data.materials.append(mats["band"] if (p is band and "band" in mats) else mats["cap"])
        shade_smooth(p)
    return join(parts, "Cap")


def build_furhat(mats):
    """털모자: 머리를 덮는 둥근 통 모양 (겨울 만주 차림)."""
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=1.0, depth=0.12, location=(0, 0.004, 1.695))
    body = bpy.context.active_object
    body.scale = (0.112, 0.122, 1.0)
    bpy.ops.object.transform_apply(scale=True)
    bev = body.modifiers.new("Bevel", 'BEVEL')
    bev.width = 0.025
    bev.segments = 3
    apply_modifiers(body)
    body.data.materials.append(mats["cap"])
    shade_smooth(body)
    return join([body], "Cap")


def build_tophat(mats):
    """높은 서양 모자(실크해트): 챙 + 높은 통. band 색이 있으면 띠를 두른다."""
    parts = []
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=1.0, depth=0.008, location=(0, 0.0, 1.672))
    brim = bpy.context.active_object
    brim.scale = (0.14, 0.15, 1.0)
    bpy.ops.object.transform_apply(scale=True)
    parts.append(brim)
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=1.0, depth=0.15, location=(0, 0.0, 1.75))
    crown = bpy.context.active_object
    crown.scale = (0.088, 0.096, 1.0)
    bpy.ops.object.transform_apply(scale=True)
    parts.append(crown)
    band = None
    if "band" in mats:
        bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=1.0, depth=0.03, location=(0, 0.0, 1.692))
        band = bpy.context.active_object
        band.scale = (0.091, 0.099, 1.0)
        bpy.ops.object.transform_apply(scale=True)
        parts.append(band)
    for p in parts:
        p.data.materials.append(mats["band"] if p is band else mats["cap"])
        shade_smooth(p)
    return join(parts, "Cap")


def build_fedora(mats):
    """중절모: 넓은 챙 + 가운데가 눌린 낮은 통. band 색이 있으면 띠를 두른다."""
    parts = []
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=1.0, depth=0.008, location=(0, 0.0, 1.668))
    brim = bpy.context.active_object
    brim.scale = (0.15, 0.165, 1.0)
    bpy.ops.object.transform_apply(scale=True)
    parts.append(brim)
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=1.0, depth=0.10, location=(0, 0.0, 1.72))
    crown = bpy.context.active_object
    crown.scale = (0.088, 0.098, 1.0)
    bpy.ops.object.transform_apply(scale=True)
    bev = crown.modifiers.new("Bevel", 'BEVEL')
    bev.width = 0.02
    bev.segments = 3
    apply_modifiers(crown)
    # 위를 앞뒤로 눌러 가운데 홈
    for v in crown.data.vertices:
        if v.co.z > 1.76:
            v.co.z -= 0.012 * max(0.0, 1.0 - abs(v.co.x) / 0.05)
    parts.append(crown)
    band = None
    if "band" in mats:
        bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=1.0, depth=0.022, location=(0, 0.0, 1.683))
        band = bpy.context.active_object
        band.scale = (0.091, 0.101, 1.0)
        bpy.ops.object.transform_apply(scale=True)
        parts.append(band)
    for p in parts:
        p.data.materials.append(mats["band"] if p is band else mats["cap"])
        shade_smooth(p)
    return join(parts, "Cap")


def build_back_bundle(cfg, mats):
    """등에 진 보따리 (장사꾼). 천으로 싼 네모 짐 + 가슴 앞 매듭."""
    b = cfg.get("build", 1.0)
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0.07 * b + 0.09, 1.20))
    box = bpy.context.active_object
    box.scale = (0.34, 0.18, 0.30)
    bpy.ops.object.transform_apply(scale=True)
    bev = box.modifiers.new("Bevel", 'BEVEL')
    bev.width = 0.05
    bev.segments = 3
    apply_modifiers(box)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=6, radius=0.035,
                                         location=(0, -(0.07 * b + 0.01), 1.33))
    knot = bpy.context.active_object
    for p in (box, knot):
        p.data.materials.append(mats["back"])
        shade_smooth(p)
    return join([box, knot], "Back")


def build_jige(cfg, mats):
    """지게 (지게꾼). 두 다리 기둥이 뒤로 조금 기울고, 가로대 둘, 뒤로 뻗은 가지 둘."""
    b = cfg.get("build", 1.0)
    y0 = 0.07 * b + 0.01
    parts = []

    def rod(p0, p1, r):
        p0, p1 = Vector(p0), Vector(p1)
        d = p1 - p0
        bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=r, depth=d.length, location=(p0 + p1) / 2)
        ob = bpy.context.active_object
        ob.rotation_mode = 'QUATERNION'
        ob.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
        bpy.ops.object.transform_apply(rotation=True)
        parts.append(ob)

    for sx in (1, -1):
        rod((0.17 * sx, y0 + 0.02, 0.45), (0.15 * sx, y0 + 0.10, 1.58), 0.022)     # 다리 기둥
        rod((0.17 * sx, y0 + 0.03, 0.78), (0.17 * sx, y0 + 0.36, 0.90), 0.016)     # 뒤로 뻗은 가지
    rod((-0.17, y0 + 0.05, 0.92), (0.17, y0 + 0.05, 0.92), 0.016)                 # 가로대
    rod((-0.16, y0 + 0.08, 1.32), (0.16, y0 + 0.08, 1.32), 0.016)
    for p in parts:
        p.data.materials.append(mats["back"])
        shade_smooth(p)
    return join(parts, "Back")


def build_front_buttons(cfg, mats):
    """앞섶 단추 한 줄 (제복). 몸통 앞면(-Y)에 붙인다."""
    b = cfg.get("build", 1.0)
    parts = []
    # (높이, 그 높이의 몸통 앞뒤 반지름) — build_body의 waist·chest·upper 값 사이
    for z, ry in ((1.33, 0.102), (1.25, 0.105), (1.17, 0.101), (1.09, 0.096), (1.01, 0.092)):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=0.011,
                                             location=(0.0, -(ry * b + 0.004), z))
        btn = bpy.context.active_object
        btn.scale = (1.0, 0.55, 1.0)
        bpy.ops.object.transform_apply(scale=True)
        btn.data.materials.append(mats["button"])
        shade_smooth(btn)
        parts.append(btn)
    return join(parts, "Buttons")


def build_face(mats):
    """위에서 내려다봐도 앞뒤가 구분되도록 눈썹·눈·코만 작게."""
    parts = []
    for s in (1, -1):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=0.009,
                                             location=(0.035 * s, -0.104, 1.612))
        eye = bpy.context.active_object
        eye.scale = (1.3, 0.5, 0.8)
        bpy.ops.object.transform_apply(scale=True)
        eye.data.materials.append(mats["hair"])
        parts.append(eye)

        bpy.ops.mesh.primitive_cube_add(size=1, location=(0.037 * s, -0.104, 1.634))
        brow = bpy.context.active_object
        brow.scale = (0.028, 0.006, 0.006)
        brow.rotation_euler = (0, math.radians(-8 * s), 0)
        bpy.ops.object.transform_apply(scale=True, rotation=True)
        brow.data.materials.append(mats["hair"])
        parts.append(brow)

    bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=0.013, location=(0, -0.108, 1.59))
    nose = bpy.context.active_object
    nose.scale = (0.9, 1.0, 1.3)
    bpy.ops.object.transform_apply(scale=True)
    nose.data.materials.append(mats["skin"])
    parts.append(nose)

    for p in parts:
        shade_smooth(p)
    return join(parts, "Face")


def join(objects, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    if len(objects) > 1:
        bpy.ops.object.join()
    ob = bpy.context.active_object
    ob.name = name
    ob.data.name = name
    return ob


# ─────────────────────────────────────────────────────────────
# 뼈대·웨이트
# ─────────────────────────────────────────────────────────────

def build_armature(name, scale):
    arm = bpy.data.armatures.new(name)
    ob = link(bpy.data.objects.new(name, arm))
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm.edit_bones
    for bname, head, tail, parent in bone_layout():
        b = eb.new(bname)
        b.head = head * scale
        b.tail = tail * scale
        b.roll = 0.0
        if parent:
            b.parent = eb[parent]
            b.use_connect = (b.head - eb[parent].tail).length < 1e-4
    bpy.ops.object.mode_set(mode='OBJECT')
    return ob


def point_segment_distance(p, a, b):
    ab = b - a
    t = 0.0 if ab.length_squared == 0 else max(0.0, min(1.0, (p - a).dot(ab) / ab.length_squared))
    return (p - (a + ab * t)).length


def auto_weights(mesh_ob, arm_ob, allowed=None, rigid=None, max_influences=3, power=5.0):
    """
    각 꼭짓점을 가장 가까운 뼈 선분들에 거리 기반으로 묶는다.
    rigid: 이 뼈 하나에만 100% (모자 등)
    allowed: 이 뼈들 중에서만 고른다 (조끼가 팔에 끌려가지 않도록)
    """
    bones = [(b.name, arm_ob.matrix_world @ b.head_local, arm_ob.matrix_world @ b.tail_local)
             for b in arm_ob.data.bones]
    if allowed:
        bones = [b for b in bones if b[0] in allowed]

    groups = {}
    def group(n):
        if n not in groups:
            groups[n] = mesh_ob.vertex_groups.get(n) or mesh_ob.vertex_groups.new(name=n)
        return groups[n]

    mw = mesh_ob.matrix_world
    for v in mesh_ob.data.vertices:
        if rigid:
            group(rigid).add([v.index], 1.0, 'REPLACE')
            continue
        p = mw @ v.co
        scored = sorted(((point_segment_distance(p, h, t), n) for n, h, t in bones))[:max_influences]
        ws = [(n, 1.0 / (max(d, 1e-4) ** power)) for d, n in scored]
        total = sum(w for _, w in ws)
        for n, w in ws:
            w /= total
            if w > 0.01:
                group(n).add([v.index], w, 'REPLACE')


def bind(mesh_ob, arm_ob):
    mesh_ob.parent = arm_ob
    mod = mesh_ob.modifiers.new("Armature", 'ARMATURE')
    mod.object = arm_ob


# ─────────────────────────────────────────────────────────────
# 전체 만들기·내보내기
# ─────────────────────────────────────────────────────────────

TORSO_BONES = {"Hips", "Spine", "Chest", "UpperChest"}


def build_character(key):
    cfg = CHARACTERS[key]
    reset_scene()
    mats = {n: make_material(f"{key}_{n}", rgb, 0.9 if n not in ("button",) else 0.5)
            for n, rgb in cfg["colors"].items()}

    body = build_body(cfg)
    body_mats = {k: mats[k] for k in ("skin", "hair", "collar", "jacket", "pants", "wraps", "shoes")}
    assign_body_materials(body, body_mats, cfg)
    subdivide(body, 1)

    extras = []
    if cfg.get("vest"):
        extras.append(("vest", build_vest(cfg, mats)))
    if cfg.get("hat") == "flatcap":
        extras.append(("hat", build_flatcap(mats)))
    elif cfg.get("hat") == "furhat":
        extras.append(("hat", build_furhat(mats)))
    elif cfg.get("hat") == "tophat":
        extras.append(("hat", build_tophat(mats)))
    elif cfg.get("hat") == "fedora":
        extras.append(("hat", build_fedora(mats)))
    if cfg.get("back") == "bundle":
        extras.append(("back", build_back_bundle(cfg, mats)))
    elif cfg.get("back") == "jige":
        extras.append(("back", build_jige(cfg, mats)))
    if cfg.get("front_buttons"):
        extras.append(("buttons", build_front_buttons(cfg, mats)))
    extras.append(("face", build_face(mats)))

    # 키에 맞춰 전체 크기 조정 (뼈대도 같은 배율)
    s = cfg.get("height", BASE_HEIGHT) / BASE_HEIGHT
    for ob in [body] + [e for _, e in extras]:
        scale_object(ob, s, s, s)

    arm = build_armature(f"{key}_Armature", s)

    auto_weights(body, arm)
    for kind, ob in extras:
        if kind in ("vest", "buttons"):
            auto_weights(ob, arm, allowed=TORSO_BONES)
        elif kind == "back":
            auto_weights(ob, arm, rigid="UpperChest")
        else:
            auto_weights(ob, arm, rigid="Head")

    # 하나의 메시로 합친다 (Unity에서 SkinnedMeshRenderer 하나)
    mesh = join([body] + [e for _, e in extras], f"{key}_Mesh")
    bind(mesh, arm)
    arm.name = key  # FBX 최상위 이름 = 인물 이름
    return arm, mesh


def export_fbx(arm, mesh, path):
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={'ARMATURE', 'MESH'},
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        use_armature_deform_only=True,
        add_leaf_bones=False,
        primary_bone_axis='Y',
        secondary_bone_axis='X',
        bake_anim=False,
        mesh_smooth_type='FACE',
        use_mesh_modifiers=True,
        path_mode='AUTO',
    )


def main(argv):
    key = argv[0] if argv else CHARACTER
    fbx = argv[1] if len(argv) > 1 else None
    blend = argv[2] if len(argv) > 2 else None
    arm, mesh = build_character(key)
    if fbx:
        export_fbx(arm, mesh, fbx)
    if blend:
        bpy.ops.wm.save_as_mainfile(filepath=blend)
    return arm, mesh


# Blender 앱에서 Run Script로 돌릴 때 만들 인물
CHARACTER = "Kang"

if __name__ == "__main__":
    if "--" in sys.argv:                                   # blender --background --python ... -- 인자
        args = sys.argv[sys.argv.index("--") + 1:]
    elif sys.argv and sys.argv[0].endswith(".py"):         # python build_character.py 인자
        args = sys.argv[1:]
    else:                                                  # Blender 앱의 Run Script
        args = []
    main(args)
