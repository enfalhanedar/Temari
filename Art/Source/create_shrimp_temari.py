"""
Temari - Shrimp Temari sushi modeli (Blender Python script'i)

Calistirmak icin: Blender > Scripting calisma alani > Text > Open > bu dosya > Run Script (Alt+P)

Olusturduklari ("Dish" koleksiyonunda, dort ayri obje):
    Rice         tamami ust uste binen dolgun pirinc taneleriyle kapli top (tek mesh)
    Top_Shrimp   tepede kivrik karides
    Top_Avocado  karidesin altinda yelpaze gibi acilmis uc ince avokado dilimi (tek obje)
    Top_Nori     alt yarida nori kusagi

Kurallar:
    - Birim metre. Pirinc yaricapi 0.46 m. Unity SphereCollider 0.5 m; karides bunu bilerek biraz asar.
    - Dort objenin de origin'i pirinc topunun merkezidir (dunya merkezi).
    - Location (0,0,0), Rotation (0,0,0), Scale (1,1,1); konum bilgisi mesh'in icindedir.
    - Collider, fizik, animasyon yok. Mesh'ler birlestirilmez.

Script tekrar calistirilabilir: eski Dish objelerini silip yeniden olusturur.
Gorunumu degistirmek icin asagidaki AYARLAR bolumundeki sayilari degistirip tekrar calistirin.
"""

import math
import random

import bpy
import bmesh
from mathutils import Vector, noise

# ============================================================================ AYARLAR

RICE_RADIUS = 0.46          # pirinc topunun yaricapi (m)
COLLIDER_RADIUS = 0.50      # Unity'deki SphereCollider yaricapi. Pirinc, avokado ve nori bunun icindedir;
                            # karides bilerek biraz tasar (yuvarlanirken zemine o kadar gomulur).
EMBED = 0.012               # malzemelerin pirincin icine gomulen kismi (m)

# Pirinc: koyu krem bir cekirdek kurenin ustunu tamamen kaplayan, ust uste binen dolgun taneler.
# Taneler malzemelerin ALTINDA da vardir; oyunun basinda yalnizca pirinc gorunur.
RICE_CORE_RADIUS = 0.440    # tanelerin oturdugu cekirdek kure (aralardan gorunen golge rengi)
RICE_LUMP = 0.003           # elle sikilmis gorunum icin yuzey dalgalanmasi (m)
GRAIN_COUNT = 760           # tane sayisi; azaltmak ucgen sayisini dusurur ama bosluk birakir
GRAIN_LENGTH = 0.095        # bir tanenin boyu (m)
GRAIN_WIDTH = 0.058         # bir tanenin eni (m)
GRAIN_HEIGHT = 0.021        # tanenin cekirdekten yuksekligi (m); 0.024'u gecerse malzemeleri deler
GRAIN_SEGMENTS = 8          # tanenin cevresindeki kose sayisi (8 = yuvarlak, 6 = daha hafif ama koseli)
GRAIN_SINK = 0.006          # tanenin cekirdege gomulen kenari (m)
GRAIN_TILT = 0.10           # tanelerin rastgele egimi (0 = hepsi duz yatar)

# Renkler (R, G, B), 0-1 arasi
COLOR_RICE_CORE = (0.80, 0.73, 0.60)         # tanelerin arasindan gorunen koyu krem
COLOR_RICE_GRAINS = (                        # taneler bu uc tondan rastgele birini alir
    (0.97, 0.95, 0.89),                      # sicak beyaz
    (0.95, 0.91, 0.82),                      # fildisi
    (0.93, 0.87, 0.75),                      # krem
)
COLOR_SHRIMP = (1.00, 0.62, 0.50)
COLOR_SHRIMP_STRIPE = (0.95, 0.36, 0.20)
COLOR_SHRIMP_TAIL = (0.85, 0.20, 0.12)
COLOR_AVOCADO_FLESH = (0.62, 0.78, 0.30)        # dilimin eti
COLOR_AVOCADO_CORE = (0.86, 0.90, 0.52)         # cekirdege bakan soluk kenar
COLOR_AVOCADO_EDGE = (0.42, 0.62, 0.22)         # disa bakan biraz koyu kenar
COLOR_NORI = (0.04, 0.10, 0.06)

# Karides (tepede, uzun ekseni X boyunca)
SHRIMP_LENGTH = 0.58        # govde uzunlugu (m, yuzey uzerinde)
SHRIMP_CURVE_RADIUS = 0.36  # kivrimin yaricapi; kuculdukce daha kivrik
SHRIMP_SEGMENTS = 6         # govdedeki bogum sayisi
SHRIMP_HALF_WIDTH = 0.125   # bas tarafindaki yari genislik (m)
SHRIMP_TAPER = 0.50         # kuyruga dogru incelme (0 = hic, 1 = sivri)
SHRIMP_EDGE_HEIGHT = 0.025  # govde kenarinin pirincten yuksekligi (m); avokadonun en yuksek noktasindan buyuk olmali
SHRIMP_HEIGHT = 0.050       # govdenin kenardan tepeye kabarikligi (m); dolgunluk
SHRIMP_RIDGE = 0.82         # bogum aralarindaki cukurluk (1 = duz, kucuk = derin bogum)
SHRIMP_TAIL_LENGTH = 0.12   # kuyruk yapraklarinin boyu (m)

# Avokado: karidesin ALTINDA, yelpaze gibi acilmis ince dilimler (hepsi tek obje: Top_Avocado).
# Dilimler karidese dik uzanir (Y boyunca); yelpaze on tarafta (-Y) birlesir.
AVOCADO_SLICE_COUNT = 3
AVOCADO_SLICE_LENGTH = 0.56 # bir dilimin boyu (m)
AVOCADO_SLICE_WIDTH = 0.170 # bir dilimin eni (m)
AVOCADO_SLICE_BEND = 0.016  # dilimin hilal kivrimi (m)
AVOCADO_FAN_STEP_DEG = 14.0 # dilimler arasindaki aci; buyudukce yelpaze acilir
AVOCADO_FAN_DISTANCE = 0.42 # yelpazenin birlesme noktasinin uzakligi (m)
AVOCADO_BASE_HEIGHT = 0.005 # en alttaki dilimin kenar yuksekligi (m); pirinc tanelerinin hemen ustu
AVOCADO_LAYER_STEP = 0.006  # her dilim bir oncekinden bu kadar yuksekte durur (m)
AVOCADO_SLICE_DOME = 0.007  # dilimin ortasindaki kabariklik (m); buyuk = dolgun dilim

# Nori kusagi (tepeden olculen acilar)
NORI_TOP_DEG = 82.0
NORI_BOTTOM_DEG = 106.0
NORI_SEGMENTS = 48
NORI_HEIGHT = 0.012

COLLECTION_NAME = "Dish"
OBJECT_NAMES = ("Rice", "Top_Shrimp", "Top_Avocado", "Top_Nori")

# ============================================================================ YARDIMCILAR

UP = Vector((0.0, 0.0, 1.0))


def direction(polar_deg, azimuth_deg):
    """Tepeden (kutuptan) polar_deg asagida, azimuth_deg yonundeki birim vektor."""
    p = math.radians(polar_deg)
    a = math.radians(azimuth_deg)
    return Vector((math.sin(p) * math.cos(a), math.sin(p) * math.sin(a), math.cos(p)))


def make_frame(center):
    """Yuzeydeki bir nokta icin (merkez yonu, saga teget, yukari teget) uclusu."""
    c = center.normalized()
    if abs(c.z) > 0.999:
        t1 = Vector((1.0, 0.0, 0.0))
    else:
        t1 = UP.cross(c).normalized()
    t2 = c.cross(t1).normalized()
    return c, t1, t2


def on_sphere(frame, u, v, radius):
    """
    Yuzey uzerinde duz cizilmis bir sekli kureye sarar.
    (u, v): parcanin merkezinden metre cinsinden uzaklik (saga, yukari).
    """
    c, t1, t2 = frame
    length = math.hypot(u, v)
    if length < 1e-9:
        return c * radius
    angle = length / RICE_RADIUS
    w = (t1 * u + t2 * v) / length
    return (c * math.cos(angle) + w * math.sin(angle)) * radius


def add_patch(bm, frame, grid, material_of=None):
    """
    Kalinligi olan, yuzeye yapisik kapali bir parca ekler.
    grid[i][j] = (u, v, yukseklik). material_of(i, j) ust yuzun malzeme sirasini verir.
    """
    rows, cols = len(grid), len(grid[0])
    top = [[bm.verts.new(on_sphere(frame, u, v, RICE_RADIUS + h)) for (u, v, h) in row] for row in grid]
    bottom = [[bm.verts.new(on_sphere(frame, u, v, RICE_RADIUS - EMBED)) for (u, v, h) in row] for row in grid]

    def mat(i, j):
        if material_of is None:
            return 0
        return material_of(min(i, rows - 2), min(j, cols - 2))

    def quad(a, b, c, d, index):
        face = bm.faces.new((a, b, c, d))
        face.material_index = index

    for i in range(rows - 1):
        for j in range(cols - 1):
            quad(top[i][j], top[i + 1][j], top[i + 1][j + 1], top[i][j + 1], mat(i, j))
            quad(bottom[i][j], bottom[i][j + 1], bottom[i + 1][j + 1], bottom[i + 1][j], mat(i, j))

    for i in range(rows - 1):
        for j in (0, cols - 1):
            quad(top[i][j], top[i + 1][j], bottom[i + 1][j], bottom[i][j], mat(i, j))
    for j in range(cols - 1):
        for i in (0, rows - 1):
            quad(top[i][j], top[i][j + 1], bottom[i][j + 1], bottom[i][j], mat(i, j))


def make_material(name, color, roughness=0.6):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    rgba = (color[0], color[1], color[2], 1.0)
    mat.diffuse_color = rgba            # Solid gorunumdeki renk
    if bpy.app.version < (5, 0, 0):     # 5.0'dan itibaren node'lar hep acik
        mat.use_nodes = True
    if mat.node_tree is not None:
        for node in mat.node_tree.nodes:
            if node.type == 'BSDF_PRINCIPLED':
                node.inputs["Base Color"].default_value = rgba
                node.inputs["Roughness"].default_value = roughness
    return mat


def finish_object(name, bm, materials, collection, smooth_material_indices=(), recalc_normals=True):
    """bmesh'i objeye cevirir. Obje dunya merkezinde, donussuz ve olceksiz olusur."""
    if recalc_normals:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    for face in bm.faces:
        face.smooth = face.material_index in smooth_material_indices

    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    for material in materials:
        mesh.materials.append(material)

    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    return obj


def max_radius_of(obj):
    return max(v.co.length for v in obj.data.vertices)


def triangle_count(obj):
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)


# ============================================================================ PARCALAR

def shrimp_centerline(s):
    """s: 0 = bas, 1 = kuyruk. (nokta, teget, normal) doner; hepsi yuzey duzleminde 2B."""
    phi = (s - 0.5) * SHRIMP_LENGTH / SHRIMP_CURVE_RADIUS
    sag = SHRIMP_CURVE_RADIUS * (1.0 - math.cos(0.5 * SHRIMP_LENGTH / SHRIMP_CURVE_RADIUS))
    point = (SHRIMP_CURVE_RADIUS * math.sin(phi),
             SHRIMP_CURVE_RADIUS * (1.0 - math.cos(phi)) - 0.5 * sag)
    tangent = (math.cos(phi), math.sin(phi))
    normal = (-math.sin(phi), math.cos(phi))
    return point, tangent, normal


def lumpy_radius(d):
    """Kusursuz kure yerine hafif yumrulu, elle sikilmis bir top."""
    return RICE_CORE_RADIUS + RICE_LUMP * noise.noise(d * 3.0)


def add_grain(bm, rng, d):
    """
    Yuzeye yatmis tek bir pirinc tanesi: oval tabanli, yumusak tepeli alcak bir kubbe.
    Alt yuzu yoktur (cekirdegin icinde kalir, gorunmez).
    """
    _, t1, t2 = make_frame(d)
    turn = rng.uniform(0.0, 2.0 * math.pi)
    along = t1 * math.cos(turn) + t2 * math.sin(turn)

    # Hafif rastgele egim: taneler ust uste yigilmis gibi durur.
    side = d.cross(along)
    up = (d + along * rng.uniform(-GRAIN_TILT, GRAIN_TILT) + side * rng.uniform(-GRAIN_TILT, GRAIN_TILT)).normalized()
    across = up.cross(along).normalized()
    along = across.cross(up).normalized()

    size = rng.uniform(0.85, 1.15)
    half_length = 0.5 * GRAIN_LENGTH * size
    half_width = 0.5 * GRAIN_WIDTH * size * rng.uniform(0.9, 1.1)
    height = GRAIN_HEIGHT * rng.uniform(0.82, 1.0)
    center = d * lumpy_radius(d)
    material_index = 1 + rng.randrange(len(COLOR_RICE_GRAINS))

    # Koseler tanenin ucuna degil yanlarina denk gelir; uclar sivri degil kut olur.
    def ring(scale, lift):
        verts = []
        for k in range(GRAIN_SEGMENTS):
            phi = (k + 0.5) * 2.0 * math.pi / GRAIN_SEGMENTS
            verts.append(bm.verts.new(center + along * (half_length * scale * math.cos(phi))
                                      + across * (half_width * scale * math.sin(phi)) + up * lift))
        return verts

    base = ring(1.0, -GRAIN_SINK)
    shoulder = ring(0.66, 0.78 * height)
    tip = bm.verts.new(center + up * height)

    for k in range(GRAIN_SEGMENTS):
        n = (k + 1) % GRAIN_SEGMENTS
        bm.faces.new((base[k], base[n], shoulder[n], shoulder[k])).material_index = material_index
        bm.faces.new((shoulder[k], shoulder[n], tip)).material_index = material_index


def build_rice(collection, materials):
    bm = bmesh.new()

    # Cekirdek: tanelerin arasindaki bosluklardan gorunen koyu krem kure.
    try:
        bmesh.ops.create_icosphere(bm, subdivisions=3, radius=RICE_CORE_RADIUS)
    except TypeError:   # Blender 2.9x
        bmesh.ops.create_icosphere(bm, subdivisions=3, diameter=RICE_CORE_RADIUS)
    for vert in bm.verts:
        d = vert.co.normalized()
        vert.co = d * lumpy_radius(d)
    for face in bm.faces:
        face.material_index = 0

    # Taneler: kurenin her yerine esit yayilir (Fibonacci dizilimi), yonleri rastgeledir.
    rng = random.Random(7)
    golden = math.pi * (3.0 - math.sqrt(5.0))
    for k in range(GRAIN_COUNT):
        z = 1.0 - 2.0 * (k + 0.5) / GRAIN_COUNT
        around = math.sqrt(max(0.0, 1.0 - z * z))
        d = Vector((around * math.cos(golden * k), around * math.sin(golden * k), z))
        jitter = Vector((rng.uniform(-1.0, 1.0), rng.uniform(-1.0, 1.0), rng.uniform(-1.0, 1.0))) * 0.035
        add_grain(bm, rng, (d + jitter).normalized())

    # Hepsi yumusak golgelenir: keskin kenar ve sivri gorunum olmaz.
    smooth = tuple(range(1 + len(COLOR_RICE_GRAINS)))
    return finish_object("Rice", bm, materials, collection, smooth_material_indices=smooth, recalc_normals=False)


def build_shrimp(collection, materials):
    bm = bmesh.new()
    frame = make_frame(UP)
    widths = (-1.0, -0.8, -0.45, 0.0, 0.45, 0.8, 1.0)

    # Govde: bastan kuyruga daralan, bogumlu, kivrik ve dolgun.
    # Kenari SHRIMP_EDGE_HEIGHT kadar yuksektir: avokado dilimlerinin ustunde durur, onlari delmez.
    rows = SHRIMP_SEGMENTS * 2 + 1
    grid = []
    for i in range(rows):
        s = i / (rows - 1)
        (px, py), _, (nx, ny) = shrimp_centerline(s)
        half = SHRIMP_HALF_WIDTH * (1.0 - SHRIMP_TAPER * s)
        half *= math.sqrt(min(1.0, (s + 0.02) / 0.15))      # yuvarlak bas
        ridge = 1.0 if i % 2 == 1 else SHRIMP_RIDGE         # bogum aralarinda hafif cukur
        row = []
        for w in widths:
            dome = max(0.0, 1.0 - w * w) ** 0.45            # dolgun, yuvarlak kesit
            row.append((px + nx * w * half, py + ny * w * half,
                        SHRIMP_EDGE_HEIGHT + SHRIMP_HEIGHT * dome * ridge))
        grid.append(row)
    add_patch(bm, frame, grid, material_of=lambda i, j: (i // 2) % 2)   # pembe / turuncu cizgiler

    # Kuyruk: iki yana acilan iki yaprak.
    (px, py), (tx, ty), _ = shrimp_centerline(1.0)
    for sign in (1.0, -1.0):
        angle = math.radians(28.0) * sign
        dx = tx * math.cos(angle) - ty * math.sin(angle)
        dy = tx * math.sin(angle) + ty * math.cos(angle)
        lobe = []
        for q in (0.0, 0.5, 1.0):
            cx = px - tx * 0.02 + dx * q * SHRIMP_TAIL_LENGTH
            cy = py - ty * 0.02 + dy * q * SHRIMP_TAIL_LENGTH
            half = SHRIMP_TAIL_LENGTH * (0.20 + 0.36 * q - (0.10 if q == 1.0 else 0.0))
            height = SHRIMP_EDGE_HEIGHT * (1.0 - 0.35 * q)
            lobe.append([(cx - dy * w * half, cy + dx * w * half, height) for w in (-1.0, 0.0, 1.0)])
        add_patch(bm, frame, lobe, material_of=lambda i, j: 2)

    return finish_object("Top_Shrimp", bm, materials, collection)


def build_avocado(collection, materials):
    """
    Karidesin altinda, yelpaze gibi acilmis ince avokado dilimleri.
    Dilimlerin hepsi TEK objedir (Top_Avocado): avokado toplaninca birlikte gorunurler.
    Dilimler karidese dik uzanir; uclari karidesin iki yanindan disari tasar.
    """
    bm = bmesh.new()
    frame = make_frame(UP)                      # karidesle ayni yer: topun tepesi
    rows, cols = 11, 5
    half_length = 0.5 * AVOCADO_SLICE_LENGTH
    half_width = 0.5 * AVOCADO_SLICE_WIDTH
    pivot_y = -AVOCADO_FAN_DISTANCE             # yelpazenin birlestigi nokta (on tarafta)

    # Enine: soluk ic kenar, yesil et, biraz koyu dis kenar.
    def material_of(i, j):
        if j == 0:
            return 1
        return 2 if j == cols - 2 else 0

    for index in range(AVOCADO_SLICE_COUNT):
        angle = math.radians(AVOCADO_FAN_STEP_DEG) * (index - 0.5 * (AVOCADO_SLICE_COUNT - 1))
        along = (math.sin(angle), math.cos(angle))          # dilimin uzun ekseni
        across = (math.cos(angle), -math.sin(angle))        # bir sonraki dilime dogru
        center = (AVOCADO_FAN_DISTANCE * along[0], pivot_y + AVOCADO_FAN_DISTANCE * along[1])
        # Her dilim bir oncekinin ustune biner.
        edge_height = AVOCADO_BASE_HEIGHT + AVOCADO_LAYER_STEP * index

        grid = []
        for i in range(rows):
            a = -1.0 + 2.0 * i / (rows - 1)
            taper = max(0.22, (1.0 - a * a) ** 0.4)        # yuvarlak, incelen uclar
            shift = AVOCADO_SLICE_BEND * (1.0 - a * a)       # hafif hilal kivrimi
            row = []
            for j in range(cols):
                w = -1.0 + 2.0 * j / (cols - 1)
                side = w * half_width * taper + shift
                dome = math.sqrt(max(0.0, 1.0 - w * w))
                row.append((center[0] + along[0] * a * half_length + across[0] * side,
                            center[1] + along[1] * a * half_length + across[1] * side,
                            edge_height + AVOCADO_SLICE_DOME * dome))
            grid.append(row)
        add_patch(bm, frame, grid, material_of=material_of)

    # Yumusak golgeleme: dilimler keskin kenarli degil, yuvarlak gorunur.
    return finish_object("Top_Avocado", bm, materials, collection, smooth_material_indices=(0, 1, 2))


def build_nori(collection, materials):
    bm = bmesh.new()
    outer_radius = RICE_RADIUS + NORI_HEIGHT
    inner_radius = RICE_RADIUS - EMBED
    rings = []
    for k in range(NORI_SEGMENTS):
        azimuth = 360.0 * k / NORI_SEGMENTS
        a = math.radians(azimuth)
        top = NORI_TOP_DEG + 1.5 * math.sin(5.0 * a)            # hafif dalgali, elle kesilmis kenar
        bottom = NORI_BOTTOM_DEG + 1.5 * math.sin(7.0 * a + 1.0)
        middle = 0.5 * (top + bottom)
        rings.append((
            bm.verts.new(direction(top, azimuth) * outer_radius),
            bm.verts.new(direction(middle, azimuth) * outer_radius),
            bm.verts.new(direction(bottom, azimuth) * outer_radius),
            bm.verts.new(direction(top, azimuth) * inner_radius),
            bm.verts.new(direction(bottom, azimuth) * inner_radius),
        ))

    for k in range(NORI_SEGMENTS):
        o_top, o_mid, o_bot, i_top, i_bot = rings[k]
        n_top, n_mid, n_bot, ni_top, ni_bot = rings[(k + 1) % NORI_SEGMENTS]
        bm.faces.new((o_top, n_top, n_mid, o_mid))      # dis yuz, ust yari
        bm.faces.new((o_mid, n_mid, n_bot, o_bot))      # dis yuz, alt yari
        bm.faces.new((i_top, ni_top, n_top, o_top))     # ust kenar
        bm.faces.new((o_bot, n_bot, ni_bot, i_bot))     # alt kenar
        bm.faces.new((i_bot, ni_bot, ni_top, i_top))    # ic yuz (pirincin icinde, gorunmez)

    return finish_object("Top_Nori", bm, materials, collection)


# ============================================================================ CALISTIR

def main():
    scene = bpy.context.scene

    # Blender'in acilis kupu modeli tamamen ortecegi icin kaldirilir (yalnizca degistirilmemis kup).
    cube = bpy.data.objects.get("Cube")
    if cube is not None and cube.type == 'MESH' and len(cube.data.vertices) == 8:
        bpy.data.objects.remove(cube, do_unlink=True)

    # Onceki calistirmadan kalan Dish objelerini temizle.
    for name in OBJECT_NAMES:
        old = bpy.data.objects.get(name)
        if old is not None:
            old_mesh = old.data
            bpy.data.objects.remove(old, do_unlink=True)
            if old_mesh is not None and old_mesh.users == 0:
                bpy.data.meshes.remove(old_mesh)

    dish = bpy.data.collections.get(COLLECTION_NAME)
    if dish is None:
        dish = bpy.data.collections.new(COLLECTION_NAME)
    if scene.collection.children.get(COLLECTION_NAME) is None:
        try:
            scene.collection.children.link(dish)
        except RuntimeError:
            pass    # koleksiyon zaten baska bir koleksiyonun icinde

    rice_materials = [make_material("Rice_Core", COLOR_RICE_CORE, 0.95)]
    for index, color in enumerate(COLOR_RICE_GRAINS):
        rice_materials.append(make_material("Rice_Grain_%d" % (index + 1), color, 0.85))
    for stale in ("Rice", "Rice_Grain", "Avocado_Skin"):        # onceki surumun kullanilmayan malzemeleri
        old_material = bpy.data.materials.get(stale)
        if old_material is not None and old_material.users == 0:
            bpy.data.materials.remove(old_material)
    shrimp_materials = [make_material("Shrimp", COLOR_SHRIMP, 0.45),
                        make_material("Shrimp_Stripe", COLOR_SHRIMP_STRIPE, 0.45),
                        make_material("Shrimp_Tail", COLOR_SHRIMP_TAIL, 0.5)]
    avocado_materials = [make_material("Avocado_Flesh", COLOR_AVOCADO_FLESH, 0.5),
                         make_material("Avocado_Core", COLOR_AVOCADO_CORE, 0.5),
                         make_material("Avocado_Edge", COLOR_AVOCADO_EDGE, 0.5)]
    nori_materials = [make_material("Nori", COLOR_NORI, 0.85)]

    objects = [
        build_rice(dish, rice_materials),
        build_shrimp(dish, shrimp_materials),
        build_avocado(dish, avocado_materials),
        build_nori(dish, nori_materials),
    ]

    print("")
    print("Shrimp Temari olusturuldu ('%s' koleksiyonu):" % COLLECTION_NAME)
    total = 0
    for obj in objects:
        tris = triangle_count(obj)
        total += tris
        reach = max_radius_of(obj)
        over = reach - COLLIDER_RADIUS
        note = "" if over <= 1e-6 else "   (carpisma kuresini %.1f cm asiyor)" % (over * 100.0)
        print("  %-12s %5d ucgen   en uzak nokta %.3f m   konum %s%s"
              % (obj.name, tris, reach, tuple(round(x, 3) for x in obj.location), note))
    print("  Toplam       %5d ucgen" % total)


main()
