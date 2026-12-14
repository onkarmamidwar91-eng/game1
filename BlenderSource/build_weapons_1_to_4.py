import math
import os
import sys
import bpy
import bmesh
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kurukshetra_blender_utils import (
    add_material_slot,
    create_mesh_object,
    export_fbx_and_blend,
    join_objects,
    make_pbr_material,
    render_preview,
    reset_scene,
    set_origin_world,
)


def create_tube_along_points(name, points, radii, segments, mat):
    bm = bmesh.new()
    rings = []
    for idx, pt in enumerate(points):
        p = Vector(pt)
        if idx == 0:
            tangent = (Vector(points[1]) - p).normalized()
        elif idx == len(points) - 1:
            tangent = (p - Vector(points[-2])).normalized()
        else:
            tangent = (Vector(points[idx + 1]) - Vector(points[idx - 1])).normalized()
        if tangent.length < 1e-6:
            tangent = Vector((0, 0, 1))
        up = Vector((1, 0, 0)) if abs(tangent.x) < 0.9 else Vector((0, 1, 0))
        binormal = tangent.cross(up).normalized()
        normal = binormal.cross(tangent).normalized()

        r = radii[idx]
        ring = []
        for s in range(segments):
            ang = 2.0 * math.pi * s / segments
            offset = normal * (math.cos(ang) * r) + binormal * (math.sin(ang) * r)
            ring.append(bm.verts.new(p + offset))
        rings.append(ring)

    for i in range(len(rings) - 1):
        for s in range(segments):
            sn = (s + 1) % segments
            bm.faces.new((rings[i][s], rings[i][sn], rings[i + 1][sn], rings[i + 1][s]))
    bm.faces.new(rings[0][::-1])
    bm.faces.new(rings[-1])
    return create_mesh_object(name, bm, mat)


def build_gandiva():
    reset_scene()
    mat_wood = make_pbr_material("Mat_GandivaWood", (0.18, 0.09, 0.04), metallic=0.0, roughness=0.55)
    mat_gold = make_pbr_material("Mat_GandivaGold", (0.90, 0.68, 0.20), metallic=0.9, roughness=0.25)
    mat_saffron = make_pbr_material("Mat_SaffronGlow", (1.0, 0.45, 0.08), metallic=0.1, roughness=0.3,
                                    emission_color=(1.0, 0.45, 0.05), emission_strength=3.5)
    mat_string = make_pbr_material("Mat_BowString", (0.85, 0.80, 0.68), metallic=0.0, roughness=0.6)

    # 1.7m tall bow along Z (-0.85 to +0.85), curve forward in +Y
    points = []
    radii = []
    steps = 16
    for i in range(steps + 1):
        t = (i / steps) * 2.0 - 1.0  # -1..1
        z = t * 0.85
        # Recurved profile
        y = 0.24 * (1.0 - t * t) - 0.14 * (t ** 4)
        # Slight handle swell in middle, tapered tips
        r = 0.024 - 0.014 * abs(t) + 0.006 * math.exp(-16.0 * t * t)
        points.append((0.0, y, z))
        radii.append(r)

    bow_body = create_tube_along_points("Gandiva_Limbs", points, radii, 8, mat_wood)
    add_material_slot(bow_body, mat_saffron)  # Secondary material slot for charged saffron glow

    parts = [bow_body]

    # Gold bands near grip and tips
    for bz, br in [(-0.74, 0.015), (-0.12, 0.026), (0.12, 0.026), (0.74, 0.015)]:
        t = bz / 0.85
        by = 0.24 * (1.0 - t * t) - 0.14 * (t ** 4)
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=br, radius2=br, depth=0.05,
                              matrix=Matrix.Translation((0.0, by, bz)))
        parts.append(create_mesh_object(f"Gandiva_Band_{bz:.2f}", bm, mat_gold))

    # Ornamental carved lotus at grip (y=0.24, z=0)
    for k in range(6):
        ang = (2.0 * math.pi * k) / 6.0
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=4, radius1=0.018, radius2=0.004, depth=0.06)
        bmesh.ops.transform(
            bm,
            matrix=Matrix.Translation((0.0, 0.26, 0.0))
            @ Matrix.Rotation(ang, 4, 'Y')
            @ Matrix.Translation((0.024, 0.0, 0.0))
            @ Matrix.Rotation(math.radians(50), 4, 'Y'),
            verts=bm.verts,
        )
        parts.append(create_mesh_object(f"Gandiva_LotusPetal_{k}", bm, mat_gold))

    bow_mesh = join_objects(parts, "Gandiva_Bow")
    set_origin_world(bow_mesh, (0.0, 0.24, 0.0))

    # Separate string object with pivot at grip (0, 0.24, 0)
    tip_y = 0.24 - 0.14
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.004, radius2=0.004, depth=1.66,
                          matrix=Matrix.Translation((0.0, tip_y, 0.0)))
    bow_string = create_mesh_object("Gandiva_String", bm, mat_string)
    set_origin_world(bow_string, (0.0, 0.24, 0.0))

    export_fbx_and_blend([bow_mesh, bow_string], "Gandiva", max_tris=4000)
    render_preview([bow_mesh, bow_string], "Gandiva", cam_offset=(1.6, -1.8, 0.4))


def build_arrow(export_name="Arrow", sun_fletching=False):
    reset_scene()
    mat_wood = make_pbr_material("Mat_ArrowShaft", (0.35, 0.22, 0.12), metallic=0.0, roughness=0.65)
    mat_steel = make_pbr_material("Mat_ArrowSteel", (0.72, 0.75, 0.78), metallic=0.92, roughness=0.22)
    mat_feather = make_pbr_material(
        "Mat_SunFletch" if sun_fletching else "Mat_FeatherWhite",
        (0.95, 0.65, 0.15) if sun_fletching else (0.90, 0.88, 0.82),
        metallic=0.2 if sun_fletching else 0.0,
        roughness=0.45 if sun_fletching else 0.85,
    )

    parts = []
    # 0.9m arrow along +Y (tail at y=-0.45, tip at y=+0.45)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.008, radius2=0.007, depth=0.78,
                          matrix=Matrix.Translation((0, -0.02, 0)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'))
    parts.append(create_mesh_object("Arrow_Shaft", bm, mat_wood))

    # Steel arrowhead
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=4, radius1=0.022, radius2=0.001, depth=0.12,
                          matrix=Matrix.Translation((0, 0.40, 0)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'))
    parts.append(create_mesh_object("Arrow_Head", bm, mat_steel))

    # Three feathers (or sun-disc fins)
    for i in range(3):
        ang = (2.0 * math.pi * i) / 3.0
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x *= 0.004
            v.co.y *= 0.13
            v.co.z *= 0.028 if not sun_fletching else 0.036
            if v.co.y > 0:
                v.co.z *= 0.45
        bmesh.ops.transform(
            bm,
            matrix=Matrix.Translation((0, -0.34, 0))
            @ Matrix.Rotation(ang, 4, 'Y')
            @ Matrix.Translation((0, 0, 0.018)),
            verts=bm.verts,
        )
        parts.append(create_mesh_object(f"Arrow_Feather_{i}", bm, mat_feather))

    if sun_fletching:
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=0.025, radius2=0.025, depth=0.008,
                              matrix=Matrix.Translation((0, -0.40, 0)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'))
        parts.append(create_mesh_object("SunArrow_Disc", bm, mat_feather))

    arrow = join_objects(parts, export_name)
    set_origin_world(arrow, (0.0, 0.0, 0.0))
    export_fbx_and_blend([arrow], export_name, max_tris=400)
    render_preview([arrow], export_name, cam_offset=(0.9, -0.9, 0.5))


def build_quiver():
    reset_scene()
    mat_leather = make_pbr_material("Mat_QuiverLeather", (0.28, 0.15, 0.08), metallic=0.0, roughness=0.72)
    mat_gold = make_pbr_material("Mat_QuiverGold", (0.85, 0.65, 0.22), metallic=0.88, roughness=0.28)
    mat_feather = make_pbr_material("Mat_QuiverFeathers", (0.90, 0.85, 0.72), metallic=0.0, roughness=0.82)

    parts = []
    # 0.8m quiver body
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=0.06, radius2=0.085, depth=0.68,
                          matrix=Matrix.Translation((0, 0, 0.34)))
    parts.append(create_mesh_object("Quiver_Body", bm, mat_leather))

    # Gold rim & bottom cap
    for z, r in [(0.04, 0.065), (0.66, 0.090)]:
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=r, radius2=r, depth=0.05,
                              matrix=Matrix.Translation((0, 0, z)))
        parts.append(create_mesh_object(f"Quiver_Band_{z:.2f}", bm, mat_gold))

    # Leather strap arc
    strap_pts = [(-0.07, 0.04, 0.15), (-0.12, 0.09, 0.38), (-0.07, 0.05, 0.62)]
    parts.append(create_tube_along_points("Quiver_Strap", strap_pts, [0.014, 0.014, 0.014], 6, mat_leather))

    # Visible arrow tops inside
    for i in range(5):
        ang = (2.0 * math.pi * i) / 5.0
        ox, oy = math.cos(ang) * 0.038, math.sin(ang) * 0.038
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.008, radius2=0.020, depth=0.14,
                              matrix=Matrix.Translation((ox, oy, 0.73)))
        parts.append(create_mesh_object(f"Quiver_ArrowTop_{i}", bm, mat_feather))

    quiver = join_objects(parts, "Quiver")
    set_origin_world(quiver, (0.0, 0.0, 0.34))
    export_fbx_and_blend([quiver], "Quiver", max_tris=2000)
    render_preview([quiver], "Quiver", cam_offset=(1.0, -1.2, 0.4))


def build_vijaya():
    reset_scene()
    mat_ebony = make_pbr_material("Mat_EbonyWood", (0.08, 0.06, 0.06), metallic=0.05, roughness=0.42)
    mat_copper = make_pbr_material("Mat_CopperGold", (0.88, 0.48, 0.16), metallic=0.92, roughness=0.22)
    mat_string = make_pbr_material("Mat_VijayaString", (0.95, 0.80, 0.45), metallic=0.3, roughness=0.35)

    # 1.6m tall sleeker angular curve
    angular_pts = [
        (0.0, 0.04, -0.80),
        (0.0, 0.10, -0.60),
        (0.0, 0.24, -0.35),
        (0.0, 0.20, -0.12),
        (0.0, 0.22, 0.00),
        (0.0, 0.20, 0.12),
        (0.0, 0.24, 0.35),
        (0.0, 0.10, 0.60),
        (0.0, 0.04, 0.80),
    ]
    radii = [0.009, 0.015, 0.020, 0.022, 0.026, 0.022, 0.020, 0.015, 0.009]
    parts = [create_tube_along_points("Vijaya_Limbs", angular_pts, radii, 8, mat_ebony)]

    # Copper/gold sun-disc motifs at limbs and grip
    for dx, dy, dz, r in [(0.0, 0.23, 0.0, 0.045), (0.0, 0.245, 0.35, 0.032), (0.0, 0.245, -0.35, 0.032)]:
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=r, radius2=r, depth=0.018,
                              matrix=Matrix.Translation((dx, dy, dz)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))
        parts.append(create_mesh_object(f"Vijaya_SunDisc_{dz:.2f}", bm, mat_copper))

    bow_mesh = join_objects(parts, "Vijaya_Bow")
    set_origin_world(bow_mesh, (0.0, 0.22, 0.0))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.004, radius2=0.004, depth=1.60,
                          matrix=Matrix.Translation((0.0, 0.04, 0.0)))
    bow_string = create_mesh_object("Vijaya_String", bm, mat_string)
    set_origin_world(bow_string, (0.0, 0.22, 0.0))

    export_fbx_and_blend([bow_mesh, bow_string], "Vijaya", max_tris=4000)
    render_preview([bow_mesh, bow_string], "Vijaya", cam_offset=(1.6, -1.8, 0.4))


def build_gada(export_name, duryodhana_variant=False):
    reset_scene()
    mat_iron = make_pbr_material("Mat_GadaIron", (0.24, 0.24, 0.27), metallic=0.85, roughness=0.38)
    mat_stone = make_pbr_material(
        "Mat_GadaHead",
        (0.16, 0.14, 0.15) if duryodhana_variant else (0.38, 0.36, 0.34),
        metallic=0.35 if duryodhana_variant else 0.15,
        roughness=0.48 if duryodhana_variant else 0.65,
    )
    mat_accent = make_pbr_material(
        "Mat_DuryodhanaRedGold" if duryodhana_variant else "Mat_BhimaBrass",
        (0.68, 0.10, 0.08) if duryodhana_variant else (0.82, 0.60, 0.20),
        metallic=0.75,
        roughness=0.28,
    )
    mat_gold = make_pbr_material("Mat_GoldStud", (0.90, 0.70, 0.22), metallic=0.92, roughness=0.22)
    mat_leather = make_pbr_material("Mat_LeatherGrip", (0.25, 0.12, 0.06), metallic=0.0, roughness=0.78)

    parts = []
    # 1.3m total length, origin at grip (z=0), pommel at z=-0.20, head centered at z=+0.92
    # Handle shaft (-0.18 to +0.76)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=0.025, radius2=0.032, depth=0.94,
                          matrix=Matrix.Translation((0, 0, 0.29)))
    parts.append(create_mesh_object("Gada_Shaft", bm, mat_iron))

    # Wrapped leather grip around z=-0.08..+0.12
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=0.030, radius2=0.030, depth=0.22,
                          matrix=Matrix.Translation((0, 0, 0.02)))
    parts.append(create_mesh_object("Gada_Grip", bm, mat_leather))

    # Pommel
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=6, radius=0.048,
                              matrix=Matrix.Translation((0, 0, -0.20)))
    parts.append(create_mesh_object("Gada_Pommel", bm, mat_accent))

    # Spherical head (~0.35m wide -> radius 0.175m) at z=0.92
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=0.175,
                              matrix=Matrix.Translation((0, 0, 0.92)))
    parts.append(create_mesh_object("Gada_Head", bm, mat_stone))

    # Carved equatorial & vertical bands
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=16, radius1=0.184, radius2=0.184, depth=0.055,
                          matrix=Matrix.Translation((0, 0, 0.92)))
    parts.append(create_mesh_object("Gada_EqBand", bm, mat_accent))

    # Gold studs or crown finial
    for i in range(8):
        ang = (2.0 * math.pi * i) / 8.0
        sx = math.cos(ang) * 0.185
        sy = math.sin(ang) * 0.185
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=6, v_segments=4, radius=0.022,
                                  matrix=Matrix.Translation((sx, sy, 0.92)))
        parts.append(create_mesh_object(f"Gada_Stud_{i}", bm, mat_gold if duryodhana_variant else mat_iron))

    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.055, radius2=0.005, depth=0.12,
                          matrix=Matrix.Translation((0, 0, 1.12)))
    parts.append(create_mesh_object("Gada_Finial", bm, mat_gold if duryodhana_variant else mat_accent))

    gada = join_objects(parts, export_name)
    set_origin_world(gada, (0.0, 0.0, 0.0))
    export_fbx_and_blend([gada], export_name, max_tris=3500)
    render_preview([gada], export_name, cam_offset=(1.2, -1.4, 0.5))


def build_vasavi_shakti():
    reset_scene()
    mat_shaft = make_pbr_material("Mat_VasaviShaft", (0.12, 0.07, 0.05), metallic=0.1, roughness=0.48)
    mat_gold = make_pbr_material("Mat_VasaviGold", (0.92, 0.72, 0.22), metallic=0.92, roughness=0.22)
    mat_steel = make_pbr_material("Mat_VasaviBlade", (0.78, 0.80, 0.85), metallic=0.95, roughness=0.18)
    mat_glow = make_pbr_material("Mat_VasaviGlow", (1.0, 0.65, 0.15), metallic=0.0, roughness=0.1,
                                 emission_color=(1.0, 0.62, 0.12), emission_strength=8.0)

    parts = []
    # 1.5m spear: butt at z=-0.45, grip at z=0, blade tip at z=+1.05
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=0.018, radius2=0.020, depth=1.08,
                          matrix=Matrix.Translation((0, 0, 0.14)))
    parts.append(create_mesh_object("Vasavi_Shaft", bm, mat_shaft))

    # Pointed butt cap
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.003, radius2=0.022, depth=0.10,
                          matrix=Matrix.Translation((0, 0, -0.45)))
    parts.append(create_mesh_object("Vasavi_ButtCap", bm, mat_gold))

    # Fine bands along shaft + gold collar at z=0.68
    for bz, br in [(-0.20, 0.022), (0.0, 0.023), (0.35, 0.022), (0.68, 0.032)]:
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=br, radius2=br, depth=0.04,
                              matrix=Matrix.Translation((0, 0, bz)))
        parts.append(create_mesh_object(f"Vasavi_Collar_{bz:.2f}", bm, mat_gold))

    # Slim leaf-shaped blade (z=0.70..1.05)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=2, use_grid_fill=True)
    for v in bm.verts:
        t = (v.co.z + 0.5)  # 0..1
        width_curve = math.sin(t * math.pi) * 0.85 + (1.0 - t) * 0.2
        v.co.x *= 0.085 * width_curve
        v.co.y *= 0.018 * (1.0 - 0.5 * t)
        v.co.z = 0.70 + t * 0.35
    parts.append(create_mesh_object("Vasavi_Blade", bm, mat_steel))

    # Separate glowing central groove strip (separate material slot Mat_VasaviGlow)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.011, radius2=0.002, depth=0.28,
                          matrix=Matrix.Translation((0, 0, 0.85)))
    parts.append(create_mesh_object("Vasavi_GlowGroove", bm, mat_glow))

    spear = join_objects(parts, "VasaviShakti")
    set_origin_world(spear, (0.0, 0.0, 0.0))
    export_fbx_and_blend([spear], "VasaviShakti", max_tris=3000)
    render_preview([spear], "VasaviShakti", cam_offset=(1.2, -1.5, 0.4))


if __name__ == "__main__":
    build_gandiva()
    build_arrow("Arrow", sun_fletching=False)
    build_quiver()
    build_vijaya()
    build_arrow("SunArrow", sun_fletching=True)
    build_gada("Gada_Bhima", duryodhana_variant=False)
    build_gada("Gada_Duryodhana", duryodhana_variant=True)
    build_vasavi_shakti()
