import math
import os
import sys
import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, ".."))
UI_DIR = os.path.join(PROJECT_ROOT, "Assets", "Art", "UI")
PORTRAITS_DIR = os.path.join(UI_DIR, "Portraits")
FRAMES_DIR = os.path.join(UI_DIR, "Frames")
KEYART_DIR = os.path.join(UI_DIR, "KeyArt")

for d in (PORTRAITS_DIR, FRAMES_DIR, KEYART_DIR):
    os.makedirs(d, exist_ok=True)

sys.path.insert(0, SCRIPT_DIR)
from kurukshetra_blender_utils import (
    create_mesh_object,
    make_pbr_material,
    reset_scene,
)


def _setup_studio_lights(center, dist, transparent=True, bg_color=(0.08, 0.05, 0.04, 1.0)):
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.film_transparent = transparent
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA' if transparent else 'RGB'

    world = bpy.data.worlds.new("StudioWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = bg_color
        bg.inputs["Strength"].default_value = 1.0

    key_data = bpy.data.lights.new("StudioKey", type='AREA')
    key_data.energy = 260.0 * max(1.0, dist * dist * 0.25)
    key_data.size = 1.8 * dist
    key_data.color = (1.0, 0.88, 0.70)
    key_obj = bpy.data.objects.new("StudioKey", key_data)
    scene.collection.objects.link(key_obj)
    key_obj.location = center + Vector((dist * 0.8, dist * 1.1, dist * 0.8))
    key_obj.rotation_euler = (center - key_obj.location).to_track_quat('-Z', 'Y').to_euler()

    rim_data = bpy.data.lights.new("StudioRim", type='AREA')
    rim_data.energy = 320.0 * max(1.0, dist * dist * 0.25)
    rim_data.size = 1.5 * dist
    rim_data.color = (1.0, 0.68, 0.28)
    rim_obj = bpy.data.objects.new("StudioRim", rim_data)
    scene.collection.objects.link(rim_obj)
    rim_obj.location = center + Vector((-dist * 0.9, -dist * 0.8, dist * 0.9))
    rim_obj.rotation_euler = (center - rim_obj.location).to_track_quat('-Z', 'Y').to_euler()

    fill_data = bpy.data.lights.new("StudioFill", type='AREA')
    fill_data.energy = 110.0 * max(1.0, dist * dist * 0.25)
    fill_data.size = 2.5 * dist
    fill_data.color = (0.62, 0.78, 1.0)
    fill_obj = bpy.data.objects.new("StudioFill", fill_data)
    scene.collection.objects.link(fill_obj)
    fill_obj.location = center + Vector((-dist * 1.1, dist * 0.9, 0.2))
    fill_obj.rotation_euler = (center - fill_obj.location).to_track_quat('-Z', 'Y').to_euler()


def render_hero_portraits():
    heroes = [
        ("Arjuna", 1.02),
        ("Karna", 1.02),
        ("Bhima", 1.10),
        ("Abhimanyu", 0.95),
        ("Nakula", 1.00),
        ("Yudhishthira", 1.04),
    ]
    for hero, hs in heroes:
        blend_path = os.path.join(SCRIPT_DIR, f"Hero_{hero}.blend")
        if not os.path.exists(blend_path):
            print(f"[PORTRAIT] Skipping {hero}, missing {blend_path}")
            continue

        bpy.ops.wm.open_mainfile(filepath=blend_path)
        scene = bpy.context.scene
        target = Vector((0.0, 0.0, 1.52 * hs))

        cam_data = bpy.data.cameras.new(f"PortraitCam_{hero}")
        cam_data.lens = 52.0
        cam_obj = bpy.data.objects.new(f"PortraitCam_{hero}", cam_data)
        scene.collection.objects.link(cam_obj)
        cam_obj.location = Vector((0.46, 1.48, 1.58 * hs))
        cam_obj.rotation_euler = (target - cam_obj.location).to_track_quat('-Z', 'Y').to_euler()
        scene.camera = cam_obj

        _setup_studio_lights(target, dist=1.6, transparent=True)
        scene.render.resolution_x = 512
        scene.render.resolution_y = 512
        out_path = os.path.join(PORTRAITS_DIR, f"Portrait_{hero}.png")
        scene.render.filepath = out_path
        bpy.ops.render.render(write_still=True)
        print(f"[PORTRAIT] Rendered {out_path}")


def _build_ornate_rect_frame(name, width, height, border_thickness, res_x, res_y, out_path, has_pillars=False):
    reset_scene()
    mat_gold = make_pbr_material("Mat_UI_Gold", (0.94, 0.72, 0.24), metallic=0.92, roughness=0.22)
    mat_bronze = make_pbr_material("Mat_UI_Bronze", (0.48, 0.30, 0.14), metallic=0.80, roughness=0.35)
    mat_dark = make_pbr_material("Mat_UI_Obsidian", (0.06, 0.04, 0.035), metallic=0.10, roughness=0.72)
    mat_gem = make_pbr_material("Mat_UI_AmberGem", (1.0, 0.56, 0.14), metallic=0.2, roughness=0.15,
                                emission_color=(1.0, 0.55, 0.12), emission_strength=2.5)

    hw = width * 0.5
    hh = height * 0.5
    bt = border_thickness

    # Inner dark backing plate
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= (width - bt * 0.5)
        v.co.y *= (height - bt * 0.5)
        v.co.z *= 0.02
    create_mesh_object("InnerPlate", bm, mat_dark, smooth=False)

    # 4 Beveled gold frame bars (top, bottom, left, right)
    bars = [
        ((0.0, hh - bt * 0.5, 0.03), (width, bt, 0.05)),
        ((0.0, -hh + bt * 0.5, 0.03), (width, bt, 0.05)),
        ((-hw + bt * 0.5, 0.0, 0.03), (bt, height, 0.05)),
        ((hw - bt * 0.5, 0.0, 0.03), (bt, height, 0.05)),
    ]
    for idx, (pos, scale) in enumerate(bars):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            if v.co.z > 0:
                v.co.x *= 0.92 if scale[0] < scale[1] else 0.98
                v.co.y *= 0.92 if scale[1] < scale[0] else 0.98
            v.co.x = pos[0] + v.co.x * scale[0]
            v.co.y = pos[1] + v.co.y * scale[1]
            v.co.z = pos[2] + v.co.z * scale[2]
        create_mesh_object(f"GoldBar_{idx}", bm, mat_gold, smooth=False)

    # Inner bronze filigree trim
    ib = bt * 0.35
    inner_bars = [
        ((0.0, hh - bt - ib * 0.5, 0.02), (width - bt * 2.0, ib, 0.03)),
        ((0.0, -hh + bt + ib * 0.5, 0.02), (width - bt * 2.0, ib, 0.03)),
        ((-hw + bt + ib * 0.5, 0.0, 0.02), (ib, height - bt * 2.0, 0.03)),
        ((hw - bt - ib * 0.5, 0.0, 0.02), (ib, height - bt * 2.0, 0.03)),
    ]
    for idx, (pos, scale) in enumerate(inner_bars):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x = pos[0] + v.co.x * scale[0]
            v.co.y = pos[1] + v.co.y * scale[1]
            v.co.z = pos[2] + v.co.z * scale[2]
        create_mesh_object(f"BronzeTrim_{idx}", bm, mat_bronze, smooth=False)

    # Sculpted corner lotus medallions + glowing gems
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            cx = sx * (hw - bt * 0.5)
            cy = sy * (hh - bt * 0.5)
            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=bt * 0.95, radius2=bt * 0.72, depth=0.06,
                                  matrix=Matrix.Translation((cx, cy, 0.045)))
            create_mesh_object(f"CornerBoss_{sx}_{sy}", bm, mat_gold)

            bm = bmesh.new()
            bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=8, radius=bt * 0.38,
                                      matrix=Matrix.Translation((cx, cy, 0.07)) @ Matrix.Diagonal((1.0, 1.0, 0.5, 1.0)))
            create_mesh_object(f"CornerGem_{sx}_{sy}", bm, mat_gem)

    if has_pillars:
        for sx in (-1.0, 1.0):
            px = sx * (hw - bt * 0.5)
            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=bt * 0.65, radius2=bt * 0.65, depth=height - bt * 2.0,
                                  matrix=Matrix.Translation((px, 0.0, 0.04)) @ Matrix.Rotation(math.pi / 2, 4, 'X'))
            create_mesh_object(f"SidePillar_{sx}", bm, mat_gold)

    scene = bpy.context.scene
    cam_data = bpy.data.cameras.new(f"Cam_{name}")
    cam_data.type = 'ORTHO'
    cam_data.ortho_scale = width * 1.02
    cam_obj = bpy.data.objects.new(f"Cam_{name}", cam_data)
    scene.collection.objects.link(cam_obj)
    cam_obj.location = Vector((0.0, 0.0, 4.0))
    cam_obj.rotation_euler = Euler((0.0, 0.0, 0.0), 'XYZ')
    scene.camera = cam_obj

    _setup_studio_lights(Vector((0.0, 0.0, 0.0)), dist=max(width, height) * 0.8, transparent=True)
    scene.render.resolution_x = res_x
    scene.render.resolution_y = res_y
    scene.render.filepath = out_path
    bpy.ops.render.render(write_still=True)
    print(f"[FRAME] Rendered {out_path}")


def render_portrait_ring():
    reset_scene()
    mat_gold = make_pbr_material("Mat_RingGold", (0.96, 0.74, 0.24), metallic=0.92, roughness=0.20)
    mat_bronze = make_pbr_material("Mat_RingBronze", (0.50, 0.32, 0.14), metallic=0.82, roughness=0.32)
    mat_gem = make_pbr_material("Mat_RingGem", (1.0, 0.60, 0.15), metallic=0.2, roughness=0.15,
                                emission_color=(1.0, 0.6, 0.15), emission_strength=2.2)

    # Sculpted circular gold ring using torus-like segments
    segs = 32
    r_mid = 1.0
    r_tube = 0.075
    bm = bmesh.new()
    rings = []
    for i in range(segs):
        a = 2.0 * math.pi * i / segs
        ca, sa = math.cos(a), math.sin(a)
        ring = []
        for j in range(10):
            b = 2.0 * math.pi * j / 10
            rr = r_mid + math.cos(b) * r_tube
            zz = math.sin(b) * r_tube * 0.7
            ring.append(bm.verts.new((ca * rr, sa * rr, zz)))
        rings.append(ring)
    for i in range(segs):
        inext = (i + 1) % segs
        for j in range(10):
            jnext = (j + 1) % 10
            bm.faces.new((rings[i][j], rings[inext][j], rings[inext][jnext], rings[i][jnext]))
    create_mesh_object("PortraitRing", bm, mat_gold)

    # 8 cardinal jewel studs
    for i in range(8):
        a = 2.0 * math.pi * i / 8
        px, py = math.cos(a) * r_mid, math.sin(a) * r_mid
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=6, radius=0.055 if i % 2 == 0 else 0.038,
                                  matrix=Matrix.Translation((px, py, 0.06)))
        create_mesh_object(f"RingGem_{i}", bm, mat_gem if i % 2 == 0 else mat_bronze)

    scene = bpy.context.scene
    cam_data = bpy.data.cameras.new("Cam_Ring")
    cam_data.type = 'ORTHO'
    cam_data.ortho_scale = 2.35
    cam_obj = bpy.data.objects.new("Cam_Ring", cam_data)
    scene.collection.objects.link(cam_obj)
    cam_obj.location = Vector((0.0, 0.0, 3.0))
    scene.camera = cam_obj

    _setup_studio_lights(Vector((0.0, 0.0, 0.0)), dist=1.8, transparent=True)
    scene.render.resolution_x = 512
    scene.render.resolution_y = 512
    out_path = os.path.join(FRAMES_DIR, "Frame_Portrait.png")
    scene.render.filepath = out_path
    bpy.ops.render.render(write_still=True)
    print(f"[FRAME] Rendered {out_path}")


def render_kurukshetra_crest():
    reset_scene()
    mat_gold = make_pbr_material("Mat_CrestGold", (0.96, 0.74, 0.22), metallic=0.94, roughness=0.20)
    mat_steel = make_pbr_material("Mat_CrestSteel", (0.80, 0.82, 0.88), metallic=0.92, roughness=0.24)
    mat_glow = make_pbr_material("Mat_CrestGlow", (1.0, 0.52, 0.10), metallic=0.1, roughness=0.2,
                                 emission_color=(1.0, 0.52, 0.08), emission_strength=4.0)

    # Central Sudarshana Chakra wheel + 12 spokes + serrated outer blades
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=24, radius1=0.62, radius2=0.58, depth=0.06,
                          matrix=Matrix.Translation((0, 0, 0)))
    create_mesh_object("ChakraHub", bm, mat_gold)

    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=14, v_segments=10, radius=0.22,
                              matrix=Matrix.Translation((0, 0, 0.04)) @ Matrix.Diagonal((1, 1, 0.5, 1)))
    create_mesh_object("ChakraCore", bm, mat_glow)

    for i in range(12):
        a = 2.0 * math.pi * i / 12
        # Spoke
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x *= 0.05
            v.co.y = 0.55 + v.co.y * 0.55
            v.co.z = 0.02 + v.co.z * 0.04
        bmesh.ops.transform(bm, matrix=Matrix.Rotation(a, 4, 'Z'), verts=bm.verts)
        create_mesh_object(f"Spoke_{i}", bm, mat_gold)

        # Outer serrated tooth
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=4, radius1=0.11, radius2=0.01, depth=0.24,
                              matrix=Matrix.Translation((0, 1.0, 0.02)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'))
        bmesh.ops.transform(bm, matrix=Matrix.Rotation(a + 0.12, 4, 'Z'), verts=bm.verts)
        create_mesh_object(f"Tooth_{i}", bm, mat_steel)

    # Outer golden ring
    segs = 32
    bm = bmesh.new()
    rings = []
    for i in range(segs):
        a = 2.0 * math.pi * i / segs
        ca, sa = math.cos(a), math.sin(a)
        ring = []
        for j in range(8):
            b = 2.0 * math.pi * j / 8
            rr = 0.88 + math.cos(b) * 0.06
            zz = 0.02 + math.sin(b) * 0.05
            ring.append(bm.verts.new((ca * rr, sa * rr, zz)))
        rings.append(ring)
    for i in range(segs):
        inext = (i + 1) % segs
        for j in range(8):
            jnext = (j + 1) % 8
            bm.faces.new((rings[i][j], rings[inext][j], rings[inext][jnext], rings[i][jnext]))
    create_mesh_object("OuterRing", bm, mat_gold)

    # Winged ceremonial bow arcs flanking left and right
    for side in (-1.0, 1.0):
        pts = []
        steps = 12
        for k in range(steps + 1):
            t = (k / steps) * 2.0 - 1.0  # -1..1
            x = side * (1.42 + 0.55 * (1.0 - t * t) - 0.18 * (t ** 4))
            y = t * 0.78
            pts.append((x, y, 0.02))
        bm = bmesh.new()
        rings = []
        for k, pt in enumerate(pts):
            p = Vector(pt)
            tang = (Vector(pts[min(k + 1, steps)]) - Vector(pts[max(k - 1, 0)])).normalized()
            nrm = Vector((-tang.y, tang.x, 0.0)).normalized()
            upv = Vector((0.0, 0.0, 1.0))
            r = 0.055 * (1.0 - 0.45 * abs((k / steps) * 2.0 - 1.0))
            ring = [bm.verts.new(p + nrm * (math.cos(2 * math.pi * s / 8) * r) + upv * (math.sin(2 * math.pi * s / 8) * r)) for s in range(8)]
            rings.append(ring)
        for k in range(steps):
            for s in range(8):
                sn = (s + 1) % 8
                bm.faces.new((rings[k][s], rings[k][sn], rings[k + 1][sn], rings[k + 1][s]))
        create_mesh_object(f"WingBow_{side}", bm, mat_gold)

    scene = bpy.context.scene
    cam_data = bpy.data.cameras.new("Cam_Crest")
    cam_data.type = 'ORTHO'
    cam_data.ortho_scale = 8.8
    cam_obj = bpy.data.objects.new("Cam_Crest", cam_data)
    scene.collection.objects.link(cam_obj)
    cam_obj.location = Vector((0.0, 0.0, 4.0))
    scene.camera = cam_obj

    _setup_studio_lights(Vector((0.0, 0.0, 0.0)), dist=4.0, transparent=True)
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 360
    out_path = os.path.join(FRAMES_DIR, "Crest_Kurukshetra.png")
    scene.render.filepath = out_path
    bpy.ops.render.render(write_still=True)
    print(f"[FRAME] Rendered {out_path}")


def _append_from_blend(blend_name, loc=(0, 0, 0), rot_deg=(0, 0, 0), scale=1.0):
    blend_path = os.path.join(SCRIPT_DIR, f"{blend_name}.blend")
    if not os.path.exists(blend_path):
        return None
    with bpy.data.libraries.load(blend_path, link=False) as (data_from, data_to):
        data_to.objects = [n for n in data_from.objects if not n.endswith("_Cam") and not n.endswith("_Key") and not n.endswith("_Rim")]
    linked = []
    for obj in data_to.objects:
        if obj is not None and obj.type == 'MESH':
            bpy.context.scene.collection.objects.link(obj)
            obj.location = Vector(loc)
            obj.rotation_euler = Euler(tuple(math.radians(a) for a in rot_deg), 'XYZ')
            obj.scale = Vector((scale, scale, scale))
            linked.append(obj)
    return linked


def render_keyart_scenes():
    # 1. MainMenu Key Art (1920x1080): Dramatic dusk battlefield with Arjuna, Gita Chariot, War Banners, Oil Lamps & Distant Ridge
    reset_scene()
    mat_sand = make_pbr_material("Mat_KeyArtSand", (0.48, 0.34, 0.21), metallic=0.0, roughness=0.92)
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=16, y_segments=16, size=40.0)
    for v in bm.verts:
        v.co.z = -0.02 + 0.15 * math.sin(v.co.x * 0.25) * math.cos(v.co.y * 0.2)
    create_mesh_object("BattlefieldPlain", bm, mat_sand)

    _append_from_blend("DistantRidge", loc=(0, 32, -0.5), scale=2.2)
    _append_from_blend("Gita_Chariot", loc=(3.2, 8.5, 0.0), rot_deg=(0, 0, 140), scale=1.05)
    _append_from_blend("Hero_Arjuna", loc=(-2.6, 4.4, 0.0), rot_deg=(0, 0, -152), scale=1.08)
    _append_from_blend("Hero_Karna", loc=(5.8, 11.5, 0.0), rot_deg=(0, 0, 155), scale=1.0)
    _append_from_blend("Menu_Banner", loc=(-4.8, 6.2, 0.0), rot_deg=(0, 0, 18), scale=1.2)
    _append_from_blend("WarBanner", loc=(6.2, 9.5, 0.0), rot_deg=(0, 0, -15), scale=1.15)
    _append_from_blend("TorchStand", loc=(-3.6, 3.8, 0.0), scale=1.0)
    _append_from_blend("TorchStand", loc=(4.4, 5.4, 0.0), scale=1.0)
    _append_from_blend("BrokenChariotWheel", loc=(0.4, 5.2, 0.0), rot_deg=(0, 0, 35), scale=1.0)

    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.film_transparent = False
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGB'

    # Warm dusk gradient sky
    world = bpy.data.worlds.new("KeyArtSky")
    scene.world = world
    world.use_nodes = True
    nt = world.node_tree
    bg = nt.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.28, 0.14, 0.08, 1.0)
        bg.inputs["Strength"].default_value = 1.2

    # Low dramatic sunset sun
    sun_data = bpy.data.lights.new("SunsetSun", type='SUN')
    sun_data.energy = 4.5
    sun_data.color = (1.0, 0.62, 0.28)
    sun_obj = bpy.data.objects.new("SunsetSun", sun_data)
    scene.collection.objects.link(sun_obj)
    sun_obj.rotation_euler = Euler((math.radians(78), math.radians(10), math.radians(-165)), 'XYZ')

    # Warm torch point lights
    for idx, lpos in enumerate(((-3.4, 3.6, 2.0), (4.2, 5.2, 2.0), (-2.0, 4.8, 1.8))):
        pt = bpy.data.lights.new(f"TorchPt_{idx}", type='POINT')
        pt.energy = 260.0
        pt.color = (1.0, 0.56, 0.18)
        pt_obj = bpy.data.objects.new(f"TorchPt_{idx}", pt)
        scene.collection.objects.link(pt_obj)
        pt_obj.location = Vector(lpos)

    cam_data = bpy.data.cameras.new("MainMenuKeyCam")
    cam_data.lens = 35.0
    cam_obj = bpy.data.objects.new("MainMenuKeyCam", cam_data)
    scene.collection.objects.link(cam_obj)
    cam_obj.location = Vector((0.0, -3.2, 2.1))
    look = Vector((0.4, 8.0, 1.4)) - cam_obj.location
    cam_obj.rotation_euler = look.to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam_obj

    scene.render.resolution_x = 1920
    scene.render.resolution_y = 1080
    out_menu = os.path.join(KEYART_DIR, "KeyArt_MainMenu.png")
    scene.render.filepath = out_menu
    bpy.ops.render.render(write_still=True)
    print(f"[KEYART] Rendered {out_menu}")

    # 2. Boot Splash Key Art (1920x1080): Closer dramatic silhouette of Gita Chariot & Dawn Rim
    cam_obj.location = Vector((1.6, 1.0, 1.45))
    look2 = Vector((2.4, 7.5, 1.8)) - cam_obj.location
    cam_obj.rotation_euler = look2.to_track_quat('-Z', 'Y').to_euler()
    out_boot = os.path.join(KEYART_DIR, "KeyArt_BootSplash.png")
    scene.render.filepath = out_boot
    bpy.ops.render.render(write_still=True)
    print(f"[KEYART] Rendered {out_boot}")


if __name__ == "__main__":
    render_hero_portraits()
    _build_ornate_rect_frame("Frame_Button", 3.2, 1.0, 0.14, 512, 160, os.path.join(FRAMES_DIR, "Frame_Button.png"))
    _build_ornate_rect_frame("Frame_Panel", 4.0, 3.0, 0.16, 1024, 768, os.path.join(FRAMES_DIR, "Frame_Panel.png"))
    _build_ornate_rect_frame("Frame_Dialogue", 7.0, 1.8, 0.16, 1400, 360, os.path.join(FRAMES_DIR, "Frame_Dialogue.png"), has_pillars=True)
    render_portrait_ring()
    render_kurukshetra_crest()
    render_keyart_scenes()
