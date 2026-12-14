import math
import os
import bpy
import bmesh
import numpy as np
from mathutils import Euler, Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, ".."))
MODELS_DIR = os.path.join(PROJECT_ROOT, "Assets", "Art", "Models")
TEXTURES_DIR = os.path.join(PROJECT_ROOT, "Assets", "Art", "Textures")
RENDERS_DIR = os.path.join(SCRIPT_DIR, "Renders")

os.makedirs(MODELS_DIR, exist_ok=True)
os.makedirs(TEXTURES_DIR, exist_ok=True)
os.makedirs(RENDERS_DIR, exist_ok=True)


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    scene.unit_settings.scale_length = 1.0
    return scene


def _classify_surface(name, metallic, roughness):
    lname = name.lower()
    if any(k in lname for k in ("gold", "brass", "accent", "crown", "inlay", "kavach", "sun", "lamp", "gandiva", "vijaya")):
        if metallic >= 0.4:
            return "hammered_metal"
    if any(k in lname for k in ("wood", "shaft", "pole", "bow", "handle", "charred", "table")):
        return "wood"
    if any(k in lname for k in ("cloth", "dhoti", "banner", "saffron", "silk", "robe", "cape")):
        return "cloth"
    if any(k in lname for k in ("skin", "face")):
        return "skin"
    if any(k in lname for k in ("hair",)):
        return "hair"
    if metallic >= 0.5:
        return "brushed_metal"
    if any(k in lname for k in ("stone", "sand", "ochre", "crack", "rock", "ridge", "arena", "floor", "ground", "hall", "lotus", "marble", "step", "wall", "tile", "lake", "snow", "grass", "earth")):
        return "stone"
    return "stone" if roughness > 0.65 else "brushed_metal"


def _fbm_noise(size, seed, octaves=(4, 8, 16, 32)):
    rng = np.random.default_rng(seed)
    acc = np.zeros((size, size), dtype=np.float32)
    weight_sum = 0.0
    for idx, freq in enumerate(octaves):
        grid = rng.uniform(0.0, 1.0, (freq, freq)).astype(np.float32)
        # Tileable bilinear upsample
        coords = np.linspace(0, freq, size, endpoint=False)
        x0 = np.floor(coords).astype(np.int32) % freq
        x1 = (x0 + 1) % freq
        fx = (coords - np.floor(coords)).astype(np.float32)
        # Smoothstep
        fx = fx * fx * (3.0 - 2.0 * fx)

        row_interp = grid[x0, :] * (1.0 - fx[:, None]) + grid[x1, :] * fx[:, None]
        up = row_interp[:, x0] * (1.0 - fx[None, :]) + row_interp[:, x1] * fx[None, :]
        w = 1.0 / (2.0 ** idx)
        acc += up * w
        weight_sum += w
    return acc / max(1e-6, weight_sum)


def _generate_surface_maps(surface_kind, base_color=(1.0, 1.0, 1.0), mat_key=None, size=512):
    """Generates and caches seamless detail height/tinted-albedo and normal PNGs."""
    safe_key = "".join(c if c.isalnum() or c in "_-" else "_" for c in (mat_key or surface_kind))
    albedo_path = os.path.join(TEXTURES_DIR, f"Tex_Alb_{safe_key}.png")
    normal_path = os.path.join(TEXTURES_DIR, f"Tex_Normal_{surface_kind}.png")
    if os.path.exists(albedo_path) and os.path.exists(normal_path):
        return albedo_path, normal_path

    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) / size
    if surface_kind == "wood":
        n = _fbm_noise(size, 101, (4, 8, 16, 32))
        rings = np.sin((xx * 18.0 + n * 4.5) * math.pi * 2.0) * 0.5 + 0.5
        grain = _fbm_noise(size, 102, (8, 32, 64))
        height = rings * 0.55 + grain * 0.45
        bump_strength = 2.2
    elif surface_kind == "cloth":
        n = _fbm_noise(size, 201, (4, 12, 24))
        weave_x = np.sin(xx * 42.0 * math.pi * 2.0) * 0.5 + 0.5
        weave_y = np.sin(yy * 42.0 * math.pi * 2.0) * 0.5 + 0.5
        height = 0.65 + ((weave_x * 0.25 + weave_y * 0.25) + n * 0.50) * 0.35
        bump_strength = 0.85
    elif surface_kind == "hammered_metal":
        n1 = _fbm_noise(size, 301, (8, 16, 32))
        n2 = _fbm_noise(size, 302, (16, 32, 64))
        height = np.clip(0.5 + (n1 - 0.5) * 0.7 + (n2 - 0.5) * 0.35, 0.0, 1.0)
        bump_strength = 1.8
    elif surface_kind == "brushed_metal":
        n = _fbm_noise(size, 401, (4, 16, 64))
        streaks = np.sin((yy * 64.0 + n * 2.0) * math.pi * 2.0) * 0.15 + 0.5
        height = streaks * 0.5 + n * 0.5
        bump_strength = 1.3
    elif surface_kind in ("skin", "hair"):
        n = _fbm_noise(size, 501 if surface_kind == "skin" else 502, (8, 24, 48))
        height = 0.75 + (n - 0.5) * 0.25
        bump_strength = 0.7 if surface_kind == "skin" else 2.0
    else:  # stone / sandstone
        n = _fbm_noise(size, 601, (4, 8, 16, 32, 64))
        speckle = _fbm_noise(size, 602, (32, 64))
        height = n * 0.72 + speckle * 0.28
        bump_strength = 2.8

    # Subtle albedo modulation tinted directly by base_color so FBX export preserves exact PBR colors
    mod = np.clip(0.84 + height * 0.16, 0.80, 1.0)
    r_ch = np.clip(mod * base_color[0], 0.0, 1.0)
    g_ch = np.clip(mod * base_color[1], 0.0, 1.0)
    b_ch = np.clip(mod * base_color[2], 0.0, 1.0)
    rgb = np.stack([r_ch, g_ch, b_ch, np.ones_like(mod)], axis=-1)

    img_alb = bpy.data.images.new(f"TmpAlb_{safe_key}", width=size, height=size, alpha=False)
    img_alb.pixels.foreach_set(rgb.ravel())
    img_alb.filepath_raw = albedo_path
    img_alb.file_format = 'PNG'
    img_alb.save()
    bpy.data.images.remove(img_alb)

    if not os.path.exists(normal_path):
        # Compute tangent-space normal map from height
        dx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * bump_strength
        dy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * bump_strength
        nx = -dx
        ny = -dy
        nz = np.ones_like(height)
        inv_len = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz + 1e-8)
        n_rgba = np.stack([
            (nx * inv_len) * 0.5 + 0.5,
            (ny * inv_len) * 0.5 + 0.5,
            (nz * inv_len) * 0.5 + 0.5,
            np.ones_like(height),
        ], axis=-1)

        img_nrm = bpy.data.images.new(f"TmpNrm_{surface_kind}", width=size, height=size, alpha=False)
        img_nrm.pixels.foreach_set(n_rgba.ravel())
        img_nrm.filepath_raw = normal_path
        img_nrm.file_format = 'PNG'
        img_nrm.save()
        bpy.data.images.remove(img_nrm)

    return albedo_path, normal_path


def _load_image_cached(path, colorspace='sRGB'):
    name = os.path.basename(path)
    for img in bpy.data.images:
        if img.filepath == path or img.name == name:
            img.colorspace_settings.name = colorspace
            return img
    img = bpy.data.images.load(path)
    img.colorspace_settings.name = colorspace
    return img


def make_pbr_material(name, base_color, metallic=0.0, roughness=0.5, emission_color=None, emission_strength=0.0):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness

        # Link direct tinted Albedo Image Texture + Normal Map so Blender FBX exports colors + textures cleanly
        surface_kind = _classify_surface(name, metallic, roughness)
        color_tag = f"{surface_kind}_{int(base_color[0]*255):02x}{int(base_color[1]*255):02x}{int(base_color[2]*255):02x}"
        alb_path, nrm_path = _generate_surface_maps(surface_kind, base_color=base_color, mat_key=color_tag)

        tex_alb = nt.nodes.new("ShaderNodeTexImage")
        tex_alb.image = _load_image_cached(alb_path, 'sRGB')
        tex_alb.location = (-340, 260)
        nt.links.new(tex_alb.outputs["Color"], bsdf.inputs["Base Color"])

        tex_nrm = nt.nodes.new("ShaderNodeTexImage")
        tex_nrm.image = _load_image_cached(nrm_path, 'Non-Color')
        tex_nrm.location = (-520, -60)

        nrm_map = nt.nodes.new("ShaderNodeNormalMap")
        nrm_map.inputs["Strength"].default_value = 0.55 if surface_kind != "skin" else 0.25
        nrm_map.location = (-240, -60)

        nt.links.new(tex_nrm.outputs["Color"], nrm_map.inputs["Color"])
        nt.links.new(nrm_map.outputs["Normal"], bsdf.inputs["Normal"])

        if emission_color is not None and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = (*emission_color, 1.0)
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def assign_material(obj, mat):
    if obj.data.materials:
        obj.data.materials[0] = mat
    else:
        obj.data.materials.append(mat)


def add_material_slot(obj, mat):
    obj.data.materials.append(mat)
    return len(obj.data.materials) - 1


def _box_project_uvs(bm, scale=0.65):
    uv_layer = bm.loops.layers.uv.verify()
    for face in bm.faces:
        n = face.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop in face.loops:
            co = loop.vert.co
            if az >= ax and az >= ay:
                u, v = co.x * scale, co.y * scale
            elif ax >= ay and ax >= az:
                u, v = co.y * scale, co.z * scale
            else:
                u, v = co.x * scale, co.z * scale
            loop[uv_layer].uv = (u, v)


def create_mesh_object(name, bm, mat=None, collection=None, smooth=True):
    bm.normal_update()
    _box_project_uvs(bm)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    if smooth:
        for poly in mesh.polygons:
            poly.use_smooth = True
    obj = bpy.data.objects.new(name, mesh)
    if collection is None:
        bpy.context.scene.collection.objects.link(obj)
    else:
        collection.objects.link(obj)
    if mat is not None:
        assign_material(obj, mat)
    return obj


def join_objects(objects, target_name):
    objs = [o for o in objects if o is not None and o.type == 'MESH']
    if not objs:
        return None
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    joined = bpy.context.view_layer.objects.active
    joined.name = target_name
    return joined


def apply_transforms_keep_origin(obj):
    if obj is None or obj.type != 'MESH':
        return
    if tuple(round(v, 5) for v in obj.rotation_euler) == (0.0, 0.0, 0.0) and tuple(round(v, 5) for v in obj.scale) == (1.0, 1.0, 1.0):
        return
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)


def set_origin_world(obj, target_world_point=(0.0, 0.0, 0.0)):
    if obj is None:
        return
    cursor = bpy.context.scene.cursor
    old_loc = cursor.location.copy()
    cursor.location = Vector(target_world_point)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    cursor.location = old_loc


def count_triangles(objects):
    total = 0
    for obj in objects:
        if obj and obj.type == 'MESH':
            obj.data.calc_loop_triangles()
            total += len(obj.data.loop_triangles)
    return total


def export_fbx_and_blend(objects, export_name, max_tris=None):
    objs = [o for o in objects if o is not None]
    for o in objs:
        apply_transforms_keep_origin(o)

    tris = count_triangles(objs)
    status = "OK"
    if max_tris is not None and tris > max_tris:
        status = f"OVER_BUDGET ({tris} > {max_tris})"
    print(f"[ASSET] {export_name}: {tris} triangles | {status}")

    blend_path = os.path.join(SCRIPT_DIR, f"{export_name}.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)

    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]

    has_hierarchy = any(o.parent is not None or o.type == 'EMPTY' for o in objs)
    fbx_path = os.path.join(MODELS_DIR, f"{export_name}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=True,
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_UNITS',
        bake_space_transform=not has_hierarchy,
        use_mesh_modifiers=True,
        mesh_smooth_type='FACE',
        path_mode='RELATIVE',
    )
    return tris, fbx_path


def render_preview(objects, render_name, cam_offset=(2.4, -2.6, 1.5), target_offset=(0.0, 0.0, 0.0)):
    if os.environ.get("KURUKSHETRA_SKIP_RENDER") == "1":
        return None
    objs = [o for o in objects if o is not None and o.type == 'MESH']
    if not objs:
        return None

    min_co = Vector((1e9, 1e9, 1e9))
    max_co = Vector((-1e9, -1e9, -1e9))
    for obj in objs:
        for corner in obj.bound_box:
            wc = obj.matrix_world @ Vector(corner)
            min_co.x = min(min_co.x, wc.x)
            min_co.y = min(min_co.y, wc.y)
            min_co.z = min(min_co.z, wc.z)
            max_co.x = max(max_co.x, wc.x)
            max_co.y = max(max_co.y, wc.y)
            max_co.z = max(max_co.z, wc.z)

    center = (min_co + max_co) * 0.5 + Vector(target_offset)
    extent = (max_co - min_co).length
    dist = max(1.4, extent * 1.85)
    dir_vec = Vector(cam_offset).normalized()

    cam_data = bpy.data.cameras.new(render_name + "_Cam")
    cam_data.lens = 45.0
    cam_obj = bpy.data.objects.new(render_name + "_Cam", cam_data)
    bpy.context.scene.collection.objects.link(cam_obj)
    cam_obj.location = center + dir_vec * dist
    direction = center - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.camera = cam_obj

    world = bpy.data.worlds.new(render_name + "_World")
    bpy.context.scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.11, 0.08, 0.07, 1.0)
        bg.inputs["Strength"].default_value = 0.95

    key_data = bpy.data.lights.new(name=render_name + "_Key", type='SUN')
    key_data.energy = 3.6
    key_data.color = (1.0, 0.88, 0.72)
    key_obj = bpy.data.objects.new(render_name + "_Key", key_data)
    bpy.context.scene.collection.objects.link(key_obj)
    key_obj.rotation_euler = Euler((math.radians(48), math.radians(15), math.radians(-35)), 'XYZ')

    fill_data = bpy.data.lights.new(name=render_name + "_Fill", type='AREA')
    fill_data.energy = 80.0 * max(1.0, dist)
    fill_data.color = (0.95, 0.78, 0.55)
    fill_obj = bpy.data.objects.new(render_name + "_Fill", fill_data)
    bpy.context.scene.collection.objects.link(fill_obj)
    fill_obj.location = center + Vector((dir_vec.y, -dir_vec.x, 0.4)).normalized() * dist
    fill_obj.rotation_euler = (center - fill_obj.location).to_track_quat('-Z', 'Y').to_euler()

    rim_data = bpy.data.lights.new(name=render_name + "_Rim", type='AREA')
    rim_data.energy = 140.0 * max(1.0, dist)
    rim_data.color = (0.65, 0.82, 1.0)
    rim_obj = bpy.data.objects.new(render_name + "_Rim", rim_data)
    bpy.context.scene.collection.objects.link(rim_obj)
    rim_obj.location = center + Vector((-dir_vec.x, -dir_vec.y, 0.8)).normalized() * dist
    rim_obj.rotation_euler = (center - rim_obj.location).to_track_quat('-Z', 'Y').to_euler()

    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = 1024
    scene.render.resolution_y = 1024
    scene.render.image_settings.file_format = 'PNG'
    out_path = os.path.join(RENDERS_DIR, f"{render_name}.png")
    scene.render.filepath = out_path
    bpy.ops.render.render(write_still=True)

    for tmp in (cam_obj, key_obj, fill_obj, rim_obj):
        bpy.data.objects.remove(tmp, do_unlink=True)
    return out_path
