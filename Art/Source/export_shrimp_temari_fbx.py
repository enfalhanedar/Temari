"""
Temari - Shrimp Temari modelini Unity icin FBX olarak disa aktarir.

Once create_shrimp_temari.py calistirilmis (ya da ShrimpTemari.blend acilmis) olmali:
bu script acik dosyadaki "Dish" koleksiyonunu oldugu gibi aktarir, modeli degistirmez.

Calistirmak icin: Blender > Scripting > Text > Open > bu dosya > Run Script (Alt+P)
Cikti: <proje>/Assets/Art/Models/ShrimpTemari.fbx  (varsa ustune yazar)

Ayarlar Unity'ye goredir: Y yukari, -Z ileri, donusumler mesh'e islenir.
Unity'de dort obje de Rotation (0,0,0) ve Scale (1,1,1) ile gelir.
"""

import os

import bpy

COLLECTION_NAME = "Dish"
OUTPUT_RELATIVE = os.path.join("Assets", "Art", "Models", "ShrimpTemari.fbx")


def find_project_root():
    """Bu script <proje>/Art/Source icinde durur; proje koku iki klasor yukaridadir."""
    candidates = []
    script_path = globals().get("__file__")
    if script_path:
        candidates.append(os.path.dirname(os.path.abspath(script_path)))
    if bpy.data.filepath:
        candidates.append(os.path.dirname(bpy.data.filepath))
    for folder in candidates:
        root = os.path.abspath(os.path.join(folder, "..", ".."))
        if os.path.isdir(os.path.join(root, "Assets")):
            return root
    raise RuntimeError("Proje koku bulunamadi. Script ya da .blend dosyasi <proje>/Art/Source icinde olmali.")


def main():
    dish = bpy.data.collections.get(COLLECTION_NAME)
    if dish is None or not dish.objects:
        raise RuntimeError("'%s' koleksiyonu bos. Once create_shrimp_temari.py calistirilmali." % COLLECTION_NAME)

    for obj in dish.objects:
        is_identity = (obj.location.length < 1e-6 and
                       all(abs(a) < 1e-6 for a in obj.rotation_euler) and
                       all(abs(s - 1.0) < 1e-6 for s in obj.scale))
        if not is_identity:
            raise RuntimeError("'%s' objesinin transform'u sifir degil. Ctrl+A > All Transforms uygulanmali." % obj.name)

    output = os.path.join(find_project_root(), OUTPUT_RELATIVE)
    os.makedirs(os.path.dirname(output), exist_ok=True)

    # Yalnizca Dish objeleri secili olsun.
    for obj in bpy.context.scene.objects:
        if obj is not None and obj.name in bpy.context.view_layer.objects:
            obj.select_set(False)
    for obj in dish.objects:
        obj.hide_set(False)
        obj.select_set(True)
    bpy.context.view_layer.objects.active = dish.objects[0]

    bpy.ops.export_scene.fbx(
        filepath=output,
        use_selection=True,
        object_types={'MESH'},
        axis_forward='-Z',
        axis_up='Y',
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        bake_space_transform=True,      # "Apply Transform": Unity'de donus 0, olcek 1 gelir
        mesh_smooth_type='FACE',
        use_mesh_modifiers=True,
        add_leaf_bones=False,
        bake_anim=False,
    )

    print("")
    print("FBX yazildi: %s" % output)
    print("Objeler: %s" % ", ".join(sorted(obj.name for obj in dish.objects)))


main()
