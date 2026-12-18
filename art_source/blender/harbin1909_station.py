# 하얼빈 미션 구간 3 "1909년 10월 26일 아침, 하얼빈역"
# 회색 상자: Assets/_Project/Scripts/Editor/SandboxBuilder.Harbin.cs
# 고증 근거: docs/기획/맵_제작_워크플로우_검증자료.md 2-3, 하얼빈 미션 문서
#   [사실] 1903년 착공, 중동철도의 아르누보 역사. 지금 역사(2017~18)는 처음 모습을 바탕으로 다시 지었고 정면은 남쪽.
#   [사실] 아르누보 특징으로 주·보조 건물의 비대칭이 꼽힌다(搜狐 「哈尔滨的新艺术运动」).
#   [대용/확인 필요] 1909년 당시 색: 사진이 흑백이라 확인 못함 → 중동철도 건물에 흔한 황토색 회벽 + 크림 띠 + 초록 철판 지붕으로 둠.
#   [창작] 시계탑 위치와 높이, 찻집 실내, 환영 천 장식(국기 대신 붉은·흰 천).
# 실행: blender --background --python harbin1909_station.py -- <출력폴더>
import sys, os, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from kit import *

OUT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.path.dirname(os.path.abspath(__file__))
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(1909)

C_GROUND = collection("Ground")
C_STATION = collection("Station")
C_PLATFORM = collection("Platform")
C_YARD = collection("Yard")
C_SQUARE = collection("Square")
C_BACK = collection("Background")
axis_markers(collection("Axis"))

ZS, ZN = -30.0, -18.0       # 역사 남쪽 정면 / 북쪽(플랫폼) 면 (Blender y = Unity z)

# ════════════ 땅 ════════════
g = Part("Ground_Harbin", C_GROUND)
g.box(0, -40, -0.2, 300, 20, 0.2, mat("M_Cobble"))                    # 광장 돌바닥 (z -50~-30)
g.box(0, -64, -0.2, 300, 28, 0.2, mat("M_Dirt"))                      # 광장 남쪽 길
g.box(0, -11, -0.2, 300, 14, 0.2, mat("M_PlatformStone"))             # 1번 플랫폼 (z -18~-4)
g.box(0, 9, -0.2, 300, 26, 0.2, mat("M_Ballast"))                     # 선로·구내 (z -4~22)
g.box(0, 40, -0.2, 300, 36, 0.2, mat("M_GrassDry"))                   # 북쪽 너머
for x in range(-60, 61, 6):                                           # 광장 돌 줄눈
    g.box(x, -40, -0.195, 0.08, 20, 0.2, mat("M_StoneDark"))
for y in (-4.1,):                                                     # 플랫폼 가장자리 돌
    g.box(0, y, -0.19, 300, 0.4, 0.2, mat("M_Stone"))
g.build()

# 선로 (1번: 특별열차, 2번: 화물, 3번)
tr = Part("Tracks", C_YARD)
for ty in (-1.0, 6.0, 12.5):
    x = -110
    while x < 110:
        tr.box(x, ty, -0.03, 0.24, 2.5, 0.07, mat("M_WoodDark"))
        x += 0.75
    for d in (-0.72, 0.72):
        tr.box(0, ty + d, 0.0, 220, 0.08, 0.12, mat("M_Rail"))
tr.build()

# ════════════ 역사 (아르누보, 정면 남쪽) ════════════
# 날개: 서쪽(찻집 포함), 가운데-서, 가운데-동, 귀빈 대합실, 동쪽 — 회색 상자 블록 범위에 맞춤
def split_wing(name, x0, x1, h, floors=2, lit=0.2, pil=4.0, gable=None):
    lo = Part(f"Station_{name}_Lower", C_STATION)
    up = Part(f"Occluder_Station_{name}", C_STATION)
    k4_wing(lo, x0, x1, ZS, ZN, h, floors=floors, lit=lit, pil=pil, upper=up)
    if gable:
        curved_gable(up, (x0 + x1) / 2, ZS, h, gable[0], gable[1], mat("M_PlasterOchre"))
        curved_gable(up, (x0 + x1) / 2, ZN, h, gable[0], gable[1], mat("M_PlasterOchre"))
    lo.build()
    up.build()


split_wing("WestWing", -57, -26, 8.0)
split_wing("EastWing", 24, 55, 8.0)
split_wing("MidWest", -12, -5, 9.5, lit=0.3, pil=3.5)
split_wing("MidEast", 5, 10, 9.5, lit=0.3, pil=2.5)
# 귀빈 대합실 (x 10~24) — 조금 높고 곡선 박공 [사실: 의거 자리 바로 옆 귀빈 대합실, 지금 기념관]
split_wing("VIPRoom", 10, 24, 9.0, floors=1, lit=0.5, pil=3.5, gable=(10, 2.6))

# 역 찻집 (x -26~-12): 1층 벽은 회색 상자 벽 자리 그대로, 2층·지붕은 잘라 보기
cf = Part("Cafe_GroundFloor", C_STATION)
H1 = 4.0
for (cx, cy, sx, sy) in ((-23, ZS + 0.25, 6, 0.5), (-15, ZS + 0.25, 6, 0.5), (-21, ZN - 0.25, 10, 0.5),
                         (-12.5, ZN - 0.25, 1, 0.5), (-12.25, -24, 0.5, 12)):
    cf.box(cx, cy, 0, sx, sy, H1, mat("M_PlasterOchre"))
cf.box(-19, -24, -0.02, 13.6, 11.4, 0.04, mat("M_WoodPlank"))            # 마루
cf.box(-24, -23, 0, 1.0, 4.0, 1.1, mat("M_WoodDark"))                     # 계산대 (Cafe_Counter)
cf.cyl((-24, -21.6, 1.1), (-24, -21.6, 1.7), 0.25, mat("M_Brass"), 10)     # 사모바르
for tx, ty in ((-20, -26.5), (-16.5, -26.5), (-20, -21.5), (-16.5, -21.0)):  # 탁자 (작게, 길 막지 않게)
    cf.cyl((tx, ty, 0), (tx, ty, 0.75), 0.45, mat("M_WoodDark"), 8)
for (x, face) in ((-23, "S"), (-15, "S")):
    arch_window(cf, x, ZS, 1.0, 1.6, 2.6, face, True)
cf.build()
cu = Part("Cutaway_Cafe_Upper", C_STATION)
cu.box(-19, -24, H1, 14.4, 12.4, 0.35, mat("M_PlasterCream"))
cu.box(-19, -24, H1 + 0.35, 14, 12, 3.65, mat("M_PlasterOchre"))
for x in (-23.5, -19, -14.5):
    arch_window(cu, x, ZS, H1 + 0.8, 1.3, 2.4, "S", x == -19)
    arch_window(cu, x, ZN, H1 + 0.8, 1.3, 2.4, "N", False)
cu.box(-19, -24, 7.5, 14.4, 12.4, 0.5, mat("M_PlasterCream"))
cu.hip(-19, -24, 8.0, 14, 12, 2.6, mat("M_RoofGreen"), over=0.35, snow=False)
cu.build()
lamp(C_STATION, "Cafe", -19, -24, 3.6, post=False)                         # 찻집 안 등

# 가운데 홀 (x -5~5): 큰 반원 창이 있는 높은 정면. 홀 안에 들어가면 지붕을 숨김
hf = Part("Hall_GroundFloor", C_STATION)
hf.box(0, -24, -0.02, 10, 12, 0.04, mat("M_PlatformStone"))
hf.box(-4, -26, 0, 1.5, 1.5, 2.2, mat("M_WoodDark"))                       # 검문 초소 (Checkpoint_Booth)
hf.box(-4, -26, 2.2, 1.8, 1.8, 0.1, mat("M_Cloth_Blue"))                   # 러시아 철도 관할 표지 (푸름)
hf.build()
hc = Part("Cutaway_Hall_Upper", C_STATION)
HH = 13.0
for sx_ in (-5.2, 5.2):                                                   # 홀 옆벽 위쪽
    hc.box(sx_, -24, 4.5, 0.4, 12, HH - 4.5, mat("M_PlasterOchre"))
for fy, face in ((ZS, "S"), (ZN, "N")):                                    # 정면·뒷면 벽 (위쪽만, 아래는 출입구)
    hc.box(0, fy, 4.5, 10.8, 0.6, HH - 4.5, mat("M_PlasterOchre"))
    arch_window(hc, 0, fy, 5.0, 6.5, 7.0, face, False)                     # 큰 반원 창
    curved_gable(hc, 0, fy, HH, 11.5, 3.4, mat("M_PlasterOchre"))
hc.box(0, ZS - 0.35, 4.1, 3.2, 0.12, 0.5, mat("M_PlasterCream"))           # 역 이름 판 자리 (가상 문안)
hc.hip(0, -24, HH, 10.4, 12, 3.0, mat("M_RoofGreen"), over=0.4, snow=False)
hc.build()
# 정면 출입구 기둥·차양 (아르누보 철 차양)
en = Part("Hall_Entrance", C_STATION)
for x in (-4.6, 4.6):
    en.box(x, ZS - 0.4, 0, 0.6, 0.8, 4.5, mat("M_PlasterCream"))
en.poly([(-5.5, ZS - 0.2, 4.0), (5.5, ZS - 0.2, 4.0), (5.5, ZS - 2.6, 3.4), (-5.5, ZS - 2.6, 3.4)],
        [(0, 1, 2, 3)], mat("M_Iron"))
for x in (-5.0, 5.0):
    en.beam((x, ZS - 2.5, 3.4), (x, ZS - 0.3, 2.2), 0.08, mat("M_Iron"))
en.build()

# 시계탑 (비대칭 — 서쪽 가운데 날개 위) [창작: 위치·높이]
ct = Part("Occluder_Station_ClockTower", C_STATION)
ct.box(-8.5, -26, 9.5, 4.0, 4.0, 7.0, mat("M_PlasterOchre"))
ct.box(-8.5, -26, 16.5, 4.4, 4.4, 0.4, mat("M_PlasterCream"))
ct.cyl((-8.5, -28.05, 13.5), (-8.5, -28.15, 13.5), 1.2, mat("M_PlasterCream"), 16)   # 시계판
ct.cyl((-8.5, -28.16, 13.5), (-8.5, -28.2, 13.5), 1.0, mat("M_Window_Dark"), 16)
ct.hip(-8.5, -26, 16.9, 4.0, 4.0, 3.2, mat("M_RoofGreen"), over=0.3, snow=False)
ct.cyl((-8.5, -26, 20.1), (-8.5, -26, 21.6), 0.06, mat("M_Iron"), 6)
ct.build()

# ════════════ 1번 플랫폼 ════════════
# 플랫폼 쪽 짧은 철 차양 (깊이 2.5m — 플랫폼 위 사람을 가리지 않게)
cn = Part("Platform_Canopy", C_PLATFORM)
for x0, x1 in ((-57, -5.5), (5.5, 55)):
    cn.poly([(x0, ZN, 4.6), (x1, ZN, 4.6), (x1, ZN + 2.5, 4.2), (x0, ZN + 2.5, 4.2)], [(0, 1, 2, 3)], mat("M_Iron"))
    x = x0 + 1
    while x < x1:
        cn.cyl((x, ZN + 2.3, 0), (x, ZN + 2.3, 4.2), 0.09, mat("M_Iron"), 6)
        cn.beam((x, ZN + 2.3, 3.6), (x, ZN + 0.2, 4.5), 0.06, mat("M_Iron"))
        x += 6
cn.build()
# 짐수레 (Platform_Cart_1~3 자리)
pc = Part("Platform_Carts", C_PLATFORM)
for (x, y) in ((-30, -10), (-22, -6.5), (30, -10)):
    pc.box(x, y, 0.5, 2.0, 1.0, 0.12, mat("M_Wood"))
    pc.box(x - 0.3, y, 0.62, 1.2, 0.8, 0.55, mat("M_Sack"))
    pc.box(x + 0.6, y + 0.1, 0.62, 0.7, 0.6, 0.45, mat("M_WoodDark"))
    for dx in (-0.7, 0.7):
        pc.cyl((x + dx, y - 0.55, 0.3), (x + dx, y + 0.55, 0.3), 0.3, mat("M_Iron"), 8)
pc.build()
# 벤치 (역사 벽 따라, 길 밖)
for i, x in enumerate((-44, -36, 34, 42)):
    b = Part(f"Solid_Platform_Bench_{i}", C_PLATFORM)
    b.box(x, ZN + 0.7, 0.45, 2.2, 0.6, 0.08, mat("M_WoodDark"))
    b.box(x, ZN + 0.45, 0.5, 2.2, 0.08, 0.5, mat("M_WoodDark"))
    for dx in (-0.9, 0.9):
        b.box(x + dx, ZN + 0.7, 0, 0.08, 0.5, 0.45, mat("M_Iron"))
    b.build()
# 가로등
gl = Part("Deco_GasLamps", C_PLATFORM)
for x in range(-48, 49, 12):
    if abs(x) > 6:
        gas_lamp(gl, x, -6.2)
for x in (-24, -8, 8, 24):
    gas_lamp(gl, x, -32.5)
gl.build()
# 일본인 환영객 구역 표시: 붉은·흰 천을 두른 낮은 줄 [창작 — 국기 대신]
wl = Part("Deco_WelcomeArea", C_PLATFORM)
for x in (-14, -2):
    wl.cyl((x, -14, 0), (x, -14, 2.2), 0.05, mat("M_WoodDark"), 6)
    wl.cyl((x, -8, 0), (x, -8, 2.2), 0.05, mat("M_WoodDark"), 6)
for (a, b) in (((-14, -14), (-2, -14)), ((-14, -8), (-2, -8))):
    for i in range(12):
        t0, t1 = i / 12, (i + 1) / 12
        x0 = a[0] + (b[0] - a[0]) * t0
        x1 = a[0] + (b[0] - a[0]) * t1
        sag = lambda t: 2.0 - 0.35 * math.sin(math.pi * t)
        wl.beam((x0, a[1], sag(t0)), (x1, a[1], sag(t1)), 0.12, mat("M_Cloth_Red" if i % 2 else "M_Snow"))
wl.box(-17.5, -12.5, 0, 1.2, 0.8, 1.0, mat("M_WoodDark"))                 # 접수대 (Welcome_Desk)
wl.box(-17.5, -12.5, 1.0, 1.3, 0.9, 0.05, mat("M_Cloth_Red"))
wl.build()

# ════════════ 1번 선로: 이토 특별열차 ════════════
for i in range(4):
    car = Part(f"Special_Car_{i + 1}", C_YARD)
    russian_car(car, i * 12.0, -1.0, 11.6, "M_TrainBlue" if i == 1 else "M_TrainGreen", lit=0.5)
    car.build()
lo = Part("Special_Locomotive", C_YARD)
locomotive(lo, 48.0, -1.0, 10.0)
lo.build()

# ════════════ 2번 선로 화물 열차, 화물 창고 ════════════
for name, fx in (("Freight_W1", -40), ("Freight_W2", -26), ("Freight_E1", 20), ("Freight_E2", 34)):
    fc = Part(name, C_YARD)
    fc.box(fx, 6, 0.7, 11.6, 2.8, 2.5, mat(random.choice(["M_WoodDark", "M_Wood", "M_RedBrick"])))
    fc.gable(fx, 6, 3.2, 11.6, 2.8, 0.35, mat("M_Iron"), along="x", over=0.1, snow=False)
    fc.box(fx, 6 - 1.42, 1.0, 2.0, 0.06, 1.9, mat("M_WoodPlank"))
    for wx in (-4.2, -3.0, 3.0, 4.2):
        for wy in (-1.0, 1.0):
            fc.cyl((fx + wx, 6 + wy, 0.42), (fx + wx, 6 + wy * 1.08, 0.42), 0.4, mat("M_Iron"), 10)
    fc.build()
for name, cx in (("Warehouse_W", -36), ("Warehouse_E", 36)):
    wh = warehouse(C_YARD, name, cx, 16, 22, 8, h=5.0, along="x", wall="M_RedBrick")
    for x in range(int(cx - 9), int(cx + 10), 6):
        wh.box(x, 16 - 4.05, 0, 2.6, 0.1, 3.2, mat("M_WoodPlank"))        # 미닫이 문
    wh.build()
# 구내 신호 기둥·급수탑 (북쪽 너머)
yd = Part("Deco_YardProps", C_YARD)
yd.cyl((-6, 22, 0), (-6, 22, 6.5), 0.1, mat("M_Iron"), 6)
yd.box(-6, 22, 6.0, 0.9, 0.12, 0.5, mat("M_Cloth_Red"))
yd.cyl((60, 22, 0), (60, 22, 7), 2.2, mat("M_RedBrick"), 12)               # 급수탑
yd.cyl((60, 22, 7), (60, 22, 9.5), 2.8, mat("M_WoodDark"), 12)
yd.build()

# ════════════ 역 앞 광장 ════════════
sq = Part("Square_Carriages", C_SQUARE)
droshky(sq, -16, -40, 0.0)          # Carriage_1
droshky(sq, 15, -43, math.pi)       # Carriage_2
sq.build()
for name, cx in (("Square_Bld_W", -47), ("Square_Bld_E", 47)):
    b = Part(name, C_SQUARE)
    k4_wing(b, cx - 8, cx + 8, -50, -34, 9.0, floors=2, lit=0.15)
    b.build()
tb = Part("Deco_Birches", C_SQUARE)
for (x, y) in ((-34, -46), (-30, -47.5), (30, -46.5), (35, -45), (-8, -49), (9, -49.5)):
    birch(tb, x, y, random.uniform(6, 8))
tb.build()

# ════════════ 원경 ════════════
for i in range(8):                                  # 남쪽 광장 너머 러시아식 거리 (시작할 때 화면 아래)
    b = Part(f"Far_South_{i}", C_BACK)
    x0 = -70 + i * 18
    k4_wing(b, x0, x0 + 15, -76, -60, random.choice([7, 9, 11]), floors=2, lit=0.1, north_windows=False)
    b.build()
for i in range(9):                                  # 북쪽 구내 너머 창고·집
    b = Part(f"Far_North_{i}", C_BACK)
    x0 = -80 + i * 18
    k4_wing(b, x0, x0 + 14, 28, 38, random.choice([5, 6, 8]), floors=1, lit=0.0, north_windows=False)
    b.build()
fb = Part("Deco_FarBirches", C_BACK)
for i in range(30):
    birch(fb, random.uniform(-90, 90), random.uniform(40, 60), random.uniform(6, 10))
fb.build()


def preview_setup():
    sc = bpy.context.scene
    w = bpy.data.worlds.new("Morning")
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.62, 0.72, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 0.6
    sc.world = w
    sun = bpy.data.lights.new("Sun", "SUN")
    sun.energy = 3.0
    sun.color = (1.0, 0.92, 0.8)
    so = bpy.data.objects.new("Sun", sun)
    so.rotation_euler = (math.radians(58), 0, math.radians(35))     # 남동쪽 낮은 아침 해 → 북서쪽으로 비춤
    sc.collection.objects.link(so)
    cam = bpy.data.cameras.new("GameCam")
    cam.sensor_fit = "VERTICAL"
    cam.angle_y = math.radians(60)
    co = bpy.data.objects.new("GameCam", cam)
    sc.collection.objects.link(co)
    sc.camera = co


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "Harbin1909_Station_Env.fbx"), object_types={"MESH"},
                             use_selection=False, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=False,
                             mesh_smooth_type="FACE", use_mesh_modifiers=True, path_mode="AUTO")
    preview_setup()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "Harbin1909_Station.blend"))
    n_obj = len([o for o in bpy.data.objects if o.type == "MESH"])
    n_tri = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.data.objects if o.type == "MESH")
    print(f"BUILD_OK objects={n_obj} tris={n_tri}")
