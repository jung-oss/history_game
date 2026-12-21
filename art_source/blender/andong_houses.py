# 안동 1920 — 들어가는 2층 집 2채 (2026-12-16, 사용자 요청 "당시 시대를 반영한 러프한 실내 + 창문")
# 회색 상자: Assets/_Project/Scripts/Editor/SandboxBuilder.AndongHouses.cs (층 높이 3m, 북쪽 벽 따라 계단, 남쪽 문)
# 모두 [창작]. 생활 모습은 1920년 무렵 남만주 도시의 일반적인 모습을 따름(통설):
#   집 A 중국인 잡화점 겸 살림집 — 1층 가게(다보격 선반·술독·주판·대저울)와 부엌(부뚜막·물독), 겨울 솜 문발(棉門簾),
#        2층 살림방의 캉(炕, 구들 침상)·캉탁(炕桌)·이불, 창고 포대·궤짝. 종이를 바른 격자창(窓戶紙).
#   집 B 일본인 상점 겸 순사 하숙 — 1층 흙바닥 가게(土間, 유리 진열장·술통·상품 선반)와 다다미방(帳場 책상·
#        조바고시 낮은 격자·화로·괘종시계), 2층 하숙방(다다미·이불·좌식 책상·순사 동복·모자·칼 걸이·행등).
#        1층 정면은 나무 격자창(格子), 옆·2층은 유리 미닫이 + 장지.
# 이름 규칙: 집이름_GroundFloor(늘 보임) / Floor2_집이름(2층 바닥·가구, 영웅이 1층에 있을 때만 숨김)
#           / Cutaway_집이름_Upper(1층 정면 벽·2층 벽·지붕, 집 안에 있으면 숨김) / Lamp_(실내 등)
# 충돌은 회색 상자가 맡는다. 실내 가구는 회색 상자 가구 자리(부뚜막·계산대·진열장·포대·이불·책상)에 맞추고,
# 나머지는 벽에 붙여 길(문 → 계단)을 막지 않게 둔다.
import math
from kit import Part, mat, window, lamp, sacks

T, H1, H2 = 0.4, 3.0, 3.0


# ───────── 창 ─────────
def _fbox(p, axis, f, out, u, z0, du, dz, depth, m):
    """벽면(f) 위의 판. axis='y': 남북 벽(면이 y=f), 'x': 동서 벽. out: 면 바깥 방향 +1/-1"""
    if axis == "y":
        p.box(u, f + out * depth / 2, z0, du, depth, dz, m)
    else:
        p.box(f + out * depth / 2, u, z0, depth, du, dz, m)


def lat_window(p, axis, f, out, u, z, w, h, kind, lit, snow=False):
    """격자창 한 면. kind: 'paper'(중국식 창호지 격자) / 'koshi'(일본식 나무 세로 격자) / 'glass'(유리 미닫이)"""
    if lit:
        pane = mat("M_Window_Lit")
    else:
        pane = mat("M_Paper" if kind == "paper" else "M_Window_Dark")
    frame = mat("M_WoodDark")
    _fbox(p, axis, f, out, u, z, w, h, 0.03, pane)
    for (du, dz, uu, zz) in ((w + 0.16, 0.08, u, z + h), (w + 0.16, 0.08, u, z - 0.08),
                             (0.08, h, u - w / 2 - 0.04, z), (0.08, h, u + w / 2 + 0.04, z)):
        _fbox(p, axis, f, out, uu, zz, du, dz, 0.07, frame)
    _fbox(p, axis, f, out, u, z - 0.12, w + 0.3, 0.05, 0.14, frame)               # 창턱
    if snow:
        _fbox(p, axis, f, out, u, z - 0.07, w + 0.2, 0.05, 0.12, mat("M_Snow"))    # 창턱에 쌓인 눈
    bar = 0.035
    if kind == "paper":
        for i in range(1, 4):                                                       # 세로 살 3
            _fbox(p, axis, f, out, u - w / 2 + w * i / 4, z, bar, h, 0.05, frame)
        for j in range(1, 5):                                                       # 가로 살 4
            _fbox(p, axis, f, out, u, z + h * j / 5, w, bar, 0.05, frame)
    elif kind == "koshi":
        n = max(3, int(w / 0.12))
        for i in range(1, n):
            _fbox(p, axis, f, out, u - w / 2 + w * i / n, z, 0.04, h, 0.07, frame)
        _fbox(p, axis, f, out, u, z + h * 0.62, w, 0.05, 0.07, frame)
    else:                                                                           # 유리 미닫이 두 짝
        _fbox(p, axis, f, out, u, z, 0.06, h, 0.06, frame)
        for j in (1, 2):
            _fbox(p, axis, f, out, u, z + h * j / 3, w, 0.03, 0.05, frame)


def wall_window(p, wall, house, u, z, w, h, kind, lit, inner=True, outer=True):
    """wall: 'S','N','E','W'. 바깥 면·안쪽 면에 같은 창 (집 안에서도 창이 보이게)"""
    x0, y0, x1, y1 = house
    if wall in ("S", "N"):
        c, sgn, axis = (y0, -1, "y") if wall == "S" else (y1, 1, "y")
    else:
        c, sgn, axis = (x1, 1, "x") if wall == "E" else (x0, -1, "x")
    if outer:
        lat_window(p, axis, c + sgn * T / 2, sgn, u, z, w, h, kind, lit, snow=True)
    if inner:
        lat_window(p, axis, c - sgn * T / 2, -sgn, u, z, w, h, kind, lit)


# ───────── 공통 소품 ─────────
def jar(p, x, y, r, h, m="M_Pottery", lid=True):
    p.cyl((x, y, 0 if not isinstance(h, tuple) else h[0]), (x, y, h if not isinstance(h, tuple) else h[1]), r, mat(m), 10)
    z1 = h if not isinstance(h, tuple) else h[1]
    if lid:
        p.cyl((x, y, z1), (x, y, z1 + 0.05), r * 0.8, mat("M_WoodDark"), 10)


def shelf_unit(p, x0, y0, x1, y1, z0, h, levels, goods):
    """벽에 붙인 칸 선반 + 위에 놓인 물건"""
    w = mat("M_WoodDark")
    cx, cy, sx, sy = (x0 + x1) / 2, (y0 + y1) / 2, x1 - x0, y1 - y0
    long_x = sx >= sy
    for k in range(levels + 1):
        p.box(cx, cy, z0 + h * k / levels, sx, sy, 0.04, w)
    n = max(2, int((sx if long_x else sy) / 0.9))
    for i in range(n + 1):
        t = i / n
        if long_x:
            p.box(x0 + sx * t, cy, z0, 0.05, sy, h, w)
        else:
            p.box(cx, y0 + sy * t, z0, sx, 0.05, h, w)
    rnd = 0
    for k in range(levels):
        z = z0 + h * k / levels + 0.04
        for i in range(n):
            for j in range(2):
                rnd = (rnd * 7 + 3) % 11
                g = goods[(i + j + k + rnd) % len(goods)]
                t = (i + 0.3 + j * 0.4) / n
                gx = x0 + sx * t if long_x else cx
                gy = cy if long_x else y0 + sy * t
                if g[0] == "jar":
                    p.cyl((gx, gy, z), (gx, gy, z + g[2]), g[1], mat(g[3]), 8)
                else:
                    p.box(gx, gy, z, g[1], g[1], g[2], mat(g[3]))


def tatami(p, x0, y0, x1, y1, z):
    """다다미 깔기: 바탕 + 1.8×0.9 이음 줄(헤리)"""
    p.box((x0 + x1) / 2, (y0 + y1) / 2, z, x1 - x0, y1 - y0, 0.03, mat("M_Tatami"))
    y = y0
    while y < y1 - 0.1:
        p.box((x0 + x1) / 2, y, z + 0.03, x1 - x0, 0.04, 0.005, mat("M_WoodDark"))
        x = x0 + (0.9 if int((y - y0) / 1.8) % 2 else 0.0)
        while x < x1 - 0.1:
            p.box(x, min(y + 0.9, y1) - 0.0, z + 0.03, 0.04, min(1.8, y1 - y), 0.005, mat("M_WoodDark"))
            x += 0.9
        y += 1.8


def hibachi(p, x, y, z):
    """화로(火鉢) + 쇠 주전자"""
    p.cyl((x, y, z), (x, y, z + 0.35), 0.28, mat("M_Pottery"), 10)
    p.cyl((x, y, z + 0.35), (x, y, z + 0.36), 0.24, mat("M_GreyBrickDark"), 10)
    p.cyl((x, y, z + 0.36), (x, y, z + 0.52), 0.13, mat("M_Iron"), 8)


def cushion(p, x, y, z):
    p.box(x, y, z, 0.5, 0.5, 0.08, mat("M_Cloth_Navy"))


def two_story_shell(C, name, house, door_x, stair_from_west, style):
    """벽·계단·2층 바닥·지붕 껍데기. 돌려줌: (1층 Part, 2층 Part, 위층 Part, 2층 바닥 구멍 경계 y, 계단 아래·위 x)"""
    x0, y0, x1, y1 = house
    wall = mat("M_GreyBrick" if style == "K6" else "M_WoodPlank")
    wall2 = mat("M_GreyBrick" if style == "K6" else "M_Plaster")
    dark = mat("M_GreyBrickDark" if style == "K6" else "M_WoodDark")
    cx, cy, w, d = (x0 + x1) / 2, (y0 + y1) / 2, x1 - x0, y1 - y0
    ix0, iy0, ix1, iy1 = x0 + T / 2, y0 + T / 2, x1 - T / 2, y1 - T / 2
    dl, dr = door_x - 0.7, door_x + 0.7
    stair_y = iy1 - 0.65 - 0.05
    low = ix0 + 1.8 if stair_from_west else ix1 - 1.8
    high = low + 4.0 if stair_from_west else low - 4.0
    hole_y = stair_y - 0.65 - 0.1

    g = Part(f"{name}_GroundFloor", C)
    u = Part(f"Cutaway_{name}_Upper", C)
    f = Part(f"Floor2_{name}", C)
    # 1층 정면(남) 벽은 위층과 함께 숨긴다 — 집 안에 들어가면 1층 안이 보이게
    u.box((x0 + dl) / 2, y0, 0, dl - x0, T, H1, wall)
    u.box((dr + x1) / 2, y0, 0, x1 - dr, T, H1, wall)
    u.box(door_x, y0, 2.3, 1.4, T, H1 - 2.3, wall)
    for dx in (-0.75, 0.75):
        u.box(door_x + dx, y0, 0, 0.12, T + 0.1, 2.3, mat("M_WoodDark"))
    g.box(cx, y1, 0, w, T, H1, wall)
    g.box(x0, cy, 0, T, d, H1, wall)
    g.box(x1, cy, 0, T, d, H1, wall)
    g.box(cx, cy, 0, w + 0.1, d + 0.1, 0.45, dark)
    g.box(cx, cy, 0.01, w - T, d - T, 0.03, mat("M_WoodPlank"))
    # 계단 12칸 + 옆 난간
    n = 12
    sgn = 1 if stair_from_west else -1
    for i in range(n):
        a, b = low + sgn * 4.0 * i / n, low + sgn * 4.0 * (i + 1) / n
        g.box((a + b) / 2, stair_y, 0, abs(b - a), 1.3, H1 * (i + 1) / n, mat("M_Wood"))
    g.beam((low, stair_y - 0.65, 0.9), (high, stair_y - 0.65, H1 + 0.9), 0.06, mat("M_WoodDark"))
    for i in range(0, n + 1, 3):
        xx = low + sgn * 4.0 * i / n
        g.beam((xx, stair_y - 0.65, H1 * i / n), (xx, stair_y - 0.65, H1 * i / n + 0.9), 0.05, mat("M_WoodDark"))
    # 2층 바닥 (계단 구멍을 비움) + 구멍 난간
    f.box((ix0 + ix1) / 2, (iy0 + hole_y) / 2, H1 - 0.2, ix1 - ix0, hole_y - iy0, 0.2, mat("M_WoodPlank"))
    lx0, lx1 = (high, ix1) if stair_from_west else (ix0, high)
    f.box((lx0 + lx1) / 2, (hole_y + iy1) / 2, H1 - 0.2, lx1 - lx0, iy1 - hole_y, 0.2, mat("M_WoodPlank"))
    f.beam((high, hole_y, H1 + 0.9), (low - sgn * 0.3, hole_y, H1 + 0.9), 0.06, mat("M_WoodDark"))
    for xx in (high, (high + low) / 2, low - sgn * 0.3):
        f.beam((xx, hole_y, H1), (xx, hole_y, H1 + 0.9), 0.05, mat("M_WoodDark"))
    # 위층 벽·지붕
    u.box(cx, cy, H1, w + 0.2, d + 0.2, 0.25, dark)
    u.box(cx, y0, H1, w, T, H2, wall2)
    u.box(cx, y1, H1, w, T, H2, wall2)
    u.box(x0, cy, H1, T, d, H2, wall2)
    u.box(x1, cy, H1, T, d, H2, wall2)
    rise = d * (0.32 if style == "K6" else 0.28)
    tiled_roof(u, cx, cy, H1 + H2, w, d, rise, 0.35, style)
    if style == "K6":                                                       # 박공 위로 솟은 벽(풍화산장)
        for ex in (x0 - 0.1, x1 + 0.1):
            u.poly([(ex - 0.2, y0 - 0.3, H1 + H2), (ex + 0.2, y0 - 0.3, H1 + H2), (ex + 0.2, y1 + 0.3, H1 + H2),
                    (ex - 0.2, y1 + 0.3, H1 + H2), (ex - 0.2, cy, H1 + H2 + rise + 0.35), (ex + 0.2, cy, H1 + H2 + rise + 0.35)],
                   [(0, 1, 5, 4), (2, 3, 4, 5), (0, 4, 3), (1, 2, 5), (0, 3, 2, 1)], dark)
    wall_dressing(g, u, f, house, style, dl, dr)
    return g, f, u, (ix0, iy0, ix1, iy1), hole_y


def tiled_roof(u, cx, cy, z0, w, d, rise, over, style):
    """맞배지붕(동서로 용마루): 기와 골이 보이게 하고 눈은 위쪽 절반만 — 1월 밤, 처마 쪽은 녹아 기와가 드러남"""
    u.gable(cx, cy, z0, w, d, rise, mat("M_RoofTile"), along="x", over=over, snow=False)
    hx, hy = w / 2 + over, d / 2 + over
    zr = z0 + rise
    x = cx - hx + 0.16
    while x < cx + hx - 0.1:
        for sgn in (-1, 1):                                                 # 기와 골 (용마루 → 처마)
            u.beam((x, cy, zr + 0.04), (x, cy + sgn * hy, z0 + 0.04), 0.09, mat("M_RoofTile"))
        x += 0.32
    u.beam((cx - hx, cy, zr + 0.06), (cx + hx, cy, zr + 0.06), 0.26, mat("M_GreyBrickDark"))   # 용마루
    if style == "K6":
        for ex in (cx - hx, cx + hx):                                       # 용마루 끝 치켜든 장식
            u.box(ex, cy, zr, 0.3, 0.3, 0.45, mat("M_GreyBrickDark"))
    k = 0.55
    for sgn in (-1, 1):                                                     # 위쪽 눈
        u.poly([(cx - hx, cy, zr + 0.13), (cx + hx, cy, zr + 0.13),
                (cx + hx, cy + sgn * hy * k, zr - rise * k + 0.13), (cx - hx, cy + sgn * hy * k, zr - rise * k + 0.13)],
               [(0, 1, 2, 3)], mat("M_Snow"))
        u.box(cx, cy + sgn * hy, z0 - 0.16, 2 * hx, 0.06, 0.18, mat("M_WoodDark"))   # 처마 널
    xs = [cx - hx + 0.5 + i * (2 * hx - 1.0) / 9 for i in range(10)]
    for i, xi in enumerate(xs):                                             # 남쪽 처마 고드름
        L = 0.15 + 0.25 * ((i * 7) % 5) / 4
        u.beam((xi, cy - hy + 0.03, z0 - 0.16), (xi, cy - hy + 0.03, z0 - 0.16 - L), 0.035, mat("M_Ice"))


def wall_dressing(g, u, f, house, style, dl, dr):
    """벽 겉면 꾸밈, 잘린 벽 그루터기(벽을 숨겼을 때 방 모양이 남게), 문짝"""
    x0, y0, x1, y1 = house
    cx, cy, w, d = (x0 + x1) / 2, (y0 + y1) / 2, x1 - x0, y1 - y0
    e = 0.012
    stub = 0.55
    # 1층 정면 벽 그루터기 (정면 벽은 Cutaway_ 라 집에 들어가면 숨는다 → 무릎 높이 벽이 남아 방 경계가 읽힘)
    #   벽 부피 안쪽에 살짝 작게 넣어, 벽이 보일 때는 겹쳐 보이지 않게 한다
    g.box((x0 + dl) / 2, y0, e, dl - x0 - 2 * e, T - 2 * e, stub, mat("M_GreyBrickDark" if style == "K6" else "M_WoodDark"))
    g.box((dr + x1) / 2, y0, e, x1 - dr - 2 * e, T - 2 * e, stub, mat("M_GreyBrickDark" if style == "K6" else "M_WoodDark"))
    # 2층 벽 그루터기 (2층에 오르면 위층 벽이 숨는다)
    for (bx, by, sx, sy) in ((cx, y0, w, T), (cx, y1, w, T), (x0, cy, T, d), (x1, cy, T, d)):
        f.box(bx, by, H1 + e, sx - 2 * e, sy - 2 * e, stub, mat("M_GreyBrickDark" if style == "K6" else "M_WoodDark"))
    if style == "K6":
        # 모서리 벽돌 기둥(조금 튀어나옴): 정면 둘은 Cutaway_, 뒤 둘은 1층 g + 2층 u
        for (px, py) in ((x0, y0), (x1, y0)):
            u.box(px, py, 0, T + 0.12, T + 0.12, H1 + H2, mat("M_GreyBrickDark"))
        for (px, py) in ((x0, y1), (x1, y1)):
            g.box(px, py, 0, T + 0.12, T + 0.12, H1, mat("M_GreyBrickDark"))
            u.box(px, py, H1, T + 0.12, T + 0.12, H2, mat("M_GreyBrickDark"))
        # 실내 벽: 아래 벽돌 징두리 + 위 회벽 (1층 북·동·서)
        ix0, iy0, ix1, iy1 = x0 + T / 2, y0 + T / 2, x1 - T / 2, y1 - T / 2
        for (bx, by, sx, sy) in ((cx, iy1 - 0.01, w - T, 0.02), (ix0 + 0.01, cy, 0.02, d - T), (ix1 - 0.01, cy, 0.02, d - T)):
            g.box(bx, by, 0.9, sx, sy, H1 - 0.9 - 0.3, mat("M_Plaster"))
        # 문: 두 짝 나무 문을 안쪽으로 접어 벽에 붙임 + 문지방
        g.box((dl + 0.33), y0 + T / 2 + 0.06, 0.05, 0.62, 0.06, 2.2, mat("M_WoodPlank"))
        g.box((dr - 0.33), y0 + T / 2 + 0.06, 0.05, 0.62, 0.06, 2.2, mat("M_WoodPlank"))
        g.box((dl + dr) / 2, y0, 0, dr - dl, T, 0.08, mat("M_WoodDark"))
    else:
        # K5: 1층 판자벽 세로 띠(누름대), 2층 회벽에 드러난 기둥과 가로 인방(長押)
        def battens(p, face, z0, h):
            if face in ("S", "N"):
                yy = (y0 - T / 2 - 0.02) if face == "S" else (y1 + T / 2 + 0.02)
                xx = x0 + 0.3
                while xx < x1 - 0.2:
                    if face == "N" or not (dl - 0.05 < xx < dr + 0.05):
                        p.box(xx, yy, z0, 0.06, 0.04, h, mat("M_WoodDark"))
                    xx += 0.6
            else:
                xx = (x0 - T / 2 - 0.02) if face == "W" else (x1 + T / 2 + 0.02)
                yy = y0 + 0.3
                while yy < y1 - 0.2:
                    p.box(xx, yy, z0, 0.04, 0.06, h, mat("M_WoodDark"))
                    yy += 0.6
        battens(u, "S", 0.45, H1 - 0.45)
        for fc in ("N", "E", "W"):
            battens(g, fc, 0.45, H1 - 0.45)
        for (bx, by, sx, sy, out) in ((cx, y0 - T / 2 - 0.03, w + 0.1, 0.06, 0), (cx, y1 + T / 2 + 0.03, w + 0.1, 0.06, 0),
                                      (x0 - T / 2 - 0.03, cy, 0.06, d + 0.1, 0), (x1 + T / 2 + 0.03, cy, 0.06, d + 0.1, 0)):
            u.box(bx, by, H1 + 0.15, sx, sy, 0.1, mat("M_WoodDark"))           # 2층 아래 인방
            u.box(bx, by, H1 + H2 - 0.25, sx, sy, 0.12, mat("M_WoodDark"))     # 2층 위 인방
        for xx in (x0, x0 + w / 3, x0 + 2 * w / 3, x1):                        # 2층 드러난 기둥
            for yy in (y0 - T / 2 - 0.03, y1 + T / 2 + 0.03):
                u.box(xx, yy, H1, 0.14, 0.06, H2, mat("M_WoodDark"))
        for yy in (y0, cy, y1):
            for xx in (x0 - T / 2 - 0.03, x1 + T / 2 + 0.03):
                u.box(xx, yy, H1, 0.06, 0.14, H2, mat("M_WoodDark"))
        # 실내: 회벽 + 기둥 + 長押 (1층 북·동·서)
        ix0, iy0, ix1, iy1 = x0 + T / 2, y0 + T / 2, x1 - T / 2, y1 - T / 2
        for (bx, by, sx, sy) in ((cx, iy1 - 0.01, w - T, 0.02), (ix0 + 0.01, cy, 0.02, d - T), (ix1 - 0.01, cy, 0.02, d - T)):
            g.box(bx, by, 0.5, sx, sy, H1 - 0.8, mat("M_Plaster"))
        for (px, py) in ((ix0 + 0.06, iy1 - 0.06), (ix1 - 0.06, iy1 - 0.06), (ix0 + 0.06, cy), (ix1 - 0.06, cy)):
            g.box(px, py, 0, 0.12, 0.12, H1, mat("M_WoodDark"))
        g.box(cx, iy1 - 0.03, 2.1, w - T, 0.05, 0.1, mat("M_WoodDark"))
        # 문: 유리 미닫이 두 짝을 양옆 벽 안쪽으로 밀어 둠 + 문지방 홈
        for xx in (dl - 0.35, dr + 0.35):
            g.box(xx, y0 + T / 2 + 0.05, 0.05, 0.7, 0.05, 2.15, mat("M_WoodDark"))
            g.box(xx, y0 + T / 2 + 0.08, 0.25, 0.56, 0.02, 1.75, mat("M_Glass"))
        g.box((dl + dr) / 2, y0, 0, dr - dl, T, 0.06, mat("M_Stone"))


# ───────── 집 A: 중국인 잡화점 겸 살림집 (K6) ─────────
def house_a(C):
    H = (-26.0, 42.0, -14.0, 50.0)
    x0, y0, x1, y1 = H
    g, f, u, (ix0, iy0, ix1, iy1), hole_y = two_story_shell(C, "HouseA", H, -20.0, True, "K6")
    # 창: 1층 정면 가게 창 둘(불 켜짐) · 서쪽 부엌 창 · 동쪽 높은 창 · 북쪽 창 / 2층 사방
    for xx in (-23.35, -16.65):
        wall_window(u, "S", H, xx, 0.9, 1.8, 1.3, "paper", True)
    wall_window(g, "W", H, 46.6, 1.2, 1.0, 0.9, "paper", True)
    wall_window(g, "E", H, 48.7, 1.6, 0.9, 0.7, "paper", False)
    wall_window(g, "N", H, -16.5, 1.4, 1.2, 1.0, "paper", False)
    wall_window(u, "S", H, -24.0, H1 + 0.6, 1.1, 1.4, "paper", False, inner=False)   # 이동 지점 3번 창
    wall_window(u, "S", H, -17.5, H1 + 0.6, 1.1, 1.4, "paper", True, inner=False)
    wall_window(u, "W", H, 46.0, H1 + 0.7, 1.0, 1.2, "paper", False, inner=False)
    wall_window(u, "E", H, 45.0, H1 + 0.7, 1.0, 1.2, "paper", True, inner=False)
    wall_window(u, "N", H, -17.0, H1 + 0.7, 1.0, 1.1, "paper", False, inner=False)
    # 정면: 세로 현판(가상 문안)·천 차양·덧문 한 짝
    u.box(-21.3, y0 - 0.25, 0.9, 0.45, 0.08, 1.9, mat("M_Cloth_Yellow"))
    u.box(-20.0, y0 - 0.75, 2.55, 12 * 0.9, 0.9, 0.06, mat("M_Cloth_Navy"))
    u.box(-24.55, y0 - 0.3, 0.8, 0.12, 0.08, 1.5, mat("M_WoodPlank"))
    # ── 1층 부엌 (서쪽): 부뚜막(회색 상자 HouseA_Kitchen 자리) + 가마솥 + 아궁이 + 연통, 물독, 장작, 찬장
    g.box(-24.6, 43.3, 0, 2.0, 1.4, 0.9, mat("M_GreyBrickDark"))
    g.box(-24.6, 43.3, 0.9, 2.1, 1.5, 0.06, mat("M_GreyBrick"))
    g.box(-24.0, 44.02, 0.15, 0.5, 0.04, 0.4, mat("M_Window_Lit"))            # 아궁이 불빛
    g.cyl((-24.9, 43.3, 0.96), (-24.9, 43.3, 1.18), 0.42, mat("M_Iron"), 10)
    g.cyl((-24.9, 43.3, 1.18), (-24.9, 43.3, 1.22), 0.44, mat("M_WoodDark"), 10)   # 솥뚜껑
    g.cyl((-25.4, 43.6, 0.96), (-25.4, 43.6, H1 + H2 + 1.2), 0.12, mat("M_Iron"), 6)
    jar(g, -25.35, 44.55, 0.32, 0.75)                                       # 물독
    g.box(-25.2, 44.55, 0.8, 0.5, 0.06, 0.03, mat("M_Wood"))                # 표주박 걸친 판
    for k in range(3):                                                       # 장작 더미
        for i in range(4 - k):
            yy = 45.3 + i * 0.22 + k * 0.11
            g.cyl((-25.75, yy, 0.12 + k * 0.2), (-25.0, yy, 0.12 + k * 0.2), 0.1, mat("M_Log"), 6)
    g.box(-25.55, 47.1, 0, 0.45, 1.3, 1.7, mat("M_Wood"))                   # 찬장
    for z in (0.6, 1.15):
        g.box(-25.3, 47.1, z, 0.05, 1.2, 0.03, mat("M_WoodDark"))
    for yy in (46.7, 47.0, 47.4):
        g.cyl((-25.5, yy, 1.7), (-25.5, yy, 1.82), 0.09, mat("M_Porcelain"), 8)   # 사발
    # ── 1층 가게 (동쪽): 계산대(회색 상자 HouseA_Counter 자리) + 주판·장부·대저울, 다보격 선반, 술독
    g.box(-16.5, 45.5, 0, 1.0, 3.0, 1.0, mat("M_WoodDark"))
    g.box(-16.5, 45.5, 1.0, 1.15, 3.15, 0.06, mat("M_Wood"))
    g.box(-16.6, 44.6, 1.06, 0.4, 0.14, 0.04, mat("M_WoodDark"))              # 주판
    for i in range(7):
        g.box(-16.75 + i * 0.05, 44.6, 1.1, 0.025, 0.1, 0.02, mat("M_Brass"))
    g.box(-16.4, 45.6, 1.06, 0.32, 0.24, 0.05, mat("M_Paper"))               # 장부
    g.beam((-16.8, 46.6, 1.06), (-16.8, 46.6, 2.9), 0.05, mat("M_WoodDark"))  # 대저울 기둥
    g.beam((-17.4, 46.6, 2.3), (-16.2, 46.6, 2.3), 0.04, mat("M_WoodDark"))  # 저울대
    g.beam((-17.35, 46.6, 2.3), (-17.35, 46.6, 1.7), 0.01, mat("M_Iron"))
    g.cyl((-17.35, 46.6, 1.66), (-17.35, 46.6, 1.7), 0.15, mat("M_Brass"), 8)   # 저울 접시
    goods = [("box", 0.28, 0.22, "M_Paper"), ("jar", 0.12, 0.3, "M_Porcelain"), ("box", 0.3, 0.18, "M_Wood"),
             ("jar", 0.1, 0.24, "M_Pottery"), ("box", 0.22, 0.28, "M_Cloth_Navy")]
    shelf_unit(g, ix1 - 0.45, 43.3, ix1, 47.7, 0, 2.3, 4, goods)            # 다보격 선반 (동쪽 벽)
    for (xx, yy) in ((-15.05, 42.75), (-15.75, 42.75)):                      # 술독(酒缸)
        jar(g, xx, yy, 0.3, 0.8)
        g.box(xx, yy - 0.18, 0.4, 0.22, 0.02, 0.22, mat("M_Paper"))          # 종이 붙임
    # 겨울 솜 문발 (말아 올린 모양, 문 안쪽 위)
    g.box(-20.0, iy0 + 0.1, 1.75, 1.3, 0.2, 0.5, mat("M_Cloth_Navy"))
    g.beam((-20.7, iy0 + 0.05, 2.25), (-19.3, iy0 + 0.05, 2.25), 0.05, mat("M_WoodDark"))
    # 천장 들보
    for xx in (-22.5, -18.0):
        g.box(xx, (iy0 + iy1) / 2, H1 - 0.45, 0.22, iy1 - iy0, 0.25, mat("M_WoodDark"))
    # ── 2층: 서쪽 창고(회색 상자 HouseA_Up_Sacks 자리) + 궤짝, 동쪽 살림방 캉
    for i in range(7):
        a = (i % 3 - 1) * 0.75
        b = (i // 3) * 0.55
        f.box(-24.5 + a, 44.5 + b, H1 + (0 if i < 6 else 0.45), 0.7, 0.5, 0.42, mat("M_Sack"))
    for k, (xx, yy) in enumerate(((-25.2, 47.3), (-24.3, 47.4), (-25.2, 47.3))):   # 궤짝 (쇠띠)
        z = H1 + (0.55 if k == 2 else 0)
        f.box(xx, yy, z, 0.8, 0.6, 0.55, mat("M_Wood"))
        f.box(xx, yy, z + 0.2, 0.82, 0.62, 0.05, mat("M_Iron"))
    kx0, kx1, ky0, ky1 = ix1 - 1.7, ix1, 42.6, 47.6
    f.box((kx0 + kx1) / 2, (ky0 + ky1) / 2, H1, kx1 - kx0, ky1 - ky0, 0.55, mat("M_GreyBrickDark"))   # 캉(炕)
    f.box((kx0 + kx1) / 2, (ky0 + ky1) / 2, H1 + 0.55, kx1 - kx0 - 0.05, ky1 - ky0 - 0.05, 0.04, mat("M_Felt"))
    f.box(kx0 + 0.02, (ky0 + ky1) / 2, H1 + 0.45, 0.08, ky1 - ky0, 0.12, mat("M_WoodDark"))   # 캉 가장자리 나무
    kt = (kx0 + kx1) / 2 - 0.1
    f.box(kt, 44.8, H1 + 0.84, 0.6, 0.9, 0.05, mat("M_Wood"))              # 캉탁(炕桌, 낮은 상)
    for (dx, dy) in ((-0.25, -0.4), (0.25, -0.4), (-0.25, 0.4), (0.25, 0.4)):
        f.box(kt + dx, 44.8 + dy, H1 + 0.59, 0.05, 0.05, 0.25, mat("M_Wood"))
    f.cyl((kt - 0.05, 44.6, H1 + 0.89), (kt - 0.05, 44.6, H1 + 0.99), 0.06, mat("M_Porcelain"), 8)  # 찻잔
    f.box(kt + 0.15, 44.95, H1 + 0.89, 0.1, 0.1, 0.18, mat("M_Lantern"))   # 작은 기름 등잔
    for k, m in enumerate(("M_Cloth_Navy", "M_Felt", "M_Cloth_Navy", "M_Paper")):        # 개어 쌓은 이불
        f.box((kx0 + kx1) / 2 + 0.2, ky1 - 0.6, H1 + 0.59 + k * 0.14, 1.0, 0.8, 0.13, mat(m))
    f.box(ix1 - 0.25, ky0 + 0.6, H1 + 0.59, 0.4, 0.9, 0.6, mat("M_WoodDark"))   # 캉 위 궤(炕柜)
    # 1층 바닥: 네모 전돌(塼) — 중국 상가 바닥
    g.box(-20.0, 46.0, 0.045, ix1 - ix0, iy1 - iy0, 0.01, mat("M_GreyBrick"))
    xx = ix0 + 0.6
    while xx < ix1:
        g.box(xx, 46.0, 0.055, 0.03, iy1 - iy0, 0.003, mat("M_GreyBrickDark")); xx += 0.6
    yy = iy0 + 0.6
    while yy < iy1:
        g.box(-20.0, yy, 0.055, ix1 - ix0, 0.03, 0.003, mat("M_GreyBrickDark")); yy += 0.6
    # 걸상 둘(가게 주인 자리·손님 자리), 월분패(月份牌) 광고 달력 — 1920년대 상점에 흔히 걸림[통설]
    for (sx_, sy_) in ((-15.4, 45.4), (-18.0, 44.4)):
        g.box(sx_, sy_, 0.45, 0.42, 0.42, 0.05, mat("M_Wood"))
        for (dx, dy) in ((-0.17, -0.17), (0.17, -0.17), (-0.17, 0.17), (0.17, 0.17)):
            g.box(sx_ + dx, sy_ + dy, 0, 0.05, 0.05, 0.45, mat("M_WoodDark"))
    g.box(-18.6, iy1 - 0.03, 1.2, 0.55, 0.02, 0.8, mat("M_Paper"))
    g.box(-18.6, iy1 - 0.045, 1.35, 0.38, 0.01, 0.5, mat("M_Cloth_Navy"))
    g.box(-18.6, iy1 - 0.045, 1.95, 0.6, 0.01, 0.06, mat("M_WoodDark"))
    # 개먹이 자리 보강: 부뚜막 위 뼈 담은 소쿠리 (회색 상자 Item_DogFood_HouseA 곁)
    g.cyl((-24.0, 42.95, 0.96), (-24.0, 42.95, 1.08), 0.2, mat("M_Wood"), 10)
    for i in range(4):
        g.beam((-24.12 + i * 0.07, 42.85, 1.1), (-24.0 + i * 0.05, 43.05, 1.12), 0.04, mat("M_Porcelain"))
    # 바깥: 업종 간판 幌子(나무 판과 술 장식을 매단 막대), 기대 세운 덧문 판자 — 정면이라 Cutaway_
    u.beam((-22.4, 41.8, 2.75), (-22.4, 40.9, 2.75), 0.07, mat("M_WoodDark"))
    for k in range(3):
        zz = 2.5 - k * 0.42
        u.cyl((-22.4, 40.95, zz), (-22.4, 40.85, zz), 0.16, mat("M_Wood"), 10)
        u.beam((-22.4, 40.9, zz - 0.16), (-22.4, 40.9, zz - 0.3), 0.08, mat("M_Cloth_Navy"))
    for k in range(3):
        u.beam((-25.4 + k * 0.34, 41.45, 0.0), (-25.45 + k * 0.34, 41.72, 2.0), 0.3, mat("M_WoodPlank"))
    lamp(C, "HouseAInside", -20.5, 45.5, 2.55, post=False)                  # 1층 천장에 매단 등롱
    g.beam((-20.5, 45.5, 2.55), (-20.5, 45.5, H1 - 0.2), 0.02, mat("M_Iron"))
    for p in (g, f, u):
        p.build()


# ───────── 집 B: 일본인 상점 겸 순사 하숙 (K5) ─────────
def house_b(C):
    H = (14.0, 42.0, 24.0, 50.0)
    x0, y0, x1, y1 = H
    g, f, u, (ix0, iy0, ix1, iy1), hole_y = two_story_shell(C, "HouseB", H, 19.0, False, "K5")
    # 창: 1층 정면 나무 격자창(格子) 둘 · 동서 유리 미닫이 · 북쪽 / 2층 유리 미닫이(장지 불빛)
    for xx in (16.15, 21.85):
        wall_window(u, "S", H, xx, 0.6, 2.4, 1.6, "koshi", True)
    wall_window(g, "E", H, 46.5, 1.0, 1.4, 1.1, "glass", True)
    wall_window(g, "W", H, 47.0, 1.0, 1.4, 1.1, "glass", False)
    wall_window(g, "N", H, 16.0, 1.3, 1.2, 0.9, "glass", False)
    wall_window(u, "S", H, 16.0, H1 + 0.6, 1.2, 1.3, "glass", False, inner=False)    # 이동 지점 3번 창
    wall_window(u, "S", H, 21.5, H1 + 0.6, 1.6, 1.3, "glass", True, inner=False)
    wall_window(u, "E", H, 45.0, H1 + 0.7, 1.4, 1.1, "glass", True, inner=False)
    wall_window(u, "W", H, 46.0, H1 + 0.7, 1.4, 1.1, "glass", False, inner=False)
    wall_window(u, "N", H, 20.0, H1 + 0.7, 1.2, 1.0, "glass", False, inner=False)
    # 정면: 노렌·간판·1층 처마(庇)
    u.box(19.0, y0 - 0.25, 1.6, 1.6, 0.04, 0.7, mat("M_Cloth_Navy"))
    u.box(19.0, y0 - 0.25, H1 - 0.55, 6.0, 0.06, 0.4, mat("M_WoodDark"))
    u.box(19.0, y0 - 0.29, H1 - 0.5, 2.2, 0.02, 0.28, mat("M_Paper"))        # 간판 글씨 자리 (가상 문안)
    u.poly([(x0 - 0.2, y0, H1 + 0.05), (x1 + 0.2, y0, H1 + 0.05), (x1 + 0.2, y0 - 1.0, H1 - 0.35), (x0 - 0.2, y0 - 1.0, H1 - 0.35)],
           [(0, 1, 2, 3)], mat("M_RoofTile"))
    # ── 1층 앞: 흙바닥 가게(土間) — 유리 진열장(회색 상자 HouseB_Shelf 자리)·술통·상품 선반
    g.box((ix0 + ix1) / 2, (iy0 + 45.3) / 2, 0.045, ix1 - ix0, 45.3 - iy0, 0.01, mat("M_Earth"))
    g.box(15.2, 43.3, 0, 1.6, 1.4, 0.75, mat("M_Wood"))                     # 진열장 아래
    g.box(15.2, 43.3, 0.75, 1.5, 1.3, 0.5, mat("M_Glass"))                  # 유리 상자
    for i in range(6):
        g.box(14.75 + (i % 3) * 0.45, 43.0 + (i // 3) * 0.55, 0.78, 0.25, 0.2, 0.12, mat("M_Paper" if i % 2 else "M_Porcelain"))
    goods = [("jar", 0.08, 0.32, "M_Pottery"), ("box", 0.25, 0.2, "M_Paper"), ("jar", 0.11, 0.22, "M_Porcelain"),
             ("box", 0.3, 0.15, "M_Wood")]
    shelf_unit(g, ix1 - 0.4, 42.6, ix1, 45.1, 0, 2.0, 4, goods)             # 상품 선반 (동쪽 벽)
    for (xx, yy, zz) in ((17.4, 42.85, 0), (17.4, 43.55, 0), (17.4, 43.2, 0.62)):   # 술통(酒樽)
        g.cyl((xx, yy, zz), (xx, yy, zz + 0.6), 0.32, mat("M_Wood"), 10)
        g.cyl((xx, yy, zz + 0.15), (xx, yy, zz + 0.2), 0.335, mat("M_WoodDark"), 10)
        g.cyl((xx, yy, zz + 0.6), (xx, yy, zz + 0.62), 0.3, mat("M_Paper"), 10)
    # ── 1층 뒤: 다다미방 — 마루 턱(上がり框)·帳場 책상과 낮은 격자 가림판(帳場格子)·화로·방석·괘종시계
    tx1 = 21.5
    g.box((ix0 + tx1) / 2, (45.4 + hole_y) / 2, 0.04, tx1 - ix0, hole_y - 45.4, 0.11, mat("M_WoodPlank"))
    tatami(g, ix0, 45.4, tx1, hole_y, 0.15)
    g.box((ix0 + tx1) / 2, 45.35, 0, tx1 - ix0, 0.12, 0.18, mat("M_WoodDark"))   # 마루 턱
    g.box(16.6, 46.3, 0.18, 1.1, 0.5, 0.3, mat("M_WoodDark"))                  # 帳場 책상
    for i in range(7):                                                         # 帳場格子 (ㄷ자 낮은 격자)
        g.box(16.05 + i * 0.18, 45.95, 0.18, 0.03, 0.03, 0.45, mat("M_WoodDark"))
    g.box(16.6, 45.95, 0.6, 1.2, 0.04, 0.04, mat("M_WoodDark"))
    g.box(16.5, 46.3, 0.48, 0.35, 0.13, 0.04, mat("M_WoodDark"))                # 주판
    g.box(16.85, 46.3, 0.48, 0.25, 0.3, 0.04, mat("M_Paper"))                   # 대복장(大福帳)
    cushion(g, 16.6, 46.9, 0.18)
    hibachi(g, 19.6, 47.2, 0.18)
    g.cyl((18.5, 47.4, 0.18), (18.5, 47.4, 0.48), 0.45, mat("M_WoodDark"), 12)    # 둥근 밥상(ちゃぶ台)
    g.box(ix0 + 0.15, 47.3, 1.7, 0.12, 0.38, 0.75, mat("M_WoodDark"))          # 괘종시계 (서쪽 벽)
    g.cyl((ix0 + 0.22, 47.3, 2.18), (ix0 + 0.25, 47.3, 2.18), 0.14, mat("M_Porcelain"), 12)
    g.beam((ix0 + 0.24, 47.3, 2.0), (ix0 + 0.24, 47.3, 1.8), 0.02, mat("M_Brass"))
    # 천장 전등(유리 갓) — 1920년 안동 일본 시가는 전등이 들어와 있었다[통설] — 빛은 Lamp_
    # 흙바닥 디딤돌(沓脱石), 가미다나(神棚: 가게 신 선반 — 일본 상점에 흔함[통설])
    for xx in (17.3, 20.4):
        g.box(xx, 45.05, 0.05, 0.7, 0.4, 0.14, mat("M_Stone"))
    g.box(15.6, iy1 - 0.2, 2.2, 1.0, 0.35, 0.04, mat("M_Wood"))
    g.box(15.6, iy1 - 0.22, 2.24, 0.36, 0.22, 0.28, mat("M_Wood"))
    g.gable(15.6, iy1 - 0.22, 2.52, 0.36, 0.22, 0.12, mat("M_WoodDark"), along="x", over=0.05, snow=False)
    for xx in (15.25, 15.95):
        g.cyl((xx, iy1 - 0.2, 2.24), (xx, iy1 - 0.2, 2.42), 0.04, mat("M_Porcelain"), 6)
    # 개먹이 자리 보강: 진열장 위 쌀겨 자루와 말린 생선 묶음 (회색 상자 Item_DogFood_HouseB 곁)
    g.box(15.7, 43.0, 1.25, 0.35, 0.25, 0.3, mat("M_Sack"))
    for i in range(3):
        g.box(14.75, 42.9 + i * 0.09, 1.25, 0.32, 0.05, 0.03, mat("M_StoneDark"))
    # 2층 서쪽 벽 오시이레(押入れ) 미닫이 두 짝
    for k, yy in enumerate((43.0, 43.9)):
        f.box(ix0 + 0.03, yy, H1 + 0.03, 0.04, 0.88, 1.8, mat("M_Paper"))
        f.box(ix0 + 0.06, yy, H1 + 0.03, 0.03, 0.9, 0.05, mat("M_WoodDark"))
        f.box(ix0 + 0.06, yy, H1 + 1.8, 0.03, 0.9, 0.05, mat("M_WoodDark"))
    # 바깥: 빗물통(天水桶) 위 방화 물통 피라미드, 세워 두는 간판 — 정면이라 Cutaway_
    u.cyl((23.25, 41.35, 0), (23.25, 41.35, 0.85), 0.38, mat("M_Wood"), 12)
    u.cyl((23.25, 41.35, 0.35), (23.25, 41.35, 0.4), 0.39, mat("M_WoodDark"), 12)
    for (dx, dz) in ((-0.15, 0), (0.15, 0), (0, 0.22)):
        u.cyl((23.25 + dx, 41.35, 0.85 + dz), (23.25 + dx, 41.35, 1.07 + dz), 0.12, mat("M_WoodDark"), 8)
    u.box(17.4, 41.45, 0, 0.45, 0.12, 1.25, mat("M_WoodPlank"))
    u.box(17.4, 41.38, 0.35, 0.3, 0.01, 0.8, mat("M_Paper"))
    lamp(C, "HouseBInside", 19.5, 44.8, 2.55, post=False)
    g.beam((19.5, 44.8, 2.55), (19.5, 44.8, H1 - 0.2), 0.02, mat("M_Iron"))
    for yy in (44.0, 47.0):
        g.box((ix0 + ix1) / 2, yy, H1 - 0.4, ix1 - ix0, 0.2, 0.2, mat("M_WoodDark"))   # 천장 들보
    # ── 2층: 순사 하숙방 — 다다미·개어 둔 이불(회색 상자 HouseB_Up_Futon 자리)·좌식 책상(통행증)·제복 걸이
    tatami(f, ix0, iy0, ix1, hole_y, H1)
    for k, m in enumerate(("M_Cloth_Navy", "M_Paper", "M_Cloth_Navy", "M_Felt")):
        f.box(15.5, 45.5, H1 + 0.03 + k * 0.1, 1.9, 2.8 - k * 0.15, 0.1, mat(m))
    f.box(22.6, 43.4, H1 + 0.03, 1.4, 1.0, 0.05, mat("M_WoodDark"))             # 좌식 책상
    f.box(22.6, 43.4, H1 + 0.35, 1.4, 1.0, 0.05, mat("M_Wood"))
    for (dx, dy) in ((-0.62, -0.42), (0.62, -0.42), (-0.62, 0.42), (0.62, 0.42)):
        f.box(22.6 + dx, 43.4 + dy, H1 + 0.03, 0.06, 0.06, 0.32, mat("M_WoodDark"))
    f.box(22.4, 43.3, H1 + 0.4, 0.3, 0.22, 0.02, mat("M_Paper"))               # 통행증 (줍기 자리)
    f.box(22.9, 43.55, H1 + 0.4, 0.35, 0.25, 0.04, mat("M_Paper"))             # 서류
    f.cyl((22.95, 43.1, H1 + 0.4), (22.95, 43.1, H1 + 0.7), 0.06, mat("M_Brass"), 8)   # 책상 등
    f.box(22.95, 43.1, H1 + 0.7, 0.2, 0.2, 0.15, mat("M_Lantern"))
    cushion(f, 22.6, 44.3, H1 + 0.03)
    # 제복 걸이 (동쪽 벽 안쪽): 동복 웃옷·모자·칼(サーベル) — 비번 순사의 방
    wx = ix1 - 0.08
    f.beam((wx, 45.6, H1 + 1.9), (wx, 47.0, H1 + 1.9), 0.05, mat("M_WoodDark"))
    f.box(wx - 0.05, 46.0, H1 + 1.0, 0.1, 0.55, 0.85, mat("M_Iron"))            # 검은 동복
    for i in range(4):
        f.box(wx - 0.11, 46.0, H1 + 1.15 + i * 0.18, 0.02, 0.04, 0.04, mat("M_Brass"))   # 단추
    f.cyl((wx - 0.12, 46.7, H1 + 1.75), (wx - 0.12, 46.7, H1 + 1.88), 0.13, mat("M_Iron"), 10)   # 모자
    f.cyl((wx - 0.12, 46.7, H1 + 1.75), (wx - 0.12, 46.7, H1 + 1.76), 0.17, mat("M_Iron"), 10)
    f.beam((wx - 0.06, 47.3, H1 + 0.4), (wx - 0.06, 47.3, H1 + 1.4), 0.04, mat("M_Iron"))        # 칼집
    f.box(wx - 0.06, 47.3, H1 + 1.4, 0.05, 0.12, 0.15, mat("M_Brass"))                           # 칼자루
    hibachi(f, 19.0, 45.6, H1 + 0.03)
    cushion(f, 19.0, 46.3, H1 + 0.03)
    f.box(14.8, 43.0, H1 + 0.03, 0.35, 0.35, 0.7, mat("M_Paper"))               # 행등(行燈)
    f.box(14.8, 43.0, H1 + 0.73, 0.4, 0.4, 0.04, mat("M_WoodDark"))
    for p in (g, f, u):
        p.build()


def brick_courses(p, house, faces, z0, z1):
    """벽돌 줄눈: 벽 바깥 면에 0.32m마다 가는 가로 줄"""
    x0, y0, x1, y1 = house
    z = z0 + 0.32
    while z < z1 - 0.05:
        for fc in faces:
            if fc == "S":
                p.box((x0 + x1) / 2, y0 - T / 2 - 0.005, z, x1 - x0, 0.01, 0.025, mat("M_GreyBrickDark"))
            elif fc == "N":
                p.box((x0 + x1) / 2, y1 + T / 2 + 0.005, z, x1 - x0, 0.01, 0.025, mat("M_GreyBrickDark"))
            elif fc == "W":
                p.box(x0 - T / 2 - 0.005, (y0 + y1) / 2, z, 0.01, y1 - y0, 0.025, mat("M_GreyBrickDark"))
            else:
                p.box(x1 + T / 2 + 0.005, (y0 + y1) / 2, z, 0.01, y1 - y0, 0.025, mat("M_GreyBrickDark"))
        z += 0.32


def snow_heaps(p, house):
    """북·동·서 벽 밑 눈 더미 (치우지 않은 쪽)"""
    x0, y0, x1, y1 = house
    for i in range(6):
        t = (i + 0.5) / 6
        p.box(x0 + (x1 - x0) * t, y1 + T / 2 + 0.35, 0, 1.6, 0.7, 0.18 + 0.08 * (i % 3), mat("M_Snow"), 0.05 * (i % 2))
    for xx in (x0 - T / 2 - 0.3, x1 + T / 2 + 0.3):
        for i in range(4):
            p.box(xx, y0 + 1.2 + i * 1.9, 0, 0.6, 1.5, 0.15 + 0.07 * (i % 2), mat("M_Snow"))


def hanging_goods(p, x, y, z, kind):
    """천장 들보에 매단 물건: 'straw' 짚신·바구니 / 'garlic' 마늘 묶음"""
    p.beam((x, y, z), (x, y, z - 0.35), 0.015, mat("M_WoodDark"))
    if kind == "straw":
        for k in range(3):
            p.box(x, y, z - 0.45 - k * 0.12, 0.1, 0.24, 0.05, mat("M_Straw"))
    elif kind == "basket":
        p.cyl((x, y, z - 0.7), (x, y, z - 0.4), 0.2, mat("M_Straw"), 8)
    else:
        for k in range(4):
            p.cyl((x + (k % 2) * 0.07, y, z - 0.45 - k * 0.09), (x + (k % 2) * 0.07, y, z - 0.37 - k * 0.09), 0.06, mat("M_Porcelain"), 6)


def detail_a(C):
    """집 A 세부 (3차): 벽돌 줄눈·눈 더미·연통·실내 생활 소품"""
    H = (-26.0, 42.0, -14.0, 50.0)
    g = Part("HouseA_Detail", C)                       # 늘 보임 (1층 실내·바깥 옆·뒤)
    f = Part("Floor2_HouseA_Detail", C)                # 2층 가구 (1층에 있을 때 숨김)
    u = Part("Cutaway_HouseA_Detail", C)               # 정면·위층 바깥 (집 안에 있으면 숨김)
    brick_courses(g, H, ("N", "E", "W"), 0.45, H1)
    brick_courses(u, H, ("N", "E", "W", "S"), H1 + 0.25, H1 + H2)
    brick_courses(u, H, ("S",), 0.45, H1)
    snow_heaps(g, H)
    # 캉 연기를 빼는 벽돌 굴뚝 (동쪽 박공 쪽 지붕 위)
    u.box(-14.9, 46.9, H1 + H2 + 0.6, 0.55, 0.55, 2.0, mat("M_GreyBrickDark"))
    u.box(-14.9, 46.9, H1 + H2 + 2.6, 0.7, 0.7, 0.1, mat("M_GreyBrickDark"))
    u.box(-14.9, 46.9, H1 + H2 + 2.7, 0.6, 0.6, 0.08, mat("M_Snow"))
    # ── 1층 부엌: 대나무 찜통 세 단, 도마와 칼, 쌀 뒤주
    for k in range(3):
        g.cyl((-23.95, 43.65, 0.96 + k * 0.16), (-23.95, 43.65, 1.1 + k * 0.16), 0.24, mat("M_Straw"), 10)
    g.cyl((-23.95, 43.65, 1.44), (-23.95, 43.65, 1.48), 0.25, mat("M_Straw"), 10)
    g.box(-25.3, 42.85, 0.96, 0.5, 0.3, 0.05, mat("M_Wood"))
    g.box(-25.25, 42.85, 1.01, 0.22, 0.08, 0.01, mat("M_Rail"))
    g.box(-25.45, 48.2, 0, 0.6, 0.55, 0.75, mat("M_Wood"))                   # 쌀 뒤주
    g.box(-25.45, 48.2, 0.75, 0.66, 0.6, 0.05, mat("M_WoodDark"))
    # ── 1층 가게: 문 서쪽에 아가리 벌린 곡식 자루 셋 + 됫박, 북쪽 기름 항아리·뒤주, 매단 물건
    for k, xx in enumerate((-23.1, -22.4, -21.7)):
        g.cyl((xx, 42.65, 0.05), (xx, 42.65, 0.65), 0.28, mat("M_Sack"), 8)
        g.cyl((xx, 42.65, 0.62), (xx, 42.65, 0.66), 0.24, mat("M_Felt" if k == 1 else "M_Paper"), 8)  # 곡식 (콩·쌀)
    g.box(-22.4, 42.65, 0.66, 0.16, 0.12, 0.08, mat("M_Wood"))               # 됫박
    for k, xx in enumerate((-16.6, -16.0)):
        jar(g, xx, 49.25, 0.22, 0.6)                                         # 기름 항아리
    g.box(-15.0, 49.1, 0, 0.9, 0.7, 0.9, mat("M_WoodDark"))                  # 상품 궤
    g.box(-15.0, 49.1, 0.9, 0.95, 0.75, 0.04, mat("M_Wood"))
    for (hx, hy, kind) in ((-22.5, 43.4, "straw"), (-22.5, 44.3, "basket"), (-18.0, 43.6, "garlic"),
                           (-18.0, 44.5, "straw"), (-22.5, 47.3, "garlic")):
        hanging_goods(g, hx, hy, H1 - 0.45, kind)
    # 계산대 앞면 널판 무늬, 계산대 위 붓·벼루
    for k in range(3):
        g.box(-17.02, 44.4 + k * 1.1, 0.2, 0.02, 0.8, 0.6, mat("M_Wood"))
    g.box(-16.3, 46.3, 1.06, 0.2, 0.14, 0.03, mat("M_StoneDark"))
    g.beam((-16.15, 46.2, 1.09), (-16.0, 46.5, 1.1), 0.02, mat("M_WoodDark"))
    # ── 2층: 옷장(衣櫃, 쇠 장식), 세숫대야 받침, 캉탁 위 긴 담뱃대·쌈지, 궤짝 위 짚 바구니
    f.box(-15.0, 49.35, H1, 1.1, 0.55, 1.8, mat("M_Lacquer"))
    for zz in (H1 + 0.5, H1 + 1.3):
        f.box(-15.0, 49.06, zz, 0.12, 0.02, 0.08, mat("M_Brass"))
    f.box(-15.0, 49.07, H1 + 0.9, 0.02, 0.02, 1.7, mat("M_WoodDark"))
    f.beam((-21.4, 42.7, H1), (-21.4, 42.7, H1 + 0.8), 0.04, mat("M_WoodDark"))     # 대야 받침
    f.beam((-21.0, 42.7, H1), (-21.0, 42.7, H1 + 0.8), 0.04, mat("M_WoodDark"))
    f.cyl((-21.2, 42.7, H1 + 0.8), (-21.2, 42.7, H1 + 0.9), 0.22, mat("M_Brass"), 10)
    f.beam((-21.2, 42.65, H1 + 1.2), (-21.2, 42.65, H1 + 1.25), 0.3, mat("M_Paper"))   # 걸린 수건
    f.beam((-15.3, 44.5, H1 + 0.9), (-14.9, 45.1, H1 + 0.9), 0.025, mat("M_WoodDark"))  # 긴 담뱃대
    f.box(-15.4, 45.2, H1 + 0.89, 0.12, 0.1, 0.04, mat("M_Felt"))
    for k in range(4):                                                        # 궤짝 위 짚 바구니
        f.cyl((-24.9 + (k % 2) * 0.5, 47.3, H1 + 1.1), (-24.9 + (k % 2) * 0.5, 47.3, H1 + 1.3), 0.18, mat("M_Straw"), 8)
    for p in (g, f, u):
        p.build()


def detail_b(C):
    """집 B 세부 (3차): 홈통·전선·눈 더미·실내 생활 소품"""
    H = (14.0, 42.0, 24.0, 50.0)
    g = Part("HouseB_Detail", C)
    f = Part("Floor2_HouseB_Detail", C)
    u = Part("Cutaway_HouseB_Detail", C)
    snow_heaps(g, H)
    # 남쪽 처마 홈통(雨樋)과 동쪽 모서리 선홈통 — 정면이라 Cutaway_
    rise = 8.0 * 0.28
    u.cyl((13.6, 41.55, H1 + H2 - 0.2), (24.4, 41.55, H1 + H2 - 0.2), 0.07, mat("M_Brass"), 6)
    u.cyl((24.35, 41.6, H1 + H2 - 0.2), (24.35, 41.6, 0.2), 0.05, mat("M_Brass"), 6)
    # 2층 정면 불 켜진 창 앞 난간(手すり)
    u.box(21.5, 41.6, H1 + 0.45, 1.9, 0.06, 0.05, mat("M_WoodDark"))
    for k in range(6):
        u.box(20.65 + k * 0.34, 41.62, H1 + 0.15, 0.04, 0.04, 0.32, mat("M_WoodDark"))
    # 전신주와 집으로 들어가는 전선·애자 (1920년 안동 일본 시가에는 전등이 들어와 있었다[통설])
    g.cyl((25.4, 41.0, 0), (25.4, 41.0, 7.2), 0.12, mat("M_WoodDark"), 6)
    g.beam((24.7, 41.0, 6.8), (26.1, 41.0, 6.8), 0.09, mat("M_WoodDark"))
    for xx in (24.8, 26.0):
        g.cyl((xx, 41.0, 6.85), (xx, 41.0, 7.0), 0.05, mat("M_Porcelain"), 6)
    g.beam((24.8, 41.0, 7.0), (24.25, 43.0, H1 + 2.4), 0.02, mat("M_Iron"))
    g.cyl((24.27, 43.0, H1 + 2.35), (24.4, 43.0, H1 + 2.35), 0.05, mat("M_Porcelain"), 6)
    # ── 1층: 금고(金庫), 술병 상자·간장 통, 장부 걸이, 안쪽 노렌
    g.box(14.65, 48.0, 0.15, 0.6, 0.55, 0.75, mat("M_Iron"))
    g.box(14.96, 48.0, 0.55, 0.02, 0.3, 0.3, mat("M_StoneDark"))
    g.cyl((14.98, 48.0, 0.7), (15.0, 48.0, 0.7), 0.06, mat("M_Brass"), 8)
    g.box(23.3, 45.9, 0.05, 0.6, 0.45, 0.3, mat("M_Wood"))                    # 술병 상자
    for k in range(6):
        xx, yy = 23.12 + (k % 3) * 0.18, 45.78 + (k // 3) * 0.22
        g.cyl((xx, yy, 0.35), (xx, yy, 0.75), 0.05, mat("M_Glass" if k % 2 else "M_Pottery"), 6)
    g.cyl((23.3, 46.9, 0.05), (23.3, 46.9, 0.7), 0.27, mat("M_Wood"), 10)    # 간장 통
    g.cyl((23.3, 46.9, 0.4), (23.3, 46.9, 0.45), 0.28, mat("M_WoodDark"), 10)
    g.box(16.0, 49.6, 1.2, 0.3, 0.04, 0.45, mat("M_Paper"))                   # 대복장 걸이
    g.beam((16.0, 49.62, 1.7), (16.0, 49.62, 1.62), 0.02, mat("M_Iron"))
    g.box(18.3, 45.4, 1.75, 0.04 + 0.0, 0.04, 0.6, mat("M_WoodDark"))         # 안쪽 노렌 막대
    g.box(17.4, 45.4, 2.2, 1.9, 0.03, 0.04, mat("M_WoodDark"))
    for k in range(3):
        g.box(16.75 + k * 0.62, 45.42, 1.6, 0.58, 0.01, 0.6, mat("M_Cloth_Navy"))
    # ── 2층: 책장, 경대(鏡臺), 신문, 재떨이, 개어 둔 겉옷
    f.box(23.55, 47.85, H1, 0.4, 0.9, 1.3, mat("M_Wood"))
    for zz in (H1 + 0.35, H1 + 0.75):
        f.box(23.55, 47.85, zz, 0.4, 0.9, 0.03, mat("M_WoodDark"))
        for k in range(6):
            f.box(23.5, 47.5 + k * 0.13, zz + 0.03, 0.2, 0.08, 0.26 + 0.04 * (k % 2),
                  mat(("M_Paper", "M_Cloth_Navy", "M_Felt")[k % 3]))
    f.box(16.6, 42.6, H1 + 0.03, 0.5, 0.35, 0.35, mat("M_Lacquer"))          # 경대
    f.box(16.6, 42.48, H1 + 0.38, 0.32, 0.03, 0.45, mat("M_Glass"))
    f.box(19.6, 46.6, H1 + 0.03, 0.45, 0.6, 0.01, mat("M_Paper"))             # 신문
    f.cyl((22.2, 43.75, H1 + 0.4), (22.2, 43.75, H1 + 0.43), 0.07, mat("M_Pottery"), 8)   # 재떨이
    f.beam((22.25, 43.6, H1 + 0.42), (22.5, 43.55, H1 + 0.42), 0.015, mat("M_WoodDark"))  # 담뱃대(키세루)
    f.box(17.6, 47.6, H1 + 0.03, 0.6, 0.45, 0.12, mat("M_Iron"))              # 개어 둔 외투
    for p in (g, f, u):
        p.build()


def smoke_marker(C, name, x, y, z):
    """굴뚝 연기 자리 표지 (작은 상자). Unity "아트 입히기"가 숨기고 그 자리에 VFX_Chimney_Smoke를 놓는다"""
    m = Part(f"VFX_Chimney_Smoke_{name}", C)
    m.box(x, y, z, 0.1, 0.1, 0.1, mat("M_Marker"))
    m.build()


def build_houses(C):
    house_a(C)
    house_b(C)
    detail_a(C)
    detail_b(C)
    smoke_marker(C, "HouseA_Kitchen", -25.4, 43.6, H1 + H2 + 1.25)   # 부엌 쇠 연통 끝
    smoke_marker(C, "HouseA_Kang", -14.9, 46.9, H1 + H2 + 2.85)      # 캉 벽돌 굴뚝 끝
    lamp(C, "HouseADoor", -18.9, 41.5, 2.6, post=False)
    lamp(C, "HouseBDoor", 20.1, 41.5, 2.6, post=False)
