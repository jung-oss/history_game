# 한국사 첩보 게임 — Blender 공용 키트 생성 함수
# 좌표 규칙: Blender X = Unity X(동), Blender Y = Unity Z(북), Blender Z = 위. 1 = 1m.
# Unity 쪽 "아트 입히기"가 Axis_* 표지로 축을 맞추므로, FBX 내보내기 축 설정에 기대지 않는다.
# 이름 규칙 (Unity가 읽는다):
#   Solid_*     : 충돌체를 붙이고 NavMesh를 다시 굽는다 (걸어 들어갈 수 없는 건물·더미)
#   Cutaway_*   : 영웅이 건물 안에 들어가면 숨긴다 (지붕·2층)
#   Occluder_*  : 영웅이 건물 북쪽 뒤(카메라 반대편)에 있으면 숨긴다 (높은 건물의 위층)
#   Lamp_*      : 그 자리에 등불 점광원을 놓는다
#   Axis_*      : 축 맞춤 표지 (Unity에서 숨김)
#   그 밖       : 보이기만 하는 장식 (충돌 없음)
import bpy, bmesh, math, random
from mathutils import Vector, Matrix

random.seed(1920)

# ───────── 재질 ─────────
PALETTE = {
    "M_Snow": (0.86, 0.89, 0.93), "M_SnowDirty": (0.62, 0.63, 0.66),
    "M_GreyBrick": (0.36, 0.36, 0.38), "M_GreyBrickDark": (0.25, 0.25, 0.27),
    "M_RoofTile": (0.11, 0.11, 0.13), "M_RedBrick": (0.42, 0.18, 0.13),
    "M_Stone": (0.46, 0.45, 0.42), "M_StoneDark": (0.30, 0.29, 0.28),
    "M_Plaster": (0.74, 0.71, 0.64), "M_Wood": (0.34, 0.23, 0.15),
    "M_WoodDark": (0.19, 0.12, 0.08), "M_WoodPlank": (0.43, 0.33, 0.23),
    "M_Iron": (0.14, 0.15, 0.17), "M_Rail": (0.50, 0.50, 0.52),
    "M_Ice": (0.66, 0.75, 0.82), "M_IceThin": (0.30, 0.40, 0.48), "M_WaterDark": (0.03, 0.06, 0.09),
    "M_Dirt": (0.33, 0.28, 0.23), "M_GroundSnow": (0.70, 0.72, 0.75), "M_Earth": (0.30, 0.26, 0.21),
    "M_Window_Lit": (1.0, 0.70, 0.36), "M_Window_Dark": (0.07, 0.09, 0.13),
    "M_Cloth_Red": (0.55, 0.12, 0.10), "M_Cloth_Yellow": (0.76, 0.60, 0.16),
    "M_Cloth_Navy": (0.12, 0.16, 0.30), "M_Log": (0.45, 0.33, 0.22), "M_LogEnd": (0.66, 0.53, 0.36),
    "M_Sack": (0.56, 0.49, 0.37), "M_Lantern": (1.0, 0.72, 0.38), "M_Pine": (0.10, 0.18, 0.14),
    "M_Reed": (0.55, 0.47, 0.32), "M_Marker": (1.0, 0.0, 1.0),
    # K4 러시아식·하얼빈 (2026-12-15 추가)
    "M_PlasterOchre": (0.60, 0.48, 0.30), "M_PlasterCream": (0.78, 0.72, 0.58), "M_RoofGreen": (0.10, 0.22, 0.18),
    "M_Cobble": (0.34, 0.33, 0.31), "M_PlatformStone": (0.46, 0.44, 0.41), "M_Ballast": (0.28, 0.26, 0.24),
    "M_TrainGreen": (0.07, 0.17, 0.13), "M_TrainBlue": (0.07, 0.10, 0.22), "M_Brass": (0.55, 0.42, 0.15),
    "M_Cloth_Blue": (0.14, 0.28, 0.58), "M_LeafYellow": (0.62, 0.45, 0.10), "M_BirchBark": (0.80, 0.78, 0.72),
    "M_Horse": (0.25, 0.16, 0.10), "M_GrassDry": (0.42, 0.38, 0.22),
    # 실내 (2026-12-16, 안동 2층 집): 창호지·다다미·펠트(캉 깔개)·자기·질그릇·유리
    "M_Paper": (0.80, 0.74, 0.58), "M_Tatami": (0.52, 0.49, 0.30), "M_Felt": (0.36, 0.28, 0.20),
    "M_Porcelain": (0.80, 0.80, 0.76), "M_Pottery": (0.28, 0.18, 0.11), "M_Glass": (0.50, 0.58, 0.62),
    "M_Straw": (0.62, 0.54, 0.34), "M_Lacquer": (0.20, 0.08, 0.06),
}
EMISSIVE = {"M_Window_Lit": 3.0, "M_Lantern": 6.0}
_mats = {}

def mat(name):
    if name in _mats:
        return _mats[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    c = PALETTE[name]
    bsdf.inputs["Base Color"].default_value = (*c, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.35 if name in ("M_Ice",) else 0.85
    if name in EMISSIVE:
        bsdf.inputs["Emission Color"].default_value = (*c, 1.0)
        bsdf.inputs["Emission Strength"].default_value = EMISSIVE[name]
    m.diffuse_color = (*c, 1.0)
    _mats[name] = m
    return m


# ───────── 메시 묶음: 한 오브젝트에 여러 도형을 모은다 ─────────
class Part:
    def __init__(self, name, collection=None):
        self.name = name
        self.bm = bmesh.new()
        self.mats = []
        self.col = collection

    def _mi(self, m):
        if m not in self.mats:
            self.mats.append(m)
        return self.mats.index(m)

    def poly(self, verts, faces, m):
        mi = self._mi(m)
        vs = [self.bm.verts.new(v) for v in verts]
        for f in faces:
            try:
                face = self.bm.faces.new([vs[i] for i in f])
                face.material_index = mi
            except ValueError:
                pass
        return self

    def box(self, cx, cy, z0, sx, sy, h, m, rot=0.0):
        hx, hy = sx / 2, sy / 2
        c, s = math.cos(rot), math.sin(rot)
        pts = []
        for z in (z0, z0 + h):
            for (x, y) in ((-hx, -hy), (hx, -hy), (hx, hy), (-hx, hy)):
                pts.append((cx + x * c - y * s, cy + x * s + y * c, z))
        faces = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
        return self.poly(pts, faces, m)

    def beam(self, p1, p2, t, m):
        """두 점 사이 네모 기둥 (트러스 부재·전선대)"""
        p1, p2 = Vector(p1), Vector(p2)
        d = p2 - p1
        L = d.length
        if L < 1e-4:
            return self
        z = d.normalized()
        up = Vector((0, 0, 1)) if abs(z.z) < 0.95 else Vector((1, 0, 0))
        x = up.cross(z).normalized() * (t / 2)
        y = z.cross(x).normalized() * (t / 2)
        pts = []
        for base in (p1, p2):
            for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                pts.append(tuple(base + x * sx + y * sy))
        faces = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
        return self.poly(pts, faces, m)

    def cyl(self, p1, p2, r, m, n=8):
        p1, p2 = Vector(p1), Vector(p2)
        z = (p2 - p1).normalized()
        up = Vector((0, 0, 1)) if abs(z.z) < 0.95 else Vector((1, 0, 0))
        x = up.cross(z).normalized()
        y = z.cross(x)
        pts = []
        for base in (p1, p2):
            for i in range(n):
                a = 2 * math.pi * i / n
                pts.append(tuple(base + (x * math.cos(a) + y * math.sin(a)) * r))
        faces = [tuple(range(n - 1, -1, -1)), tuple(range(n, 2 * n))]
        for i in range(n):
            j = (i + 1) % n
            faces.append((i, j, n + j, n + i))
        return self.poly(pts, faces, m)

    def gable(self, cx, cy, z0, sx, sy, rise, m, along="x", over=0.4, snow=True):
        """맞배지붕: along 방향으로 용마루. 눈 덮개를 얇게 얹는다"""
        hx, hy = sx / 2 + over, sy / 2 + over
        if along == "x":
            pts = [(cx - hx, cy - hy, z0), (cx + hx, cy - hy, z0), (cx + hx, cy + hy, z0), (cx - hx, cy + hy, z0),
                   (cx - hx, cy, z0 + rise), (cx + hx, cy, z0 + rise)]
            faces = [(0, 1, 5, 4), (2, 3, 4, 5), (0, 4, 3), (1, 2, 5), (0, 3, 2, 1)]
        else:
            pts = [(cx - hx, cy - hy, z0), (cx + hx, cy - hy, z0), (cx + hx, cy + hy, z0), (cx - hx, cy + hy, z0),
                   (cx, cy - hy, z0 + rise), (cx, cy + hy, z0 + rise)]
            faces = [(3, 0, 4, 5), (1, 2, 5, 4), (0, 1, 4), (2, 3, 5), (0, 3, 2, 1)]
        self.poly(pts, faces, m)
        if snow:
            e = 0.06
            sp = [(x, y, z + e + (0.04 if z > z0 else 0.0)) for (x, y, z) in pts]
            # 눈은 처마 끝 조금 안쪽까지
            self.poly(sp, faces[:2], mat("M_Snow"))
        return self

    def hip(self, cx, cy, z0, sx, sy, rise, m, over=0.4, snow=True):
        hx, hy = sx / 2 + over, sy / 2 + over
        r = min(hx, hy) * 0.9
        if hx >= hy:
            top = [(cx - (hx - r), cy, z0 + rise), (cx + (hx - r), cy, z0 + rise)]
        else:
            top = [(cx, cy - (hy - r), z0 + rise), (cx, cy + (hy - r), z0 + rise)]
        pts = [(cx - hx, cy - hy, z0), (cx + hx, cy - hy, z0), (cx + hx, cy + hy, z0), (cx - hx, cy + hy, z0)] + top
        if hx >= hy:
            faces = [(0, 1, 5, 4), (2, 3, 4, 5), (3, 0, 4), (1, 2, 5)]
        else:
            faces = [(1, 2, 5, 4), (3, 0, 4, 5), (0, 1, 4), (2, 3, 5)]
        self.poly(pts, faces, m)
        if snow:
            sp = [(x, y, z + 0.07) for (x, y, z) in pts]
            self.poly(sp, faces, mat("M_Snow"))
        return self

    def build(self):
        me = bpy.data.meshes.new(self.name)
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        self.bm.to_mesh(me)
        self.bm.free()
        for m in self.mats:
            me.materials.append(m)
        ob = bpy.data.objects.new(self.name, me)
        (self.col or bpy.context.scene.collection).objects.link(ob)
        return ob


def collection(name, parent=None):
    c = bpy.data.collections.new(name)
    (parent or bpy.context.scene.collection).children.link(c)
    return c


# ───────── 창·문 (벽면에 붙는 얇은 판) ─────────
def window(p, cx, cy, z, w, h, facing, lit):
    """facing: 'N','S','E','W' 벽 바깥쪽 방향. cx,cy는 벽 바깥 면 위의 점"""
    m = mat("M_Window_Lit" if lit else "M_Window_Dark")
    d = 0.06
    if facing in ("N", "S"):
        off = d if facing == "N" else -d
        p.box(cx, cy + off / 2, z, w, abs(off), h, m)
        p.box(cx, cy + off, z - 0.08, w + 0.2, abs(off) * 1.5, 0.08, mat("M_WoodDark"))  # 창턱
    else:
        off = d if facing == "E" else -d
        p.box(cx + off / 2, cy, z, abs(off), w, h, m)
        p.box(cx + off, cy, z - 0.08, abs(off) * 1.5, w + 0.2, 0.08, mat("M_WoodDark"))


def lamp(col, name, x, y, z, post=True, hanging=False, color="M_Lantern"):
    """등불: 기둥 + 등. Lamp_ 이름은 Unity가 점광원을 붙이는 자리"""
    if post:
        p = Part(f"Deco_LampPost_{name}", col)
        p.cyl((x, y, 0), (x, y, z), 0.07, mat("M_WoodDark"), 6)
        p.box(x, y + 0.25, z - 0.05, 0.08, 0.5, 0.08, mat("M_WoodDark"))
        p.build()
        ly = y + 0.45
    else:
        ly = y
    L = Part(f"Lamp_{name}", col)
    L.box(x, ly, z - 0.55, 0.32, 0.32, 0.45, mat(color))
    L.box(x, ly, z - 0.12, 0.38, 0.38, 0.06, mat("M_WoodDark"))
    L.build()


# ───────── 건물 키트 ─────────
def k6_shop(col, name, cx, cy, sx, sy, floors=1, face="S", solid=True, sign=True, lit=0.4):
    """K6 중국식 회색 벽돌 상가: 박공벽이 솟은 맞배지붕(경산식), 세로 현판, 천 차양, 덧문"""
    p = Part(("Solid_" if solid else "Deco_") + name, col)
    h = 3.2 * floors
    p.box(cx, cy, 0, sx, sy, h, mat("M_GreyBrick"))
    p.box(cx, cy, 0, sx + 0.1, sy + 0.1, 0.45, mat("M_GreyBrickDark"))  # 아랫돌
    along = "x" if face in ("N", "S") else "y"
    rise = (sy if along == "x" else sx) * 0.32
    p.gable(cx, cy, h, sx, sy, rise, mat("M_RoofTile"), along=along, over=0.25)
    # 박공 위로 솟은 벽(풍화산장)
    if along == "x":
        for ex in (cx - sx / 2 - 0.1, cx + sx / 2 + 0.1):
            p.poly([(ex - 0.2, cy - sy / 2 - 0.3, h), (ex + 0.2, cy - sy / 2 - 0.3, h), (ex + 0.2, cy + sy / 2 + 0.3, h),
                    (ex - 0.2, cy + sy / 2 + 0.3, h), (ex - 0.2, cy, h + rise + 0.35), (ex + 0.2, cy, h + rise + 0.35)],
                   [(0, 1, 5, 4), (2, 3, 4, 5), (0, 4, 3), (1, 2, 5), (0, 3, 2, 1)], mat("M_GreyBrickDark"))
    # 정면: 문·덧문·창·현판·차양
    fy = {"S": cy - sy / 2, "N": cy + sy / 2}.get(face)
    fx = {"E": cx + sx / 2, "W": cx - sx / 2}.get(face)
    n = max(1, int((sx if along == "x" else sy) // 3))
    for i in range(n):
        t = (i + 0.5) / n - 0.5
        if along == "x":
            wx = cx + t * sx
            window(p, wx, fy, 0.5, 1.6, 2.1, face, random.random() < lit)   # 덧문 사이 가게 창
            if floors > 1:
                window(p, wx, fy, 4.0, 1.0, 1.4, face, random.random() < lit * 0.7)
        else:
            wy = cy + t * sy
            window(p, fx, wy, 0.5, 1.6, 2.1, face, random.random() < lit)
            if floors > 1:
                window(p, fx, wy, 4.0, 1.0, 1.4, face, random.random() < lit * 0.7)
    if sign:
        cloth = mat(random.choice(["M_Cloth_Yellow", "M_Cloth_Red", "M_WoodDark"]))
        if along == "x":
            off = -0.15 if face == "S" else 0.15
            p.box(cx - sx / 2 + 0.6, fy + off, 1.0, 0.45, 0.08, 1.9, cloth)          # 세로 현판
            p.box(cx, fy + off * 5, 2.55, sx * 0.9, 0.9, 0.06, mat("M_Cloth_Navy"))  # 천 차양
        else:
            off = 0.15 if face == "E" else -0.15
            p.box(fx + off, cy - sy / 2 + 0.6, 1.0, 0.08, 0.45, 1.9, cloth)
            p.box(fx + off * 5, cy, 2.55, 0.9, sy * 0.9, 0.06, mat("M_Cloth_Navy"))
    # 굴뚝 연기 자리
    p.box(cx + sx * 0.3, cy + (0.6 if along == "x" else 0), h + rise * 0.5, 0.5, 0.5, rise * 0.8 + 0.6, mat("M_GreyBrickDark"))
    return p.build()


def k5_house(col, name, cx, cy, sx, sy, floors=2, face="N", solid=True, shop=True, lit=0.45):
    """K5 일본식 목조 상점: 판자벽, 2층 처마 차양, 노렌, 기와 맞배지붕"""
    p = Part(("Solid_" if solid else "Deco_") + name, col)
    h1 = 3.0
    p.box(cx, cy, 0, sx, sy, h1, mat("M_WoodPlank"))
    along = "x" if face in ("N", "S") else "y"
    fy = {"S": cy - sy / 2, "N": cy + sy / 2}.get(face)
    fx = {"E": cx + sx / 2, "W": cx - sx / 2}.get(face)
    sgn = {"S": -1, "N": 1, "E": 1, "W": -1}[face]
    if floors > 1:
        p.box(cx, cy, h1, sx, sy, 2.6, mat("M_Plaster"))
        # 1층 차양(庇)
        if along == "x":
            p.poly([(cx - sx / 2 - 0.2, fy, h1 + 0.1), (cx + sx / 2 + 0.2, fy, h1 + 0.1),
                    (cx + sx / 2 + 0.2, fy + sgn * 1.1, h1 - 0.35), (cx - sx / 2 - 0.2, fy + sgn * 1.1, h1 - 0.35)],
                   [(0, 1, 2, 3)], mat("M_RoofTile"))
        else:
            p.poly([(fx, cy - sy / 2 - 0.2, h1 + 0.1), (fx, cy + sy / 2 + 0.2, h1 + 0.1),
                    (fx + sgn * 1.1, cy + sy / 2 + 0.2, h1 - 0.35), (fx + sgn * 1.1, cy - sy / 2 - 0.2, h1 - 0.35)],
                   [(0, 1, 2, 3)], mat("M_RoofTile"))
    top = h1 + (2.6 if floors > 1 else 0)
    rise = (sy if along == "x" else sx) * 0.28
    p.gable(cx, cy, top, sx, sy, rise, mat("M_RoofTile"), along=along, over=0.5)
    n = max(1, int((sx if along == "x" else sy) // 2.2))
    for i in range(n):
        t = (i + 0.5) / n - 0.5
        if along == "x":
            window(p, cx + t * sx, fy, 0.3, 1.5, 2.2, face, random.random() < lit)
            if floors > 1:
                window(p, cx + t * sx, fy, h1 + 0.7, 1.1, 1.2, face, random.random() < lit * 0.8)
        else:
            window(p, fx, cy + t * sy, 0.3, 1.5, 2.2, face, random.random() < lit)
            if floors > 1:
                window(p, fx, cy + t * sy, h1 + 0.7, 1.1, 1.2, face, random.random() < lit * 0.8)
    if shop:
        if along == "x":
            p.box(cx, fy + sgn * 0.12, 1.75, sx * 0.5, 0.04, 0.75, mat("M_Cloth_Navy"))   # 노렌
            p.box(cx, fy + sgn * 0.1, h1 - 0.55, sx * 0.6, 0.06, 0.4, mat("M_WoodDark"))  # 간판
        else:
            p.box(fx + sgn * 0.12, cy, 1.75, 0.04, sy * 0.5, 0.75, mat("M_Cloth_Navy"))
            p.box(fx + sgn * 0.1, cy, h1 - 0.55, 0.06, sy * 0.6, 0.4, mat("M_WoodDark"))
    return p.build()


def warehouse(col, name, cx, cy, sx, sy, h=4.0, solid=True, along="x", wall="M_WoodPlank"):
    p = Part(("Solid_" if solid else "Deco_") + name, col)
    p.box(cx, cy, 0, sx, sy, h, mat(wall))
    p.box(cx, cy, 0, sx + 0.1, sy + 0.1, 0.6, mat("M_StoneDark"))
    # 세로 띠 (판자 이음)
    if along == "x":
        for i in range(int(sx // 1.5) + 1):
            x = cx - sx / 2 + i * 1.5
            p.box(x, cy - sy / 2 - 0.03, 0.6, 0.12, 0.06, h - 0.6, mat("M_WoodDark"))
            p.box(x, cy + sy / 2 + 0.03, 0.6, 0.12, 0.06, h - 0.6, mat("M_WoodDark"))
    else:
        for i in range(int(sy // 1.5) + 1):
            y = cy - sy / 2 + i * 1.5
            p.box(cx - sx / 2 - 0.03, y, 0.6, 0.06, 0.12, h - 0.6, mat("M_WoodDark"))
            p.box(cx + sx / 2 + 0.03, y, 0.6, 0.06, 0.12, h - 0.6, mat("M_WoodDark"))
    p.gable(cx, cy, h, sx, sy, (sy if along == "x" else sx) * 0.22, mat("M_RoofTile"), along=along, over=0.35)
    return p


def log_stack(p, cx, cy, length, rows, along="x", r=0.22):
    """원목 더미 (압록강 상류 목재 — 안동 경제의 바탕)"""
    for row in range(rows):
        cnt = rows - row + 2
        for i in range(cnt):
            off = (i - (cnt - 1) / 2) * r * 2.05
            z = r + row * r * 1.75
            L = length * random.uniform(0.92, 1.0)
            if along == "x":
                p.cyl((cx - L / 2, cy + off, z), (cx + L / 2, cy + off, z), r * random.uniform(0.9, 1.08), mat("M_Log"), 7)
            else:
                p.cyl((cx + off, cy - L / 2, z), (cx + off, cy + L / 2, z), r * random.uniform(0.9, 1.08), mat("M_Log"), 7)
    p.box(cx, cy, rows * r * 1.75 + r * 0.6, (length if along == "x" else (rows + 2) * r * 2) * 0.85,
          ((rows + 2) * r * 2 if along == "x" else length) * 0.7, 0.08, mat("M_Snow"))


def sacks(p, cx, cy, n, rot=0.0):
    for i in range(n):
        a = rot + random.uniform(-0.3, 0.3)
        ox = (i % 3 - 1) * 0.75
        oy = (i // 3) * 0.55
        z = 0 if i < 6 else 0.45
        p.box(cx + ox, cy + oy, z, 0.7, 0.5, 0.42, mat("M_Sack"), a)


def pine(p, x, y, h):
    p.cyl((x, y, 0), (x, y, h * 0.3), 0.15, mat("M_WoodDark"), 5)
    for k in range(3):
        z = h * (0.25 + k * 0.22)
        rr = h * (0.28 - k * 0.07)
        pts = [(x + rr * math.cos(a), y + rr * math.sin(a), z) for a in [i * 2 * math.pi / 6 for i in range(6)]]
        pts.append((x, y, z + h * 0.35))
        faces = [(i, (i + 1) % 6, 6) for i in range(6)] + [tuple(range(5, -1, -1))]
        p.poly(pts, faces, mat("M_Pine"))
        p.poly([(a, b, c + 0.05) for (a, b, c) in pts], [(i, (i + 1) % 6, 6) for i in range(6)], mat("M_Snow"))


def axis_markers(col):
    """Unity 축 맞춤용 표지. Blender (x, y, z) = Unity (x, z, y) 로 만들었다는 기준점"""
    for name, pos in (("Axis_Origin", (0, 0, 0)), ("Axis_East", (50, 0, 0)),
                      ("Axis_North", (0, 50, 0)), ("Axis_Up", (0, 0, 50))):
        p = Part(name, col)
        p.box(pos[0], pos[1], pos[2] - 0.05, 0.1, 0.1, 0.1, mat("M_Marker"))
        p.build()


# ───────── K4 러시아식·아르누보 (하얼빈, 블라디보스토크) ─────────
def arch_window(p, cx, fy, z0, w, h, facing, lit, frame="M_PlasterCream", n=8):
    """반원 머리 창: 네모 + 반원. facing 'S'/'N'은 y 면, 'E'/'W'는 x 면"""
    window(p, cx, fy, z0, w, h - w / 2, facing, lit)
    m = mat("M_Window_Lit" if lit else "M_Window_Dark")
    r = w / 2
    zc = z0 + h - w / 2
    off = {"S": -0.06, "N": 0.06, "E": 0.06, "W": -0.06}[facing]
    pts = []
    for i in range(n + 1):
        a = math.pi * i / n
        dx, dz = -math.cos(a) * r, math.sin(a) * r
        if facing in ("S", "N"):
            pts.append((cx + dx, fy + off, zc + dz))
        else:
            pts.append((fy + off, cx + dx, zc + dz))
    centre = (cx, fy + off, zc) if facing in ("S", "N") else (fy + off, cx, zc)
    pts.append(centre)
    p.poly(pts, [(i, i + 1, n + 1) for i in range(n)], m)
    # 창 둘레 띠 (머리 돌림)
    fm = mat(frame)
    for i in range(n):
        a0, a1 = math.pi * i / n, math.pi * (i + 1) / n
        r2 = r + 0.18
        if facing in ("S", "N"):
            p.beam((cx - math.cos(a0) * r2, fy + off * 1.6, zc + math.sin(a0) * r2),
                   (cx - math.cos(a1) * r2, fy + off * 1.6, zc + math.sin(a1) * r2), 0.16, fm)
        else:
            p.beam((fy + off * 1.6, cx - math.cos(a0) * r2, zc + math.sin(a0) * r2),
                   (fy + off * 1.6, cx - math.cos(a1) * r2, zc + math.sin(a1) * r2), 0.16, fm)


def curved_gable(p, cx, fy, z0, w, h, m, thick=0.45, n=12):
    """아르누보 곡선 박공(파라펫): 정면(y=fy) 위에 솟는 둥근 벽"""
    pts_f, pts_b = [], []
    for i in range(n + 1):
        t = i / n
        x = cx - w / 2 + w * t
        z = z0 + h * (math.sin(math.pi * t) ** 0.6)
        pts_f.append((x, fy - thick / 2, z))
        pts_b.append((x, fy + thick / 2, z))
    base_f = [(cx + w / 2, fy - thick / 2, z0), (cx - w / 2, fy - thick / 2, z0)]
    base_b = [(cx + w / 2, fy + thick / 2, z0), (cx - w / 2, fy + thick / 2, z0)]
    p.poly(pts_f + base_f, [tuple(range(len(pts_f) + 2))], m)
    p.poly(list(reversed(pts_b)) + list(reversed(base_b)), [tuple(range(len(pts_b) + 2))], m)
    for i in range(n):
        p.poly([pts_f[i], pts_f[i + 1], pts_b[i + 1], pts_b[i]], [(0, 1, 2, 3)], m)
        p.poly([(a, b, c + 0.06) for (a, b, c) in (pts_f[i], pts_f[i + 1], pts_b[i + 1], pts_b[i])],
               [(0, 1, 2, 3)], mat("M_RoofGreen"))


def k4_wing(p, x0, x1, fy_s, fy_n, h, floors=2, lit=0.25, roof="M_RoofGreen", pil=4.0, north_windows=True,
            upper=None, split=3.6):
    """러시아 철도 건물 날개: 황토색 회벽, 크림색 기둥띠, 반원 창, 초록 철판 모임지붕.
    upper를 주면 split 높이 위(위층·지붕)를 upper에 따로 담는다 — Unity에서 Occluder_로 숨길 수 있게"""
    U = upper or p
    cx, cy, w, d = (x0 + x1) / 2, (fy_s + fy_n) / 2, x1 - x0, fy_n - fy_s
    if upper is None:
        p.box(cx, cy, 0, w, d, h, mat("M_PlasterOchre"))
    else:
        p.box(cx, cy, 0, w, d, split, mat("M_PlasterOchre"))
        p.box(cx, cy, split - 0.12, w + 0.2, d + 0.2, 0.14, mat("M_PlasterCream"))   # 위층을 숨겼을 때 보이는 1층 머리띠
        U.box(cx, cy, split, w, d, h - split, mat("M_PlasterOchre"))
    p.box(cx, cy, 0, w + 0.1, d + 0.1, 0.7, mat("M_StoneDark"))           # 아랫돌
    U.box(cx, cy, h - 0.5, w + 0.3, d + 0.3, 0.5, mat("M_PlasterCream"))  # 처마 돌림띠
    if floors > 1:
        U.box(cx, cy, h / floors - 0.15, w + 0.12, d + 0.12, 0.3, mat("M_PlasterCream"))
    n = max(1, int(w // pil))
    for i in range(n + 1):
        x = x0 + i * w / n
        for fy, sgn in ((fy_s, -1), (fy_n, 1)):
            if upper is None:
                p.box(x, fy + sgn * 0.08, 0.7, 0.5, 0.16, h - 1.2, mat("M_PlasterCream"))
            else:
                p.box(x, fy + sgn * 0.08, 0.7, 0.5, 0.16, split - 0.7, mat("M_PlasterCream"))
                U.box(x, fy + sgn * 0.08, split, 0.5, 0.16, h - 0.5 - split, mat("M_PlasterCream"))
    for i in range(n):
        x = x0 + (i + 0.5) * w / n
        for f in range(floors):
            z = 1.1 + f * h / floors
            hh = h / floors - 1.9
            if upper is not None and floors == 1:
                hh = min(hh, split - 1.3)                                  # 1층짜리는 창을 1층 높이 안에
            T = p if (upper is None or z + hh <= split + 0.01) else U
            arch_window(T, x, fy_s, z, 1.3, hh, "S", random.random() < lit)
            if north_windows:
                arch_window(T, x, fy_n, z, 1.3, hh, "N", random.random() < lit)
    U.hip(cx, cy, h, w, d, min(w, d) * 0.22, mat(roof), over=0.35, snow=False)


def russian_car(p, cx, cy, L, color="M_TrainGreen", lit=0.3):
    """1900년대 러시아 객차: 둥근 지붕, 창 줄, 양 끝 승강대, 2축 대차 둘"""
    p.box(cx, cy, 0.9, L - 1.0, 2.8, 2.5, mat(color))
    p.box(cx, cy, 0.9, L - 1.0 + 0.04, 2.84, 0.25, mat("M_Brass"))       # 아래 띠
    # 둥근 지붕 (반원기둥 근사)
    n = 8
    for i in range(n):
        a0, a1 = math.pi * i / n, math.pi * (i + 1) / n
        p.poly([(cx - L / 2 + 0.4, cy - math.cos(a0) * 1.45, 3.4 + math.sin(a0) * 0.55),
                (cx + L / 2 - 0.4, cy - math.cos(a0) * 1.45, 3.4 + math.sin(a0) * 0.55),
                (cx + L / 2 - 0.4, cy - math.cos(a1) * 1.45, 3.4 + math.sin(a1) * 0.55),
                (cx - L / 2 + 0.4, cy - math.cos(a1) * 1.45, 3.4 + math.sin(a1) * 0.55)],
               [(0, 1, 2, 3)], mat("M_Iron"))
    for i in range(int((L - 3) // 1.4)):
        x = cx - L / 2 + 1.8 + i * 1.4
        for sgn in (-1, 1):
            window(p, x, cy + sgn * 1.4, 2.0, 0.8, 0.9, "N" if sgn > 0 else "S", random.random() < lit)
    for sgn in (-1, 1):                                                     # 승강대 난간
        p.box(cx + sgn * (L / 2 - 0.25), cy, 0.9, 0.5, 2.6, 0.08, mat("M_Iron"))
        p.beam((cx + sgn * (L / 2 - 0.05), cy - 1.3, 0.9), (cx + sgn * (L / 2 - 0.05), cy - 1.3, 2.0), 0.05, mat("M_Iron"))
        p.beam((cx + sgn * (L / 2 - 0.05), cy + 1.3, 0.9), (cx + sgn * (L / 2 - 0.05), cy + 1.3, 2.0), 0.05, mat("M_Iron"))
        for dx in (-0.9, 0.9):                                              # 바퀴
            for wy in (-0.75, 0.75):
                x = cx + sgn * (L / 2 - 2.2) + dx
                p.cyl((x, cy + wy, 0.5), (x, cy + wy * 1.12, 0.5), 0.48, mat("M_Iron"), 10)


def locomotive(p, cx, cy, L=10.0):
    """증기기관차: 원통 보일러, 굴뚝, 기관실, 탄수차"""
    p.box(cx, cy, 0.9, L, 2.6, 0.5, mat("M_Iron"))
    p.cyl((cx - L / 2 + 0.6, cy, 2.3), (cx + L / 2 - 3.6, cy, 2.3), 0.95, mat("M_Iron"), 12)
    p.cyl((cx - L / 2 + 1.4, cy, 3.1), (cx - L / 2 + 1.4, cy, 4.4), 0.32, mat("M_Iron"), 10)   # 굴뚝
    p.cyl((cx - 0.5, cy, 3.1), (cx - 0.5, cy, 3.7), 0.38, mat("M_Brass"), 10)                 # 증기돔
    p.box(cx + L / 2 - 2.4, cy, 1.4, 2.4, 2.7, 2.6, mat("M_TrainGreen"))                     # 기관실
    p.box(cx + L / 2 - 2.4, cy, 4.0, 2.8, 3.0, 0.15, mat("M_Iron"))
    window(p, cx + L / 2 - 2.4, cy - 1.35, 2.6, 0.9, 0.7, "S", False)
    for i in range(4):
        x = cx - L / 2 + 1.8 + i * 1.6
        for wy in (-0.95, 0.95):
            p.cyl((x, cy + wy, 0.75), (x, cy + wy * 1.1, 0.75), 0.72 if i else 0.5, mat("M_Iron"), 12)


def birch(p, x, y, h, leaves="M_LeafYellow"):
    """10월 자작나무: 흰 줄기 + 노란 잎 덩어리"""
    p.cyl((x, y, 0), (x + random.uniform(-0.3, 0.3), y + random.uniform(-0.3, 0.3), h * 0.85), 0.13, mat("M_BirchBark"), 6)
    for k in range(3):
        cx, cy, cz = x + random.uniform(-0.8, 0.8), y + random.uniform(-0.8, 0.8), h * (0.6 + 0.15 * k)
        r = h * random.uniform(0.15, 0.22)
        pts = [(cx + r, cy, cz), (cx - r, cy, cz), (cx, cy + r, cz), (cx, cy - r, cz), (cx, cy, cz + r * 1.2), (cx, cy, cz - r)]
        p.poly(pts, [(0, 2, 4), (2, 1, 4), (1, 3, 4), (3, 0, 4), (2, 0, 5), (1, 2, 5), (3, 1, 5), (0, 3, 5)], mat(leaves))


def droshky(p, x, y, rot=0.0):
    """마차(드로시키) + 말 (단순한 덩어리)"""
    c, s = math.cos(rot), math.sin(rot)
    def T(dx, dy, z):
        return (x + dx * c - dy * s, y + dx * s + dy * c, z)
    p.box(x, y, 0.7, 1.5, 2.4, 0.7, mat("M_WoodDark"), rot)
    p.box(*T(0, 0.5, 0)[:2], 1.4, 1.3, 0.7, 0.6, mat("M_Cloth_Navy"), rot)
    for dx in (-0.8, 0.8):
        for dy in (-0.8, 0.9):
            a, b, _ = T(dx, dy, 0)
            a2, b2, _ = T(dx * 1.08, dy, 0)
            p.cyl((a, b, 0.55), (a2, b2, 0.55), 0.55, mat("M_WoodDark"), 10)
    hx, hy, _ = T(0, -2.6, 0)                                                # 말
    p.box(hx, hy, 1.0, 0.6, 2.0, 0.8, mat("M_Horse"), rot)
    for dx in (-0.2, 0.2):
        for dy in (-0.75, 0.75):
            a, b, _ = T(dx, -2.6 + dy, 0)
            p.box(a, b, 0, 0.14, 0.14, 1.0, mat("M_Horse"), rot)
    a, b, _ = T(0, -3.7, 0)
    p.box(a, b, 1.5, 0.35, 0.9, 0.45, mat("M_Horse"), rot)


def gas_lamp(p, x, y, h=3.6):
    """가로등 (아침이라 꺼져 있음)"""
    p.cyl((x, y, 0), (x, y, h), 0.07, mat("M_Iron"), 6)
    p.box(x, y, h, 0.35, 0.35, 0.45, mat("M_Window_Dark"))
    p.box(x, y, h + 0.45, 0.45, 0.45, 0.08, mat("M_Iron"))
