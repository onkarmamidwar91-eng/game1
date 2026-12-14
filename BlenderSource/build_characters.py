import math
import os
import sys
import bpy
import bmesh
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kurukshetra_blender_utils import (
    apply_transforms_keep_origin,
    create_mesh_object,
    export_fbx_and_blend,
    join_objects,
    make_pbr_material,
    render_preview,
    reset_scene,
    set_origin_world,
)


def _finalize_limb(parts, name, pivot_world, parent_obj):
    obj = join_objects(parts, name)
    if obj is None:
        return None
    # Bake 180-deg Z rotation into vertices around world origin so the character faces -Y (Unity +Z) with zero root rotation
    obj.rotation_euler = (0.0, 0.0, math.pi)
    apply_transforms_keep_origin(obj)
    rotated_pivot = Vector((-pivot_world[0], -pivot_world[1], pivot_world[2]))
    set_origin_world(obj, rotated_pivot)
    bpy.context.view_layer.update()
    parent_world = parent_obj.matrix_world.translation.copy()
    obj.parent = parent_obj
    obj.matrix_parent_inverse = Matrix.Identity(4)
    obj.location = rotated_pivot - parent_world
    return obj


def _make_empty(name, location, parent_obj):
    emp = bpy.data.objects.new(name, None)
    emp.empty_display_type = 'PLAIN_AXES'
    emp.empty_display_size = 0.15
    bpy.context.scene.collection.objects.link(emp)
    rotated_loc = Vector((-location[0], -location[1], location[2]))
    bpy.context.view_layer.update()
    parent_world = parent_obj.matrix_world.translation.copy()
    emp.parent = parent_obj
    emp.matrix_parent_inverse = Matrix.Identity(4)
    emp.location = rotated_loc - parent_world
    return emp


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

    hs = height_scale
    ss = shoulder_scale

    # Root Empty at world origin
    root_obj = bpy.data.objects.new(export_name, None)
    root_obj.empty_display_type = 'PLAIN_AXES'
    root_obj.empty_display_size = 0.25
    bpy.context.scene.collection.objects.link(root_obj)

    # 1. PELVIS (WaistWrap + Belt + Buckle)
    pelvis_parts = []
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=16, radius1=0.245 * ss, radius2=0.205 * ss, depth=0.28 * hs,
                          matrix=Matrix.Translation((0.0, 0.0, 0.87 * hs)))
    pelvis_parts.append(create_mesh_object("WaistWrap", bm, mat_dhoti))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=16, radius1=0.215 * ss, radius2=0.215 * ss, depth=0.095 * hs,
                          matrix=Matrix.Translation((0.0, 0.0, 0.99 * hs)))
    pelvis_parts.append(create_mesh_object("Belt", bm, mat_accent))

    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=8, radius=0.055 * ss,
                              matrix=Matrix.Translation((0.0, 0.21 * ss, 0.99 * hs)) @ Matrix.Diagonal((1.0, 0.45, 1.0, 1.0)))
    pelvis_parts.append(create_mesh_object("BeltBuckle", bm, mat_gem))
    pelvis_obj = _finalize_limb(pelvis_parts, "Pelvis", (0.0, 0.0, 0.92 * hs), root_obj)

    # 2. LEGS (-X before Z-flip becomes +X in Blender -> Unity -X = Left)
    for side, limb_name in ((-1.0, "Leg_L"), (1.0, "Leg_R")):
        lx = side * 0.13 * ss
        leg_parts = []
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=1.0)
        for v in bm.verts:
            v.co.x = lx + v.co.x * 0.062
            v.co.y = 0.045 + v.co.y * 0.115
            v.co.z = max(0.0, 0.045 + v.co.z * 0.045)
        leg_parts.append(create_mesh_object(f"Boot_{side}", bm, mat_armor))

        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.075 * ss, radius2=0.082 * ss, depth=0.14 * hs,
                              matrix=Matrix.Translation((lx, 0.0, 0.14 * hs)))
        leg_parts.append(create_mesh_object(f"Greave_{side}", bm, mat_accent))

        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=14, radius1=0.082 * ss, radius2=0.115 * ss, depth=0.72 * hs,
                              matrix=Matrix.Translation((lx, 0.0, 0.50 * hs)))
        leg_parts.append(create_mesh_object(f"LegMesh_{side}", bm, mat_dhoti))
        _finalize_limb(leg_parts, limb_name, (lx, 0.0, 0.84 * hs), pelvis_obj)

    # 3. TORSO (Child of Pelvis, pivot at waist Z = 0.98 * hs)
    torso_parts = []
    torso_mat = mat_armor if (has_kavach or has_helmet_crest) else mat_skin
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=16, radius1=0.185 * ss, radius2=0.215 * ss, depth=0.40 * hs,
                          matrix=Matrix.Translation((0.0, 0.0, 1.22 * hs)))
    torso_parts.append(create_mesh_object("TorsoMesh", bm, torso_mat))

    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=1.0)
    for v in bm.verts:
        v.co.x *= 0.245 * ss
        v.co.y *= 0.165 * ss
        v.co.z = 1.40 * hs + v.co.z * 0.095 * hs
    torso_parts.append(create_mesh_object("ShoulderCap", bm, torso_mat))

    for side in (-1.0, 1.0):
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=8, radius=0.095 * ss,
                                  matrix=Matrix.Translation((side * 0.095 * ss, 0.14 * ss, 1.33 * hs)) @ Matrix.Diagonal((1.0, 0.55, 0.85, 1.0)))
        torso_parts.append(create_mesh_object(f"PecPlate_{side}", bm, mat_armor if has_kavach else torso_mat))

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
    torso_parts.append(create_mesh_object("ChestSash", bm, mat_accent))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=14, radius1=0.092 * ss, radius2=0.075 * ss, depth=0.045 * hs,
                          matrix=Matrix.Translation((0.0, 0.0, 1.48 * hs)))
    torso_parts.append(create_mesh_object("Necklace", bm, mat_accent))

    if has_kavach:
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=16, radius1=0.078, radius2=0.072, depth=0.032,
                              matrix=Matrix.Translation((0.0, 0.215 * ss, 1.29 * hs)) @ Matrix.Rotation(math.pi / 2, 4, 'X'))
        torso_parts.append(create_mesh_object("Kavach_SunDisc", bm, mat_accent))

    if has_quiver:
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.055, radius2=0.070, depth=0.52,
                              matrix=Matrix.Translation((-0.08, -0.21 * ss, 1.28 * hs)) @ Matrix.Rotation(math.radians(-22), 4, 'Y'))
        torso_parts.append(create_mesh_object("BackQuiver", bm, mat_accent))

    if has_cape:
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            t = 0.5 - v.co.z
            v.co.x *= 0.42 * ss * (1.0 + 0.35 * t)
            v.co.y = -0.20 * ss - 0.14 * t + v.co.y * 0.025
            v.co.z = 0.88 * hs + v.co.z * 0.96 * hs
        torso_parts.append(create_mesh_object("RoyalCape", bm, mat_dhoti))

    torso_obj = _finalize_limb(torso_parts, "Torso", (0.0, 0.0, 0.98 * hs), pelvis_obj)

    # 4. HEAD (Child of Torso, pivot at neck Z = 1.48 * hs)
    head_parts = []
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.068, radius2=0.060, depth=0.13 * hs,
                          matrix=Matrix.Translation((0.0, 0.0, 1.52 * hs)))
    head_parts.append(create_mesh_object("Neck", bm, mat_skin))

    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=12, radius=0.126)
    for v in bm.verts:
        if v.co.z < 0:
            v.co.x *= 0.85
            v.co.y *= 0.92
        v.co.z = 1.66 * hs + v.co.z * 1.12
    head_parts.append(create_mesh_object("HeadMesh", bm, mat_skin))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.018, radius2=0.008, depth=0.045,
                          matrix=Matrix.Translation((0.0, 0.125, 1.655 * hs)) @ Matrix.Rotation(math.radians(75), 4, 'X'))
    head_parts.append(create_mesh_object("Nose", bm, mat_skin))

    for side in (-1.0, 1.0):
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=6, radius=0.015,
                                  matrix=Matrix.Translation((side * 0.042, 0.112, 1.68 * hs)))
        head_parts.append(create_mesh_object(f"Eye_{side}", bm, mat_eyes))

        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=6, radius=0.009,
                                  matrix=Matrix.Translation((side * 0.042, 0.123, 1.68 * hs)))
        head_parts.append(create_mesh_object(f"Pupil_{side}", bm, mat_hair))

        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x = side * 0.042 + v.co.x * 0.032
            v.co.y = 0.116 + v.co.y * 0.012
            v.co.z = 1.703 * hs + v.co.z * 0.009
        head_parts.append(create_mesh_object(f"Brow_{side}", bm, mat_hair))

    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=14, v_segments=10, radius=0.132,
                              matrix=Matrix.Translation((0.0, -0.022, 1.695 * hs)))
    head_parts.append(create_mesh_object("Hair", bm, mat_hair))

    if has_crown:
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=16, radius1=0.132, radius2=0.122, depth=0.045,
                              matrix=Matrix.Translation((0.0, -0.01, 1.75 * hs)))
        head_parts.append(create_mesh_object("Crown_Band", bm, mat_accent))

        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=16, radius1=0.112, radius2=0.068, depth=0.14,
                              matrix=Matrix.Translation((0.0, -0.01, 1.84 * hs)))
        head_parts.append(create_mesh_object("Crown_Tier1", bm, mat_accent))

        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=14, radius1=0.065, radius2=0.015, depth=0.11,
                              matrix=Matrix.Translation((0.0, -0.01, 1.96 * hs)))
        head_parts.append(create_mesh_object("Crown_Spire", bm, mat_accent))

        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=6, radius=0.024,
                                  matrix=Matrix.Translation((0.0, 0.118, 1.77 * hs)))
        head_parts.append(create_mesh_object("Crown_Gem", bm, mat_gem))

    if has_hair_knot:
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.062,
                                  matrix=Matrix.Translation((0.0, -0.03, 1.84 * hs)))
        head_parts.append(create_mesh_object("HairKnot", bm, mat_hair))

    if has_helmet_crest:
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=14, radius1=0.136, radius2=0.088, depth=0.16,
                              matrix=Matrix.Translation((0.0, -0.01, 1.78 * hs)))
        head_parts.append(create_mesh_object("Soldier_Helmet", bm, mat_armor))

    if has_kavach:
        for side in (-1.0, 1.0):
            bm = bmesh.new()
            bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=8, radius=0.032,
                                      matrix=Matrix.Translation((side * 0.136, 0.0, 1.62 * hs)))
            head_parts.append(create_mesh_object(f"Kundal_{side}", bm, mat_accent))

    _finalize_limb(head_parts, "Head", (0.0, 0.0, 1.48 * hs), torso_obj)

    # 5. ARMS (-X before Z-flip -> Left in Unity; +X before Z-flip -> Right in Unity)
    for side, arm_name, sock_name in ((-1.0, "Arm_L", "HandSocket_L"), (1.0, "Arm_R", "HandSocket_R")):
        sx = side * 0.28 * ss
        arm_parts = []
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.095 * ss,
                                  matrix=Matrix.Translation((sx, 0.0, 1.44 * hs)) @ Matrix.Diagonal((1.05, 1.0, 0.82, 1.0)))
        arm_parts.append(create_mesh_object(f"Pauldron_{side}", bm, mat_armor))

        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.088 * ss, radius2=0.10 * ss, depth=0.04 * hs,
                              matrix=Matrix.Translation((sx + side * 0.02, 0.0, 1.39 * hs)))
        arm_parts.append(create_mesh_object(f"PauldronTrim_{side}", bm, mat_accent))

        arm_mat = Matrix.Translation((sx + side * 0.06, 0.02, 1.19 * hs)) @ Matrix.Rotation(side * math.radians(-10), 4, 'Y')
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.064 * ss, radius2=0.050 * ss, depth=0.48 * hs, matrix=arm_mat)
        arm_parts.append(create_mesh_object(f"ArmMesh_{side}", bm, mat_skin))

        bracer_mat = Matrix.Translation((sx + side * 0.09, 0.02, 1.04 * hs)) @ Matrix.Rotation(side * math.radians(-10), 4, 'Y')
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.058 * ss, radius2=0.054 * ss, depth=0.16 * hs, matrix=bracer_mat)
        arm_parts.append(create_mesh_object(f"Bracer_{side}", bm, mat_accent))

        hand_pos = (sx + side * 0.11, 0.02, 0.92 * hs)
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=8, radius=0.048 * ss,
                                  matrix=Matrix.Translation(hand_pos))
        arm_parts.append(create_mesh_object(f"Hand_{side}", bm, mat_skin))

        arm_obj = _finalize_limb(arm_parts, arm_name, (sx, 0.0, 1.44 * hs), torso_obj)
        _make_empty(sock_name, hand_pos, arm_obj)

    bpy.context.view_layer.update()

    all_export = [root_obj] + list(root_obj.children_recursive)
    export_fbx_and_blend(all_export, export_name, max_tris=6500)
    mesh_objs = [o for o in all_export if o.type == 'MESH']
    render_preview(mesh_objs, export_name, cam_offset=(-1.5, -2.3, 1.15), target_offset=(0.0, 0.0, 0.08))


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
