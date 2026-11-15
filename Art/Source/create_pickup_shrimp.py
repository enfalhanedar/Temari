"""
Temari - Pickup_Shrimp: levelde toplanan, ziplayarak kacan karides (Blender Python script'i)

Calistirmak icin: Blender > Scripting > Text > Open > bu dosya > Run Script (Alt+P)
Renkleri gormek icin 3B gorunumde Z > Material Preview.

Bu, pirinc topunun ustundeki Top_Shrimp DEGILDIR; levelde kacan ayri bir modeldir.

Tasarim: yari stilize, agirlikli turuncu bir karides. Sivrilen dogal bir bas, ust uste binen
yumusak kabuk plakalari, kivrik govde, acik kuyruk yelpazesi, iki ince anten, uc cift sade bacak.

Yapi ("Pickup_Shrimp" koleksiyonu) - kemik yerine bolumlu hiyerarsi:
    Shrimp_Rig                      bos obje; origin'i zeminde, govdenin altinda
      Head                          bas + govdenin on kabugu, gozler, bacaklar
        Antenna_L, Antenna_R        antenler (origin'leri diplerinde; sallanabilir)
        Seg_1 > Seg_2 > Seg_3 > Seg_4 > Seg_5     karin plakalari (her biri bir oncekinin cocugu)
          Tail                      kuyruk yelpazesi (Seg_5'in cocugu)

Her plakanin origin'i ONDEKI plakayla birlestigi mentesededir (sirt tarafinda). Bir plakayi X ekseninde
dondurmek govdeyi o mentesededen buker; her plakanin onu bir oncekinin altina girdigi icin bukulunce
aralik acilmaz. Kivrilma = bes mentesenin ve kuyrugun birlikte donmesidir.

Renk: tek bir palet dokusu (ivory > seftali > turuncu > mercan) + govdeye yayilan hafif benek.
Tonlar koseler arasinda yumusak gecer; sert cizgi yoktur. Gozler ayri, parlak siyah malzemedir.

Kurallar:
    - Birim metre. Karides -Y yonune bakar (Unity'de +Z = ileri).
    - "rest" pozunda butun objelerin Rotation (0,0,0) ve Scale (1,1,1) degerindedir.
    - Collider, fizik, animasyon verisi yok.

Pozlari gormek icin asagidaki PREVIEW_POSE degerini degistirip tekrar calistirin.
FBX almadan once PREVIEW_POSE mutlaka "rest" olmalidir (butun donusler sifir).
"""

import math
import os

import bpy
import bmesh
from mathutils import Matrix, Vector, noise

# ============================================================================ AYARLAR

PREVIEW_POSE = "rest"       # "rest" (FBX icin), "relaxed", "curled", "takeoff" ya da "landing"

SCALE = 1.00                # butun modelin boyutu
REST_STEP_DEG = -21.0       # her mentesenin bir oncekine gore dogal egimi (eksi = karina dogru kivrik)

# Karin plakalari, bastan kuyruga: (boy, yari genislik, yari yukseklik) metre
SEGMENTS = (
    (0.088, 0.108, 0.110),
    (0.088, 0.106, 0.106),
    (0.084, 0.098, 0.097),
    (0.080, 0.085, 0.084),
    (0.094, 0.069, 0.067),
)

# Pozlar. joint/tail: her mentesenin dogal egimine EK donusu (derece, eksi = kivril).
# pitch: butun govdenin egimi (arti = burun asagi). lift: zeminden yukseklik (m). squash: dikey ezilme.
POSES = {
    "rest": {"joint": 0.0, "tail": 0.0, "pitch": 0.0, "lift": 0.0, "squash": 1.00},
    "relaxed": {"joint": 0.0, "tail": 0.0, "pitch": 15.0, "lift": 0.0, "squash": 1.00},
    "curled": {"joint": -8.0, "tail": -6.0, "pitch": 24.0, "lift": 0.0, "squash": 0.95},
    "takeoff": {"joint": 15.0, "tail": 24.0, "pitch": -22.0, "lift": 0.20, "squash": 1.05},
    "landing": {"joint": -4.0, "tail": -6.0, "pitch": 20.0, "lift": 0.0, "squash": 0.92},
}

# Palet: ton 0 = en acik (karin), ton 1 = en koyu (plaka kenarlari, uclar). (ton, (R, G, B))
PALETTE = (
    (0.00, (1.00, 0.93, 0.82)),     # kremsi ivory
    (0.22, (1.00, 0.81, 0.60)),     # acik seftali
    (0.45, (1.00, 0.64, 0.36)),     # seftali-turuncu
    (0.68, (0.98, 0.49, 0.20)),     # sicak karides turuncusu
    (0.86, (0.91, 0.36, 0.15)),     # mercan-turuncu
    (1.00, (0.78, 0.26, 0.12)),     # koyu mercan
)
TEXTURE_SIZE = 128          # palet dokusunun kenari (piksel)
TEXTURE_SPECKLE = 0.075     # kabuktaki benegin gucu (0 = duz renk)

TONE_BELLY = 0.06           # karin
TONE_SIDE = 0.46            # yanlar
TONE_BACK = 0.66            # sirt
TONE_RIM = 0.90             # plakalarin arka kenari (bolumler arasindaki koyu mercan)
TONE_DETAIL = 0.84          # antenler, bacak uclari, kuyruk uclari

COLOR_EYE = (0.015, 0.015, 0.02)

COLLECTION_NAME = "Pickup_Shrimp"
TEXTURE_NAME = "PickupShrimp_Palette"
BODY, EYE = 0, 1            # malzeme siralari
AROUND = 16                 # kesitlerin cevresindeki kose sayisi (yuvarlaklik)

# ============================================================================ YARDIMCILAR

S = SCALE


def rot_x(degrees):
    return Matrix.Rotation(math.radians(degrees), 3, 'X')


def rot_z(degrees):
    return Matrix.Rotation(math.radians(degrees), 3, 'Z')


def smoothstep(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


def sample(keys, t):
    """keys: (t, deger...) satirlari. Aradaki degerler yumusak gecisle bulunur."""
    if t <= keys[0][0]:
        return keys[0][1:]
    for a, b in zip(keys, keys[1:]):
        if t <= b[0]:
            k = smoothstep(a[0], b[0], t)
            return tuple(x + (y - x) * k for x, y in zip(a[1:], b[1:]))
    return keys[-1][1:]


def smooth_path(points, steps):
    """Kontrol noktalarindan gecen yumusak bir egri uretir (Catmull-Rom); koseli gorunumu giderir."""
    pts = [Vector(p) for p in points]
    result = []
    for i in range(len(pts) - 1):
        p0, p1, p2, p3 = pts[max(i - 1, 0)], pts[i], pts[i + 1], pts[min(i + 2, len(pts) - 1)]
        for k in range(steps):
            t = k / steps
            result.append(0.5 * ((2.0 * p1) + (p2 - p0) * t + (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3) * t * t
                                 + (3.0 * p1 - p0 - 3.0 * p2 + p3) * t * t * t))
    result.append(pts[-1])
    return result


class Builder:
    """bmesh + her kose icin palet tonu. Ton, UV'nin U ekseni olur; boylece renkler yumusak gecer."""

    def __init__(self):
        self.bm = bmesh.new()
        self.tone = {}
        self.grain = {}

    def vert(self, position, tone, grain=0.0):
        v = self.bm.verts.new(position)
        self.tone[v] = max(0.02, min(0.98, tone))
        self.grain[v] = grain
        return v

    def face(self, verts, material=BODY):
        f = self.bm.faces.new(verts)
        f.material_index = material
        return f

    def loft(self, stations, basis=None, origin=(0.0, 0.0, 0.0), around=AROUND, tone_of=None):
        """
        Kesitleri birlestirerek yumusak, kapali bir govde olusturur.
        stations: (y, merkez_z, yari_genislik, ust_yukseklik, alt_yukseklik) satirlari, onden arkaya.
        tone_of(i, s, c): i = kesit sirasi, s = -1 (karin) .. +1 (sirt), c = yana uzaklik (0..1).
        """
        basis = basis or Matrix.Identity(3)
        origin = Vector(origin)
        rings = []
        for i, (y, cz, half_width, top, bottom) in enumerate(stations):
            ring = []
            for k in range(around):
                phi = 2.0 * math.pi * k / around
                s, c = math.sin(phi), math.cos(phi)
                local = Vector((half_width * c, y, cz + (top if s > 0.0 else bottom) * s))
                tone = tone_of(i, s, abs(c)) if tone_of else TONE_SIDE
                # Benek koordinati cevrede kesintisizdir (dikis izi olmaz).
                ring.append(self.vert(origin + basis @ local, tone, grain=y * 5.0 + 0.5 * s + 0.3 * math.cos(2.0 * phi)))
            rings.append(ring)

        for a, b in zip(rings, rings[1:]):
            for k in range(around):
                n = (k + 1) % around
                self.face((a[k], b[k], b[n], a[n]))
        self.face(rings[0])
        self.face(rings[-1])

    def tube(self, points, radius, tone_start, tone_end, sides=6, taper=0.7, material=BODY):
        """Noktalari izleyen, ucuna dogru incelen ince boru (anten, bacak)."""
        points = [Vector(p) for p in points]
        rings = []
        last = len(points) - 1
        for i, p in enumerate(points):
            d = (points[min(i + 1, last)] - points[max(i - 1, 0)]).normalized()
            ref = Vector((1.0, 0.0, 0.0)) if abs(d.x) < 0.9 else Vector((0.0, 1.0, 0.0))
            u = d.cross(ref).normalized()
            w = d.cross(u).normalized()
            t = i / last
            r = radius * (1.0 - taper * t)
            tone = tone_start + (tone_end - tone_start) * t
            rings.append([self.vert(p + (u * math.cos(2.0 * math.pi * k / sides) + w * math.sin(2.0 * math.pi * k / sides)) * r,
                                    tone, grain=t * 3.0) for k in range(sides)])
        for a, b in zip(rings, rings[1:]):
            for k in range(sides):
                n = (k + 1) % sides
                self.face((a[k], b[k], b[n], a[n]), material)
        self.face(rings[0], material)
        self.face(rings[-1], material)

    def ball(self, center, radii, tone, material=BODY, rings=6, sides=10, basis=None):
        """Kucuk elipsoid (goz, yuzgec). Uzun ekseni yerel Y."""
        basis = basis or Matrix.Identity(3)
        center = Vector(center)

        def vert(u):
            return self.vert(center + basis @ Vector((u.x * radii[0], u.y * radii[1], u.z * radii[2])), tone, grain=u.y)

        front = vert(Vector((0.0, -1.0, 0.0)))
        loops = []
        for i in range(1, rings):
            t = math.pi * i / rings
            y, r = -math.cos(t), math.sin(t)
            loops.append([vert(Vector((r * math.cos(2.0 * math.pi * k / sides), y, r * math.sin(2.0 * math.pi * k / sides))))
                          for k in range(sides)])
        back = vert(Vector((0.0, 1.0, 0.0)))
        for k in range(sides):
            n = (k + 1) % sides
            self.face((front, loops[0][k], loops[0][n]), material)
            for a, b in zip(loops, loops[1:]):
                self.face((a[k], b[k], b[n], a[n]), material)
            self.face((back, loops[-1][n], loops[-1][k]), material)

    def finish(self, name, rest_rotation, materials, collection):
        """
        Objeye cevirir. Mesh once dogal egimine dondurulur (rest_rotation mesh'e islenir),
        boylece objenin kendi Rotation degeri sifir kalir.
        """
        bm = self.bm
        for v in bm.verts:
            v.co = rest_rotation @ v.co
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])

        uv = bm.loops.layers.uv.new("UVMap")
        for f in bm.faces:
            f.smooth = True
            for loop in f.loops:
                loop[uv].uv = (self.tone[loop.vert], self.grain[loop.vert])

        mesh = bpy.data.meshes.new(name)
        bm.to_mesh(mesh)
        bm.free()
        for material in materials:
            mesh.materials.append(material)
        obj = bpy.data.objects.new(name, mesh)
        collection.objects.link(obj)
        return obj


def shell_tone(s, c, along):
    """Kabugun rengi: karin ivory, yanlar seftali, sirt turuncu; arkaya dogru hafifce koyulasir."""
    if s < 0.0:
        base = TONE_BELLY + (TONE_SIDE - TONE_BELLY) * smoothstep(-0.95, 0.05, s)
    else:
        base = TONE_SIDE + (TONE_BACK - TONE_SIDE) * smoothstep(0.0, 0.85, s)
    return base + 0.07 * (along - 0.5) * smoothstep(-0.3, 0.4, s)


# ============================================================================ DOKU VE MALZEME

def palette_color(tone):
    return sample(tuple((t,) + tuple(color) for t, color in PALETTE), tone)


def script_folder():
    path = globals().get("__file__")
    if path and os.path.isdir(os.path.dirname(os.path.abspath(path))):
        return os.path.dirname(os.path.abspath(path))
    if bpy.data.filepath:
        return os.path.dirname(bpy.data.filepath)
    return None


def make_palette_image():
    """U ekseni: ivory'den koyu mercana ton. V ekseni: kabuga yayilan hafif, tekrarlanabilir benek."""
    size = TEXTURE_SIZE
    image = bpy.data.images.get(TEXTURE_NAME)
    if image is not None and (image.size[0] != size or image.size[1] != size):
        bpy.data.images.remove(image)
        image = None
    if image is None:
        image = bpy.data.images.new(TEXTURE_NAME, size, size, alpha=False)

    pixels = [1.0] * (size * size * 4)
    for row in range(size):
        angle = 2.0 * math.pi * row / size
        for column in range(size):
            u = column / (size - 1)
            r, g, b = palette_color(u)
            speckle = noise.noise(Vector((u * 9.0, math.cos(angle) * 2.2, math.sin(angle) * 2.2)))
            fine = noise.noise(Vector((u * 31.0, math.cos(angle) * 7.0 + 5.0, math.sin(angle) * 7.0)))
            k = 1.0 + TEXTURE_SPECKLE * (speckle + 0.5 * fine)
            i = (row * size + column) * 4
            pixels[i] = min(1.0, r * k)
            pixels[i + 1] = min(1.0, g * k * (1.0 - 0.25 * TEXTURE_SPECKLE * fine))
            pixels[i + 2] = min(1.0, b * k)
    image.pixels.foreach_set(pixels)

    folder = script_folder()
    if folder:
        image.filepath_raw = os.path.join(folder, TEXTURE_NAME + ".png")
        image.file_format = 'PNG'
        image.save()
    else:
        image.pack()
    return image


def principled_of(mat):
    if mat.node_tree is None:
        mat.use_nodes = True
    for node in mat.node_tree.nodes:
        if node.type == 'BSDF_PRINCIPLED':
            return node
    return None


def make_body_material(image):
    mat = bpy.data.materials.get("PickupShrimp_Body") or bpy.data.materials.new("PickupShrimp_Body")
    mat.diffuse_color = (0.98, 0.52, 0.24, 1.0)
    shader = principled_of(mat)
    if shader is not None:
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        texture = nodes.get("Palette") or nodes.new("ShaderNodeTexImage")
        texture.name = "Palette"
        texture.image = image
        texture.location = (shader.location.x - 320.0, shader.location.y)
        links.new(texture.outputs["Color"], shader.inputs["Base Color"])
        shader.inputs["Roughness"].default_value = 0.58      # saten; parlak plastik degil
        nodes.active = texture
    return mat


def make_eye_material():
    mat = bpy.data.materials.get("PickupShrimp_Eye") or bpy.data.materials.new("PickupShrimp_Eye")
    mat.diffuse_color = (COLOR_EYE[0], COLOR_EYE[1], COLOR_EYE[2], 1.0)
    shader = principled_of(mat)
    if shader is not None:
        shader.inputs["Base Color"].default_value = (COLOR_EYE[0], COLOR_EYE[1], COLOR_EYE[2], 1.0)
        shader.inputs["Roughness"].default_value = 0.12      # parlak
    return mat


# ============================================================================ PARCALAR

# Bas kabugunun profili, burun ucundan arkaya:
# (t, merkez_z, yari_genislik, ust_yukseklik, alt_yukseklik)
HEAD_PROFILE = (
    (0.00, 0.046, 0.004, 0.004, 0.004),
    (0.07, 0.044, 0.012, 0.012, 0.010),
    (0.18, 0.034, 0.028, 0.028, 0.024),
    (0.32, 0.020, 0.052, 0.052, 0.046),
    (0.50, 0.008, 0.078, 0.082, 0.070),
    (0.70, 0.000, 0.102, 0.108, 0.088),
    (0.88, 0.000, 0.110, 0.116, 0.092),
    (1.00, 0.000, 0.107, 0.113, 0.086),
)
HEAD_FRONT, HEAD_LENGTH = -0.250, 0.385


def build_head():
    b = Builder()
    count = 15
    stations = []
    for i in range(count):
        t = i / (count - 1)
        cz, half_width, top, bottom = sample(HEAD_PROFILE, t)
        stations.append(((HEAD_FRONT + HEAD_LENGTH * t) * S, cz * S, half_width * S, top * S, bottom * S))
    # Arka kenarin icinde kalan kapanis halkasi.
    last = stations[-1]
    stations.append((last[0] + 0.012 * S, last[1], last[2] * 0.72, last[3] * 0.72, last[4] * 0.72))

    def tone_of(i, s, c):
        t = min(1.0, i / (count - 1))
        tone = shell_tone(s, c, t)
        tone += 0.20 * smoothstep(0.25, 0.0, t)                 # burun ucu mercana doner
        tone += (TONE_RIM - tone) * smoothstep(0.90, 1.0, t) * smoothstep(-0.5, 0.2, s)   # arka kenar
        return tone

    b.loft(stations, tone_of=tone_of)

    for side in (1.0, -1.0):
        # Kucuk, parlak siyah gozler; kisa bir sapin ucunda.
        b.tube([(side * 0.040 * S, -0.150 * S, 0.040 * S), (side * 0.058 * S, -0.162 * S, 0.056 * S)],
               0.011 * S, TONE_SIDE, TONE_BACK, sides=6, taper=0.2)
        b.ball((side * 0.064 * S, -0.166 * S, 0.061 * S), (0.018 * S, 0.018 * S, 0.018 * S), 0.5, EYE,
               rings=6, sides=10)

        # Uc cift sade, ince bacak: disa-asagi iner, dizden one kivrilir.
        for k in range(3):
            y = (-0.075 + 0.070 * k) * S
            b.tube([(side * 0.050 * S, y, -0.070 * S),
                    (side * 0.078 * S, y - 0.012 * S, -0.125 * S),
                    (side * 0.086 * S, y - 0.036 * S, -0.180 * S),
                    (side * 0.078 * S, y - 0.064 * S, -0.222 * S)],
                   0.0105 * S, TONE_SIDE - 0.08, TONE_DETAIL, sides=6, taper=0.72)
    return b


def antenna_points(side):
    """Diplerinden (0,0,0) baslar: once ileri-yukari, sonra govdenin ustunden geriye yay cizer."""
    return [(0.0, 0.0, 0.0),
            (side * 0.012 * S, -0.050 * S, 0.030 * S),
            (side * 0.026 * S, -0.090 * S, 0.085 * S),
            (side * 0.042 * S, -0.100 * S, 0.150 * S),
            (side * 0.060 * S, -0.075 * S, 0.210 * S),
            (side * 0.078 * S, -0.020 * S, 0.250 * S),
            (side * 0.094 * S, 0.050 * S, 0.268 * S),
            (side * 0.108 * S, 0.130 * S, 0.262 * S),
            (side * 0.118 * S, 0.210 * S, 0.236 * S)]


def build_antenna(side):
    b = Builder()
    b.tube(smooth_path(antenna_points(side), 4), 0.0048 * S, TONE_BACK, TONE_DETAIL + 0.08, sides=6, taper=0.75)
    return b


def build_segment(index):
    """Mentese (origin) plakanin on-ust kosesindedir; plaka arkaya ve asagiya uzanir."""
    length, half_width, half_height = SEGMENTS[index]
    is_last = index == len(SEGMENTS) - 1
    end = 0.74 if is_last else 1.03         # son plaka kuyruga dogru daralir; digerlerinin kenari hafif acilir
    b = Builder()

    # (boy orani, kalinlik carpani): on kisim bir onceki plakanin altina girer.
    profile = ((-0.42, 0.86), (-0.20, 0.93), (0.05, 0.99), (0.35, 1.00), (0.65, 1.00 + (end - 1.0) * 0.5),
               (0.88, end), (1.00, end * 0.985))
    stations = []
    for t, k in profile:
        stations.append((t * length * S, -half_height * S, half_width * k * S, half_height * k * S,
                         half_height * 0.80 * k * S))
    last = stations[-1]
    stations.append((last[0] + 0.010 * S, last[1], last[2] * 0.70, last[3] * 0.70, last[4] * 0.70))

    def tone_of(i, s, c):
        t = profile[min(i, len(profile) - 1)][0]
        tone = shell_tone(s, c, max(0.0, t))
        rim = smoothstep(0.80, 1.0, t) * smoothstep(-0.6, 0.1, s)
        return tone + (TONE_RIM - tone) * rim

    b.loft(stations, tone_of=tone_of)

    # Karnin altinda bir cift kucuk yuzgec (ilk dort plakada).
    if not is_last:
        for side in (1.0, -1.0):
            b.ball((side * 0.50 * half_width * S, 0.50 * length * S, -1.86 * half_height * S),
                   (0.012 * S, 0.022 * S, 0.034 * S), TONE_SIDE + 0.06, rings=5, sides=8, basis=rot_x(-18.0))
    return b


def build_tail():
    """Kuyruk yelpazesi: ortada sivri bir plaka, iki yaninda ikiser yaprak. Origin son plakanin ucunda."""
    b = Builder()
    #       aci,  boy,   en,   kalinlik
    lobes = ((0.0, 0.118, 0.030, 0.016),
             (20.0, 0.162, 0.041, 0.011), (-20.0, 0.162, 0.041, 0.011),
             (46.0, 0.146, 0.039, 0.010), (-46.0, 0.146, 0.039, 0.010))
    for angle, length, width, thickness in lobes:
        basis = rot_z(angle) @ rot_x(-4.0 - 0.10 * abs(angle))      # yanlara dogru hafifce cukur
        stations = []
        for t, w in ((0.00, 0.30), (0.12, 0.52), (0.35, 0.86), (0.60, 1.00), (0.82, 0.84), (0.95, 0.50), (1.00, 0.16)):
            stations.append((t * length * S, 0.0, width * w * S, thickness * (0.5 + 0.5 * w) * S,
                             thickness * (0.5 + 0.5 * w) * S))

        def tone_of(i, s, c, n=len(stations)):
            t = i / (n - 1)
            return TONE_BACK - 0.08 + (TONE_DETAIL + 0.06 - TONE_BACK) * smoothstep(0.25, 1.0, t) - 0.10 * (1.0 - c) * (s < 0.0)

        b.loft(stations, basis=basis, around=10, tone_of=tone_of)
    return b


# ============================================================================ POZ

def rig_objects():
    names = ["Head"] + ["Seg_%d" % (i + 1) for i in range(len(SEGMENTS))] + ["Tail"]
    return [bpy.data.objects[n] for n in names]


def apply_pose(name):
    """Menteseleri verilen poza getirir ve karidesi zemine oturtur. Yalnizca onizleme icindir."""
    pose = POSES[name]
    head = bpy.data.objects["Head"]
    parts = rig_objects()

    head.rotation_euler = (math.radians(pose["pitch"]), 0.0, 0.0)
    squash = pose["squash"]
    side = 1.0 / math.sqrt(squash)
    head.scale = (side, side, squash)
    for obj in parts[1:-1]:
        obj.rotation_euler = (math.radians(pose["joint"]), 0.0, 0.0)
    parts[-1].rotation_euler = (math.radians(pose["tail"]), 0.0, 0.0)

    # En alcak nokta zemine degsin, sonra ziplama yuksekligi eklensin.
    head.location.z = 0.0
    bpy.context.view_layer.update()
    lowest = min((obj.matrix_world @ v.co).z for obj in parts for v in obj.data.vertices)
    head.location.z = -lowest + pose["lift"] * S
    bpy.context.view_layer.update()
    return head.location.z


# ============================================================================ CALISTIR

def main():
    scene = bpy.context.scene

    cube = bpy.data.objects.get("Cube")
    if cube is not None and cube.type == 'MESH' and len(cube.data.vertices) == 8:
        bpy.data.objects.remove(cube, do_unlink=True)

    collection = bpy.data.collections.get(COLLECTION_NAME)
    if collection is None:
        collection = bpy.data.collections.new(COLLECTION_NAME)
    if scene.collection.children.get(COLLECTION_NAME) is None:
        try:
            scene.collection.children.link(collection)
        except RuntimeError:
            pass

    # Onceki calistirmadan kalanlari temizle.
    for old in list(collection.objects):
        old_mesh = old.data
        bpy.data.objects.remove(old, do_unlink=True)
        if old_mesh is not None and old_mesh.users == 0:
            bpy.data.meshes.remove(old_mesh)
    for stale in ("PickupShrimp_Shell", "PickupShrimp_White", "PickupShrimp_Red"):
        old_material = bpy.data.materials.get(stale)
        if old_material is not None and old_material.users == 0:
            bpy.data.materials.remove(old_material)

    materials = [make_body_material(make_palette_image()), make_eye_material()]

    rig = bpy.data.objects.new("Shrimp_Rig", None)
    rig.empty_display_size = 0.1
    collection.objects.link(rig)

    identity = Matrix.Identity(3)
    head = build_head().finish("Head", identity, materials, collection)
    head.parent = rig

    for side, name in ((1.0, "Antenna_L"), (-1.0, "Antenna_R")):
        antenna = build_antenna(side).finish(name, identity, materials, collection)
        antenna.parent = head
        antenna.location = (side * 0.020 * S, -0.205 * S, 0.052 * S)

    # Zincir: her plaka bir oncekinin cocugu. Dogal egim mesh'e islenir, obje donusu sifir kalir.
    parent, parent_rest = head, identity
    offset = Vector((0.0, (HEAD_FRONT + HEAD_LENGTH - 0.030) * S, (SEGMENTS[0][2] - 0.004) * S))
    for index, (length, half_width, half_height) in enumerate(SEGMENTS):
        rest = rot_x(REST_STEP_DEG * (index + 1))
        obj = build_segment(index).finish("Seg_%d" % (index + 1), rest, materials, collection)
        obj.parent = parent
        obj.location = parent_rest @ offset
        # Bir sonraki mentese: bu plakanin arka-ust kenarinin hemen altinda.
        offset = Vector((0.0, 0.90 * length * S, -0.012 * S))
        parent, parent_rest = obj, rest

    last_length, _, last_height = SEGMENTS[-1]
    tail = build_tail().finish("Tail", rot_x(REST_STEP_DEG * (len(SEGMENTS) + 1)), materials, collection)
    tail.parent = parent
    tail.location = parent_rest @ Vector((0.0, 0.92 * last_length * S, -0.95 * last_height * S))

    height = apply_pose(PREVIEW_POSE)

    # Solid gorunum varsayilan olarak malzemenin tek duz rengini gosterir.
    # Acik 3B gorunumleri "Texture" rengine al ki palet dokusu (tonlar) hemen gorunsun.
    for window in bpy.context.window_manager.windows:
        for area in window.screen.areas:
            if area.type != 'VIEW_3D':
                continue
            for space in area.spaces:
                if space.type == 'VIEW_3D':
                    space.shading.color_type = 'TEXTURE'

    everything = [o for o in collection.objects if o.type == 'MESH']
    points = [obj.matrix_world @ v.co for obj in everything for v in obj.data.vertices]
    size = [max(p[i] for p in points) - min(p[i] for p in points) for i in range(3)]
    triangles = sum(len(p.vertices) - 2 for obj in everything for p in obj.data.polygons)
    print("")
    print("Pickup_Shrimp olusturuldu ('%s' koleksiyonu), poz: %s" % (COLLECTION_NAME, PREVIEW_POSE))
    print("  Zincir   : %s" % " > ".join(obj.name for obj in rig_objects()))
    print("  Boyut    : en %.2f m, boy %.2f m, yukseklik %.2f m" % (size[0], size[1], size[2]))
    print("  Ucgen    : %d" % triangles)
    print("  Head yuksekligi (zeminden): %.3f m" % height)
    if PREVIEW_POSE != "rest":
        print("  UYARI: FBX almadan once PREVIEW_POSE = \"rest\" yapip tekrar calistirin.")


main()
