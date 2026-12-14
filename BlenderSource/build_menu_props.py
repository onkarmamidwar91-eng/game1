import math
import os
import sys
import bpy
import bmesh
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kurukshetra_blender_utils import (
    assign_material,
    create_mesh_object,
    export_fbx_and_blend,
    join_objects,
    make_pbr_material,
    render_preview,
    reset_scene,
    set_origin_world,
)


def build_hero_dais():
    reset_scene()
    mat_stone = make_pbr_material("Mat_Sandstone", (0.58, 0.45, 0.32), metallic=0.0, roughness=0.78)
    mat_gold = make_pbr_material("Mat_TempleGold", (0.85, 0.65, 0.22), metallic=0.85, roughness=0.28)
    mat_lotus = make_pbr_material("Mat_LotusCarving", (0.72, 0.56, 0.38), metallic=0.05, roughness=0.65)

    parts = []

    # Lower plinth: 3.0m wide (radius 1.5m), height 0.22m, Z=0..0.22
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=24, radius1=1.55, radius2=1.48, depth=0.22,
                          matrix=Matrix.Translation((0, 0, 0.11)))
    parts.append(create_mesh_object("Dais_Base", bm, mat_stone))

    # Upper platform: radius 1.32m, Z=0.22..0.38
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=24, radius1=1.36, radius2=1.30, depth=0.16,
                          matrix=Matrix.Translation((0, 0, 0.30)))
    parts.append(create_mesh_object("Dais_Top", bm, mat_stone))

    # Gold inlay ring on top
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=24, radius1=1.08, radius2=1.06, depth=0.025,
                          matrix=Matrix.Translation((0, 0, 0.385)))
    parts.append(create_mesh_object("Dais_Inlay", bm, mat_gold))

    # Carved lotus petals around the rim (16 stylized low-poly petals)
    petal_count = 16
    for i in range(petal_count):
        ang = (2.0 * math.pi * i) / petal_count
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        # Shape into a tapered petal
        for v in bm.verts:
            if v.co.z > 0:
                v.co.x *= 0.45
                v.co.y *= 0.65
            v.co.x *= 0.32
            v.co.y *= 0.18
            v.co.z *= 0.22
        rot = Matrix.Rotation(math.radians(18), 4, 'X') @ Matrix.Rotation(ang + math.pi / 2, 4, 'Z')
        pos = Vector((math.cos(ang) * 1.38, math.sin(ang) * 1.38, 0.24))
        bmesh.ops.transform(bm, matrix=Matrix.Translation(pos) @ Matrix.Rotation(ang + math.pi / 2, 4, 'Z') @ Matrix.Rotation(math.radians(-18), 4, 'X'), verts=bm.verts)
        parts.append(create_mesh_object(f"Lotus_Petal_{i}", bm, mat_lotus))

    # Four small carved corner pillars
    for i in range(4):
        ang = math.radians(45 + 90 * i)
        px = math.cos(ang) * 1.24
        py = math.sin(ang) * 1.24

        # Pillar shaft
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.10, radius2=0.08, depth=0.85,
                              matrix=Matrix.Translation((px, py, 0.38 + 0.425)))
        parts.append(create_mesh_object(f"Pillar_Shaft_{i}", bm, mat_stone))

        # Pillar cap (gold finial)
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.12, radius2=0.02, depth=0.16,
                              matrix=Matrix.Translation((px, py, 0.38 + 0.85 + 0.08)))
        parts.append(create_mesh_object(f"Pillar_Cap_{i}", bm, mat_gold))

    dais = join_objects(parts, "Hero_Dais")
    set_origin_world(dais, (0.0, 0.0, 0.0))
    export_fbx_and_blend([dais], "Hero_Dais", max_tris=3000)
    render_preview([dais], "Hero_Dais", cam_offset=(2.6, -2.8, 1.8))


def build_menu_banner():
    reset_scene()
    mat_wood = make_pbr_material("Mat_DarkWood", (0.22, 0.13, 0.07), metallic=0.0, roughness=0.72)
    mat_brass = make_pbr_material("Mat_Brass", (0.78, 0.56, 0.20), metallic=0.85, roughness=0.32)
    mat_cloth = make_pbr_material("Mat_SaffronCloth", (0.78, 0.28, 0.08), metallic=0.0, roughness=0.85)

    parts = []
    # Pole (3.0m tall, origin at base)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.045, radius2=0.032, depth=3.0,
                          matrix=Matrix.Translation((0, 0, 1.5)))
    parts.append(create_mesh_object("Banner_Pole", bm, mat_wood))

    # Crossbar
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.025, radius2=0.025, depth=0.85,
                          matrix=Matrix.Translation((0.35, 0, 2.75)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'))
    parts.append(create_mesh_object("Banner_Crossbar", bm, mat_brass))

    # Finial spear tip
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.055, radius2=0.005, depth=0.22,
                          matrix=Matrix.Translation((0, 0, 3.10)))
    parts.append(create_mesh_object("Banner_Finial", bm, mat_brass))

    # Hanging pennant cloth (subdivided slightly for subtle wave)
    bm = bmesh.new()
    rows, cols = 6, 4
    w, h = 0.72, 1.45
    verts_grid = []
    for r in range(rows + 1):
        t = r / rows
        row_verts = []
        for c in range(cols + 1):
            u = c / cols
            x = 0.05 + u * w * (1.0 - 0.15 * t)
            y = math.sin(t * math.pi * 1.5 + u * 0.8) * 0.04
            z = 2.74 - t * h
            if r == rows and c == cols // 2:
                z -= 0.18  # Swallowtail / pointed tip
            row_verts.append(bm.verts.new((x, y, z)))
        verts_grid.append(row_verts)
    for r in range(rows):
        for c in range(cols):
            bm.faces.new((verts_grid[r][c], verts_grid[r][c + 1], verts_grid[r + 1][c + 1], verts_grid[r + 1][c]))
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.012)
    parts.append(create_mesh_object("Banner_Cloth", bm, mat_cloth))

    banner = join_objects(parts, "Menu_Banner")
    set_origin_world(banner, (0.0, 0.0, 0.0))
    export_fbx_and_blend([banner], "Menu_Banner", max_tris=2000)
    render_preview([banner], "Menu_Banner", cam_offset=(2.0, -3.2, 0.6))


def build_menu_oil_lamps():
    reset_scene()
    mat_brass = make_pbr_material("Mat_AntiquedBrass", (0.74, 0.52, 0.18), metallic=0.88, roughness=0.35)
    mat_flame = make_pbr_material("Mat_LampFlame", (1.0, 0.55, 0.12), metallic=0.0, roughness=0.2,
                                  emission_color=(1.0, 0.6, 0.15), emission_strength=6.0)

    def make_single_lamp(offset_x, suffix):
        lamp_parts = []
        # Chain rod hanging from Z=0 down to Z=-0.7
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.012, radius2=0.012, depth=0.70,
                              matrix=Matrix.Translation((offset_x, 0, -0.35)))
        lamp_parts.append(create_mesh_object(f"Lamp_Chain_{suffix}", bm, mat_brass))

        # Bowl / oil dish
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.06, radius2=0.18, depth=0.10,
                              matrix=Matrix.Translation((offset_x, 0, -0.75)))
        lamp_parts.append(create_mesh_object(f"Lamp_Bowl_{suffix}", bm, mat_brass))

        # Lower finial
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.05, radius2=0.005, depth=0.10,
                              matrix=Matrix.Translation((offset_x, 0, -0.85)))
        lamp_parts.append(create_mesh_object(f"Lamp_Finial_{suffix}", bm, mat_brass))

        # Flame cone
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.035, radius2=0.002, depth=0.09,
                              matrix=Matrix.Translation((offset_x, 0, -0.66)))
        lamp_parts.append(create_mesh_object(f"Lamp_Flame_{suffix}", bm, mat_flame))
        return join_objects(lamp_parts, f"HangingOilLamp_{suffix}")

    lamp_a = make_single_lamp(-0.35, "Left")
    lamp_b = make_single_lamp(0.35, "Right")
    set_origin_world(lamp_a, (-0.35, 0.0, 0.0))
    set_origin_world(lamp_b, (0.35, 0.0, 0.0))
    export_fbx_and_blend([lamp_a, lamp_b], "Menu_OilLamps", max_tris=2000)
    render_preview([lamp_a, lamp_b], "Menu_OilLamps", cam_offset=(1.6, -2.4, 0.4))


if __name__ == "__main__":
    build_hero_dais()
    build_menu_banner()
    build_menu_oil_lamps()
