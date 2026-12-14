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


def build_tournament_arena():
    reset_scene()
    mat_sand = make_pbr_material("Mat_TourneySand", (0.64, 0.50, 0.32), metallic=0.0, roughness=0.90)
    mat_stone = make_pbr_material("Mat_TourneyStone", (0.52, 0.43, 0.34), metallic=0.0, roughness=0.78)
    mat_wood = make_pbr_material("Mat_TourneyWood", (0.28, 0.16, 0.08), metallic=0.0, roughness=0.72)
    mat_banner = make_pbr_material("Mat_TourneyBanner", (0.72, 0.22, 0.12), metallic=0.0, roughness=0.82)
    mat_target = make_pbr_material("Mat_ArcheryTarget", (0.90, 0.78, 0.42), metallic=0.0, roughness=0.65)

    parts = []
    # 50m across open circular/oval ground (radius 25m)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=32, radius1=25.0, radius2=25.0, depth=0.4,
                          matrix=Matrix.Translation((0, 0, -0.2)))
    parts.append(create_mesh_object("Tourney_Floor", bm, mat_sand))

    # Tiered spectator stands along North (+Y) & South (-Y) edges
    for side in (-1.0, 1.0):
        for tier in range(3):
            bm = bmesh.new()
            bmesh.ops.create_cube(bm, size=1.0)
            for v in bm.verts:
                v.co.x *= 28.0
                v.co.y = side * (21.0 + tier * 1.8) + v.co.y * 1.7
                v.co.z = (tier + 0.5) * 0.7 + v.co.z * 0.7
            parts.append(create_mesh_object(f"Stand_{side}_{tier}", bm, mat_stone))

    # Archery lanes & dummy targets along +X side
    for lane in range(-2, 3):
        ly = lane * 3.5
        # Lane divider curb
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x = 6.0 + v.co.x * 16.0
            v.co.y = ly + 1.75 + v.co.y * 0.18
            v.co.z = 0.06 + v.co.z * 0.12
        parts.append(create_mesh_object(f"Lane_Curb_{lane}", bm, mat_wood))

        # Target stand & disc at x=16
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.05, radius2=0.05, depth=1.6,
                              matrix=Matrix.Translation((16.0, ly, 0.8)))
        parts.append(create_mesh_object(f"Target_Post_{lane}", bm, mat_wood))

        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.55, radius2=0.55, depth=0.14,
                              matrix=Matrix.Translation((15.9, ly, 1.35)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))
        parts.append(create_mesh_object(f"Target_Disc_{lane}", bm, mat_target))

    # Corner royal banners
    for bx in (-14.0, 14.0):
        for by in (-19.0, 19.0):
            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.06, radius2=0.04, depth=4.0,
                                  matrix=Matrix.Translation((bx, by, 2.0)))
            parts.append(create_mesh_object(f"BannerPole_{bx}_{by}", bm, mat_wood))
            bm = bmesh.new()
            bmesh.ops.create_cube(bm, size=1.0)
            for v in bm.verts:
                v.co.x = bx + v.co.x * 0.9
                v.co.y = by + v.co.y * 0.04
                v.co.z = 3.1 + v.co.z * 1.5
            parts.append(create_mesh_object(f"BannerCloth_{bx}_{by}", bm, mat_banner))

    arena = join_objects(parts, "Tournament_Arena")
    set_origin_world(arena, (0.0, 0.0, 0.0))
    export_fbx_and_blend([arena], "Tournament_Arena", max_tris=20000)
    render_preview([arena], "Tournament_Arena", cam_offset=(-24.0, -24.0, 16.0))


def build_swayamvara_hall():
    reset_scene()
    mat_marble = make_pbr_material("Mat_SwayamvaraMarble", (0.74, 0.66, 0.56), metallic=0.0, roughness=0.55)
    mat_gold = make_pbr_material("Mat_SwayamvaraGold", (0.90, 0.70, 0.22), metallic=0.90, roughness=0.25)
    mat_oil = make_pbr_material("Mat_OilPool", (0.06, 0.05, 0.04), metallic=0.2, roughness=0.05)
    mat_red = make_pbr_material("Mat_SwayamvaraCrimson", (0.60, 0.12, 0.12), metallic=0.0, roughness=0.78)

    parts = []
    # Hall floor 26m x 22m
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 26.0
        v.co.y *= 22.0
        v.co.z = -0.15 + v.co.z * 0.3
    parts.append(create_mesh_object("Hall_Floor", bm, mat_marble))

    # Central reflection pool of oil (3.6m diameter, rim + dark mirror surface)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=20, radius1=2.1, radius2=2.0, depth=0.35,
                          matrix=Matrix.Translation((0, 0, 0.175)))
    parts.append(create_mesh_object("Pool_Rim", bm, mat_gold))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=20, radius1=1.8, radius2=1.8, depth=0.05,
                          matrix=Matrix.Translation((0, 0, 0.34)))
    parts.append(create_mesh_object("Pool_OilSurface", bm, mat_oil))

    # Viewing gallery platforms around edges
    for gy in (-8.5, 8.5):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x *= 22.0
            v.co.y = gy + v.co.y * 3.5
            v.co.z = 0.6 + v.co.z * 1.2
        parts.append(create_mesh_object(f"Gallery_{gy}", bm, mat_marble))

        for px in (-8.0, 0.0, 8.0):
            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.35, radius2=0.30, depth=5.5,
                                  matrix=Matrix.Translation((px, gy * 0.8, 2.75)))
            parts.append(create_mesh_object(f"Hall_Pillar_{gy}_{px}", bm, mat_marble))

    # Tall central pole beside pool holding the rotating overhead target ring
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=0.14, radius2=0.10, depth=6.2,
                          matrix=Matrix.Translation((0.0, 2.4, 3.1)))
    parts.append(create_mesh_object("Target_Pole", bm, mat_gold))

    hall_body = join_objects(parts, "Swayamvara_HallBody")
    set_origin_world(hall_body, (0.0, 0.0, 0.0))

    # Separate rotating target wheel + fish emblem overhead at Z=5.8, Y=0.0 so Unity rotates it cleanly
    t_parts = []
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=16, radius1=1.35, radius2=1.35, depth=0.10,
                          matrix=Matrix.Translation((0.0, 0.0, 5.8)))
    t_parts.append(create_mesh_object("Rotating_Disc", bm, mat_red))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.25, radius2=0.05, depth=0.65,
                          matrix=Matrix.Translation((0.85, 0.0, 5.55)) @ Matrix.Rotation(math.pi / 2, 4, 'X'))
    t_parts.append(create_mesh_object("Target_Emblem", bm, mat_gold))

    rotating_target = join_objects(t_parts, "Swayamvara_RotatingTarget")
    set_origin_world(rotating_target, (0.0, 0.0, 5.8))

    export_fbx_and_blend([hall_body, rotating_target], "Swayamvara_Hall", max_tris=20000)
    render_preview([hall_body, rotating_target], "Swayamvara_Hall", cam_offset=(-15.0, -16.0, 10.0))


def build_indrakila_clearing():
    reset_scene()
    mat_moss = make_pbr_material("Mat_ForestMoss", (0.20, 0.34, 0.16), metallic=0.0, roughness=0.92)
    mat_rock = make_pbr_material("Mat_MountainRock", (0.34, 0.34, 0.36), metallic=0.0, roughness=0.86)
    mat_stream = make_pbr_material("Mat_MountainStream", (0.16, 0.44, 0.56), metallic=0.05, roughness=0.12)
    mat_bark = make_pbr_material("Mat_PineBark", (0.22, 0.14, 0.08), metallic=0.0, roughness=0.86)
    mat_leaf = make_pbr_material("Mat_PineFoliage", (0.12, 0.28, 0.14), metallic=0.0, roughness=0.82)

    parts = []
    # 36m mountain forest clearing disc (radius 18m)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=28, radius1=18.0, radius2=18.0, depth=0.5,
                          matrix=Matrix.Translation((0, 0, -0.25)))
    parts.append(create_mesh_object("Clearing_Floor", bm, mat_moss))

    # Stream winding across one side
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x = -6.5 + v.co.x * 2.4
        v.co.y *= 30.0
        v.co.z = 0.02 + v.co.z * 0.04
    parts.append(create_mesh_object("Forest_Stream", bm, mat_stream))

    # Carved rock shrine at +Y end (y=11m)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=2.6, radius2=2.2, depth=0.6,
                          matrix=Matrix.Translation((0, 11.0, 0.3)))
    parts.append(create_mesh_object("Shrine_Base", bm, mat_rock))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=0.45, radius2=0.35, depth=1.2,
                          matrix=Matrix.Translation((0, 11.0, 1.1)))
    parts.append(create_mesh_object("Shrine_Altar", bm, mat_rock))

    # Stylized pine trees & boulders around perimeter
    for i in range(14):
        ang = (2.0 * math.pi * i) / 14.0
        if abs(math.cos(ang)) < 0.25 and math.sin(ang) > 0:
            continue  # Leave shrine clear
        r = 14.5 + (i % 2) * 1.8
        tx, ty = math.cos(ang) * r, math.sin(ang) * r
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.22, radius2=0.14, depth=2.4,
                              matrix=Matrix.Translation((tx, ty, 1.2)))
        parts.append(create_mesh_object(f"Tree_Trunk_{i}", bm, mat_bark))

        for layer, (lz, lr, lh) in enumerate([(2.6, 1.4, 2.2), (3.9, 1.0, 1.8)]):
            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=7, radius1=lr, radius2=0.08, depth=lh,
                                  matrix=Matrix.Translation((tx, ty, lz)))
            parts.append(create_mesh_object(f"Tree_Crown_{i}_{layer}", bm, mat_leaf))

        if i % 3 == 0:
            bm = bmesh.new()
            bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.85,
                                       matrix=Matrix.Translation((tx * 0.84, ty * 0.84, 0.4)))
            parts.append(create_mesh_object(f"Boulder_{i}", bm, mat_rock))

    clearing = join_objects(parts, "Indrakila_Clearing")
    set_origin_world(clearing, (0.0, 0.0, 0.0))
    export_fbx_and_blend([clearing], "Indrakila_Clearing", max_tris=20000)
    render_preview([clearing], "Indrakila_Clearing", cam_offset=(-18.0, -20.0, 12.0))


def build_himalaya_path():
    reset_scene()
    mat_rock = make_pbr_material("Mat_HimalayaRock", (0.36, 0.38, 0.42), metallic=0.0, roughness=0.88)
    mat_snow = make_pbr_material("Mat_HimalayaSnow", (0.90, 0.94, 0.98), metallic=0.0, roughness=0.65)

    parts = []
    # Gentle ascending mountain ridge path 45m long along +Y rising to Z=8m
    steps = 12
    for i in range(steps):
        t = i / steps
        y = -18.0 + t * 42.0
        z = t * 7.5
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x *= 4.5 - 0.8 * t
            v.co.y = y + v.co.y * 4.0
            v.co.z = z - 0.3 + v.co.z * 0.6
        parts.append(create_mesh_object(f"Path_Seg_{i}", bm, mat_snow if i > 4 else mat_rock))

    # Flanking snow peaks
    for side in (-1.0, 1.0):
        for k in range(5):
            px = side * (6.5 + (k % 2) * 2.5)
            py = -10.0 + k * 8.5
            pz = k * 1.4
            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=5, radius1=4.5, radius2=0.25, depth=7.5,
                                  matrix=Matrix.Translation((px, py, pz + 3.2)))
            parts.append(create_mesh_object(f"Peak_{side}_{k}", bm, mat_snow))

    path_obj = join_objects(parts, "Himalaya_Path")
    set_origin_world(path_obj, (0.0, 0.0, 0.0))
    export_fbx_and_blend([path_obj], "Himalaya_Path", max_tris=20000)
    render_preview([path_obj], "Himalaya_Path", cam_offset=(-20.0, -28.0, 15.0))


if __name__ == "__main__":
    build_tournament_arena()
    build_swayamvara_hall()
    build_indrakila_clearing()
    build_himalaya_path()
