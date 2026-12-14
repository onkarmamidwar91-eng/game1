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


def build_chariot_wheel(export_name="ChariotWheel", worn=False):
    reset_scene()
    mat_wood = make_pbr_material(
        "Mat_WheelWoodWorn" if worn else "Mat_WheelWood",
        (0.20, 0.12, 0.07) if worn else (0.34, 0.20, 0.10),
        metallic=0.0,
        roughness=0.86 if worn else 0.68,
    )
    mat_iron = make_pbr_material(
        "Mat_WheelIronWorn" if worn else "Mat_WheelIron",
        (0.28, 0.25, 0.24) if worn else (0.42, 0.44, 0.46),
        metallic=0.85,
        roughness=0.55 if worn else 0.35,
    )
    mat_gold = make_pbr_material("Mat_HubBrass", (0.78, 0.56, 0.20), metallic=0.88, roughness=0.30)

    parts = []
    # 1.1m diameter (outer radius 0.55m), wheel lies in X-Z plane (axle along Y), origin at hub center (0,0,0)
    segments = 24
    r_inner = 0.45
    r_outer = 0.55
    half_w = 0.055

    # Build rim ring cleanly with bmesh
    bm = bmesh.new()
    ring_verts = []
    for i in range(segments):
        ang = (2.0 * math.pi * i) / segments
        ca, sa = math.cos(ang), math.sin(ang)
        # Slight notch if worn
        notch = 0.03 if (worn and i in (3, 14)) else 0.0
        v_in_f = bm.verts.new((ca * r_inner, half_w, sa * r_inner))
        v_in_b = bm.verts.new((ca * r_inner, -half_w, sa * r_inner))
        v_out_f = bm.verts.new((ca * (r_outer - notch), half_w * 0.9, sa * (r_outer - notch)))
        v_out_b = bm.verts.new((ca * (r_outer - notch), -half_w * 0.9, sa * (r_outer - notch)))
        ring_verts.append((v_in_f, v_in_b, v_out_f, v_out_b))

    for i in range(segments):
        ni = (i + 1) % segments
        a0, a1, a2, a3 = ring_verts[i]
        b0, b1, b2, b3 = ring_verts[ni]
        bm.faces.new((a0, b0, b2, a2))  # front
        bm.faces.new((a3, b3, b1, a1))  # back
        bm.faces.new((a2, b2, b3, a3))  # outer tread
        bm.faces.new((a1, b1, b0, a0))  # inner rim
    parts.append(create_mesh_object("Wheel_Rim", bm, mat_wood))

    # Central hub along Y
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.11, radius2=0.11, depth=0.22,
                          matrix=Matrix.Rotation(math.pi / 2, 4, 'X'))
    parts.append(create_mesh_object("Wheel_Hub", bm, mat_iron))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.06, radius2=0.04, depth=0.28,
                          matrix=Matrix.Rotation(math.pi / 2, 4, 'X'))
    parts.append(create_mesh_object("Wheel_HubCap", bm, mat_gold))

    # 12 spokes
    for s in range(12):
        if worn and s == 5:
            # Cracked/shortened spoke for worn Abhimanyu variant
            spoke_len = 0.22
            mid_r = 0.19
        else:
            spoke_len = 0.38
            mid_r = 0.27
        ang = (2.0 * math.pi * s) / 12.0
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.022, radius2=0.018, depth=spoke_len)
        bmesh.ops.transform(
            bm,
            matrix=Matrix.Rotation(-ang, 4, 'Y') @ Matrix.Translation((0.0, 0.0, mid_r)),
            verts=bm.verts,
        )
        parts.append(create_mesh_object(f"Wheel_Spoke_{s}", bm, mat_wood))

    # Iron edge studs around rim
    for st in range(12):
        if worn and st in (2, 7):
            continue
        ang = (2.0 * math.pi * st) / 12.0 + (math.pi / 12.0)
        sx = math.cos(ang) * (r_outer + 0.008)
        sz = math.sin(ang) * (r_outer + 0.008)
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=0.045, matrix=Matrix.Translation((sx, 0, sz)) @ Matrix.Rotation(-ang, 4, 'Y'))
        parts.append(create_mesh_object(f"Wheel_Stud_{st}", bm, mat_iron))

    wheel = join_objects(parts, export_name)
    set_origin_world(wheel, (0.0, 0.0, 0.0))
    export_fbx_and_blend([wheel], export_name, max_tris=3500)
    render_preview([wheel], export_name, cam_offset=(1.1, -1.4, 0.6))


def build_khadga():
    reset_scene()
    mat_steel = make_pbr_material("Mat_KhadgaSteel", (0.76, 0.78, 0.82), metallic=0.95, roughness=0.20)
    mat_gold = make_pbr_material("Mat_KhadgaGold", (0.88, 0.68, 0.22), metallic=0.90, roughness=0.24)
    mat_leather = make_pbr_material("Mat_KhadgaGrip", (0.24, 0.12, 0.07), metallic=0.0, roughness=0.75)

    parts = []
    # 1.0m sword: pommel at z=-0.16, grip at z=0, guard at z=0.10, blade tip at z=0.84
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.018, radius2=0.020, depth=0.20,
                          matrix=Matrix.Translation((0, 0, -0.01)))
    parts.append(create_mesh_object("Khadga_Grip", bm, mat_leather))

    # Pommel
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=5, radius=0.032, matrix=Matrix.Translation((0, 0, -0.14)))
    parts.append(create_mesh_object("Khadga_Pommel", bm, mat_gold))

    # Round hand guard
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.075, radius2=0.075, depth=0.022,
                          matrix=Matrix.Translation((0, 0, 0.10)))
    parts.append(create_mesh_object("Khadga_Guard", bm, mat_gold))

    # Single-edged curved blade (z=0.11..0.84) curving slightly in +Y
    bm = bmesh.new()
    slices = 10
    rings = []
    for i in range(slices + 1):
        t = i / slices
        z = 0.11 + t * 0.73
        curve_y = 0.085 * (t ** 1.8)
        width = 0.055 * (1.0 - 0.65 * (t ** 2))
        thick = 0.010 * (1.0 - 0.55 * t)
        # Diamond/single-edge cross-section (spine -Y, sharp edge +Y)
        v_spine = bm.verts.new((0.0, curve_y - width * 0.45, z))
        v_left = bm.verts.new((-thick, curve_y - width * 0.15, z))
        v_edge = bm.verts.new((0.0, curve_y + width * 0.55, z))
        v_right = bm.verts.new((thick, curve_y - width * 0.15, z))
        rings.append((v_spine, v_left, v_edge, v_right))
    for i in range(slices):
        for k in range(4):
            nk = (k + 1) % 4
            bm.faces.new((rings[i][k], rings[i][nk], rings[i + 1][nk], rings[i + 1][k]))
    bm.faces.new(rings[0][::-1])
    bm.faces.new(rings[-1])
    parts.append(create_mesh_object("Khadga_Blade", bm, mat_steel))

    sword = join_objects(parts, "Khadga")
    set_origin_world(sword, (0.0, 0.0, 0.0))
    export_fbx_and_blend([sword], "Khadga", max_tris=2500)
    render_preview([sword], "Khadga", cam_offset=(1.0, -1.1, 0.3))


def build_khadga_scabbard():
    reset_scene()
    mat_leather = make_pbr_material("Mat_ScabbardLeather", (0.28, 0.10, 0.08), metallic=0.0, roughness=0.68)
    mat_gold = make_pbr_material("Mat_ScabbardGold", (0.88, 0.68, 0.22), metallic=0.90, roughness=0.25)

    parts = []
    bm = bmesh.new()
    slices = 10
    rings = []
    for i in range(slices + 1):
        t = i / slices
        z = 0.10 + t * 0.76
        curve_y = 0.085 * (t ** 1.8)
        w = 0.068 * (1.0 - 0.55 * (t ** 2))
        th = 0.020 * (1.0 - 0.35 * t)
        rings.append((
            bm.verts.new((0.0, curve_y - w * 0.5, z)),
            bm.verts.new((-th, curve_y, z)),
            bm.verts.new((0.0, curve_y + w * 0.6, z)),
            bm.verts.new((th, curve_y, z)),
        ))
    for i in range(slices):
        for k in range(4):
            nk = (k + 1) % 4
            bm.faces.new((rings[i][k], rings[i][nk], rings[i + 1][nk], rings[i + 1][k]))
    bm.faces.new(rings[0][::-1])
    bm.faces.new(rings[-1])
    parts.append(create_mesh_object("Scabbard_Body", bm, mat_leather))

    # Mouth locket & tip chape
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 0.044
        v.co.y *= 0.078
        v.co.z = 0.12 + v.co.z * 0.05
    parts.append(create_mesh_object("Scabbard_Locket", bm, mat_gold))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.024, radius2=0.004, depth=0.08,
                          matrix=Matrix.Translation((0.0, 0.085, 0.87)))
    parts.append(create_mesh_object("Scabbard_Chape", bm, mat_gold))

    scabbard = join_objects(parts, "Khadga_Scabbard")
    set_origin_world(scabbard, (0.0, 0.0, 0.10))
    export_fbx_and_blend([scabbard], "Khadga_Scabbard", max_tris=2500)
    render_preview([scabbard], "Khadga_Scabbard", cam_offset=(1.0, -1.1, 0.3))


def build_bhala():
    reset_scene()
    mat_wood = make_pbr_material("Mat_BhalaWood", (0.20, 0.11, 0.06), metallic=0.0, roughness=0.68)
    mat_steel = make_pbr_material("Mat_BhalaSteel", (0.76, 0.79, 0.82), metallic=0.95, roughness=0.20)
    mat_gold = make_pbr_material("Mat_BhalaGold", (0.88, 0.68, 0.22), metallic=0.90, roughness=0.25)
    mat_leather = make_pbr_material("Mat_BhalaGrip", (0.26, 0.14, 0.08), metallic=0.0, roughness=0.78)
    mat_tassel = make_pbr_material("Mat_BhalaTassel", (0.82, 0.24, 0.08), metallic=0.0, roughness=0.82)

    parts = []
    # 2.2m spear: butt at z=-0.80, grip at z=0, blade tip at z=1.40
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=0.020, radius2=0.022, depth=1.78,
                          matrix=Matrix.Translation((0, 0, 0.12)))
    parts.append(create_mesh_object("Bhala_Shaft", bm, mat_wood))

    # Wrapped grip
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=0.025, radius2=0.025, depth=0.30,
                          matrix=Matrix.Translation((0, 0, 0.0)))
    parts.append(create_mesh_object("Bhala_Grip", bm, mat_leather))

    # Gold collar & butt spike
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=0.032, radius2=0.032, depth=0.06,
                          matrix=Matrix.Translation((0, 0, 1.00)))
    parts.append(create_mesh_object("Bhala_Collar", bm, mat_gold))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.003, radius2=0.022, depth=0.08,
                          matrix=Matrix.Translation((0, 0, -0.80)))
    parts.append(create_mesh_object("Bhala_Butt", bm, mat_gold))

    # Leaf-shaped steel head (z=1.02..1.40)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=2, use_grid_fill=True)
    for v in bm.verts:
        t = v.co.z + 0.5
        w = math.sin(t * math.pi) * 0.9 + (1.0 - t) * 0.2
        v.co.x *= 0.10 * w
        v.co.y *= 0.022 * (1.0 - 0.55 * t)
        v.co.z = 1.02 + t * 0.38
    parts.append(create_mesh_object("Bhala_Head", bm, mat_steel))

    spear_mesh = join_objects(parts, "Bhala_Spear")
    set_origin_world(spear_mesh, (0.0, 0.0, 0.0))

    # Separate banner tassel near head for cloth animation
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=2, use_grid_fill=True)
    for v in bm.verts:
        t = 0.5 - v.co.z
        v.co.x *= 0.01
        v.co.y = 0.03 + (v.co.y + 0.5) * 0.11 * (1.0 - 0.3 * t)
        v.co.z = 0.98 - t * 0.28
    tassel = create_mesh_object("Bhala_Tassel", bm, mat_tassel)
    set_origin_world(tassel, (0.0, 0.03, 0.98))

    export_fbx_and_blend([spear_mesh, tassel], "Bhala", max_tris=2800)
    render_preview([spear_mesh, tassel], "Bhala", cam_offset=(1.6, -2.0, 0.4))


def build_brahmastra():
    reset_scene()
    mat_gold = make_pbr_material("Mat_BrahmaGold", (0.95, 0.78, 0.25), metallic=0.9, roughness=0.2)
    mat_crystal = make_pbr_material("Mat_BrahmaCrystal", (0.95, 0.92, 0.70), metallic=0.1, roughness=0.12,
                                    emission_color=(1.0, 0.85, 0.45), emission_strength=5.5)

    parts = []
    # 1.2m glowing spiral arrow along +Y (y=-0.60..+0.60)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.012, radius2=0.012, depth=1.00,
                          matrix=Matrix.Translation((0, -0.05, 0)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'))
    parts.append(create_mesh_object("Brahmastra_Shaft", bm, mat_gold))

    # Spiral engraving collars
    for i in range(10):
        t = i / 9.0
        y = -0.45 + t * 0.80
        ang = t * math.pi * 4.0
        ox, oz = math.cos(ang) * 0.014, math.sin(ang) * 0.014
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=6, v_segments=4, radius=0.010, matrix=Matrix.Translation((ox, y, oz)))
        parts.append(create_mesh_object(f"Brahmastra_Spiral_{i}", bm, mat_crystal))

    # Crystalline arrowhead
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.045, radius2=0.002, depth=0.18,
                          matrix=Matrix.Translation((0, 0.52, 0)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'))
    parts.append(create_mesh_object("Brahmastra_Head", bm, mat_crystal))

    arrow_body = join_objects(parts, "Brahmastra_Body")
    set_origin_world(arrow_body, (0.0, 0.0, 0.0))

    # Separate floating light fragments ring around tip
    frag_parts = []
    for k in range(6):
        ang = (2.0 * math.pi * k) / 6.0
        fx = math.cos(ang) * 0.085
        fz = math.sin(ang) * 0.085
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=4, radius1=0.012, radius2=0.001, depth=0.06,
                              matrix=Matrix.Translation((fx, 0.44, fz)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'))
        frag_parts.append(create_mesh_object(f"Brahmastra_Frag_{k}", bm, mat_crystal))
    fragments = join_objects(frag_parts, "Brahmastra_Fragments")
    set_origin_world(fragments, (0.0, 0.44, 0.0))

    export_fbx_and_blend([arrow_body, fragments], "Brahmastra", max_tris=1500)
    render_preview([arrow_body, fragments], "Brahmastra", cam_offset=(1.1, -1.0, 0.5))


def build_pashupatastra():
    reset_scene()
    mat_dark = make_pbr_material("Mat_PashupatiDark", (0.14, 0.14, 0.18), metallic=0.45, roughness=0.4)
    mat_silver = make_pbr_material("Mat_PashupatiSilver", (0.85, 0.88, 0.95), metallic=0.92, roughness=0.18)
    mat_energy = make_pbr_material("Mat_PashupatiEnergy", (0.45, 0.85, 1.0), metallic=0.0, roughness=0.1,
                                   emission_color=(0.35, 0.80, 1.0), emission_strength=6.5)

    parts = []
    # 1.3m trident-shaped energy arrow along +Y (y=-0.65..+0.65)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.014, radius2=0.014, depth=1.05,
                          matrix=Matrix.Translation((0, -0.10, 0)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'))
    parts.append(create_mesh_object("Pashupatastra_Shaft", bm, mat_dark))

    # Silver bands
    for sy in (-0.45, -0.15, 0.15, 0.38):
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.020, radius2=0.020, depth=0.03,
                              matrix=Matrix.Translation((0, sy, 0)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'))
        parts.append(create_mesh_object(f"Pashupatastra_Band_{sy:.2f}", bm, mat_silver))

    # Central prong + 2 outer curved prongs (Trishula)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=4, radius1=0.025, radius2=0.002, depth=0.26,
                          matrix=Matrix.Translation((0, 0.52, 0)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'))
    parts.append(create_mesh_object("Pashupatastra_CenterProng", bm, mat_energy))

    for side in (-1.0, 1.0):
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=4, radius1=0.018, radius2=0.002, depth=0.20,
                              matrix=Matrix.Translation((side * 0.065, 0.49, 0)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'))
        parts.append(create_mesh_object(f"Pashupatastra_SideProng_{side:.0f}", bm, mat_energy))

        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x = side * (0.035 + v.co.x * 0.035)
            v.co.y = 0.40 + v.co.y * 0.02
            v.co.z *= 0.016
        parts.append(create_mesh_object(f"Pashupatastra_CrossBar_{side:.0f}", bm, mat_silver))

    body = join_objects(parts, "Pashupatastra_Body")
    set_origin_world(body, (0.0, 0.0, 0.0))

    # Floating third-eye symbol ring behind head (y=0.32)
    ring_parts = []
    for k in range(8):
        ang = (2.0 * math.pi * k) / 8.0
        rx, rz = math.cos(ang) * 0.075, math.sin(ang) * 0.075
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=0.022, matrix=Matrix.Translation((rx, 0.32, rz)) @ Matrix.Rotation(-ang, 4, 'Y'))
        ring_parts.append(create_mesh_object(f"ThirdEye_Seg_{k}", bm, mat_energy))
    ring = join_objects(ring_parts, "Pashupatastra_ThirdEyeRing")
    set_origin_world(ring, (0.0, 0.32, 0.0))

    export_fbx_and_blend([body, ring], "Pashupatastra", max_tris=1800)
    render_preview([body, ring], "Pashupatastra", cam_offset=(1.2, -1.1, 0.5))


def build_narayanastra_arrow():
    reset_scene()
    mat_light = make_pbr_material("Mat_NarayanaLight", (1.0, 0.90, 0.55), metallic=0.1, roughness=0.15,
                                  emission_color=(1.0, 0.85, 0.45), emission_strength=6.0)

    parts = []
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.008, radius2=0.006, depth=0.60,
                          matrix=Matrix.Translation((0, -0.02, 0)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'))
    parts.append(create_mesh_object("Narayana_Shaft", bm, mat_light))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=4, radius1=0.022, radius2=0.001, depth=0.14,
                          matrix=Matrix.Translation((0, 0.32, 0)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'))
    parts.append(create_mesh_object("Narayana_Head", bm, mat_light))

    arrow = join_objects(parts, "NarayanastraArrow")
    set_origin_world(arrow, (0.0, 0.0, 0.0))
    export_fbx_and_blend([arrow], "NarayanastraArrow", max_tris=500)
    render_preview([arrow], "NarayanastraArrow", cam_offset=(0.8, -0.8, 0.4))


if __name__ == "__main__":
    build_chariot_wheel("ChariotWheel", worn=False)
    build_chariot_wheel("ChariotWheel_Worn", worn=True)
    build_khadga()
    build_khadga_scabbard()
    build_bhala()
    build_brahmastra()
    build_pashupatastra()
    build_narayanastra_arrow()
