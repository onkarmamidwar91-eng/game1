import math
import os
import sys
import bpy
import bmesh
from mathutils import Matrix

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
from build_characters import build_stylized_warrior


def build_boss_bhishma():
    # Elder commander in white/silver armor with white hair/beard silhouette
    build_stylized_warrior(
        "Boss_Bhishma",
        dhoti_color=(0.88, 0.88, 0.90),
        armor_color=(0.76, 0.78, 0.84),
        accent_color=(0.86, 0.72, 0.30),
        skin_color=(0.62, 0.46, 0.34),
        shoulder_scale=1.12,
        height_scale=1.08,
        has_crown=True,
    )


def build_boss_drona():
    # Brahmin preceptor-commander in saffron-ivory robes and brass armor
    build_stylized_warrior(
        "Boss_Drona",
        dhoti_color=(0.82, 0.44, 0.14),
        armor_color=(0.68, 0.52, 0.24),
        accent_color=(0.90, 0.74, 0.28),
        skin_color=(0.60, 0.44, 0.32),
        shoulder_scale=1.02,
        height_scale=1.04,
        has_crown=False,
        has_hair_knot=True,
    )


def build_boss_ashwatthama():
    # Fierce warrior with dark crimson armor and glowing forehead gem crown
    build_stylized_warrior(
        "Boss_Ashwatthama",
        dhoti_color=(0.36, 0.10, 0.10),
        armor_color=(0.24, 0.22, 0.26),
        accent_color=(0.94, 0.30, 0.18),
        skin_color=(0.56, 0.38, 0.26),
        shoulder_scale=1.10,
        height_scale=1.05,
        has_crown=True,
        has_helmet_crest=True,
    )


def build_boss_duryodhana():
    # Kaurava king in royal crimson, dark iron, and heavy gold crown
    build_stylized_warrior(
        "Boss_Duryodhana",
        dhoti_color=(0.62, 0.08, 0.10),
        armor_color=(0.26, 0.22, 0.22),
        accent_color=(0.92, 0.70, 0.20),
        skin_color=(0.58, 0.40, 0.28),
        shoulder_scale=1.22,
        height_scale=1.10,
        has_crown=True,
        has_kavach=True,
    )


def build_bed_of_arrows():
    reset_scene()
    mat_wood = make_pbr_material("Mat_ArrowBedShaft", (0.34, 0.22, 0.12), metallic=0.0, roughness=0.7)
    mat_steel = make_pbr_material("Mat_ArrowBedTip", (0.76, 0.78, 0.82), metallic=0.9, roughness=0.25)
    mat_stone = make_pbr_material("Mat_PillowStone", (0.50, 0.46, 0.42), metallic=0.0, roughness=0.82)

    parts = []
    # Base sand mound
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= 1.4
        v.co.y *= 2.4
        v.co.z = 0.04 + v.co.z * 0.08
    parts.append(create_mesh_object("GroundPad", bm, mat_stone))

    # Three-arrow headrest pillow (as requested by Bhishma in the epic)
    for px in (-0.12, 0.0, 0.12):
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.014, radius2=0.012, depth=0.75,
                              matrix=Matrix.Translation((px, 0.92, 0.36)) @ Matrix.Rotation(math.radians(28), 4, 'X'))
        parts.append(create_mesh_object(f"Headrest_Arrow_{px}", bm, mat_steel))

    # Bed of upright arrows (5x8 grid)
    for r in range(8):
        for c in range(5):
            ax = -0.40 + c * 0.20
            ay = -0.85 + r * 0.23
            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=5, radius1=0.010, radius2=0.008, depth=0.42,
                                  matrix=Matrix.Translation((ax, ay, 0.21)))
            parts.append(create_mesh_object(f"BedShaft_{r}_{c}", bm, mat_wood))

            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=4, radius1=0.018, radius2=0.002, depth=0.07,
                                  matrix=Matrix.Translation((ax, ay, 0.45)))
            parts.append(create_mesh_object(f"BedTip_{r}_{c}", bm, mat_steel))

    bed = join_objects(parts, "BedOfArrows")
    set_origin_world(bed, (0.0, 0.0, 0.0))
    export_fbx_and_blend([bed], "BedOfArrows", max_tris=4000)
    render_preview([bed], "BedOfArrows", cam_offset=(1.8, -2.2, 1.3))


if __name__ == "__main__":
    build_boss_bhishma()
    build_boss_drona()
    build_boss_ashwatthama()
    build_boss_duryodhana()
    build_bed_of_arrows()
