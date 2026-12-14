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


def build_court_hall():
    reset_scene()
    mat_marble = make_pbr_material("Mat_CourtStone", (0.68, 0.56, 0.42), metallic=0.0, roughness=0.62)
    mat_red = make_pbr_material("Mat_CourtDeepRed", (0.52, 0.09, 0.09), metallic=0.0, roughness=0.78)
    mat_gold = make_pbr_material("Mat_CourtGold", (0.88, 0.68, 0.22), metallic=0.88, roughness=0.25)
    mat_lamp = make_pbr_material("Mat_CourtLampGlow", (1.0, 0.65, 0.20), metallic=0.0, roughness=0.2,
                                 emission_color=(1.0, 0.62, 0.18), emission_strength=4.5)

    parts = []
    # 30m x 18m floor (X=-15..15, Y=-9..9)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 30.0
        v.co.y *= 18.0
        v.co.z = -0.15 + v.co.z * 0.3
    parts.append(create_mesh_object("Court_Floor", bm, mat_marble))

    # Central crimson carpet runner
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 22.0
        v.co.y *= 4.2
        v.co.z = 0.015 + v.co.z * 0.03
    parts.append(create_mesh_object("Court_Carpet", bm, mat_red))

    # Raised throne dais at +X end (x=11..14.5) with 3 steps
    for s in range(3):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        w = 4.6 - s * 0.5
        for v in bm.verts:
            v.co.x = 12.2 + s * 0.35 + v.co.x * w
            v.co.y *= 7.5 - s * 0.6
            v.co.z = (s + 0.5) * 0.24 + v.co.z * 0.24
        parts.append(create_mesh_object(f"Throne_Step_{s}", bm, mat_marble))

    # Throne seat
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x = 13.4 + v.co.x * 1.1
        v.co.y *= 1.3
        v.co.z = 1.2 + v.co.z * 1.0
    parts.append(create_mesh_object("Throne_Base", bm, mat_gold))

    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x = 13.85 + v.co.x * 0.25
        v.co.y *= 1.4
        v.co.z = 2.1 + v.co.z * 1.8
    parts.append(create_mesh_object("Throne_Back", bm, mat_gold))

    # Two rows of tall carved pillars (6 per row = 12 pillars)
    for row_y in (-5.5, 5.5):
        for i in range(6):
            px = -11.0 + i * 4.4
            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=0.42, radius2=0.36, depth=6.5,
                                  matrix=Matrix.Translation((px, row_y, 3.25)))
            parts.append(create_mesh_object(f"Pillar_{row_y}_{i}", bm, mat_marble))

            bm = bmesh.new()
            bmesh.ops.create_cube(bm, size=1.0)
            for v in bm.verts:
                v.co.x = px + v.co.x * 1.05
                v.co.y = row_y + v.co.y * 1.05
                v.co.z = 6.55 + v.co.z * 0.35
            parts.append(create_mesh_object(f"Pillar_Cap_{row_y}_{i}", bm, mat_gold))

            # Hanging lamp & drape between pillars
            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.22, radius2=0.06, depth=0.35,
                                  matrix=Matrix.Translation((px, row_y * 0.78, 4.8)))
            parts.append(create_mesh_object(f"Court_Lamp_{row_y}_{i}", bm, mat_lamp))

    # Deep red drapes along side walls
    for wy in (-8.7, 8.7):
        for i in range(5):
            dx = -9.0 + i * 4.5
            bm = bmesh.new()
            bmesh.ops.create_cube(bm, size=1.0)
            for v in bm.verts:
                v.co.x = dx + v.co.x * 1.5
                v.co.y = wy + v.co.y * 0.18
                v.co.z = 3.8 + v.co.z * 5.2
            parts.append(create_mesh_object(f"Drape_{wy}_{i}", bm, mat_red))

    hall = join_objects(parts, "Court_Hall")
    set_origin_world(hall, (0.0, 0.0, 0.0))
    export_fbx_and_blend([hall], "Court_Hall", max_tris=20000)
    render_preview([hall], "Court_Hall", cam_offset=(-18.0, -14.0, 9.0))


def build_court_dice_table():
    reset_scene()
    mat_wood = make_pbr_material("Mat_DiceTableWood", (0.24, 0.12, 0.07), metallic=0.0, roughness=0.52)
    mat_gold = make_pbr_material("Mat_DiceTableGold", (0.88, 0.68, 0.22), metallic=0.88, roughness=0.26)
    mat_ivory = make_pbr_material("Mat_IvoryDice", (0.94, 0.90, 0.78), metallic=0.0, roughness=0.35)

    parts = []
    # Carved pedestal base
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=0.48, radius2=0.26, depth=0.62,
                          matrix=Matrix.Translation((0, 0, 0.31)))
    parts.append(create_mesh_object("Table_Base", bm, mat_wood))

    # 1.2m x 1.2m tabletop at Z=0.72
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 1.2
        v.co.y *= 1.2
        v.co.z = 0.68 + v.co.z * 0.12
    parts.append(create_mesh_object("Table_Top", bm, mat_wood))

    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 1.24
        v.co.y *= 1.24
        v.co.z = 0.68 + v.co.z * 0.06
    parts.append(create_mesh_object("Table_Trim", bm, mat_gold))

    # Two long traditional dice (pasha) on table
    for dx in (-0.12, 0.12):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x = dx + v.co.x * 0.03
            v.co.y *= 0.12
            v.co.z = 0.755 + v.co.z * 0.03
        parts.append(create_mesh_object(f"Pasha_Die_{dx}", bm, mat_ivory))

    table = join_objects(parts, "Court_DiceTable")
    set_origin_world(table, (0.0, 0.0, 0.0))
    export_fbx_and_blend([table], "Court_DiceTable", max_tris=2000)
    render_preview([table], "Court_DiceTable", cam_offset=(1.4, -1.6, 1.1))


def build_court_mannequin():
    reset_scene()
    mat_robe = make_pbr_material("Mat_CouncilRobe", (0.76, 0.66, 0.50), metallic=0.0, roughness=0.78)
    mat_sash = make_pbr_material("Mat_CouncilSash", (0.64, 0.14, 0.12), metallic=0.0, roughness=0.75)
    mat_crown = make_pbr_material("Mat_CouncilCrown", (0.86, 0.66, 0.20), metallic=0.88, roughness=0.28)

    parts = []
    # Stylized capsule-based standing council figure (~1.8m tall)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.28, radius2=0.20, depth=1.35,
                          matrix=Matrix.Translation((0, 0, 0.675)))
    parts.append(create_mesh_object("Torso", bm, mat_robe))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=0.22, radius2=0.22, depth=0.18,
                          matrix=Matrix.Translation((0, 0, 1.15)))
    parts.append(create_mesh_object("Sash", bm, mat_sash))

    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.14, matrix=Matrix.Translation((0, 0, 1.52)))
    parts.append(create_mesh_object("Head", bm, mat_robe))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=0.13, radius2=0.05, depth=0.22,
                          matrix=Matrix.Translation((0, 0, 1.72)))
    parts.append(create_mesh_object("Crown", bm, mat_crown))

    fig = join_objects(parts, "Court_Mannequin")
    set_origin_world(fig, (0.0, 0.0, 0.0))
    export_fbx_and_blend([fig], "Court_Mannequin", max_tris=2000)
    render_preview([fig], "Court_Mannequin", cam_offset=(1.6, -2.0, 1.1))


def build_gita_chariot():
    reset_scene()
    mat_wood = make_pbr_material("Mat_ChariotWood", (0.28, 0.16, 0.08), metallic=0.0, roughness=0.65)
    mat_gold = make_pbr_material("Mat_ChariotGold", (0.90, 0.70, 0.22), metallic=0.90, roughness=0.25)
    mat_cloth = make_pbr_material("Mat_ChariotCanopy", (0.85, 0.48, 0.12), metallic=0.0, roughness=0.82)
    mat_horse = make_pbr_material("Mat_WhiteHorse", (0.90, 0.89, 0.85), metallic=0.0, roughness=0.65)

    body_parts = []
    # Raised standing platform (1.6m wide x 1.9m long at Z=0.75)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 1.6
        v.co.y = -0.7 + v.co.y * 1.9
        v.co.z = 0.75 + v.co.z * 0.14
    body_parts.append(create_mesh_object("Chariot_Platform", bm, mat_wood))

    # Front curved-style guard rail + side rails
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 1.65
        v.co.y = 0.22 + v.co.y * 0.12
        v.co.z = 1.28 + v.co.z * 0.95
    body_parts.append(create_mesh_object("Chariot_FrontRail", bm, mat_gold))

    for sx in (-0.78, 0.78):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x = sx + v.co.x * 0.08
            v.co.y = -0.65 + v.co.y * 1.8
            v.co.z = 1.22 + v.co.z * 0.85
        body_parts.append(create_mesh_object(f"Chariot_SideRail_{sx}", bm, mat_wood))

    # Flag mast (Kapi Dhwaja pole)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.04, radius2=0.03, depth=2.8,
                          matrix=Matrix.Translation((0, 0.15, 2.4)))
    body_parts.append(create_mesh_object("Chariot_Mast", bm, mat_gold))

    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 0.04
        v.co.y = -0.35 + v.co.y * 0.95
        v.co.z = 3.3 + v.co.z * 0.8
    body_parts.append(create_mesh_object("Chariot_Flag", bm, mat_cloth))

    # Axle rod (at Y=-0.7, Z=0.65)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.05, radius2=0.05, depth=2.1,
                          matrix=Matrix.Translation((0, -0.7, 0.65)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))
    body_parts.append(create_mesh_object("Chariot_Axle", bm, mat_wood))

    # Yoke pole (Y=0.25..2.8) + cross yoke
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.05, radius2=0.04, depth=2.6,
                          matrix=Matrix.Translation((0, 1.5, 0.82)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'))
    body_parts.append(create_mesh_object("Chariot_Pole", bm, mat_wood))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.04, radius2=0.04, depth=2.8,
                          matrix=Matrix.Translation((0, 2.5, 1.05)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))
    body_parts.append(create_mesh_object("Chariot_Yoke", bm, mat_gold))

    # Four simplified stylized horse bodies in front (total chariot length ~4m)
    for hx in (-1.05, -0.35, 0.35, 1.05):
        # Barrel body
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x = hx + v.co.x * 0.34
            v.co.y = 2.0 + v.co.y * 1.15
            v.co.z = 1.05 + v.co.z * 0.42
        body_parts.append(create_mesh_object(f"Horse_Body_{hx}", bm, mat_horse))
        # Neck & head
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x = hx + v.co.x * 0.22
            v.co.y = 2.62 + v.co.y * 0.32
            v.co.z = 1.42 + v.co.z * 0.48
        body_parts.append(create_mesh_object(f"Horse_Neck_{hx}", bm, mat_horse))
        # 4 simple legs
        for lx in (-0.11, 0.11):
            for ly in (-0.42, 0.42):
                bm = bmesh.new()
                bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=5, radius1=0.04, radius2=0.03, depth=0.85,
                                      matrix=Matrix.Translation((hx + lx, 2.0 + ly, 0.425)))
                body_parts.append(create_mesh_object(f"Horse_Leg_{hx}_{lx}_{ly}", bm, mat_horse))

    chariot_body = join_objects(body_parts, "Chariot_Body")
    set_origin_world(chariot_body, (0.0, 0.0, 0.0))

    # Two separate spoked wheels with pivot at the axle!
    wheels = []
    for side, wx in [("Left", -1.02), ("Right", 1.02)]:
        w_parts = []
        r_in, r_out, segs = 0.54, 0.65, 16
        bm = bmesh.new()
        ring = []
        for i in range(segs):
            ang = (2.0 * math.pi * i) / segs
            ca, sa = math.cos(ang), math.sin(ang)
            ring.append((
                bm.verts.new((wx - 0.05, -0.7 + ca * r_in, 0.65 + sa * r_in)),
                bm.verts.new((wx + 0.05, -0.7 + ca * r_in, 0.65 + sa * r_in)),
                bm.verts.new((wx - 0.05, -0.7 + ca * r_out, 0.65 + sa * r_out)),
                bm.verts.new((wx + 0.05, -0.7 + ca * r_out, 0.65 + sa * r_out)),
            ))
        for i in range(segs):
            ni = (i + 1) % segs
            a0, a1, a2, a3 = ring[i]
            b0, b1, b2, b3 = ring[ni]
            bm.faces.new((a0, b0, b2, a2))
            bm.faces.new((a3, b3, b1, a1))
            bm.faces.new((a2, b2, b3, a3))
            bm.faces.new((a1, b1, b0, a0))
        w_parts.append(create_mesh_object(f"WheelRim_{side}", bm, mat_wood))

        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=0.11, radius2=0.11, depth=0.18,
                              matrix=Matrix.Translation((wx, -0.7, 0.65)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))
        w_parts.append(create_mesh_object(f"WheelHub_{side}", bm, mat_gold))

        for sp in range(8):
            ang = (2.0 * math.pi * sp) / 8.0
            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=5, radius1=0.022, radius2=0.018, depth=0.50,
                                  matrix=Matrix.Translation((wx, -0.7, 0.65)) @ Matrix.Rotation(ang, 4, 'X') @ Matrix.Translation((0, 0, 0.28)))
            w_parts.append(create_mesh_object(f"WheelSpoke_{side}_{sp}", bm, mat_wood))

        w_obj = join_objects(w_parts, f"Chariot_Wheel_{side}")
        set_origin_world(w_obj, (wx, -0.7, 0.65))
        wheels.append(w_obj)

    all_objs = [chariot_body] + wheels
    export_fbx_and_blend(all_objs, "Gita_Chariot", max_tris=15000)
    render_preview(all_objs, "Gita_Chariot", cam_offset=(4.2, -4.4, 2.4))


def build_karna_duel_arena():
    reset_scene()
    mat_dirt = make_pbr_material("Mat_DuelDust", (0.55, 0.40, 0.25), metallic=0.0, roughness=0.92)
    mat_pit = make_pbr_material("Mat_WheelPit", (0.28, 0.19, 0.12), metallic=0.0, roughness=0.95)
    mat_wood = make_pbr_material("Mat_WreckWood", (0.24, 0.14, 0.08), metallic=0.0, roughness=0.80)
    mat_banner = make_pbr_material("Mat_DuelBanner", (0.68, 0.16, 0.10), metallic=0.0, roughness=0.84)

    parts = []
    # 40m circular duel ground (radius 20m)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=32, radius1=20.0, radius2=20.0, depth=0.4,
                          matrix=Matrix.Translation((0, 0, -0.2)))
    parts.append(create_mesh_object("Duel_Ground", bm, mat_dirt))

    # Small sunken wheel pit hazard near center (offset 2.2m, radius 1.4m)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=16, radius1=1.45, radius2=1.15, depth=0.08,
                          matrix=Matrix.Translation((2.2, 0.5, 0.01)))
    parts.append(create_mesh_object("Sunken_WheelPit", bm, mat_pit))

    # Rim of wreckage, fallen beams, and banners at radius ~19m
    for i in range(12):
        ang = (2.0 * math.pi * i) / 12.0
        rx, ry = math.cos(ang) * 19.2, math.sin(ang) * 19.2
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x *= 1.4
            v.co.y *= 3.2
            v.co.z = 0.45 + v.co.z * 0.9
        bmesh.ops.transform(bm, matrix=Matrix.Translation((rx, ry, 0)) @ Matrix.Rotation(ang, 4, 'Z'), verts=bm.verts)
        parts.append(create_mesh_object(f"WreckRim_{i}", bm, mat_wood))

        if i % 2 == 0:
            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.05, radius2=0.04, depth=3.2,
                                  matrix=Matrix.Translation((rx, ry, 1.6)))
            parts.append(create_mesh_object(f"RimPole_{i}", bm, mat_wood))
            bm = bmesh.new()
            bmesh.ops.create_cube(bm, size=1.0)
            for v in bm.verts:
                v.co.x *= 0.03
                v.co.y *= 0.75
                v.co.z *= 1.4
            bmesh.ops.transform(bm, matrix=Matrix.Translation((rx, ry, 2.3)) @ Matrix.Rotation(ang, 4, 'Z'), verts=bm.verts)
            parts.append(create_mesh_object(f"RimBanner_{i}", bm, mat_banner))

    arena = join_objects(parts, "KarnaDuel_Arena")
    set_origin_world(arena, (0.0, 0.0, 0.0))
    export_fbx_and_blend([arena], "KarnaDuel_Arena", max_tris=20000)
    render_preview([arena], "KarnaDuel_Arena", cam_offset=(20.0, -24.0, 16.0))


def build_lake_shore_arena():
    reset_scene()
    mat_sand = make_pbr_material("Mat_LakeSand", (0.68, 0.56, 0.36), metallic=0.0, roughness=0.88)
    mat_water = make_pbr_material("Mat_LakeWater", (0.14, 0.36, 0.44), metallic=0.1, roughness=0.12)
    mat_stone = make_pbr_material("Mat_LakeStone", (0.44, 0.40, 0.35), metallic=0.0, roughness=0.82)
    mat_reed = make_pbr_material("Mat_LakeReeds", (0.28, 0.42, 0.16), metallic=0.0, roughness=0.85)

    parts = []
    # 35m wide sand & stone duel floor (radius 17.5m)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=32, radius1=17.5, radius2=17.5, depth=0.4,
                          matrix=Matrix.Translation((0, 0, -0.2)))
    parts.append(create_mesh_object("LakeShore_SandFloor", bm, mat_sand))

    # Shallow water edge on +Y side
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 38.0
        v.co.y = 14.5 + v.co.y * 14.0
        v.co.z = 0.02 + v.co.z * 0.04
    parts.append(create_mesh_object("Lake_ShallowWater", bm, mat_water))

    # Ring of low stone seats + occasional broken pillars around the land arc
    for i in range(14):
        ang = math.radians(150 + i * 18)  # Arc on the dry shore side
        sx, sy = math.cos(ang) * 16.5, math.sin(ang) * 16.5
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x *= 1.4
            v.co.y *= 2.4
            v.co.z = 0.35 + v.co.z * 0.7
        bmesh.ops.transform(bm, matrix=Matrix.Translation((sx, sy, 0)) @ Matrix.Rotation(ang, 4, 'Z'), verts=bm.verts)
        parts.append(create_mesh_object(f"StoneSeat_{i}", bm, mat_stone))

        if i % 4 == 0:
            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.45, radius2=0.38, depth=2.6,
                                  matrix=Matrix.Translation((sx * 1.04, sy * 1.04, 1.3)))
            parts.append(create_mesh_object(f"BrokenPillar_{i}", bm, mat_stone))

    # Reeds near water edge
    for i in range(12):
        rx = -13.0 + i * 2.3
        ry = 8.2 + math.sin(i * 1.7) * 0.8
        for k in range(3):
            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=4, radius1=0.03, radius2=0.005, depth=1.2,
                                  matrix=Matrix.Translation((rx + k * 0.14, ry, 0.6)))
            parts.append(create_mesh_object(f"Reed_{i}_{k}", bm, mat_reed))

    arena = join_objects(parts, "LakeShore_Arena")
    set_origin_world(arena, (0.0, 0.0, 0.0))
    export_fbx_and_blend([arena], "LakeShore_Arena", max_tris=20000)
    render_preview([arena], "LakeShore_Arena", cam_offset=(18.0, -22.0, 14.0))


if __name__ == "__main__":
    build_court_hall()
    build_court_dice_table()
    build_court_mannequin()
    build_gita_chariot()
    build_karna_duel_arena()
    build_lake_shore_arena()
