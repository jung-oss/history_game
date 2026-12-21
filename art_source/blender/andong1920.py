# MVP 맵 "남은 문서를 옮겨라 (1920년 1월)" — 안동(북) · 압록강 · 신의주(남)
# 회색 상자: Assets/_Project/Scripts/Editor/SandboxBuilder.Mission.cs (2026-12-15 지리대로 뒤집은 판)
# 고증 근거: docs/기획/맵_아트_안동1920.md 2절
# 실행: blender --background --python andong1920.py -- <출력폴더>
import sys, os, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from kit import *

OUT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.path.dirname(os.path.abspath(__file__))

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
root = scene.collection

C_GROUND = collection("Ground")
C_ANDONG = collection("Andong")
C_RIVER = collection("Yalu")
C_BRIDGE = collection("Bridge")
C_SINUIJU = collection("Sinuiju")
C_BACK = collection("Background")
C_AXIS = collection("Axis")
axis_markers(C_AXIS)

RZ0, RZ1 = -10.0, 10.0          # 강 (Unity z = Blender y)
BX0, BX1 = -13.0, -7.0          # 철교
TX0, TX1 = -11.2, -8.8          # 철길
IX0, IX1 = 6.0, 16.0            # 단단히 언 곳 (걸을 수 있음)

# ════════════ 땅 ════════════
g = Part("Ground_Andong", C_GROUND)
g.box(0, 40.5, -0.2, 280, 61, 0.2, mat("M_GroundSnow"))                 # 안동 쪽 눈 덮인 땅 (y 10~64)
g.box(-2, 31, -0.19, 58, 22, 0.2, mat("M_Dirt"))                      # 구시가 큰길 (순사 순찰로 둘레)
g.box(0, 44, -0.19, 1.8, 8, 0.2, mat("M_Dirt"))                       # 이륭양행 앞 길
for yy in (24.6, 25.4, 33.6, 34.4):                                    # 동서 바퀴 자국 (다져진 눈)
    g.box(-2, yy, -0.185, 56, 0.25, 0.2, mat("M_SnowDirty"))
for xx in (-22.4, -21.6, 21.6, 22.4):                                  # 남북 바퀴 자국
    g.box(xx, 27, -0.185, 0.25, 15, 0.2, mat("M_SnowDirty"))
g.build()
# 길 가장자리 눈 둔덕 (치운 눈이 쌓인 낮은 둑, 충돌 없음)
sd = Part("Deco_SnowDrifts", C_GROUND)
def drift(x0, y0, x1, y1, w=0.9, h=0.22):
    import mathutils
    d = mathutils.Vector((x1 - x0, y1 - y0, 0))
    n = mathutils.Vector((-d.y, d.x, 0)).normalized() * (w / 2)
    pts = [(x0 - n.x, y0 - n.y, 0), (x1 - n.x, y1 - n.y, 0), (x1 + n.x, y1 + n.y, 0), (x0 + n.x, y0 + n.y, 0),
           (x0, y0, h), (x1, y1, h)]
    sd.poly(pts, [(0, 1, 5, 4), (2, 3, 4, 5), (0, 4, 3), (1, 2, 5)], mat("M_Snow"))
for (x0, y0, x1, y1) in ((-31, 41.5, -21, 41.5), (-19, 41.5, -9, 41.5), (9, 41.5, 18.2, 41.5), (19.8, 41.5, 31, 41.5),
                         (-31, 20.2, -26, 20.2), (-27.5, 19.8, -27.5, 41),
                         (27.5, 19.8, 27.5, 25.5), (-31, 19.6, 27, 19.6)):
    drift(x0, y0, x1, y1)
for (x0, y0, x1, y1) in ((-34, -26.6, 34, -26.6), (-34, -33.4, 34, -33.4), (-46, -15.9, 44, -15.9)):
    drift(x0, y0, x1, y1, 0.8, 0.18)
sd.build()
g = Part("Ground_Sinuiju", C_GROUND)
g.box(0, -42, -0.2, 280, 64, 0.2, mat("M_GroundSnow"))                 # 신의주 (y -74 ~ -10)
g.box(0, -30, -0.19, 70, 6, 0.2, mat("M_Dirt"))                       # 바둑판 큰길 (동서)
g.box(-6, -36, -0.187, 6, 24, 0.2, mat("M_Dirt"))                      # 남북 길
g.box(12, -14, -0.188, 30, 3.5, 0.2, mat("M_Dirt"))                    # 강둑 길 (순사 순찰)
g.box(-5, -49.5, -0.19, 70, 2.2, 0.2, mat("M_Dirt"))                  # 철길 옆 길
g.build()

# ════════════ 압록강 ════════════
r = Part("River_Ice", C_RIVER)
# 단단히 언 곳 (걸을 수 있는 언 강, 뱃사공 썰매 길)
r.box((IX0 + IX1) / 2, 0, -0.05, IX1 - IX0, RZ1 - RZ0 + 0.4, 0.05, mat("M_Ice"))
# 눈 쌓인 얼음 무늬
for i in range(18):
    r.box(random.uniform(IX0 + 0.5, IX1 - 0.5), random.uniform(RZ0, RZ1), -0.003, random.uniform(0.8, 2.5),
          random.uniform(0.4, 1.4), 0.006, mat("M_Snow"), random.uniform(0, 3.14))
# 썰매 자국 두 줄 (다져진 눈 — 덜 미끄러운 길)
for x in (10.6, 11.4, 13.2, 14.0):
    r.box(x, 0, -0.001, 0.12, RZ1 - RZ0 + 0.4, 0.004, mat("M_SnowDirty"))
r.build()
# 걸을 수 없는 곳: 얇은 얼음 + 얼지 않은 물길
w = Part("River_ThinIceAndWater", C_RIVER)
for (x0, x1) in ((-130, BX0), (BX1, IX0), (IX1, 130)):
    w.box((x0 + x1) / 2, 0, -0.12, x1 - x0, RZ1 - RZ0 + 0.4, 0.05, mat("M_IceThin"))
    # 물길 (구불구불 이어지는 검은 물)
    x = x0 + 1.0
    cy = random.uniform(-2, 2)
    while x < x1 - 1.0:
        L = min(random.uniform(4, 9), x1 - 1.0 - x)
        if L < 1.5:
            break
        cy = max(-5, min(5, cy + random.uniform(-1.5, 1.5)))
        n = 9
        pts = []
        for k in range(n):
            a_ = 2 * math.pi * k / n
            rr = random.uniform(0.75, 1.0)
            pts.append((x + L / 2 + math.cos(a_) * L / 2 * rr, cy + math.sin(a_) * random.uniform(0.6, 1.6), -0.06))
        w.poly(pts, [tuple(range(n))], mat("M_WaterDark"))
        x += L * random.uniform(0.7, 1.3)
# 언 곳과 얇은 얼음의 경계: 얼음 덩어리가 솟은 띠 (걸을 수 있는 곳이 눈에 읽히게)
for xe in (IX0 - 0.2, IX1 + 0.2):
    y = RZ0 + 0.3
    while y < RZ1:
        s = random.uniform(0.3, 0.8)
        w.box(xe + random.uniform(-0.3, 0.3), y, -0.05, s, s * 1.4, random.uniform(0.15, 0.45), mat("M_Ice"),
              random.uniform(0, 3.14))
        y += random.uniform(0.6, 1.2)
w.build()
# 강둑 (북: 안동, 남: 신의주) — 돌 쌓은 둑 위에 눈
for name, y0, sgn in (("Bank_North", RZ1, 1), ("Bank_South", RZ0, -1)):
    b = Part(name, C_RIVER)
    b.box(0, y0 + sgn * 0.6, -0.4, 260, 1.2, 0.4, mat("M_StoneDark"))
    b.box(0, y0 + sgn * 1.6, -0.02, 260, 1.0, 0.04, mat("M_Snow"))
    for i in range(40):
        b.box(random.uniform(-60, 60), y0 + sgn * random.uniform(0.2, 1.2), -0.05, random.uniform(0.3, 0.9),
              random.uniform(0.3, 0.7), random.uniform(0.15, 0.35), mat(random.choice(["M_Stone", "M_Snow"])),
              random.uniform(0, 3))
    b.build()
# 갈대 (안동 쪽 강가, 언 강 둘레)
reed = Part("Deco_Reeds", C_RIVER)
for cx, cy in ((4.5, 11.2), (17.5, 11.0), (18.5, -11.0), (3.8, -11.3), (24, 11.4), (28, -11.2)):
    for i in range(14):
        x = cx + random.uniform(-1.2, 1.2)
        y = cy + random.uniform(-0.4, 0.4)
        h = random.uniform(0.7, 1.4)
        reed.beam((x, y, 0), (x + random.uniform(-0.15, 0.15), y + random.uniform(-0.1, 0.1), h), 0.04, mat("M_Reed"))
reed.build()
# 썰매 (겨울 압록강의 교통수단, 교토대 엽서 「鴨緑江氷上の橇」) — 뱃사공 자리 둘레, 충돌 없음
sl = Part("Deco_Sledges", C_RIVER)
for (x, y, a) in ((14.6, 15.2, 0.1), (11.0, 3.0, 0.0), (19.5, 14.5, 1.2)):
    c, s = math.cos(a), math.sin(a)
    def P(dx, dy, z):
        return (x + dx * c - dy * s, y + dx * s + dy * c, z)
    for dx in (-0.45, 0.45):                                            # 썰매 날
        sl.beam(P(dx, -1.1, 0.06), P(dx, 1.1, 0.06), 0.07, mat("M_WoodDark"))
        sl.beam(P(dx, 1.1, 0.06), P(dx, 1.35, 0.3), 0.07, mat("M_WoodDark"))
    sl.box(x, y, 0.32, 1.1, 2.1, 0.08, mat("M_Wood"), a)                  # 바닥판
    sl.box(x + 0.1 * c, y + 0.1 * s, 0.4, 0.8, 0.9, 0.35, mat("M_Sack"), a)  # 짐
sl.beam((15.6, 14.0, 0), (15.9, 14.2, 2.6), 0.06, mat("M_Wood"))       # 장대
sl.build()
# 얼음 위에 끌어 올린 나룻배 (겨울엔 쓰지 못함)
bt = Part("Deco_BoatOnIce", C_RIVER)
bt.poly([(18.0, 12.6, 0), (21.6, 12.9, 0), (21.9, 13.6, 0.05), (18.3, 13.9, 0.05),
         (17.6, 12.3, 0.65), (22.2, 12.7, 0.75), (22.4, 14.0, 0.75), (17.7, 14.2, 0.65)],
        [(0, 1, 2, 3), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], mat("M_WoodDark"))
bt.box(20, 13.35, 0.7, 3.8, 1.4, 0.05, mat("M_Snow"), 0.08)
bt.build()

# ════════════ 압록강 철교 (1911): 강철 트러스 + 가운데 단선 철길 + 양쪽 인도 ════════════
# 실제 경간 약 80m를 게임에선 16m로 줄이고, 트러스를 바깥 난간 자리에 둔다(창작: 게임용 단순화)
br = Part("Bridge_Deck", C_BRIDGE)
Y0, Y1 = RZ0 - 2.5, RZ1 + 3.5
br.box((BX0 + BX1) / 2, (Y0 + Y1) / 2, -0.35, BX1 - BX0 + 0.6, Y1 - Y0, 0.3, mat("M_Iron"))       # 바닥 보
for x0, x1 in ((BX0, TX0), (TX1, BX1)):                                                              # 인도 판자
    br.box((x0 + x1) / 2, (Y0 + Y1) / 2, -0.06, x1 - x0, Y1 - Y0, 0.06, mat("M_Wood"))
    br.box((x0 + x1) / 2, (Y0 + Y1) / 2, -0.001, (x1 - x0) * 0.7, Y1 - Y0, 0.004, mat("M_SnowDirty"))
br.box((TX0 + TX1) / 2, (Y0 + Y1) / 2, -0.08, TX1 - TX0, Y1 - Y0, 0.05, mat("M_StoneDark"))       # 철길 바닥
y = Y0
while y < Y1:                                                                                        # 침목
    br.box((TX0 + TX1) / 2, y, -0.03, 2.3, 0.22, 0.06, mat("M_WoodDark"))
    y += 0.6
for xr in (TX0 + 0.6, TX1 - 0.6):                                                                    # 레일
    br.box(xr, (Y0 + Y1) / 2, 0.0, 0.08, Y1 - Y0, 0.1, mat("M_Rail"))
for xs in (TX0, TX1):                                                                                # 철길·인도 경계 낮은 턱
    br.box(xs, (Y0 + Y1) / 2, 0, 0.12, Y1 - Y0, 0.15, mat("M_Iron"))
br.build()
# 돌 교각 (안동 쪽·신의주 쪽 둑, 가운데)
pr = Part("Bridge_Piers", C_BRIDGE)
for yp in (RZ1 - 0.5, 0.0, RZ0 + 0.5):
    pr.box((BX0 + BX1) / 2, yp, -2.5, BX1 - BX0 + 1.4, 2.0, 2.2, mat("M_Stone"))
    pr.poly([(BX0 - 0.7, yp - 1, -0.3), (BX1 + 0.7, yp - 1, -0.3), (BX1 + 0.7, yp + 1, -0.3), (BX0 - 0.7, yp + 1, -0.3),
             (BX0 - 1.7, yp, -0.3)], [(0, 3, 4)], mat("M_Stone"))
pr.build()
# 트러스 (곡선 윗현 — 다각형 트러스, 엽서 「鴨緑江鉄橋正面」 참고)
tr = Part("Bridge_Truss", C_BRIDGE)
spans = [(RZ1 + 3.0, 0.0), (0.0, RZ0 - 2.0)]
for xt in (BX0 - 0.15, BX1 + 0.15):
    for (ya, yb) in spans:
        n = 6
        top = []
        for i in range(n + 1):
            t = i / n
            yy = ya + (yb - ya) * t
            hh = 2.9 + 1.3 * math.sin(math.pi * t)                      # 끝 2.9m → 가운데 4.2m (내려다보는 카메라용으로 낮춤)
            top.append((xt, yy, hh))
        bot = [(xt, ya + (yb - ya) * i / n, 0.05) for i in range(n + 1)]
        for i in range(n):
            tr.beam(top[i], top[i + 1], 0.32, mat("M_Iron"))            # 윗현
            tr.beam(bot[i], bot[i + 1], 0.3, mat("M_Iron"))             # 아랫현
            tr.beam(bot[i], top[i], 0.18, mat("M_Iron"))                # 수직재
            if i < n / 2:
                tr.beam(bot[i + 1], top[i], 0.13, mat("M_Iron"))        # 사재
            else:
                tr.beam(bot[i], top[i + 1], 0.13, mat("M_Iron"))
        tr.beam(bot[n], top[n], 0.18, mat("M_Iron"))
        tr.beam((xt, ya, 0.05), (xt, ya, 2.9), 0.34, mat("M_Iron"))      # 끝 기둥
    # 인도 난간 (트러스 안쪽)
    xi = xt + (0.35 if xt < -10 else -0.35)
    tr.beam((xi, Y0, 1.0), (xi, Y1, 1.0), 0.06, mat("M_Iron"))
# 다리 입구 문틀(포털) — 위쪽 가로 부재만 얇게 (내려다보는 카메라를 가리지 않게)
for yp in (RZ1 + 3.0, RZ0 - 2.0):
    tr.beam((BX0 - 0.15, yp, 2.9), (BX1 + 0.15, yp, 2.9), 0.22, mat("M_Iron"))
tr.build()
# 전신주 (철교 옆을 따라)
tp = Part("Deco_TelegraphPoles", C_BRIDGE)
for yy in (14.5, -13.5, -26, -40):
    tp.cyl((BX0 - 1.6, yy, 0), (BX0 - 1.6, yy, 6.5), 0.11, mat("M_WoodDark"), 6)
    tp.beam((BX0 - 2.4, yy, 6.0), (BX0 - 0.8, yy, 6.0), 0.1, mat("M_WoodDark"))
tp.build()
lamp(C_BRIDGE, "BridgeNorth", BX0 - 0.6, RZ1 + 3.2, 3.0)
lamp(C_BRIDGE, "BridgeMid", BX1 + 0.6, 0.0, 2.8, post=False)
lamp(C_BRIDGE, "BridgeSouth", BX1 + 0.6, RZ0 - 2.2, 3.0)

# 검문소 초소 (Checkpoint_Booth: -14.5, 12.5, 2×2, 높이 2.2) — 일본식 목조 보초막 + 붉은 관할 표지
cb = Part("Solid_Checkpoint_Booth", C_BRIDGE)
cb.box(-14.5, 12.5, 0, 2.0, 2.0, 2.3, mat("M_WoodPlank"))
cb.box(-14.5, 12.5, 0, 2.1, 2.1, 0.35, mat("M_StoneDark"))
window(cb, -14.5, 12.5 + 1.0, 1.0, 1.2, 0.8, "N", True)
window(cb, -14.5 + 1.0, 12.5, 1.0, 1.0, 0.8, "E", True)
cb.gable(-14.5, 12.5, 2.3, 2.0, 2.0, 0.7, mat("M_RoofTile"), along="x", over=0.35)
cb.box(-14.5, 13.55, 2.35, 1.4, 0.06, 0.35, mat("M_Cloth_Red"))         # 관할 표지판 (가상 문양 자리)
cb.build()
bar = Part("Deco_CheckpointBarrier", C_BRIDGE)
bar.box(-13.3, 13.6, 0, 0.3, 0.3, 1.1, mat("M_WoodDark"))
for i in range(6):                                                       # 올려 둔 차단봉 (흰·붉은 줄)
    a = math.radians(70)
    p0 = (-13.3 + i * 0.5 * math.cos(a) * 0.3, 13.6, 1.0 + i * 0.5 * math.sin(a))
    p1 = (-13.3 + (i + 1) * 0.5 * math.cos(a) * 0.3, 13.6, 1.0 + (i + 1) * 0.5 * math.sin(a))
    bar.beam(p0, p1, 0.12, mat("M_Cloth_Red" if i % 2 else "M_Snow"))
bar.build()
lamp(C_BRIDGE, "Checkpoint", -15.9, 13.8, 2.6)

# ════════════ 안동 구시가 ════════════
# ── 이륭양행: 1층 중국식 회색 벽돌 + 2층 서양식 세로 창 ("양행"). 2층·지붕은 Cutaway(들어가면 숨김) ──
IX, IY, IW, ID = 0.0, 46.0, 16.0, 12.0
f1 = Part("Iryung_GroundFloor", C_ANDONG)
# 회색 상자 벽과 같은 자리 (북 52, 서 -8, 동 8, 남 40 가운데 2m 출입구)
# 북쪽 벽 가운데 뒷문 1.6m → 뒷마당 (2026-12-16, 회색 상자 Iryung_North_L/R)
f1.box(-4.525, 52, 0, 7.45, 0.6, 3.2, mat("M_GreyBrick"))
f1.box(4.525, 52, 0, 7.45, 0.6, 3.2, mat("M_GreyBrick"))
f1.box(0, 52, 2.3, 1.6, 0.6, 0.9, mat("M_GreyBrick"))                    # 뒷문 위 인방
for dx in (-0.85, 0.85):                                                  # 뒷문 문틀
    f1.box(dx, 52, 0, 0.12, 0.7, 2.3, mat("M_WoodDark"))
f1.box(-0.45, 52.75, 0, 0.9, 0.06, 2.2, mat("M_WoodPlank"), 0.9)         # 열어 둔 문짝 (마당 쪽)
f1.box(-8, 46, 0, 0.6, 12.5, 3.2, mat("M_GreyBrick"))
f1.box(8, 46, 0, 0.6, 12.5, 3.2, mat("M_GreyBrick"))
f1.box(-4.5, 40, 0, 7.0, 0.6, 3.2, mat("M_GreyBrick"))
f1.box(4.5, 40, 0, 7.0, 0.6, 3.2, mat("M_GreyBrick"))
f1.box(0, 40, 2.4, 2.2, 0.6, 0.8, mat("M_GreyBrick"))                    # 출입구 위 인방
f1.box(0, 46, -0.02, 15.4, 11.4, 0.04, mat("M_WoodPlank"))              # 마루
f1.box(2.5, 46, 0, 0.3, 6.0, 3.0, mat("M_WoodPlank"))                    # 사무실 칸막이
f1.box(-4, 49, 0, 2.0, 1.0, 0.8, mat("M_WoodDark"))                      # 책상 (회색 상자 Iryung_Desk)
f1.box(5.5, 51.3, 0, 4.0, 0.6, 2.2, mat("M_WoodDark"))                   # 서류 선반
f1.box(-6.5, 43, 0, 1.2, 4.0, 1.2, mat("M_Sack"))                        # 1층 창고 짐 (벽에 붙임)
f1.box(-6.8, 48.5, 0, 0.8, 3.0, 1.6, mat("M_Wood"))
for wx in (-6, -2, 2, 6):                                                # 남쪽 정면 창 (1층)
    if abs(wx) > 1.5:
        window(f1, wx, 40 - 0.3, 0.9, 1.3, 1.6, "S", wx < 0)
f1.box(0, 40 - 0.35, 0, 16.6, 0.1, 0.5, mat("M_GreyBrickDark"))          # 아랫돌
f1.build()
lamp(C_ANDONG, "IryungDoor", 1.6, 39.3, 2.6, post=False)
up = Part("Cutaway_Iryung_Upper", C_ANDONG)
up.box(0, 46, 3.2, 16.6, 12.6, 0.3, mat("M_GreyBrickDark"))              # 돌림띠 (층 사이)
up.box(0, 46, 3.5, 16.4, 12.4, 3.1, mat("M_GreyBrick"))                  # 2층 (교통국 사무국이 있던 층)
up.box(0, 46, 6.6, 16.8, 12.8, 0.25, mat("M_GreyBrickDark"))             # 처마 돌림띠
for wx in (-6.4, -3.2, 0, 3.2, 6.4):                                     # 서양식 세로 창
    window(up, wx, 46 - 6.2, 4.0, 0.9, 1.9, "S", wx in (-3.2, 3.2))
    up.box(wx, 46 - 6.28, 5.95, 1.2, 0.12, 0.22, mat("M_Plaster"))        # 창 머리 장식
for wy in (42, 46, 50):
    window(up, 8.2, wy, 4.0, 0.9, 1.9, "E", False)
    window(up, -8.2, wy, 4.0, 0.9, 1.9, "W", wy == 46)
up.hip(0, 46, 6.85, 16.4, 12.4, 2.4, mat("M_RoofTile"), over=0.45)
up.box(0, 46 - 6.35, 3.2, 3.0, 0.08, 0.7, mat("M_WoodDark"))             # 정면 한자 현판 자리 (怡隆洋行, 가상 문안)
up.box(4.5, 48, 8.4, 0.6, 0.6, 1.5, mat("M_GreyBrickDark"))              # 굴뚝
_sm = Part("VFX_Chimney_Smoke_Iryung", C_ANDONG)                        # 굴뚝 연기 자리 표지 (Unity가 숨기고 연기를 놓음)
_sm.box(4.5, 48, 9.95, 0.1, 0.1, 0.1, mat("M_Marker"))
_sm.build()
up.build()

# ── 거리 둘레 상가 (K6). 북쪽 줄은 이륭양행 뒤, 동·서 끝은 길을 막지 않는 자리 ──
for i, (cx, w_) in enumerate(((-44, 8), (-35.5, 8), (-26, 9), (-17, 8), (16, 8), (25, 9), (34.5, 8), (44, 9))):
    k6_shop(C_ANDONG, f"Andong_ShopN_{i}", cx, 58.5, w_ - 0.4, 7.5, floors=1 + (i % 3 == 1), face="S")
# 이륭양행 양옆: 들어가는 2층 집 2채 (2026-12-16, [창작]) — 예전 작은 상가 Andong_ShopIr_0/1 자리를 대신함
# 실내·창은 andong_houses.py (집 A 중국인 잡화점 겸 살림집 / 집 B 일본인 상점 겸 순사 하숙)
from andong_houses import build_houses
build_houses(C_ANDONG)

# 이륭양행 뒷마당 (z 52~58): 높은 담 2.2m, 동쪽 쪽문, 개집 — 영사관 경찰이 뒷골목 감시용으로 풀어 둔 경비견 2마리 [창작]
yd = Part("IryungYard", C_ANDONG)
for (bx, by, sx, sy) in ((0, 58, 16.5, 0.4), (-8, 55, 0.4, 6), (8, 53, 0.4, 2), (8, 57, 0.4, 2)):
    yd.box(bx, by, 0, sx, sy, 2.2, mat("M_GreyBrick"))
    yd.box(bx, by, 2.2, sx + 0.1, sy + 0.1, 0.12, mat("M_Snow"))
for gy in (53.95, 56.05):                                                 # 쪽문 기둥
    yd.box(8, gy, 0, 0.5, 0.3, 2.5, mat("M_WoodDark"))
yd.box(8.9, 54.4, 0, 0.06, 1.0, 1.9, mat("M_WoodPlank"), 0.4)            # 열린 쪽문 (바깥으로)
# 개 우리 (12-18, 회색 상자 IryungYard_Pen_*): 마당 북서쪽 모서리, 동·남 1m 나무 울타리, 남쪽 문 x -7.2~-5.6 (열어 둠)
yd.box(-7.35, 57.4, 0, 0.9, 0.8, 0.7, mat("M_Wood"))                    # 개집 (우리 안 구석)
yd.gable(-7.35, 57.4, 0.7, 0.9, 0.8, 0.3, mat("M_WoodDark"), along="y", over=0.08)
yd.box(-6.89, 57.4, 0.05, 0.04, 0.4, 0.45, mat("M_Window_Dark"))       # 개집 입구 (동쪽)
yd.box(-6.3, 56.9, 0.005, 2.2, 1.6, 0.02, mat("M_Straw"))               # 깔짚
for (x0_, y0_, x1_, y1_) in ((-4.8, 55.6, -4.8, 58.0), (-8.0, 55.6, -7.2, 55.6), (-5.6, 55.6, -4.8, 55.6)):
    L = max(abs(x1_ - x0_), abs(y1_ - y0_))
    n = max(1, int(L / 0.6))
    for i in range(n + 1):
        t = i / n
        yd.box(x0_ + (x1_ - x0_) * t, y0_ + (y1_ - y0_) * t, 0, 0.1, 0.1, 1.05, mat("M_WoodDark"))   # 기둥
    for zz in (0.4, 0.85):
        yd.beam((x0_, y0_, zz), (x1_, y1_, zz), 0.06, mat("M_Wood"))                                # 가로대
yd.box(-7.2, 54.85, 0, 0.06, 1.5, 0.95, mat("M_WoodPlank"))             # 열린 우리 문 (밖으로)
yd.box(-2.5, 57.4, 0, 0.6, 0.4, 0.25, mat("M_Iron"))                    # 빈 밥그릇
for (px, py, L, a) in ((-3.8, 54.5, 4.6, 0.0), (4.3, 55.8, 4.8, -0.3)):  # 개가 오가며 다진 눈길
    yd.box(px, py, 0.005, L, 0.9, 0.01, mat("M_SnowDirty"), a)
yd.build()
lamp(C_ANDONG, "IryungBack", 1.3, 52.45, 2.6, post=False)
# 동쪽: 해관 검화방 창고 (Andong_Customs_Shed: 31, 32, 6×12, 높이 3.5) — 노랑(중국 관헌) 관할
cs = warehouse(C_ANDONG, "Andong_Customs_Shed", 31, 32, 6, 12, h=3.6, along="y", wall="M_GreyBrick")
cs.box(27.9, 32, 2.5, 0.1, 2.4, 0.5, mat("M_Cloth_Yellow"))             # 관할 표지판
window(cs, 28.0, 28, 1.0, 1.2, 1.0, "W", True)
cs.build()
lamp(C_ANDONG, "Customs", 27.3, 35.2, 2.7)
for i, cy in enumerate((45, 18)):
    k6_shop(C_ANDONG, f"Andong_ShopE_{i}", 42, cy + (1 if i else 0), 10, 8, floors=1 + i, face="W")
# 동쪽 강가: 저목장 (원목 더미) — 해관 창고 남쪽
for i, (cx, cy) in enumerate(((32, 18), (32, 22.3), (40, 13.5))):     # 덩어리마다 따로 (Unity 충돌 상자)
    ly = Part(f"Solid_Andong_LogYard_{i}", C_ANDONG)
    log_stack(ly, cx, cy, 6.5, 3)
    ly.build()
# ── 거리 짐 (회색 상자 1.5m 상자 자리) ──
cr = Part("Andong_Crates", C_ANDONG)
log_stack(cr, -6, 30, 1.6, 2, along="y", r=0.2)                          # Crate_1: 원목 묶음
sacks(cr, 7, 26.7, 8)                                                    # Crate_2: 포대
for k in range(4):                                                       # Crate_3: 나무 통
    cr.cyl((-17.4 + (k % 2) * 0.8, 16.6 + (k // 2) * 0.8, 0), (-17.4 + (k % 2) * 0.8, 16.6 + (k // 2) * 0.8, 1.1),
           0.36, mat("M_Wood"), 8)
cr.box(19, 23, 0, 1.5, 1.5, 1.5, mat("M_Wood"))                          # Crate_4: 궤짝 + 수레
cr.box(19, 23, 1.5, 1.4, 1.4, 0.06, mat("M_Snow"))
cr.build()
cart = Part("Deco_Cart", C_ANDONG)
cart.box(21.3, 23.2, 0.55, 1.3, 2.4, 0.1, mat("M_Wood"))
for dy in (-0.5, 0.5):
    cart.cyl((20.55, 23.2 + dy, 0.45), (22.05, 23.2 + dy, 0.45), 0.02, mat("M_WoodDark"), 4)
cart.cyl((20.6, 23.6, 0.45), (20.5, 23.6, 0.45), 0.45, mat("M_WoodDark"), 10)
cart.cyl((22.0, 23.6, 0.45), (22.1, 23.6, 0.45), 0.45, mat("M_WoodDark"), 10)
cart.beam((21.0, 21.9, 0.6), (20.9, 20.3, 0.2), 0.08, mat("M_WoodDark"))
cart.beam((21.6, 21.9, 0.6), (21.7, 20.3, 0.2), 0.08, mat("M_WoodDark"))
cart.build()
# ── 그림자 구역을 만드는 가림막 (달빛은 남쪽에서 → 그림자는 북쪽으로) ──
sh = Part("Solid_Andong_ShadowLogs", C_ANDONG)
log_stack(sh, 13, 26.6, 6.0, 3)                                         # Shadow_Andong_E (13, 30) 남쪽
sh.build()
sh = Part("Solid_Andong_ShadowSacks", C_ANDONG)
sacks(sh, -5.2, 12.6, 9)                                                 # Shadow_Andong_N (-8, 16) 남쪽 — 강가 하역 포대
sh.build()

# ── 서쪽: 일본 신시가를 둘러싼 제방 (Andong_Embankment: -32, 39, 8×38, 높이 2.5) ──
em = Part("Solid_Andong_Embankment", C_ANDONG)
y0, y1 = 20.0, 58.0
em.poly([(-28, y0, 0), (-28, y1, 0), (-30, y1, 2.5), (-30, y0, 2.5),      # 동쪽 비탈 (구시가 쪽)
         (-34, y0, 2.5), (-34, y1, 2.5), (-36, y1, 0), (-36, y0, 0)],
        [(0, 3, 2, 1), (3, 4, 5, 2), (4, 7, 6, 5), (0, 7, 4, 3), (1, 2, 5, 6)], mat("M_Earth"))
em.poly([(-28.02, y0, 0.02), (-28.02, y1, 0.02), (-30.02, y1, 2.52), (-30.02, y0, 2.52)],
        [(0, 3, 2, 1)], mat("M_SnowDirty"))
em.box(-32, (y0 + y1) / 2, 2.5, 3.6, y1 - y0, 0.06, mat("M_Dirt"))       # 제방 위 길
for yy in range(int(y0) + 1, int(y1), 2):                                # 길 가장자리 말뚝 울타리
    em.box(-30.2, yy, 2.5, 0.12, 0.12, 0.9, mat("M_WoodDark"))
em.beam((-30.2, y0 + 1, 3.25), (-30.2, y1 - 1, 3.25), 0.06, mat("M_WoodDark"))
em.build()
# 제방 위 일본 영사관 경찰 파출소 (붉음 관할)
ko = Part("Deco_Embankment_PoliceBox", C_ANDONG)
ko.box(-32.6, 44, 2.5, 2.6, 3.0, 2.4, mat("M_WoodPlank"))
ko.gable(-32.6, 44, 4.9, 2.6, 3.0, 0.8, mat("M_RoofTile"), along="y", over=0.4)
window(ko, -31.3, 44, 3.4, 1.2, 0.9, "E", True)
ko.box(-31.22, 44, 4.35, 0.06, 1.8, 0.35, mat("M_Cloth_Red"))
ko.build()
for i, yy in enumerate((24, 34, 52)):
    lamp(C_ANDONG, f"Embankment_{i}", -30.6, yy, 5.4)
# 제방 너머 일본 신시가 (반듯한 바둑판 — 거류민단 계획 시가)
for gx in (-41, -48):
    for j, gy in enumerate(range(23, 64, 9)):
        k5_house(C_ANDONG, f"NewTown_{gx}_{j}", gx, gy, 6, 7, floors=2 if (j + gx) % 2 else 1, face="E",
                 shop=gx == -41, lit=0.35)
# 서쪽 강가: 하역장 창고 (제방 남쪽 끝 바깥)
wh = warehouse(C_ANDONG, "Andong_WestWarehouse", -40, 13.5, 14, 5, h=4.2)
wh.build()

# 거리 등불 (구시가 — 종이 등)
for i, (x, y) in enumerate(((-12, 38.8), (10.5, 38.8), (-22, 25), (22.5, 30), (-2, 21), (5, 14.5))):
    lamp(C_ANDONG, f"Street_{i}", x, y, 2.9)
# 굴뚝 연기 대신 눈 덮인 지붕 너머 북쪽 원경: 진강산(鎮江山) 실루엣과 소나무
bg = Part("Deco_Background_Zhenjiang", C_BACK)
xs = list(range(-160, 161, 16))
hs = [max(2.0, 26 * math.exp(-((x - 10) / 70) ** 2) + random.uniform(-3, 5)) for x in xs]
for i in range(len(xs) - 1):
    bg.poly([(xs[i], 70, -0.2), (xs[i + 1], 70, -0.2), (xs[i + 1], 112, hs[i + 1]), (xs[i], 112, hs[i])],
            [(0, 1, 2, 3)], mat("M_GroundSnow"))
bg.build()

# 원경 지붕들 (북쪽 맵 밖)
for i in range(10):
    k6_shop(C_BACK, f"Far_Andong_{i}", -54 + i * 12 + random.uniform(-1, 1), 67 + random.uniform(0, 2),
            9, 6, floors=1 + (i % 2), face="S", solid=False, sign=False, lit=0.25)

# ════════════ 신의주 (1910년대 신흥 도시, 일본식 목조 + 넓은 새 길) ════════════
k5_house(C_SINUIJU, "Sinuiju_House_1", -24, -22, 8, 6, floors=2, face="S")
k5_house(C_SINUIJU, "Sinuiju_House_2", -1, -24, 6, 6, floors=1, face="S", shop=False)
k5_house(C_SINUIJU, "Sinuiju_House_3", 21, -22, 8, 6, floors=2, face="S")
warehouse(C_SINUIJU, "Sinuiju_House_4", -14, -36, 6, 8, h=3.6, along="y").build()
k5_house(C_SINUIJU, "Sinuiju_House_5", 12, -36, 8, 6, floors=2, face="S", shop=False)
for i, (cx, cy, f) in enumerate(((-40, -22, 2), (38, -22, 2), (-38, -38, 1), (36, -38, 2), (46, -22, 1))):
    k5_house(C_SINUIJU, f"Sinuiju_Edge_{i}", cx, cy, 8, 6, floors=f, face="S")
# 그림자 가림막
ss = Part("Solid_Sinuiju_ShadowWood", C_SINUIJU)
log_stack(ss, -6, -35.8, 4.6, 2, r=0.2)                                  # Shadow_Sinuiju_W (-6,-32) 남쪽 장작
ss.build()
ss = Part("Solid_Sinuiju_ShadowCrates", C_SINUIJU)
for k in range(4):                                                       # Shadow_Station (20,-46) 남쪽 짐 상자
    ss.box(17.8 + k * 1.5, -49.2, 0, 1.4, 1.2, 1.3 + (k % 2) * 0.6, mat("M_Wood"), random.uniform(-0.1, 0.1))
ss.build()
sc = Part("Sinuiju_Crate", C_SINUIJU)
sc.box(4, -44, 0, 1.5, 1.5, 1.5, mat("M_Wood"))
sc.box(4, -44, 1.5, 1.4, 1.4, 0.06, mat("M_Snow"))
sc.build()
# 철길과 화물 열차 (Freight_Car_1~3: x -20/-5/10, y -53, 12×3, 높이 3)
rl = Part("Sinuiju_Tracks", C_SINUIJU)
for ty in (-53.0,):
    yy = ty
    x = -70
    while x < 70:
        rl.box(x, yy, -0.02, 0.22, 2.4, 0.06, mat("M_WoodDark"))
        x += 0.7
    for d in (-0.72, 0.72):
        rl.box(0, yy + d, 0.0, 140, 0.08, 0.1, mat("M_Rail"))
rl.build()
for i, fx in enumerate((-20, -5, 10)):
    fc = Part(f"Solid_Freight_Car_{i + 1}", C_SINUIJU)
    fc.box(fx, -53, 0.7, 11.6, 2.8, 2.5, mat(random.choice(["M_WoodDark", "M_Wood"])))
    fc.gable(fx, -53, 3.2, 11.6, 2.8, 0.35, mat("M_Iron"), along="x", over=0.1)
    fc.box(fx, -53 + 1.42, 1.0, 2.0, 0.06, 1.9, mat("M_WoodPlank"))       # 미닫이 문
    for wx in (-4.2, -3.0, 3.0, 4.2):
        for wy in (-1.0, 1.0):
            fc.cyl((fx + wx, -53 + wy, 0.42), (fx + wx, -53 + wy * 1.08, 0.42), 0.4, mat("M_Iron"), 10)
    fc.build()
# 플랫폼과 신의주역 (1911년 3층 유럽식, 위층 철도호텔 — 한밤에도 불 켜진 창)
st = Part("Solid_Sinuiju_Station", C_SINUIJU)
st.box(-5, -57.4, 0, 60, 3.2, 0.7, mat("M_Stone"))                       # 플랫폼
SX, SY, SW, SD = -5.0, -66.0, 34.0, 12.0
st.box(SX, SY, 0, SW, SD, 3.6, mat("M_RedBrick"))
st.box(SX, SY, 3.6, SW, SD, 0.3, mat("M_Stone"))                         # 돌 띠
st.box(SX, SY, 3.9, SW, SD, 3.4, mat("M_RedBrick"))
st.box(SX, SY, 7.3, SW, SD, 0.3, mat("M_Stone"))
st.box(SX, SY, 7.6, SW - 6, SD - 2, 3.0, mat("M_RedBrick"))              # 3층 (가운데)
st.hip(SX, SY, 10.6, SW - 6, SD - 2, 3.2, mat("M_RoofTile"), over=0.5)
st.hip(SX - SW / 2 + 3, SY, 7.6, 6, SD, 2.4, mat("M_RoofTile"), over=0.4)
st.hip(SX + SW / 2 - 3, SY, 7.6, 6, SD, 2.4, mat("M_RoofTile"), over=0.4)
st.box(SX, SY + SD / 2 - 1, 10.6, 3.0, 3.0, 4.8, mat("M_RedBrick"))      # 가운데 탑
st.hip(SX, SY + SD / 2 - 1, 15.4, 3.0, 3.0, 2.0, mat("M_Iron"), over=0.2)
fy = SY + SD / 2
for i in range(11):
    wx = SX - SW / 2 + 1.6 + i * (SW - 3.2) / 10
    window(st, wx, fy, 0.6, 1.2, 2.4, "N", i % 3 == 0)
    window(st, wx, fy, 4.6, 1.0, 1.9, "N", i in (1, 4, 7, 8))            # 2층 호텔
    if SX - SW / 2 + 3 < wx < SX + SW / 2 - 3:
        window(st, wx, fy - 1.0, 8.2, 0.9, 1.6, "N", i in (3, 6))        # 3층
st.poly([(SX - 14, fy, 3.4), (SX + 14, fy, 3.4), (SX + 14, fy + 4.4, 2.8), (SX - 14, fy + 4.4, 2.8)],
        [(0, 1, 2, 3)], mat("M_Iron"))                                   # 플랫폼 지붕
for k in range(8):
    st.cyl((SX - 13 + k * 3.7, fy + 4.1, 0.7), (SX - 13 + k * 3.7, fy + 4.1, 2.85), 0.1, mat("M_Iron"), 6)
st.poly([(SX - 14, fy, 3.45), (SX + 14, fy, 3.45), (SX + 14, fy + 4.4, 2.85), (SX - 14, fy + 4.4, 2.85)],
        [(0, 1, 2, 3)], mat("M_Snow"))
st.build()
for i, x in enumerate((-17, -5, 7)):
    lamp(C_SINUIJU, f"Platform_{i}", x, -56.4, 3.0, post=False)
# 신의주 거리 등불·전신주
for i, (x, y) in enumerate(((-30, -27.2), (-10, -27.2), (10, -32.8), (28, -27.2), (0, -15.8), (20, -15.8))):
    lamp(C_SINUIJU, f"Street_{i}", x, y, 3.2)
tp = Part("Deco_Sinuiju_Poles", C_SINUIJU)
for x in range(-44, 46, 11):
    tp.cyl((x, -26.6, 0), (x, -26.6, 6.5), 0.1, mat("M_WoodDark"), 6)
    tp.beam((x - 0.8, -26.6, 6.1), (x + 0.8, -26.6, 6.1), 0.09, mat("M_WoodDark"))
tp.beam((-44, -26.6, 6.05), (44, -26.6, 6.05), 0.02, mat("M_Iron"))
tp.build()
# 빈 땅 (아직 덜 찬 신도시): 낮은 나무 울타리와 눈 더미
fn = Part("Deco_Sinuiju_Fences", C_SINUIJU)
for (x0, x1, yy) in ((-36, -28, -44), (26, 40, -44), (30, 44, -16)):
    x = x0
    while x <= x1:
        fn.box(x, yy, 0, 0.1, 0.1, 1.0, mat("M_WoodDark"))
        x += 1.2
    fn.box((x0 + x1) / 2, yy, 0.75, x1 - x0, 0.06, 0.1, mat("M_WoodDark"))
fn.build()

# ════════════ 조명·카메라 (미리 보기용, Unity에는 FBX 메시만 간다) ════════════
def preview_setup():
    import mathutils
    sc = bpy.context.scene
    w = bpy.data.worlds.new("Night")
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.02, 0.03, 0.06, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 1.0
    sc.world = w
    sun = bpy.data.lights.new("Moon", "SUN")
    sun.energy = 0.6
    sun.color = (0.65, 0.75, 1.0)
    so = bpy.data.objects.new("Moon", sun)
    so.rotation_euler = (math.radians(35), 0, math.radians(200))     # 남쪽 하늘에서 비춤
    sc.collection.objects.link(so)
    for ob in list(bpy.data.objects):
        if ob.name.startswith("Lamp_"):
            c = sum((ob.matrix_world @ v.co for v in ob.data.vertices), mathutils.Vector()) / len(ob.data.vertices)
            L = bpy.data.lights.new("PL_" + ob.name, "POINT")
            L.energy = 250
            L.color = (1.0, 0.7, 0.4)
            L.shadow_soft_size = 0.3
            lo = bpy.data.objects.new("PL_" + ob.name, L)
            lo.location = c
            sc.collection.objects.link(lo)
    cam = bpy.data.cameras.new("GameCam")
    cam.sensor_fit = "VERTICAL"
    cam.angle_y = math.radians(60)
    co = bpy.data.objects.new("GameCam", cam)
    sc.collection.objects.link(co)
    sc.camera = co
    return co

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    # FBX: 미리 보기용 조명·카메라를 만들기 전에 메시만 내보낸다
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "Andong1920_Env.fbx"), object_types={"MESH"},
                             use_selection=False, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=False,
                             mesh_smooth_type="FACE", use_mesh_modifiers=True, path_mode="AUTO")
    preview_setup()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "Andong1920.blend"))
    n_obj = len([o for o in bpy.data.objects if o.type == "MESH"])
    n_tri = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.data.objects if o.type == "MESH")
    print(f"BUILD_OK objects={n_obj} tris={n_tri}")
