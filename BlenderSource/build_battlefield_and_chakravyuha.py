import math
import os
import sys
import bpy
import bmesh
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kurukshetra_blender_utils import (
    create_mesh_object,
    export_fbx_and_blend,
    join_objects,
    make_pbr_material,
    render_preview,
    reset_scene,
    set_origin_world,
)


def build_ground_tile(export_name, variant_idx):
    reset_scene()
    mat_ochre = make_pbr_material("Mat_DryOchre", (0.58, 0.44, 0.27), metallic=0.0, roughness=0.92)
    mat_crack = make_pbr_material("Mat_CrackDark", (0.32, 0.23, 0.14), metallic=0.0, roughness=0.95)

    parts = []
    # 4m x 4m base slab (Z=-0.10..0.0)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 4.0
        v.co.y *= 4.0
        v.co.z = -0.05 + v.co.z * 0.10
    parts.append(create_mesh_object("Tile_Base", bm, mat_ochre))

    # Stylized raised cracked earth plates (3 distinct arrangements)
    layouts = [
        [(-0.9, -0.9, 1.7, 1.6), (0.95, -0.8, 1.6, 1.8), (-0.8, 1.0, 1.8, 1.5), (0.95, 0.95, 1.5, 1.6)],
        [(-1.0, 0.0, 1.5, 3.3), (0.95, -0.95, 1.6, 1.6), (0.95, 0.95, 1.6, 1.6)],
        [(0.0, -1.0, 3.4, 1.4), (-0.9, 0.95, 1.6, 1.5), (0.95, 0.95, 1.5, 1.5)],
    ]
    for i, (cx, cy, sx, sy) in enumerate(layouts[variant_idx % 3]):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            taper = 0.88 if v.co.z > 0 else 1.0
            v.co.x = cx + v.co.x * sx * taper
            v.co.y = cy + v.co.y * sy * taper
            v.co.z = 0.02 + v.co.z * 0.04
        parts.append(create_mesh_object(f"Tile_Plate_{i}", bm, mat_crack if i % 2 == 1 else mat_ochre))

    tile = join_objects(parts, export_name)
    set_origin_world(tile, (0.0, 0.0, 0.0))
    export_fbx_and_blend([tile], export_name, max_tris=2000)
    render_preview([tile], export_name, cam_offset=(3.2, -3.4, 2.8))


def build_battle_rocks():
    reset_scene()
    mat_rock = make_pbr_material("Mat_BattleStone", (0.36, 0.31, 0.26), metallic=0.0, roughness=0.88)

    parts = []
    specs = [(0.0, 0.0, 0.45, 0.65), (0.65, 0.35, 0.30, 0.42), (-0.55, 0.40, 0.25, 0.35)]
    for i, (x, y, z, r) in enumerate(specs):
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=1, radius=r)
        for v in bm.verts:
            v.co.z *= 0.72
            v.co.x *= 1.15 if i == 0 else 0.9
            v.co += Vector((x, y, z * 0.6))
        parts.append(create_mesh_object(f"Rock_{i}", bm, mat_rock))

    rocks = join_objects(parts, "Battle_Rocks")
    set_origin_world(rocks, (0.0, 0.0, 0.0))
    export_fbx_and_blend([rocks], "Battle_Rocks", max_tris=2000)
    render_preview([rocks], "Battle_Rocks", cam_offset=(1.8, -2.0, 1.2))


def build_broken_chariot_wheel():
    reset_scene()
    mat_wood = make_pbr_material("Mat_CharredWood", (0.24, 0.14, 0.08), metallic=0.0, roughness=0.85)
    mat_iron = make_pbr_material("Mat_RustIron", (0.35, 0.22, 0.16), metallic=0.75, roughness=0.58)

    parts = []
    # Broken 3/4 rim lying tilted on ground
    bm = bmesh.new()
    segs = 14
    arc = math.pi * 1.45
    ring = []
    for i in range(segs + 1):
        ang = (arc * i) / segs
        ca, sa = math.cos(ang), math.sin(ang)
        ring.append((
            bm.verts.new((ca * 0.42, 0.05, sa * 0.42)),
            bm.verts.new((ca * 0.42, -0.05, sa * 0.42)),
            bm.verts.new((ca * 0.52, 0.05, sa * 0.52)),
            bm.verts.new((ca * 0.52, -0.05, sa * 0.52)),
        ))
    for i in range(segs):
        a0, a1, a2, a3 = ring[i]
        b0, b1, b2, b3 = ring[i + 1]
        bm.faces.new((a0, b0, b2, a2))
        bm.faces.new((a3, b3, b1, a1))
        bm.faces.new((a2, b2, b3, a3))
        bm.faces.new((a1, b1, b0, a0))
    bm.faces.new((ring[0][0], ring[0][2], ring[0][3], ring[0][1]))
    bm.faces.new((ring[-1][1], ring[-1][3], ring[-1][2], ring[-1][0]))
    parts.append(create_mesh_object("BrokenRim", bm, mat_wood))

    # Hub & surviving spokes
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=0.10, radius2=0.10, depth=0.20,
                          matrix=Matrix.Rotation(math.pi / 2, 4, 'X'))
    parts.append(create_mesh_object("BrokenHub", bm, mat_iron))

    for s in range(7):
        ang = (arc * s) / 6.0
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.02, radius2=0.015, depth=0.38,
                              matrix=Matrix.Rotation(-ang, 4, 'Y') @ Matrix.Translation((0, 0, 0.24)))
        parts.append(create_mesh_object(f"BrokenSpoke_{s}", bm, mat_wood))

    prop = join_objects(parts, "BrokenChariotWheel")
    prop.rotation_euler = (math.radians(65), 0.0, math.radians(20))
    prop.location = (0.0, 0.0, 0.18)
    set_origin_world(prop, (0.0, 0.0, 0.0))
    export_fbx_and_blend([prop], "BrokenChariotWheel", max_tris=2000)
    render_preview([prop], "BrokenChariotWheel", cam_offset=(1.3, -1.5, 0.9))


def build_war_banner():
    reset_scene()
    mat_wood = make_pbr_material("Mat_PoleWood", (0.20, 0.12, 0.07), metallic=0.0, roughness=0.75)
    mat_rust = make_pbr_material("Mat_RustBanner", (0.62, 0.16, 0.10), metallic=0.0, roughness=0.85)
    mat_gold = make_pbr_material("Mat_BannerBrass", (0.82, 0.60, 0.22), metallic=0.85, roughness=0.30)

    parts = []
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.04, radius2=0.03, depth=3.0,
                          matrix=Matrix.Translation((0, 0, 1.5)))
    parts.append(create_mesh_object("Pole", bm, mat_wood))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.05, radius2=0.004, depth=0.20,
                          matrix=Matrix.Translation((0, 0, 3.08)))
    parts.append(create_mesh_object("SpearTip", bm, mat_gold))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.02, radius2=0.02, depth=0.75,
                          matrix=Matrix.Translation((0.35, 0, 2.75)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))
    parts.append(create_mesh_object("Crossbar", bm, mat_gold))

    bm = bmesh.new()
    rows, cols = 6, 4
    verts_grid = []
    for r in range(rows + 1):
        t = r / rows
        row = []
        for c in range(cols + 1):
            u = c / cols
            x = 0.05 + u * 0.66 * (1.0 - 0.12 * t)
            y = math.sin(t * 4.0 + u) * 0.035
            z = 2.74 - t * 1.45 - (0.18 if r == rows and c == cols // 2 else 0.0)
            row.append(bm.verts.new((x, y, z)))
        verts_grid.append(row)
    for r in range(rows):
        for c in range(cols):
            bm.faces.new((verts_grid[r][c], verts_grid[r][c + 1], verts_grid[r + 1][c + 1], verts_grid[r + 1][c]))
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.012)
    parts.append(create_mesh_object("Cloth", bm, mat_rust))

    banner = join_objects(parts, "WarBanner")
    set_origin_world(banner, (0.0, 0.0, 0.0))
    export_fbx_and_blend([banner], "WarBanner", max_tris=2000)
    render_preview([banner], "WarBanner", cam_offset=(2.2, -3.6, 1.0))


def build_torch_stand():
    reset_scene()
    mat_iron = make_pbr_material("Mat_CharcoalIron", (0.16, 0.16, 0.18), metallic=0.85, roughness=0.45)
    mat_flame = make_pbr_material("Mat_TorchFire", (1.0, 0.50, 0.10), metallic=0.0, roughness=0.2,
                                  emission_color=(1.0, 0.52, 0.10), emission_strength=6.5)

    parts = []
    # Tripod base + pole + brazier bowl (1.8m tall)
    for i in range(3):
        ang = (2.0 * math.pi * i) / 3.0
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.025, radius2=0.02, depth=0.55,
                              matrix=Matrix.Rotation(ang, 4, 'Z') @ Matrix.Translation((0.16, 0, 0.22)) @ Matrix.Rotation(math.radians(-32), 4, 'Y'))
        parts.append(create_mesh_object(f"Leg_{i}", bm, mat_iron))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.035, radius2=0.028, depth=1.45,
                          matrix=Matrix.Translation((0, 0, 0.92)))
    parts.append(create_mesh_object("Shaft", bm, mat_iron))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=0.08, radius2=0.22, depth=0.18,
                          matrix=Matrix.Translation((0, 0, 1.68)))
    parts.append(create_mesh_object("Brazier", bm, mat_iron))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.10, radius2=0.005, depth=0.28,
                          matrix=Matrix.Translation((0, 0, 1.88)))
    parts.append(create_mesh_object("Flame", bm, mat_flame))

    torch = join_objects(parts, "TorchStand")
    set_origin_world(torch, (0.0, 0.0, 0.0))
    export_fbx_and_blend([torch], "TorchStand", max_tris=2000)
    render_preview([torch], "TorchStand", cam_offset=(1.6, -2.2, 0.9))


def build_camp_tent():
    reset_scene()
    mat_canvas = make_pbr_material("Mat_TentSaffron", (0.76, 0.42, 0.16), metallic=0.0, roughness=0.86)
    mat_trim = make_pbr_material("Mat_TentRust", (0.52, 0.16, 0.10), metallic=0.0, roughness=0.84)
    mat_wood = make_pbr_material("Mat_TentWood", (0.22, 0.13, 0.08), metallic=0.0, roughness=0.75)

    parts = []
    # 3.6m x 3.6m square pavilion tent, height 3.0m
    for px in (-1.7, 1.7):
        for py in (-1.7, 1.7):
            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.05, radius2=0.04, depth=2.1,
                                  matrix=Matrix.Translation((px, py, 1.05)))
            parts.append(create_mesh_object(f"CornerPole_{px}_{py}", bm, mat_wood))

    # Central mast
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.06, radius2=0.04, depth=3.2,
                          matrix=Matrix.Translation((0, 0, 1.6)))
    parts.append(create_mesh_object("CenterPole", bm, mat_wood))

    # Pyramid roof canopy
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=4, radius1=2.65, radius2=0.06, depth=1.15,
                          matrix=Matrix.Translation((0, 0, 2.55)) @ Matrix.Rotation(math.pi / 4, 4, 'Z'))
    parts.append(create_mesh_object("TentRoof", bm, mat_canvas))

    # Decorative skirt band
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=False, cap_tris=False, segments=4, radius1=2.65, radius2=2.65, depth=0.25,
                          matrix=Matrix.Translation((0, 0, 1.88)) @ Matrix.Rotation(math.pi / 4, 4, 'Z'))
    parts.append(create_mesh_object("TentValance", bm, mat_trim))

    tent = join_objects(parts, "CampTent")
    set_origin_world(tent, (0.0, 0.0, 0.0))
    export_fbx_and_blend([tent], "CampTent", max_tris=2000)
    render_preview([tent], "CampTent", cam_offset=(4.0, -4.5, 2.6))


def build_fallen_spear_arrows():
    reset_scene()
    mat_wood = make_pbr_material("Mat_FallenWood", (0.28, 0.17, 0.09), metallic=0.0, roughness=0.72)
    mat_steel = make_pbr_material("Mat_FallenSteel", (0.58, 0.60, 0.64), metallic=0.88, roughness=0.35)

    parts = []
    # Fallen spear + 3 broken arrows stuck at angles
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.018, radius2=0.015, depth=1.9,
                          matrix=Matrix.Translation((0, 0, 0.04)) @ Matrix.Rotation(math.radians(86), 4, 'Y'))
    parts.append(create_mesh_object("FallenSpear", bm, mat_wood))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=4, radius1=0.045, radius2=0.002, depth=0.22,
                          matrix=Matrix.Translation((1.05, 0, 0.10)) @ Matrix.Rotation(math.radians(86), 4, 'Y'))
    parts.append(create_mesh_object("FallenSpearHead", bm, mat_steel))

    for idx, (ax, ay, rx, ry) in enumerate([(-0.3, 0.25, 22, 18), (0.15, -0.30, -18, 28), (0.45, 0.15, 14, -22)]):
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=5, radius1=0.008, radius2=0.006, depth=0.75,
                              matrix=Matrix.Translation((ax, ay, 0.34)) @ Matrix.Rotation(math.radians(rx), 4, 'X') @ Matrix.Rotation(math.radians(ry), 4, 'Y'))
        parts.append(create_mesh_object(f"StuckArrow_{idx}", bm, mat_wood))

    cluster = join_objects(parts, "FallenSpearArrows")
    set_origin_world(cluster, (0.0, 0.0, 0.0))
    export_fbx_and_blend([cluster], "FallenSpearArrows", max_tris=2000)
    render_preview([cluster], "FallenSpearArrows", cam_offset=(1.8, -2.0, 1.2))


def build_distant_ridge():
    reset_scene()
    mat_ridge = make_pbr_material("Mat_DistantRidge", (0.28, 0.21, 0.17), metallic=0.0, roughness=0.95)

    bm = bmesh.new()
    # 24m wide low-poly jagged horizon ridge
    cols = 12
    heights = [0.5, 2.2, 4.1, 3.0, 5.5, 4.2, 2.4, 4.8, 6.2, 3.6, 2.0, 0.6, 0.2]
    front_v = []
    peak_v = []
    back_v = []
    for i in range(cols + 1):
        x = -12.0 + (24.0 * i) / cols
        h = heights[i]
        front_v.append(bm.verts.new((x, -2.5, 0.0)))
        peak_v.append(bm.verts.new((x, 0.0, h)))
        back_v.append(bm.verts.new((x, 2.5, 0.0)))
    for i in range(cols):
        bm.faces.new((front_v[i], front_v[i + 1], peak_v[i + 1], peak_v[i]))
        bm.faces.new((peak_v[i], peak_v[i + 1], back_v[i + 1], back_v[i]))
    ridge = create_mesh_object("DistantRidge", bm, mat_ridge)
    set_origin_world(ridge, (0.0, 0.0, 0.0))
    export_fbx_and_blend([ridge], "DistantRidge", max_tris=2000)
    render_preview([ridge], "DistantRidge", cam_offset=(0.0, -18.0, 5.0))


def build_chakravyuha_arena():
    reset_scene()
    mat_stone = make_pbr_material("Mat_ChakraStone", (0.48, 0.39, 0.30), metallic=0.0, roughness=0.84)
    mat_wall = make_pbr_material("Mat_ChakraWall", (0.34, 0.26, 0.20), metallic=0.0, roughness=0.88)
    mat_pole = make_pbr_material("Mat_ChakraPole", (0.20, 0.12, 0.07), metallic=0.0, roughness=0.72)

    ring_colors = [
        (0.75, 0.18, 0.12),  # Ring 1 crimson
        (0.85, 0.45, 0.10),  # Ring 2 saffron
        (0.88, 0.72, 0.18),  # Ring 3 gold
        (0.20, 0.56, 0.32),  # Ring 4 emerald
        (0.18, 0.44, 0.74),  # Ring 5 cobalt
        (0.45, 0.22, 0.62),  # Ring 6 indigo
        (0.92, 0.88, 0.78),  # Ring 7 ivory-gold
    ]
    banner_mats = [make_pbr_material(f"Mat_RingBanner_{i+1}", c, roughness=0.8) for i, c in enumerate(ring_colors)]

    parts = []
    # 7 concentric rings, total diameter 60m (outer radius 30m), each inner ring raised +0.3m
    # Ring 1 outer=30..26.5, Ring 2=26..22.5, ..., Ring 7=6..2.5, plus Central Dais r=3.5
    segs = 32
    for r_idx in range(7):
        r_outer = 30.0 - r_idx * 3.8
        r_inner = r_outer - 3.0
        top_z = r_idx * 0.3
        # Ring walkway floor slab
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r_outer, radius2=r_outer, depth=0.35,
                              matrix=Matrix.Translation((0, 0, top_z - 0.175)))
        parts.append(create_mesh_object(f"RingFloor_{r_idx+1}", bm, mat_stone))

        # Low outer perimeter wall segments with a gate gap rotating around the spiral
        gate_seg = (r_idx * 5) % segs
        wall_r = r_outer - 0.35
        for s in range(segs):
            if s in (gate_seg, (gate_seg + 1) % segs):
                continue  # Spiral entrance gap for Chakravyuha_Gate
            ang = (2.0 * math.pi * (s + 0.5)) / segs
            seg_len = (2.0 * math.pi * wall_r) / segs * 0.94
            wx, wy = math.cos(ang) * wall_r, math.sin(ang) * wall_r
            bm = bmesh.new()
            bmesh.ops.create_cube(bm, size=1.0)
            for v in bm.verts:
                v.co.x *= 0.45
                v.co.y *= seg_len
                v.co.z = top_z + 0.85 + v.co.z * 1.7
            bmesh.ops.transform(bm, matrix=Matrix.Translation((wx, wy, 0.0)) @ Matrix.Rotation(ang, 4, 'Z'), verts=bm.verts)
            parts.append(create_mesh_object(f"RingWall_{r_idx+1}_{s}", bm, mat_wall))

        # Distinct colored ring banner at the gate opening side
        b_ang = (2.0 * math.pi * gate_seg) / segs
        bx, by = math.cos(b_ang) * (r_outer - 0.5), math.sin(b_ang) * (r_outer - 0.5)
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.05, radius2=0.04, depth=3.2,
                              matrix=Matrix.Translation((bx, by, top_z + 1.6)))
        parts.append(create_mesh_object(f"RingBannerPole_{r_idx+1}", bm, mat_pole))

        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x *= 0.03
            v.co.y *= 0.8
            v.co.z *= 1.5
        bmesh.ops.transform(bm, matrix=Matrix.Translation((bx, by, top_z + 2.3)) @ Matrix.Rotation(b_ang, 4, 'Z'), verts=bm.verts)
        parts.append(create_mesh_object(f"RingBannerCloth_{r_idx+1}", bm, banner_mats[r_idx]))

    # Central elevated dais (ring 7 center)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=24, radius1=4.2, radius2=3.8, depth=0.5,
                          matrix=Matrix.Translation((0, 0, 6 * 0.3 + 0.25)))
    parts.append(create_mesh_object("Central_Dais", bm, mat_stone))

    arena = join_objects(parts, "Chakravyuha_Arena")
    set_origin_world(arena, (0.0, 0.0, 0.0))
    export_fbx_and_blend([arena], "Chakravyuha_Arena", max_tris=20000)
    render_preview([arena], "Chakravyuha_Arena", cam_offset=(28.0, -32.0, 26.0))


def build_chakravyuha_gate():
    reset_scene()
    mat_stone = make_pbr_material("Mat_GateStone", (0.38, 0.30, 0.23), metallic=0.0, roughness=0.86)
    mat_bronze = make_pbr_material("Mat_GateBronze", (0.55, 0.40, 0.18), metallic=0.82, roughness=0.35)

    frame_parts = []
    # Arch pillars (span 4.0m wide, 3.6m tall)
    for px in (-2.1, 2.1):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x = px + v.co.x * 0.65
            v.co.y *= 0.85
            v.co.z = 1.7 + v.co.z * 3.4
        frame_parts.append(create_mesh_object(f"Gate_Pillar_{px}", bm, mat_stone))

    # Arch lintel
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 5.2
        v.co.y *= 0.95
        v.co.z = 3.65 + v.co.z * 0.6
    frame_parts.append(create_mesh_object("Gate_Lintel", bm, mat_stone))
    arch = join_objects(frame_parts, "Chakravyuha_GateArch")
    set_origin_world(arch, (0.0, 0.0, 0.0))

    # Separate moving gate door with pivot at bottom-center (0, 0, 0) so Unity can slide/rotate it open
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 3.55
        v.co.y *= 0.20
        v.co.z = 1.65 + v.co.z * 3.3
    door = create_mesh_object("Chakravyuha_GateDoor", bm, mat_bronze)
    set_origin_world(door, (0.0, 0.0, 0.0))

    export_fbx_and_blend([arch, door], "Chakravyuha_Gate", max_tris=2000)
    render_preview([arch, door], "Chakravyuha_Gate", cam_offset=(4.0, -5.0, 2.4))


if __name__ == "__main__":
    build_ground_tile("GroundTile_A", 0)
    build_ground_tile("GroundTile_B", 1)
    build_ground_tile("GroundTile_C", 2)
    build_battle_rocks()
    build_broken_chariot_wheel()
    build_war_banner()
    build_torch_stand()
    build_camp_tent()
    build_fallen_spear_arrows()
    build_distant_ridge()
    build_chakravyuha_arena()
    build_chakravyuha_gate()
