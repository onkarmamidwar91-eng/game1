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


def build_stylized_warrior(
    export_name,
    dhoti_color,
    armor_color,
    accent_color,
    skin_color=(0.56, 0.38, 0.26),
    shoulder_scale=1.0,
    height_scale=1.0,
    has_crown=True,
    has_helmet_crest=False,
    has_kavach=False,
    has_hair_knot=False,
    has_quiver=False,
    has_cape=False,
    gem_color=(0.95, 0.18, 0.16),
):
    reset_scene()
    mat_skin = make_pbr_material(f"Mat_{export_name}_Skin", skin_color, metallic=0.0, roughness=0.62)
    mat_dhoti = make_pbr_material(f"Mat_{export_name}_Dhoti", dhoti_color, metallic=0.0, roughness=0.80)
    mat_armor = make_pbr_material(f"Mat_{export_name}_Armor", armor_color, metallic=0.78, roughness=0.32)
    mat_accent = make_pbr_material(f"Mat_{export_name}_Accent", accent_color, metallic=0.88, roughness=0.24)
    mat_hair = make_pbr_material(f"Mat_{export_name}_Hair", (0.07, 0.05, 0.04), metallic=0.0, roughness=0.84)
    mat_eyes = make_pbr_material(f"Mat_{export_name}_Eyes", (0.94, 0.92, 0.88), metallic=0.0, roughness=0.25)
    mat_gem = make_pbr_material(f"Mat_{export_name}_Gem", gem_color, metallic=0.2, roughness=0.12,
                                emission_color=gem_color, emission_strength=1.5)

    parts = []
    hs = height_scale
    ss = shoulder_scale

    # Sculpted Sandals / Boots + Greaves + Legs (Z = 0.0 .. 0.85 * hs)
    for side in (-1.0, 1.0):
        lx = side * 0.13 * ss

        # Rounded sandal/boot base + toe cap
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=1.0)
        for v in bm.verts:
            v.co.x = lx + v.co.x * 0.062
            v.co.y = 0.045 + v.co.y * 0.115
            v.co.z = max(0.0, 0.045 + v.co.z * 0.045)
        parts.append(create_mesh_object(f"Boot_{side}", bm, mat_armor))

        # Ankle guard ring
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.075 * ss, radius2=0.082 * ss, depth=0.14 * hs,
                              matrix=Matrix.Translation((lx, 0.0, 0.14 * hs)))
        parts.append(create_mesh_object(f"Greave_{side}", bm, mat_accent))

        # Sculpted calf & thigh dhoti drape
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=14, radius1=0.082 * ss, radius2=0.115 * ss, depth=0.72 * hs,
                              matrix=Matrix.Translation((lx, 0.0, 0.50 * hs)))
        parts.append(create_mesh_object(f"Leg_{side}", bm, mat_dhoti))

    # Layered Dhoti waist wrap + Gold Border Trim (Z = 0.74 .. 1.02 * hs)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=16, radius1=0.245 * ss, radius2=0.205 * ss, depth=0.28 * hs,
                          matrix=Matrix.Translation((0.0, 0.0, 0.87 * hs)))
    parts.append(create_mesh_object("WaistWrap", bm, mat_dhoti))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=16, radius1=0.215 * ss, radius2=0.215 * ss, depth=0.095 * hs,
                          matrix=Matrix.Translation((0.0, 0.0, 0.99 * hs)))
    parts.append(create_mesh_object("Belt", bm, mat_accent))

    # Central Belt Medallion Buckle
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=8, radius=0.055 * ss,
                              matrix=Matrix.Translation((0.0, 0.21 * ss, 0.99 * hs)) @ Matrix.Diagonal((1.0, 0.45, 1.0, 1.0)))
    parts.append(create_mesh_object("BeltBuckle", bm, mat_gem))

    # Torso / Chestplate (Z = 1.02 .. 1.48 * hs) with smooth rounded shoulders
    torso_mat = mat_armor if (has_kavach or has_helmet_crest) else mat_skin
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=16, radius1=0.185 * ss, radius2=0.215 * ss, depth=0.40 * hs,
                          matrix=Matrix.Translation((0.0, 0.0, 1.22 * hs)))
    parts.append(create_mesh_object("Torso", bm, torso_mat))

    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=1.0)
    for v in bm.verts:
        v.co.x *= 0.245 * ss
        v.co.y *= 0.165 * ss
        v.co.z = 1.40 * hs + v.co.z * 0.095 * hs
    parts.append(create_mesh_object("ShoulderCap", bm, torso_mat))

    # Sculpted Pectoral Plates / Armor Relief
    for side in (-1.0, 1.0):
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=8, radius=0.095 * ss,
                                  matrix=Matrix.Translation((side * 0.095 * ss, 0.14 * ss, 1.33 * hs)) @ Matrix.Diagonal((1.0, 0.55, 0.85, 1.0)))
        parts.append(create_mesh_object(f"PecPlate_{side}", bm, mat_armor if has_kavach else torso_mat))

    # Angavastram / diagonal gold shoulder sash
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=1, use_grid_fill=True)
    for v in bm.verts:
        v.co.x *= 0.065 * ss
        v.co.y *= 0.30 * ss
        v.co.z *= 0.42 * hs
    bmesh.ops.transform(
        bm,
        matrix=Matrix.Translation((0.0, 0.0, 1.23 * hs)) @ Matrix.Rotation(math.radians(34), 4, 'Y'),
        verts=bm.verts,
    )
    parts.append(create_mesh_object("ChestSash", bm, mat_accent))

    # Shoulders, Pauldrons, Arms, Bracers, and Hands
    for side in (-1.0, 1.0):
        sx = side * 0.28 * ss
        # Layered shoulder pauldron
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.095 * ss,
                                  matrix=Matrix.Translation((sx, 0.0, 1.44 * hs)) @ Matrix.Diagonal((1.05, 1.0, 0.82, 1.0)))
        parts.append(create_mesh_object(f"Pauldron_{side}", bm, mat_armor))

        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.088 * ss, radius2=0.10 * ss, depth=0.04 * hs,
                              matrix=Matrix.Translation((sx + side * 0.02, 0.0, 1.39 * hs)))
        parts.append(create_mesh_object(f"PauldronTrim_{side}", bm, mat_accent))

        # Arm
        arm_mat = Matrix.Translation((sx + side * 0.10, 0.02, 1.19 * hs)) @ Matrix.Rotation(side * math.radians(-20), 4, 'Y')
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.064 * ss, radius2=0.050 * ss, depth=0.48 * hs, matrix=arm_mat)
        parts.append(create_mesh_object(f"Arm_{side}", bm, mat_skin))

        # Forearm Bracer
        bracer_mat = Matrix.Translation((sx + side * 0.16, 0.02, 1.04 * hs)) @ Matrix.Rotation(side * math.radians(-20), 4, 'Y')
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.058 * ss, radius2=0.054 * ss, depth=0.16 * hs, matrix=bracer_mat)
        parts.append(create_mesh_object(f"Bracer_{side}", bm, mat_accent))

        # Sculpted Hand
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=8, radius=0.048 * ss,
                                  matrix=Matrix.Translation((sx + side * 0.20, 0.02, 0.92 * hs)))
        parts.append(create_mesh_object(f"Hand_{side}", bm, mat_skin))

    # Neck & Sculpted Head (Z = 1.50 .. 1.78 * hs)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.068, radius2=0.060, depth=0.13 * hs,
                          matrix=Matrix.Translation((0.0, 0.0, 1.52 * hs)))
    parts.append(create_mesh_object("Neck", bm, mat_skin))

    # Golden Neck Collar / Mala
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=14, radius1=0.092 * ss, radius2=0.075 * ss, depth=0.045 * hs,
                          matrix=Matrix.Translation((0.0, 0.0, 1.48 * hs)))
    parts.append(create_mesh_object("Necklace", bm, mat_accent))

    # Head sphere with gentle jaw taper
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=12, radius=0.126)
    for v in bm.verts:
        if v.co.z < 0:
            v.co.x *= 0.85
            v.co.y *= 0.92
        v.co.z = 1.66 * hs + v.co.z * 1.12
    parts.append(create_mesh_object("Head", bm, mat_skin))

    # Nose bridge + Eyes + Brow for clear facial silhouette
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.018, radius2=0.008, depth=0.045,
                          matrix=Matrix.Translation((0.0, 0.125, 1.655 * hs)) @ Matrix.Rotation(math.radians(75), 4, 'X'))
    parts.append(create_mesh_object("Nose", bm, mat_skin))

    for side in (-1.0, 1.0):
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=6, radius=0.015,
                                  matrix=Matrix.Translation((side * 0.042, 0.112, 1.68 * hs)))
        parts.append(create_mesh_object(f"Eye_{side}", bm, mat_eyes))

        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=6, radius=0.009,
                                  matrix=Matrix.Translation((side * 0.042, 0.123, 1.68 * hs)))
        parts.append(create_mesh_object(f"Pupil_{side}", bm, mat_hair))

        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x = side * 0.042 + v.co.x * 0.032
            v.co.y = 0.116 + v.co.y * 0.012
            v.co.z = 1.703 * hs + v.co.z * 0.009
        parts.append(create_mesh_object(f"Brow_{side}", bm, mat_hair))

    # Hair cap
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=14, v_segments=10, radius=0.132,
                              matrix=Matrix.Translation((0.0, -0.022, 1.695 * hs)))
    parts.append(create_mesh_object("Hair", bm, mat_hair))

    if has_crown:
        # Tiered Mukuta crown + headband + central jewel + spire finial
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=16, radius1=0.132, radius2=0.122, depth=0.045,
                              matrix=Matrix.Translation((0.0, -0.01, 1.75 * hs)))
        parts.append(create_mesh_object("Crown_Band", bm, mat_accent))

        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=16, radius1=0.112, radius2=0.068, depth=0.14,
                              matrix=Matrix.Translation((0.0, -0.01, 1.84 * hs)))
        parts.append(create_mesh_object("Crown_Tier1", bm, mat_accent))

        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=14, radius1=0.065, radius2=0.015, depth=0.11,
                              matrix=Matrix.Translation((0.0, -0.01, 1.96 * hs)))
        parts.append(create_mesh_object("Crown_Spire", bm, mat_accent))

        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=6, radius=0.024,
                                  matrix=Matrix.Translation((0.0, 0.118, 1.77 * hs)))
        parts.append(create_mesh_object("Crown_Gem", bm, mat_gem))

    if has_hair_knot:
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.062,
                                  matrix=Matrix.Translation((0.0, -0.03, 1.84 * hs)))
        parts.append(create_mesh_object("HairKnot", bm, mat_hair))

    if has_helmet_crest:
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=14, radius1=0.136, radius2=0.088, depth=0.16,
                              matrix=Matrix.Translation((0.0, -0.01, 1.78 * hs)))
        parts.append(create_mesh_object("Soldier_Helmet", bm, mat_armor))

    if has_kavach:
        # Surya solar medallion on chest + golden kundal earrings
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=16, radius1=0.078, radius2=0.072, depth=0.032,
                              matrix=Matrix.Translation((0.0, 0.215 * ss, 1.29 * hs)) @ Matrix.Rotation(math.pi / 2, 4, 'X'))
        parts.append(create_mesh_object("Kavach_SunDisc", bm, mat_accent))
        for side in (-1.0, 1.0):
            bm = bmesh.new()
            bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=8, radius=0.032,
                                      matrix=Matrix.Translation((side * 0.136, 0.0, 1.62 * hs)))
            parts.append(create_mesh_object(f"Kundal_{side}", bm, mat_accent))

    if has_quiver:
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.055, radius2=0.070, depth=0.52,
                              matrix=Matrix.Translation((-0.08, -0.21 * ss, 1.28 * hs)) @ Matrix.Rotation(math.radians(-22), 4, 'Y'))
        parts.append(create_mesh_object("BackQuiver", bm, mat_accent))

    if has_cape:
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            t = 0.5 - v.co.z
            v.co.x *= 0.42 * ss * (1.0 + 0.35 * t)
            v.co.y = -0.20 * ss - 0.14 * t + v.co.y * 0.025
            v.co.z = 0.88 * hs + v.co.z * 0.96 * hs
        parts.append(create_mesh_object("RoyalCape", bm, mat_dhoti))

    char_obj = join_objects(parts, export_name)
    set_origin_world(char_obj, (0.0, 0.0, 0.0))
    export_fbx_and_blend([char_obj], export_name, max_tris=6500)
    render_preview([char_obj], export_name, cam_offset=(1.5, 2.3, 1.15), target_offset=(0.0, 0.0, 0.08))


if __name__ == "__main__":
    # 6 Playable Heroes
    build_stylized_warrior("Hero_Arjuna", dhoti_color=(0.88, 0.85, 0.78), armor_color=(0.24, 0.36, 0.62), accent_color=(0.94, 0.72, 0.22), shoulder_scale=1.0, height_scale=1.02, has_crown=True, has_quiver=True, gem_color=(0.20, 0.65, 1.0))
    build_stylized_warrior("Hero_Karna", dhoti_color=(0.70, 0.15, 0.10), armor_color=(0.88, 0.64, 0.18), accent_color=(0.98, 0.80, 0.24), shoulder_scale=1.04, height_scale=1.02, has_crown=True, has_kavach=True, has_quiver=True, gem_color=(1.0, 0.42, 0.10))
    build_stylized_warrior("Hero_Bhima", dhoti_color=(0.78, 0.38, 0.12), armor_color=(0.36, 0.26, 0.18), accent_color=(0.88, 0.66, 0.20), shoulder_scale=1.24, height_scale=1.10, has_crown=True, gem_color=(0.95, 0.30, 0.12))
    build_stylized_warrior("Hero_Abhimanyu", dhoti_color=(0.84, 0.54, 0.14), armor_color=(0.22, 0.44, 0.35), accent_color=(0.92, 0.74, 0.24), shoulder_scale=0.92, height_scale=0.95, has_crown=False, has_hair_knot=True, gem_color=(0.22, 0.88, 0.48))
    build_stylized_warrior("Hero_Nakula", dhoti_color=(0.20, 0.40, 0.56), armor_color=(0.30, 0.32, 0.38), accent_color=(0.88, 0.74, 0.28), shoulder_scale=0.96, height_scale=1.0, has_crown=True, gem_color=(0.25, 0.85, 0.90))
    build_stylized_warrior("Hero_Yudhishthira", dhoti_color=(0.90, 0.88, 0.82), armor_color=(0.76, 0.58, 0.22), accent_color=(0.94, 0.76, 0.26), shoulder_scale=1.0, height_scale=1.04, has_crown=True, has_cape=True, gem_color=(0.95, 0.85, 0.35))

    # 3 Enemy Archetypes
    build_stylized_warrior("Enemy_Infantry", dhoti_color=(0.48, 0.12, 0.10), armor_color=(0.30, 0.28, 0.28), accent_color=(0.65, 0.44, 0.18), shoulder_scale=0.98, height_scale=0.98, has_crown=False, has_helmet_crest=True)
    build_stylized_warrior("Enemy_Archer", dhoti_color=(0.38, 0.22, 0.14), armor_color=(0.24, 0.24, 0.22), accent_color=(0.74, 0.36, 0.14), shoulder_scale=0.92, height_scale=0.98, has_crown=False, has_hair_knot=True, has_quiver=True)
    build_stylized_warrior("Enemy_CharioteerElite", dhoti_color=(0.56, 0.10, 0.12), armor_color=(0.45, 0.34, 0.22), accent_color=(0.88, 0.66, 0.20), shoulder_scale=1.14, height_scale=1.08, has_crown=True, has_helmet_crest=True)
