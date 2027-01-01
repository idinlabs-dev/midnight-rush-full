"""Arena Raja #11 (Senja Braga) dan #12 (Sumbu Nusantara) versi HD.

- Atlas 2048 berisi FOTO (tools/livery/hd_*.jpg + material ambientCG CC0).
- Objek dibangun ulang sebagai bentuk 3D (pilar, lis, kanopi, kubah halus, pohon berbatang,
  gedung berlantai timbul) — bukan lagi kotak polos / satu bidang bergambar.
- Nama prefab dan radius (jari) SAMA dengan versi lama, sehingga rute & posisi objek tidak berubah.

Dipanggil otomatis oleh buat_arena_raja.py untuk rank 11 dan 12.
"""
import math, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter
import buat_arena_raja as G
import foto_tekstur as F
from buat_arena_raja import Mesh, teks

AT = 2048
GLOW_PX = 1152          # = 576/1024: batasNyala 0.4375 di MRArenaRajaDaftar tetap berlaku
PI2 = math.pi * 2


# ====================================================================== atlas HD
class Atlas:
    def __init__(self):
        self.img = Image.new("RGBA", (AT, AT), (96, 92, 88, 255))
        self.uv = {}
        self.terpakai = []

    def pasang(self, nama, x, y, im):
        im = im.convert("RGBA")
        w, h = im.size
        assert x + w <= AT and y + h <= AT, "di luar atlas: " + nama
        for n, (a, b, c, d) in self.terpakai:
            assert x >= c or x + w <= a or y >= d or y + h <= b, "atlas tumpang tindih: %s / %s" % (nama, n)
        if im.getchannel("A").getextrema()[0] < 250:
            im = F.rapikan_alfa(im)
        self.img.paste(im, (x, y))
        self.terpakai.append((nama, (x, y, x + w, y + h)))
        p = 4.0
        self.uv[nama] = ((x + p) / AT, 1 - (y + h - p) / AT, (x + w - p) / AT, 1 - (y + p) / AT)


def gambar_hd(nama):
    return Image.open(os.path.join(F.LIVERY, "hd_%s.jpg" % nama)).convert("RGB")


def kuadran(nama, q, p=6):
    im = gambar_hd(nama)
    w, h = im.width // 2, im.height // 2
    return im.crop(((q % 2) * w + p, (q // 2) * h + p, (q % 2 + 1) * w - p, (q // 2 + 1) * h - p))


def cutout(nama, q, w, h):
    """Objek foto berlatar magenta -> RGBA seukuran w x h."""
    a = np.array(kuadran(nama, q, 2)).astype(np.float32)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    magenta = np.minimum(r, b) - g
    alfa = np.clip((100 - magenta) / 60, 0, 1)
    lebih = np.clip(magenta, 0, None) * (magenta > 10)
    a[..., 0] = r - lebih * 0.85
    a[..., 2] = b - lebih * 0.85
    im = Image.fromarray(np.dstack([np.clip(a, 0, 255), alfa * 255]).astype(np.uint8), "RGBA")
    im = im.crop(im.getchannel("A").point(lambda v: 255 if v > 128 else 0).getbbox())
    hasil = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    hasil.paste(im.resize((w - 8, h - 8), Image.LANCZOS), (4, 4))
    return hasil


def bahan(nama, w, h, warna=None, ubin_px=None, kontras=1.1, relief=0.9):
    """Material foto (ambientCG) dengan bayangan normal map dipanggang."""
    px = ubin_px or max(w, h)
    t = F.relief(nama, w, h, px, relief)
    return F.warnai(t, warna, kontras) if warna else t


def cermin2(im, w, h):
    """Foto + pantulannya berdampingan -> dinding lebar tanpa meregang."""
    s = im.resize((w // 2, h), Image.LANCZOS)
    hasil = Image.new("RGB", (w, h))
    hasil.paste(s, (0, 0))
    hasil.paste(s.transpose(Image.FLIP_LEFT_RIGHT), (w - w // 2, 0))
    return hasil


def papan(w, h, latar, isi, warna, aksen, seed=1):
    im = bahan("PaintedMetal004", w, h, latar, max(w, h), 0.35, 0.4).convert("RGB")
    d = ImageDraw.Draw(im)
    d.rectangle([5, 5, w - 6, h - 6], outline=aksen, width=max(3, h // 22))
    n = len(isi)
    for i, s in enumerate(isi):
        box = (12, 10 + i * (h - 20) / n, w - 12, 10 + (i + 1) * (h - 20) / n)
        teks(d, (box[0] + 2, box[1] + 3, box[2] + 2, box[3] + 3), s, (16, 12, 10), int((h - 20) / n * 0.76))
        teks(d, box, s, warna, int((h - 20) / n * 0.76))
    return F.lapuk(im, 0.35, seed)


# ====================================================================== bentuk 3D
def muka(m, nama, pts, normals, uv01, cut=0):
    """Segitiga/quad dengan normal per titik (permukaan halus). uv01 = UV 0..1 di dalam bagian atlas."""
    u0, v0, u1, v1 = m.A.uv[nama]
    v, t = m.sub[cut]
    b = len(v)
    for p, n, (a, c) in zip(pts, normals, uv01):
        v.append((*p, *n, u0 + (u1 - u0) * a, v0 + (v1 - v0) * c))
    t.extend((b, b + 1, b + 2) if len(pts) == 3 else (b, b + 1, b + 2, b, b + 2, b + 3))


def bubut(m, nama, cx, y0, cz, profil, seg, ulang=1):
    """Benda putar halus (kubah, bola, tiang, ban). profil = [(radius, tinggi), ...]."""
    panjang = [0.0]
    for (r0, h0), (r1, h1) in zip(profil, profil[1:]):
        panjang.append(panjang[-1] + math.hypot(r1 - r0, h1 - h0))
    for k in range(len(profil) - 1):
        (r0, h0), (r1, h1) = profil[k], profil[k + 1]
        L = math.hypot(r1 - r0, h1 - h0) or 1.0
        nr, ny = (h1 - h0) / L, -(r1 - r0) / L
        va, vb = panjang[k] / panjang[-1], panjang[k + 1] / panjang[-1]
        for i in range(seg):
            a, b = PI2 * i / seg, PI2 * (i + 1) / seg
            ua = (i % (seg // ulang)) / (seg // ulang)
            ub = ua + 1.0 / (seg // ulang)
            P = lambda g, r, h: (cx + math.cos(g) * r, y0 + h, cz + math.sin(g) * r)
            N = lambda g: (math.cos(g) * nr, ny, math.sin(g) * nr)
            muka(m, nama, [P(a, r0, h0), P(a, r1, h1), P(b, r1, h1), P(b, r0, h0)],
                 [N(a), N(a), N(b), N(b)], [(ua, va), (ua, vb), (ub, vb), (ub, va)])


def balok(m, nama, cx, y0, cz, w, h, d, tutup=True, bawah=False, belakang=True):
    m.sisi(nama, (cx, y0 + h / 2, cz - d / 2), w, h, (0, 0, -1))
    if belakang:
        m.sisi(nama, (cx, y0 + h / 2, cz + d / 2), w, h, (0, 0, 1))
    m.sisi(nama, (cx - w / 2, y0 + h / 2, cz), d, h, (-1, 0, 0))
    m.sisi(nama, (cx + w / 2, y0 + h / 2, cz), d, h, (1, 0, 0))
    if tutup:
        m.datar(nama, cx, y0 + h, cz, w, d)
    if bawah:
        m.datar(nama, cx, y0, cz, w, d)


def kartu(m, nama, cx, cy, cz, w, h, sudut, miring=0.0):
    """Bidang daun (alpha) berorientasi bebas."""
    a = math.radians(sudut)
    rx, rz = math.cos(a), math.sin(a)
    t = math.radians(miring)
    ux, uy, uz = -rz * math.sin(t), math.cos(t), rx * math.sin(t)
    P = lambda s, q: (cx + rx * w / 2 * s + ux * h / 2 * q, cy + uy * h / 2 * q, cz + rz * w / 2 * s + uz * h / 2 * q)
    n = (-rz * math.cos(t), math.sin(t), rx * math.cos(t))
    muka(m, nama, [P(-1, -1), P(-1, 1), P(1, 1), P(1, -1)], [n] * 4, [(0, 0), (0, 1), (1, 1), (1, 0)], cut=1)


def pohon3d(m, batang, daun, tinggi, lebar, rumpun, seed, r_batang=0.18):
    """Batang bulat meruncing + dahan + rumpun daun foto dari segala arah."""
    rng = random.Random(seed)
    tb = tinggi * 0.62
    bubut(m, batang, 0, 0, 0, [(r_batang * 1.7, 0), (r_batang, 0.5), (r_batang * 0.75, tb * 0.7), (r_batang * 0.35, tb)], 7)
    ukuran = lebar * 0.62
    titik = [(0, tinggi - ukuran * 0.45, 0)]
    for i in range(rumpun - 1):
        g = PI2 * i / (rumpun - 1) + rng.uniform(-.3, .3)
        r = lebar * rng.uniform(0.2, 0.34)
        titik.append((math.cos(g) * r, tinggi - ukuran * rng.uniform(0.55, 0.95), math.sin(g) * r))
    for i, (x, y, z) in enumerate(titik):
        if i and i % 2:      # dahan menuju rumpun
            muka(m, batang, [(-0.06, tb * 0.7, 0), (x - 0.03, y, z), (x + 0.03, y, z), (0.06, tb * 0.7, 0)],
                 [(0, 0, -1)] * 4, [(0, 0), (0, 1), (1, 1), (1, 0)])
        s = ukuran * rng.uniform(0.85, 1.1)
        g = rng.uniform(0, 180)
        kartu(m, daun, x, y, z, s, s * 0.9, g)
        kartu(m, daun, x, y, z, s, s * 0.9, g + 90, rng.uniform(-18, 18))


# ====================================================================== #11 BRAGA
def atlas_drift():
    A = Atlas()
    cat = ("krem", "putih", "salem", "hijau")
    for i, (n, q) in enumerate(zip(cat, (0, 1, 2, 3))):        # lantai atas: foto fasad kolonial
        A.pasang("atas_" + n, (i % 2) * 768, (i // 2) * 336, cermin2(kuadran("braga_atas", q), 768, 336))
    lm = gambar_hd("braga_landmark")
    h = lm.height // 2
    A.pasang("merdeka", 0, 672, lm.crop((0, 4, lm.width, h - 4)).resize((1024, 288), Image.LANCZOS))
    A.pasang("masjid_muka", 1024, 672, lm.crop((0, h + 4, lm.width, int(h * 1.86))).resize((1024, 288), Image.LANCZOS))

    # material foto: petak 128 px
    polos = [("plester_krem", "PaintedPlaster017", (214, 190, 150)), ("plester_putih", "PaintedPlaster017", (224, 220, 208)),
             ("plester_salem", "PaintedPlaster017", (196, 128, 102)), ("plester_hijau", "PaintedPlaster017", (136, 156, 126)),
             ("batu", "Rock030", (142, 136, 126)), ("batu_tua", "Concrete034", (96, 92, 88)),
             ("kayu", "Wood049", (108, 70, 44)), ("besi", "Metal032", (40, 46, 46)),
             ("hitam", "Metal032", (26, 26, 28)), ("ban", "Asphalt031", (34, 33, 34)),
             ("batang", "Bark012", (118, 100, 80)), ("emas", "Metal032", (206, 164, 74))]
    for i, (n, mat, warna) in enumerate(polos):
        A.pasang(n, 1536 + (i % 4) * 128, (i // 4) * 128, bahan(mat, 128, 128, warna))
    for i, (n, warna) in enumerate((("kanopi_merah", (150, 38, 34)), ("kanopi_tosca", (28, 90, 92)),
                                     ("kanopi_coklat", (100, 66, 42)), ("kanopi_navy", (38, 44, 90)))):
        k = np.array(bahan("Fabric061", 128, 128, warna)).astype(np.float32)
        k *= (1.0 + 0.24 * (((np.arange(128) // 21) % 2) * 2 - 1))[None, :, None]     # garis kain tenda
        A.pasang(n, 1536 + i * 128, 384, Image.fromarray(np.clip(k, 0, 255).astype(np.uint8)))
    A.pasang("genteng", 1536, 512, F.lapuk(bahan("RoofingTiles006", 256, 160, (150, 76, 50), 200), 0.5, 3))
    A.pasang("rumput", 1792, 512, bahan("Grass001", 256, 160, (92, 128, 54), 256))

    # potongan foto
    A.pasang("daun", 0, 960, cutout("braga_objek", 0, 192, 192))
    A.pasang("lukisan", 192, 960, cutout("braga_objek", 1, 320, 192))
    A.pasang("semak", 512, 960, cutout("braga_objek", 3, 160, 192))
    ch = bahan("PaintedMetal004", 256, 128, (234, 100, 24), 256, 0.3, 0.4).convert("RGB")
    d = ImageDraw.Draw(ch)
    for i in range(3):
        x = 30 + i * 72
        d.polygon([(x, 14), (x + 40, 14), (x + 78, 64), (x + 40, 114), (x, 114), (x + 38, 64)], fill=(22, 20, 26))
    A.pasang("chevron", 672, 960, F.lapuk(ch, 0.4, 5))
    u0, v0, u1, v1 = A.uv["chevron"]
    A.uv["chevron_kiri"] = (u1, v0, u0, v1)
    # pagar besi balkon (alpha)
    pg = Image.new("RGBA", (512, 96), (0, 0, 0, 0))
    d = ImageDraw.Draw(pg)
    hitam = (34, 36, 36, 255)
    d.rectangle([0, 0, 511, 9], fill=hitam)
    d.rectangle([0, 84, 511, 95], fill=hitam)
    for x in range(6, 512, 25):
        d.line([x, 0, x, 95], fill=hitam, width=5)
        d.ellipse([x + 3, 30, x + 22, 62], outline=hitam, width=3)
    A.pasang("pagar_besi", 928, 960, pg)
    kr = bahan("PaintedMetal004", 128, 192, (232, 96, 22), 192, 0.4, 0.4).convert("RGB")
    d = ImageDraw.Draw(kr)
    d.rectangle([0, 58, 127, 96], fill=(232, 232, 226))
    A.pasang("oranye", 1440, 960, F.lapuk(kr, 0.5, 9))
    A.pasang("bendera", 1568, 960, F.lapuk(papan(192, 128, (236, 234, 228), [" "], (0, 0, 0), (236, 234, 228)), 0.2, 1))
    bd = Image.new("RGB", (192, 128), (236, 234, 228))
    ImageDraw.Draw(bd).rectangle([0, 0, 192, 64], fill=(192, 30, 34))
    A.img.paste(bd.convert("RGBA"), (1568, 960))
    A.pasang("ubin_kubah", 1760, 960, bahan("Tiles107", 192, 192, (54, 128, 100), 192, 0.8, 1.2))

    # ---------------- di bawah GLOW_PX: menyala sendiri (etalase, lampu, papan)
    toko = (("toko_roti", 0, "ROTI SUMBER HANGAT", (255, 226, 150)), ("toko_galeri", 1, "GALERI LUKIS SENJA", (255, 240, 214)),
            ("toko_kopi", 2, "KEDAI KOPI RIAN", (255, 190, 100)), ("toko_kafe", 3, "KAFE 1920", (240, 222, 180)))
    for i, (n, q, label, warna) in enumerate(toko):
        im = kuadran("braga_toko", q)
        atas = int(im.height * 0.2)
        baru = cermin2(im.crop((0, atas, im.width, im.height)), 768, 250)
        utuh = Image.new("RGB", (768, 312), (30, 24, 22))
        utuh.paste(cermin2(im.crop((0, 0, im.width, atas)), 768, 62), (0, 0))
        utuh.paste(ImageEnhance.Brightness(baru).enhance(1.05), (0, 62))
        d = ImageDraw.Draw(utuh)
        d.rectangle([150, 8, 618, 56], fill=(34, 24, 20), outline=(176, 138, 72), width=3)
        teks(d, (150, 8, 618, 56), label, warna, 32)
        A.pasang(n, (i % 2) * 768, GLOW_PX + (i // 2) * 312, utuh)
    A.pasang("gapura", 1536, 1152, papan(512, 112, (46, 30, 38), ["JALAN BRAGA", "BANDUNG • ZONA DRIFT SENJA"], (255, 212, 130), (214, 140, 60), 2))
    A.pasang("alun", 1536, 1264, papan(512, 112, (26, 84, 62), ["ALUN-ALUN BANDUNG"], (244, 244, 236), (206, 170, 76), 3))
    A.pasang("drift", 1536, 1376, papan(256, 96, (28, 24, 34), ["DRIFT ZONE", "RIAN #11"], (255, 152, 60), (190, 100, 220), 4))
    for x, n, warna in ((1792, "lentera", (255, 206, 120)), (1920, "jendela", (236, 168, 90))):
        g = np.zeros((96, 128, 3), np.float32) + warna
        yy, xx = np.mgrid[0:96, 0:128]
        g *= (1.12 - 0.5 * np.clip(np.hypot((xx - 64) / 90, (yy - 48) / 70), 0, 1))[..., None]
        im = Image.fromarray(np.clip(g, 0, 255).astype(np.uint8))
        d = ImageDraw.Draw(im)
        for k in (0, 62, 123):
            d.rectangle([k, 0, k + 4, 95], fill=(40, 30, 24))
        d.rectangle([0, 0, 127, 4], fill=(40, 30, 24))
        A.pasang(n, x, 1376, im)
    gt = Image.new("RGBA", (1024, 128), (0, 0, 0, 0))
    d = ImageDraw.Draw(gt)
    d.arc([-80, -120, 1104, 60], 20, 160, fill=(40, 30, 28, 255), width=4)
    for x in range(48, 1000, 60):
        y = 26 + 30 * math.sin(math.pi * x / 1024)
        d.rectangle([x - 5, y, x + 5, y + 10], fill=(60, 44, 30, 255))
        d.ellipse([x - 11, y + 8, x + 11, y + 34], fill=(255, 198, 104, 255))
        d.ellipse([x - 6, y + 12, x + 4, y + 26], fill=(255, 244, 206, 255))
    A.pasang("gantung", 0, 1792, gt)
    return A


def prefab_drift(A):
    P = {}

    def baru(nama, jari):
        P[nama] = (Mesh(A, 3), Mesh(A), jari)
        return P[nama][0], P[nama][1]

    ruko = (("braga_roti", "krem", "toko_roti", "kanopi_merah", True), ("braga_galeri", "putih", "toko_galeri", "kanopi_tosca", False),
            ("braga_kopi", "salem", "toko_kopi", "kanopi_coklat", True), ("braga_kafe", "hijau", "toko_kafe", "kanopi_navy", False))
    for nama, cat, toko, tenda, balkon in ruko:
        a, b = baru(nama, 4.8)
        atas, pl = "atas_" + cat, "plester_" + cat
        for m in (a, b):
            m.sisi(toko, (0, 1.7, -3), 8.4, 3.4, (0, 0, -1))
            m.sisi(atas, (0, 5.2, -3), 8.4, 3.6, (0, 0, -1))
            for s in (-1, 1):
                m.sisi(atas, (s * 4.2, 3.5, 0), 6, 7.0, (s, 0, 0))
            m.sisi(atas, (0, 3.5, 3), 8.4, 7.0, (0, 0, 1))
            m.pelana("genteng", pl, 8.4, 5.4, 7.0, 1.5, 0.05, segitiga=m is a)
            balok(m, pl, 0, 3.32, -3.18, 8.5, 0.28, 0.4, bawah=True, belakang=False)      # lis antar lantai
        balok(a, pl, 0, 6.86, -3.2, 8.6, 0.16, 0.5, bawah=True, belakang=False)           # lis atap bertingkat
        balok(a, pl, 0, 7.02, -3.08, 8.5, 0.34, 0.26, belakang=False)
        balok(a, pl, 0, 7.36, -2.98, 3.4, 0.55, 0.24)                                     # pedimen art deco
        balok(a, pl, 0, 7.91, -2.98, 1.6, 0.3, 0.24)
        for x in (-4.06, 0.0, 4.06):                                                      # pilaster timbul
            lebar = 0.28 if x else 0.16
            balok(a, pl, x, 3.6, -3.07, lebar, 3.26, 0.16, tutup=False, belakang=False)
            if x:
                balok(a, "batu", x, 0, -3.1, 0.34, 0.6, 0.24, belakang=False)
                balok(a, pl, x, 0.6, -3.07, 0.26, 2.72, 0.16, tutup=False, belakang=False)
        tepi = [(-3.0, 3.08), (-3.5, 2.98), (-3.9, 2.78), (-4.15, 2.5)]                   # kanopi kain melengkung
        for (z0, y0), (z1, y1) in zip(tepi, tepi[1:]):
            a.poly(tenda, [(-3.85, y1, z1), (-3.85, y0, z0), (3.85, y0, z0), (3.85, y1, z1)], (0, 0.86, -0.5))
        a.sisi(tenda, (0, 2.38, -4.15), 7.7, 0.24, (0, 0, -1))
        for x in (-3.85, 3.85):
            a.poly(tenda, [(x, 2.5, -3.0), (x, 3.08, -3.0), (x, 2.5, -4.15)], (1 if x > 0 else -1, 0, 0))
        b.poly(tenda, [(-3.85, 2.5, -4.1), (-3.85, 3.05, -3.0), (3.85, 3.05, -3.0), (3.85, 2.5, -4.1)], (0, 0.86, -0.5))
        if balkon:
            balok(a, "batu", 0, 3.6, -3.45, 6.4, 0.1, 0.8, bawah=True, belakang=False)
            a.sisi("pagar_besi", (0, 4.15, -3.82), 6.4, 0.9, (0, 0, -1), cut=1)
            for x in (-3.18, 3.18):
                a.sisi("pagar_besi", (x, 4.15, -3.45), 0.74, 0.9, (1 if x > 0 else -1, 0, 0), cut=1)
            for x in (-2.6, 2.6):
                kartu(a, "semak", x, 4.12, -3.55, 0.75, 0.9, 10)
        else:
            for x in (-2.75, -1.35, 1.35, 2.75):                                          # ambang jendela
                balok(a, "batu", x, 4.05, -3.09, 1.0, 0.1, 0.2, bawah=True, belakang=False)

    a, b = baru("lampu_braga", 0.4)                      # lampu besi tuang dua lentera
    bubut(a, "besi", 0, 0, 0, [(0.24, 0), (0.24, 0.14), (0.16, 0.22), (0.13, 0.75), (0.17, 0.82), (0.08, 0.95),
                               (0.06, 3.75), (0.11, 3.82), (0.05, 3.92), (0.03, 4.35), (0.08, 4.42), (0.0, 4.55)], 10)
    for s in (-1, 1):
        for (x0, y0), (x1, y1) in zip([(0, 3.5), (0.25, 3.86), (0.52, 3.94)], [(0.25, 3.86), (0.52, 3.94), (0.66, 3.75)]):
            balok(a, "besi", s * (x0 + x1) / 2, (y0 + y1) / 2 - 0.03, 0, abs(x1 - x0) + 0.05, 0.07 + abs(y1 - y0) * 0.5, 0.05)
        bubut(a, "lentera", s * 0.66, 3.24, 0, [(0.11, 0), (0.2, 0.4)], 6)
        bubut(a, "besi", s * 0.66, 3.18, 0, [(0.0, 0), (0.12, 0.06)], 6)
        bubut(a, "besi", s * 0.66, 3.64, 0, [(0.24, 0), (0.14, 0.09), (0.03, 0.17)], 6)
        bubut(b, "lentera", s * 0.66, 3.24, 0, [(0.12, 0), (0.22, 0.46)], 4)
    bubut(b, "besi", 0, 0, 0, [(0.13, 0), (0.06, 4.3)], 4)

    a, b = baru("bola", 0.35)                            # bola batu pembatas: bola 3D sungguhan
    profil = lambda n: [(0.16, 0.0), (0.12, 0.1)] + [(0.34 * math.sin(t), 0.43 - 0.34 * math.cos(t))
                                                     for t in np.linspace(0.38, math.pi, n)]
    bubut(a, "batu", 0, 0, 0, profil(8), 12)
    bubut(b, "batu", 0, 0, 0, profil(4), 6)

    a, b = baru("lukisan", 1.4)
    for m in (a, b):
        m.sisi("lukisan", (0, 0.95, 0), 2.8, 1.9, (0, 0, -1), cut=1)
    for x in (-1.15, 1.15):
        balok(a, "kayu", x, 0, 0.12, 0.08, 1.7, 0.08)
    balok(a, "kayu", 0, 0.5, 0.06, 2.6, 0.08, 0.08)

    a, b = baru("pohon", 1.4)
    pohon3d(a, "batang", "daun", 5.4, 3.8, 9, 111, 0.16)
    pohon3d(b, "batang", "daun", 5.4, 3.8, 3, 112, 0.16)
    bubut(a, "batu_tua", 0, 0, 0, [(0.62, 0), (0.62, 0.3), (0.5, 0.34), (0.0, 0.34)], 10)
    kartu(a, "semak", 0, 0.55, 0, 1.0, 0.6, 20)
    kartu(a, "semak", 0, 0.55, 0, 1.0, 0.6, 110)

    a, b = baru("gantung", 0.0)
    for m in (a, b):
        m.sisi("gantung", (0, 6.5, 0), 17.0, 1.9, (0, 0, -1), cut=1)

    a, b = baru("gedung_merdeka", 17.0)
    for m in (a, b):
        m.sisi("merdeka", (0, 4, -5), 32, 8, (0, 0, -1))
        m.sisi("merdeka", (0, 4, 5), 32, 8, (0, 0, 1))
        for x in (-16, 16):
            m.sisi("plester_putih", (x, 4, 0), 10, 8, (1 if x > 0 else -1, 0, 0))
        m.datar("batu_tua", 0, 8, 0, 32, 10)
    for y in (3.75, 7.75):
        balok(a, "plester_putih", 0, y, -5.3, 32.6, 0.28, 0.7, bawah=True, belakang=False)
    balok(a, "batu", 0, 0, -5.35, 32.4, 0.4, 0.7, belakang=False)
    for x in (-5.2, -3.1, -1.0, 1.0, 3.1, 5.2):
        bubut(a, "plester_putih", x, 0.4, -5.55, [(0.26, 0), (0.2, 0.15), (0.17, 3.15), (0.28, 3.35)], 10)
    balok(a, "plester_putih", 0, 8.03, -4.6, 12, 0.8, 0.8)
    for m, seg in ((a, 18), (b, 8)):
        bubut(m, "plester_putih", -15.4, 0, -4.6, [(2.5, 0), (2.5, 8.6), (2.85, 8.7), (2.85, 9.1), (2.3, 9.2), (2.3, 9.9),
                                                    (1.7, 10.6), (0.8, 11.1), (0.0, 11.3)], seg)
    for x in range(-6, 15, 5):
        bubut(a, "emas", x, 8.8, -4.6, [(0.06, 0), (0.04, 3.6), (0.1, 3.7), (0, 3.8)], 6)
        for i in range(4):                       # bendera berkibar
            z0, z1 = -4.6 + 0.18 * math.sin(i * 1.5), -4.6 + 0.18 * math.sin((i + 1) * 1.5)
            muka(a, "bendera", [(x + i * .34, 11.4, z0), (x + i * .34, 12.35, z0), (x + (i + 1) * .34, 12.35, z1),
                                (x + (i + 1) * .34, 11.4, z1)], [(0, 0, -1)] * 4,
                 [(i / 4, 0), (i / 4, 1), ((i + 1) / 4, 1), ((i + 1) / 4, 0)])

    a, b = baru("masjid_raya", 20.0)
    kubah = lambda r, t: [(r, 0), (r * 1.04, t * .16), (r * .99, t * .36), (r * .84, t * .56), (r * .6, t * .74),
                          (r * .32, t * .88), (r * .1, t * .96), (0.0, t)]
    for m, seg in ((a, 24), (b, 10)):
        m.sisi("masjid_muka", (0, 3.6, -9), 30, 7.2, (0, 0, -1))
        m.sisi("masjid_muka", (0, 3.6, 9), 30, 7.2, (0, 0, 1))
        for x in (-15, 15):
            m.sisi("masjid_muka", (x, 3.6, 0), 18, 7.2, (1 if x > 0 else -1, 0, 0))
        m.datar("batu", 0, 7.2, 0, 30, 18)
        bubut(m, "plester_krem", 0, 7.2, 0, [(7.2, 0), (7.2, 1.2), (6.6, 1.3)], seg, 2)
        bubut(m, "ubin_kubah", 0, 8.5, 0, kubah(6.6, 7.4), seg, 2)
        for x in (-10.5, 10.5):
            bubut(m, "ubin_kubah", x, 7.2, -3, kubah(3.0, 3.6), seg // 2 * 2)
        for x in (-19, 19):
            bubut(m, "plester_krem", x, 0, -3, [(2.1, 0), (1.9, 1.0), (1.4, 24), (2.25, 24.6), (2.25, 25.2), (1.25, 25.3),
                                                 (1.2, 30), (1.9, 30.4), (1.5, 30.8)], seg // 2 * 2)
            bubut(m, "ubin_kubah", x, 30.8, -3, kubah(1.5, 4.0), seg // 2 * 2)
    bubut(a, "emas", 0, 15.9, 0, [(0.25, 0), (0.1, .5), (0.4, .9), (0.06, 1.3), (0.0, 2.6)], 8)
    for x in (-19, 19):
        bubut(a, "jendela", x, 26.2, -3, [(1.3, 0), (1.3, 1.5)], 12, 4)
        bubut(a, "emas", x, 34.7, -3, [(0.18, 0), (0.05, 1.0), (0.22, 1.3), (0.0, 2.2)], 8)
    for x in range(-15, 16, 5):
        balok(a, "plester_krem", x, 0, -9.25, 0.6, 7.6, 0.5, belakang=False)
    balok(a, "plester_krem", 0, 7.0, -9.25, 30.8, 0.35, 0.7, bawah=True, belakang=False)
    balok(a, "batu", 0, 0, -10.2, 22, 0.25, 2.2)

    a, b = baru("rumput", 11.5)
    for m in (a, b):
        m.datar("rumput", 0, -0.04, 0, 16, 16)
    rng = random.Random(4)
    for _ in range(7):
        x, z = rng.uniform(-7, 7), rng.uniform(-7, 7)
        kartu(a, "semak", x, 0.35, z, 0.8, 0.75, rng.uniform(0, 180))

    a, b = baru("papan_alun", 0.0)
    for m in (a, b):
        m.sisi("alun", (0, 1.65, -0.12), 11.0, 2.2, (0, 0, -1))
    balok(a, "emas", 0, 0.45, 0, 11.2, 0.1, 0.24)
    balok(a, "emas", 0, 2.75, 0, 11.2, 0.1, 0.24)
    for x in (-5.6, 5.6):
        bubut(a, "besi", x, 0, 0, [(0.2, 0), (0.12, 0.3), (0.1, 2.9), (0.18, 3.0), (0.0, 3.2)], 10)

    a, b = baru("papan_drift", 1.6)
    for m in (a, b):
        m.sisi("drift", (0, 2.0, -0.05), 2.4, 0.9, (0, 0, -1))
    a.sisi("hitam", (0, 2.0, 0.05), 2.4, 0.9, (0, 0, 1))
    balok(a, "besi", 0, 2.45, 0, 2.5, 0.07, 0.14)
    balok(a, "besi", 0, 1.49, 0, 2.5, 0.07, 0.14)
    for x in (-0.9, 0.9):
        bubut(a, "besi", x, 0, 0.08, [(0.07, 0), (0.06, 1.55)], 8)

    a, b = baru("kerucut", 0.3)
    balok(a, "hitam", 0, 0, 0, 0.62, 0.07, 0.62)
    bubut(a, "oranye", 0, 0.07, 0, [(0.24, 0), (0.2, 0.08), (0.05, 0.74), (0.0, 0.77)], 14)
    bubut(b, "oranye", 0, 0, 0, [(0.26, 0), (0.04, 0.8)], 6)

    a, b = baru("ban", 0.7)                              # tiga ban bertumpuk, profil bulat
    for i in range(3):
        bubut(a, "ban", 0, i * 0.33, 0, [(0.36, 0.02), (0.55, 0.0), (0.65, 0.07), (0.67, 0.17), (0.65, 0.26),
                                         (0.55, 0.33), (0.36, 0.31), (0.34, 0.17), (0.36, 0.02)], 14, 2)
    bubut(a, "oranye", 0, 0.41, 0, [(0.685, 0), (0.685, 0.17)], 14)
    bubut(b, "ban", 0, 0, 0, [(0.65, 0), (0.65, 1.0), (0.0, 1.0)], 8)

    a, b = baru("gapura", 0.0)
    for m in (a, b):
        for s in (-1, 1):
            m.kotak("plester_krem", s * 8.9, 0, 0, 1.0, 7.4, 1.0, atas="batu")
        m.sisi("gapura", (0, 6.55, -0.2), 17.0, 2.5, (0, 0, -1))
        m.sisi("gapura", (0, 6.55, 0.2), 17.0, 2.5, (0, 0, 1))
        balok(m, "besi", 0, 7.8, 0, 17.0, 0.16, 0.5)
        balok(m, "besi", 0, 5.14, 0, 17.0, 0.16, 0.5, bawah=True)
    for s in (-1, 1):
        for y, w in ((0, 1.35), (0.7, 1.15), (5.0, 1.2), (7.4, 1.35), (7.65, 1.0)):
            balok(a, "batu", s * 8.9, y, 0, w, 0.25, w, bawah=True)
        bubut(a, "lentera", s * 8.9, 7.9, 0, [(0.15, 0), (0.34, 0.3), (0.28, 0.55), (0.0, 0.7)], 10)

    for nama in ("chevron", "chevron_kiri"):
        a, b = baru(nama, 1.4)
        for m in (a, b):
            m.sisi(nama, (0, 1.5, -0.05), 2.6, 1.3, (0, 0, -1))
        a.sisi("hitam", (0, 1.5, 0.05), 2.6, 1.3, (0, 0, 1))
        balok(a, "besi", 0, 2.14, 0, 2.7, 0.07, 0.14)
        balok(a, "besi", 0, 0.8, 0, 2.7, 0.07, 0.14)
        for x in (-0.9, 0.9):
            bubut(a, "besi", x, 0, 0.08, [(0.07, 0), (0.06, 0.9)], 8)
    return P


# ====================================================================== #12 IKN
def atlas_top():
    A = Atlas()
    # fasad gedung foto, disusun 2 tingkat supaya menara tinggi tidak meregang
    for i, (n, q) in enumerate((("fasad_sirip", 0), ("fasad_kayu", 1))):
        s = kuadran("ikn_gedung", q).resize((512, 448), Image.LANCZOS)
        im = Image.new("RGB", (512, 896))
        im.paste(s, (0, 0))
        im.paste(s, (0, 448))
        A.pasang(n, i * 512, 0, im)
    A.pasang("lobi", 1024, 0, cermin2(kuadran("ikn_gedung", 2), 512, 320))
    A.pasang("marmer_istana", 1536, 0, cermin2(kuadran("ikn_gedung", 3), 512, 320))
    polos = [("putih", "Marble012", (226, 224, 216)), ("beton", "Concrete034", (164, 160, 152)),
             ("batu", "Rock030", (128, 122, 110)), ("baja", "Metal032", (150, 156, 164)),
             ("hitam", "Metal032", (30, 32, 36)), ("emas", "Metal032", (212, 170, 72)),
             ("kuning", "PaintedMetal004", (226, 172, 28)), ("batang", "Bark012", (132, 116, 92)),
             ("tanah_merah", "Ground048", (150, 88, 54)), ("hijau", "Grass001", (76, 112, 48)),
             ("kayu", "Wood049", (150, 104, 64)), ("panel", "Metal032", (32, 46, 84))]
    for i, (n, mat, warna) in enumerate(polos):
        im = bahan(mat, 128, 128, warna, 192 if n == "putih" else 128)
        if n == "panel":
            d = ImageDraw.Draw(im)
            for k in range(0, 128, 21):
                d.line([k, 0, k, 128], fill=(150, 160, 180), width=1)
                d.line([0, k, 128, k], fill=(150, 160, 180), width=1)
        A.pasang(n, 1024 + (i % 8) * 128, 320 + (i // 8) * 128, im)
    A.pasang("garuda", 1024, 576, F.muat_ke(F.potongan("ikn", 2), 1024, 384))
    A.pasang("tajuk1", 0, 896, cutout("ikn_tanaman", 0, 320, 320))
    A.pasang("tajuk2", 320, 896, cutout("ikn_tanaman", 1, 320, 320))
    A.pasang("meranti", 640, 896, cutout("ikn_tanaman", 2, 256, 448))
    A.pasang("semak", 896, 960, cutout("ikn_tanaman", 3, 512, 320))
    # dinding hutan di latar: tepi bergerigi mengikuti tajuk
    A.pasang("hutan", 1408, 960, F.isi_bagian("hutan", Image.new("RGBA", (8, 8)), 384, 384, "topspeed"))
    rk = Image.new("RGBA", (64, 384), (0, 0, 0, 0))
    d = ImageDraw.Draw(rk)
    for y in range(0, 384, 48):
        d.line([4, y, 60, y + 48], fill=(255, 255, 255, 255), width=6)
        d.line([60, y, 4, y + 48], fill=(255, 255, 255, 255), width=6)
        d.line([0, y, 64, y], fill=(255, 255, 255, 255), width=5)
    d.rectangle([0, 0, 8, 383], fill=(255, 255, 255, 255))
    d.rectangle([55, 0, 63, 383], fill=(255, 255, 255, 255))
    cat = bahan("PaintedMetal004", 64, 384, (228, 170, 26), 256, 0.5, 0.5).convert("RGBA")
    cat.putalpha(rk.getchannel("A"))
    A.pasang("rangka", 1792, 960, cat)
    biru, hijau = (20, 68, 150), (18, 108, 68)
    A.pasang("gantry", 0, 1600, papan(1024, 192, biru, ["IKN NUSANTARA", "SUMBU KEBANGSAAN • KALIMANTAN TIMUR"], (246, 248, 250), (230, 234, 240), 2))
    A.pasang("titik_nol", 1024, 1600, papan(384, 128, (230, 228, 220), ["TITIK NOL", "NUSANTARA"], (130, 20, 20), (180, 140, 56), 3))
    A.pasang("jarak500", 1408, 1600, papan(256, 160, hijau, ["500 m"], (255, 255, 255), (235, 240, 235), 4))
    A.pasang("jarak1", 1664, 1600, papan(256, 160, hijau, ["GASPOL ▲"], (255, 255, 255), (235, 240, 235), 5))
    ch = bahan("PaintedMetal004", 256, 128, (24, 86, 190), 256, 0.3, 0.4).convert("RGB")
    d = ImageDraw.Draw(ch)
    for i in range(3):
        x = 30 + i * 72
        d.polygon([(x, 14), (x + 40, 14), (x + 78, 64), (x + 40, 114), (x, 114), (x + 38, 64)], fill=(244, 246, 248))
    A.pasang("chevron", 0, 1792, F.lapuk(ch, 0.4, 6))
    u0, v0, u1, v1 = A.uv["chevron"]
    A.uv["chevron_kiri"] = (u1, v0, u0, v1)
    bd = bahan("Fabric061", 192, 128, (232, 230, 226), 192, 0.5, 0.6).convert("RGB")
    bd.paste(bahan("Fabric061", 192, 64, (196, 28, 34), 192, 0.5, 0.6), (0, 0))
    A.pasang("bendera", 256, 1792, bd)
    return A


def segi8(m, nama, cx, y0, cz, w, h, d, c, ulang_u=2, atas=None):
    """Prisma bersudut tumpul (denah segi delapan) dibungkus foto fasad."""
    x, z = w / 2, d / 2
    t = [(-x + c, -z), (x - c, -z), (x, -z + c), (x, z - c), (x - c, z), (-x + c, z), (-x, z - c), (-x, -z + c)]
    for i in range(8):
        (ax, az), (bx, bz) = t[i], t[(i + 1) % 8]
        L = math.hypot(bx - ax, bz - az)
        n = ((bz - az) / L, 0, -(bx - ax) / L)
        lebar = 1.0 if L > min(w, d) * 0.5 else min(1.0, L / w * ulang_u)
        muka(m, nama, [(cx + ax, y0, cz + az), (cx + ax, y0 + h, cz + az), (cx + bx, y0 + h, cz + bz), (cx + bx, y0, cz + bz)],
             [n] * 4, [(0, 0), (0, 1), (lebar, 1), (lebar, 0)])
    if atas:
        for i in range(8):
            (ax, az), (bx, bz) = t[i], t[(i + 1) % 8]
            muka(m, atas, [(cx + ax, y0 + h, cz + az), (cx, y0 + h, cz), (cx + bx, y0 + h, cz + bz)],
                 [(0, 1, 0)] * 3, [(0, 0), (.5, 1), (1, 0)])


def prefab_top(A):
    P = {}

    def baru(nama, jari):
        P[nama] = (Mesh(A, 3), Mesh(A), jari)
        return P[nama][0], P[nama][1]

    # hutan: batang 3D + rumpun daun + semak bawah, dinding hutan hanya sebagai latar tengah
    a, b = baru("hutan", 4.0)
    rng = random.Random(12)
    kartu(a, "hutan", 0, 4.6, 0.6, 9.5, 9.6, 12)
    for i in range(4):
        x, z = math.cos(i * 1.7) * 3.0, math.sin(i * 1.7) * 3.0
        t = rng.uniform(6.5, 10.5)
        bubut(a, "batang", x, 0, z, [(0.28, 0), (0.15, 0.5), (0.08, t * .8)], 6)
        daun = "tajuk1" if i % 2 else "tajuk2"
        for j in range(2):
            kartu(a, daun, x, t - 1.4, z, 4.2, 4.0, i * 40 + j * 90, rng.uniform(-15, 15))
    for i in range(6):
        x, z = math.cos(i * 1.05) * 3.6, math.sin(i * 1.05) * 3.6
        kartu(a, "semak", x, 1.1, z, 3.8, 2.4, i * 55)
    b.silang("hutan", 0, 0, 0, 10, 10, 2)

    a, b = baru("emergen", 2.5)
    pohon3d(a, "batang", "tajuk1", 17, 9, 8, 21, 0.38)
    for g in (0, 90):
        kartu(a, "semak", 0, 0.8, 0, 3.2, 1.8, g)
    b.silang("meranti", 0, 0, 0, 8, 17, 2)

    a, b = baru("tebing", 5.0)                            # gundukan halus (normal per titik)
    for m, nx, nz in ((a, 16, 10), (b, 6, 4)):
        def tinggi(i, k):
            x, z = -7.5 + 15 * i / nx, -2.8 + 8.4 * k / nz
            e = max(0.0, 1 - (x / 7.5) ** 2) * max(0.0, math.sin(math.pi * k / nz))
            bergelombang = 1 + 0.18 * math.sin(x * 0.9 + z * 0.7) + 0.1 * math.sin(x * 2.3 - z * 1.9)
            return (x, 3.2 * e ** 0.75 * bergelombang, z)

        def normal(i, k):
            p = lambda i, k: np.array(tinggi(min(nx, max(0, i)), min(nz, max(0, k))))
            n = np.cross(p(i, k + 1) - p(i, k - 1), p(i + 1, k) - p(i - 1, k))
            L = np.linalg.norm(n)
            return tuple(float(c) for c in n / L) if L > 1e-6 else (0.0, 1.0, 0.0)
        for i in range(nx):
            for k in range(nz):
                q = [(i, k), (i, k + 1), (i + 1, k + 1), (i + 1, k)]
                muka(m, "tanah_merah" if k < 3 else "hijau", [tinggi(*c) for c in q], [normal(*c) for c in q],
                     [(0, 0), (0, 1), (1, 1), (1, 0)])
    rng = random.Random(8)
    for _ in range(9):
        x = rng.uniform(-5.5, 5.5)
        kartu(a, "semak", x, 3.0 * (1 - (x / 7.5) ** 2), rng.uniform(0, 2.6), 2.6, 1.6, rng.uniform(0, 180))

    for nama, fasad, t in (("menara_biru", "fasad_sirip", 32), ("menara_tosca", "fasad_kayu", 22)):
        a, b = baru(nama, 10.0)
        for m in (a, b):
            segi8(m, "lobi", 0, 0, 0, 15.6, 5.0, 12.6, 1.4, atas="beton")
            segi8(m, fasad, 0, 5.0, 0, 14, t - 5, 11, 2.0, atas="beton")
        segi8(a, "putih", 0, 4.75, 0, 16.4, 0.4, 13.4, 1.6, atas="putih")             # kanopi podium
        lantai = (t - 5) / 8
        for i in range(1, 9):                                                        # plat lantai timbul
            segi8(a, "putih", 0, 5.0 + i * lantai - 0.12, 0, 14.5, 0.22, 11.5, 2.1, atas="putih")
        for x in (-6.6, -3.3, 0, 3.3, 6.6):
            bubut(a, "putih", x, 0, -6.6, [(0.22, 0), (0.18, 4.8)], 8)
        if nama == "menara_biru":
            for x in (-4.9, -2.45, 0, 2.45, 4.9):                                     # sirip peneduh
                balok(a, "putih", x, 5.2, -5.65, 0.14, t - 5.2, 0.4, belakang=False)
        else:
            rng = random.Random(t)
            for i in (2, 4, 6):                                                       # taman gantung
                for x in (-4.4, -1.4, 1.8, 4.6):
                    kartu(a, "semak", x + rng.uniform(-.5, .5), 5.0 + i * lantai + 0.45, -5.9, 2.4, 1.2, 0)
        segi8(a, "kayu" if nama == "menara_tosca" else "baja", 0, t, 0, 8, 1.8, 6, 1.2, atas="panel")
        bubut(a, "baja", 2.5, t + 1.8, 0, [(0.09, 0), (0.03, 4.5)], 6)

    a, b = baru("rel", 3.0)                               # guardrail profil gelombang W
    profil = [(0.52, 0.0), (0.6, -0.08), (0.68, -0.01), (0.76, -0.08), (0.86, 0.0)]
    for (y0, z0), (y1, z1) in zip(profil, profil[1:]):
        a.poly("baja", [(-3, y0, z0), (-3, y1, z1), (3, y1, z1), (3, y0, z0)], (0, (z1 - z0) * 5, -0.8))
    b.sisi("baja", (0, 0.69, 0), 6.0, 0.34, (0, 0, -1))
    for x in (-2, 2):
        balok(a, "hitam", x, 0, 0.08, 0.12, 0.84, 0.12)

    a, b = baru("lampu_surya", 0.3)
    bubut(a, "putih", 0, 0, 0, [(0.26, 0), (0.24, 0.5), (0.16, 0.6), (0.08, 9.0), (0.0, 9.05)], 10)
    for (z0, y0), (z1, y1) in zip([(0, 8.5), (-0.5, 9.05), (-1.3, 9.2)], [(-0.5, 9.05), (-1.3, 9.2), (-2.1, 9.1)]):
        balok(a, "putih", 0, min(y0, y1), (z0 + z1) / 2, 0.1, 0.1 + abs(y1 - y0) * 0.6, abs(z1 - z0) + 0.05)
    balok(a, "baja", 0, 8.98, -2.2, 0.38, 0.14, 0.72, bawah=True)
    muka(a, "panel", [(-0.9, 9.25, -0.45), (-0.9, 9.75, 0.55), (0.9, 9.75, 0.55), (0.9, 9.25, -0.45)],
         [(0, 0.9, -0.44)] * 4, [(0, 0), (0, 1), (1, 1), (1, 0)])
    b.sisi("putih", (0, 4.5, 0), 0.22, 9, (0, 0, -1))

    a, b = baru("bendera", 0.3)
    bubut(a, "baja", 0, 0, 0, [(0.09, 0), (0.05, 6.8), (0.11, 6.9), (0.0, 7.0)], 8)
    b.sisi("baja", (0, 3.4, 0), 0.12, 6.8, (0, 0, -1))
    for m, n in ((a, 8), (b, 2)):
        for i in range(n):                                # kain berkibar bergelombang
            x0, x1 = 0.05 + 1.9 * i / n, 0.05 + 1.9 * (i + 1) / n
            z0, z1 = 0.16 * math.sin(i * 8 / n * 1.3) * i / n, 0.16 * math.sin((i + 1) * 8 / n * 1.3) * (i + 1) / n
            L = math.hypot(x1 - x0, z1 - z0)
            muka(m, "bendera", [(x0, 5.45 - x0 * .08, z0), (x0, 6.7 - x0 * .08, z0), (x1, 6.7 - x1 * .08, z1), (x1, 5.45 - x1 * .08, z1)],
                 [((z1 - z0) / L, 0, -(x1 - x0) / L)] * 4, [(i / n, 0), (i / n, 1), ((i + 1) / n, 1), ((i + 1) / n, 0)])

    a, b = baru("crane", 3.0)
    for m in (a, b):
        m.sisi("rangka", (0, 20, 0), 2.4, 40, (0, 0, -1), cut=1)
        m.kotak("beton", -4.5, 38.4, 0, 3, 1.6, 1.4)
    for x, z, n in ((0, 1.2, (0, 0, 1)), (1.2, 0, (1, 0, 0)), (-1.2, 0, (-1, 0, 0))):
        a.sisi("rangka", (x, 20, z if x == 0 else 0), 2.4, 40, n, cut=1)
    a.sisi("rangka", (0, 20, -1.2), 2.4, 40, (0, 0, -1), cut=1)
    for y0, y1 in ((40.0, 40.15), (41.2, 41.35)):
        balok(a, "kuning", 7, y0, 0, 26, y1 - y0, 0.9, bawah=True)
    b.kotak("kuning", 7, 40, 0, 26, 1.0, 1.0)
    for x in np.arange(-5.0, 19.0, 2.0):
        muka(a, "kuning", [(x, 40.1, -0.45), (x + 1, 41.3, -0.45), (x + 1.2, 41.3, -0.45), (x + 0.2, 40.1, -0.45)],
             [(0, 0, -1)] * 4, [(0, 0), (0, 1), (1, 1), (1, 0)])
    balok(a, "putih", 1.4, 38.6, -0.2, 1.8, 1.4, 1.6, bawah=True)                   # kabin operator
    balok(a, "hitam", 14, 30, 0, 0.05, 10, 0.05, tutup=False)
    balok(a, "hitam", 14, 29.5, 0, 0.5, 0.6, 0.3, bawah=True)

    a, b = baru("garuda", 28.0)                           # Istana Garuda: tangga, kolom, sayap melengkung
    for m in (a, b):
        m.kotak("marmer_istana", 0, 0, 0, 52, 5, 16, samping="marmer_istana", atas="beton")
    for i in range(6):
        balok(a, "beton", 0, i * 0.34, -12.4 + i * 0.75, 22 - i * 0.6, 0.34, 0.8)
    balok(a, "putih", 0, 4.9, -8.6, 53, 0.5, 1.6, bawah=True)
    for x in np.arange(-25.0, 25.1, 2.5):
        bubut(a, "putih", float(x), 0.0, -8.9, [(0.36, 0), (0.26, 0.2), (0.22, 4.6), (0.38, 4.9)], 10)
    for m, n in ((a, 24), (b, 8)):
        for i in range(n):                                # bilah sayap mengikuti lengkung
            xa, xb = -33 + 66 * i / n, -33 + 66 * (i + 1) / n
            za, zb = 1.0 - 7.0 * (xa / 33) ** 2, 1.0 - 7.0 * (xb / 33) ** 2
            L = math.hypot(xb - xa, zb - za)
            muka(m, "garuda", [(xa, 5.35, za), (xa, 30.35, za), (xb, 30.35, zb), (xb, 5.35, zb)],
                 [((zb - za) / L, 0, -(xb - xa) / L)] * 4, [(i / n, 0), (i / n, 1), ((i + 1) / n, 1), ((i + 1) / n, 0)], cut=1)
    for x in (-27, 27):
        for g in (0, 90):
            kartu(a, "tajuk2", x, 3.4, -10, 6, 5.5, g)
        bubut(a, "batang", x, 0, -10, [(0.3, 0), (0.18, 2.2)], 8)

    a, b = baru("titik_nol", 4.0)
    for m, seg in ((a, 24), (b, 10)):
        bubut(m, "putih", 0, 0, 0, [(3.7, 0), (3.6, 0.3), (3.15, 0.32), (3.05, 0.6), (2.6, 0.62), (2.5, 0.9), (0.0, 0.9)], seg, 2)
        m.sisi("titik_nol", (0, 2.15, -1.6), 4.8, 1.7, (0, 0, -1))
        bubut(m, "emas", 0, 0.9, 0, [(0.75, 0), (0.5, 0.5), (0.3, 1.2), (0.16, 7.0), (0.34, 7.6), (0.0, 9.2)], seg // 2)
    balok(a, "batu", 0, 0.9, -1.45, 5.1, 2.25, 0.22, belakang=True)

    a, b = baru("gantry", 0.0)
    for m in (a, b):
        for s in (-1, 1):
            bubut(m, "baja", s * 11.0, 0, 0, [(0.5, 0), (0.34, 0.4), (0.26, 9.2), (0.0, 9.3)], 10 if m is a else 5)
        m.sisi("gantry", (0, 7.3, -0.45), 16.6, 3.1, (0, 0, -1))
        m.sisi("gantry", (0, 7.3, 0.45), 16.6, 3.1, (0, 0, 1))
        for y in (5.6, 8.95):
            balok(m, "baja", 0, y, 0, 22, 0.16, 0.6, bawah=True)
    for s in (-1, 1):                                     # rangka batang di sisi papan
        for y in (5.76, 7.36):
            muka(a, "baja", [(s * 8.4, y, 0), (s * 8.4, y + .16, 0), (s * 10.8, y + 1.6, 0), (s * 10.8, y + 1.44, 0)],
                 [(0, 0, -1)] * 4, [(0, 0), (0, 1), (1, 1), (1, 0)])
        balok(a, "baja", s * 8.5, 5.76, 0, 0.14, 3.2, 0.5, tutup=False)

    for nama in ("jarak500", "jarak1"):
        a, b = baru(nama, 1.2)
        for m in (a, b):
            m.sisi(nama, (0, 1.9, -0.06), 2.6, 1.6, (0, 0, -1))
        balok(a, "baja", 0, 1.1, 0, 2.7, 1.6, 0.08)
        bubut(a, "baja", 0, 0, 0.1, [(0.09, 0), (0.08, 1.2)], 8)
    for nama in ("chevron", "chevron_kiri"):
        a, b = baru(nama, 1.6)
        for m in (a, b):
            m.sisi(nama, (0, 1.7, -0.05), 3.4, 1.7, (0, 0, -1))
        a.sisi("hitam", (0, 1.7, 0.05), 3.4, 1.7, (0, 0, 1))
        balok(a, "baja", 0, 2.54, 0, 3.5, 0.08, 0.14)
        balok(a, "baja", 0, 0.8, 0, 3.5, 0.08, 0.14)
        for x in (-1.2, 1.2):
            bubut(a, "baja", x, 0, 0.08, [(0.08, 0), (0.07, 0.9)], 8)
    return P


# ====================================================================== jalan / tanah / langit
def jalan_braga(setengah, bahu):
    """Batu andesit Braga (foto) + normal map + bekas drift + kerb drift oranye-putih."""
    JW, JH = F.JW, F.JH
    total = 2 * (setengah + bahu)
    ppx, ppy = JW / total, JH / 20.0
    X = lambda m: int((m + setengah + bahu) * ppx)
    ub = lambda n, m, peta="Color": F.ubin(F.material(n, peta), JW, JH, m * ppx, m * ppy)
    a = np.array(F.warnai(ub("PavingStones138", 3.0), (78, 72, 72), 1.0)).astype(np.float32)
    nrm = ub("PavingStones138", 3.0, "NormalGL")
    rng = random.Random(11)
    jejak = Image.new("L", (JW, JH), 0)
    d = ImageDraw.Draw(jejak)
    for k in range(7):                                    # jejak ban drift melengkung
        x = rng.uniform(-setengah * .6, setengah * .6)
        amp, fase, f = rng.uniform(.5, 1.6), rng.uniform(0, PI2), rng.choice((1, 2))
        for geser in (0, 1.5):
            pts = [(X(x + geser + amp * math.sin(t / JH * PI2 * f + fase)), t) for t in range(0, JH + 1, 24)]
            d.line(pts, fill=rng.randrange(110, 200), width=int(0.22 * ppx))
    m = np.array(jejak.filter(ImageFilter.GaussianBlur(3))).astype(np.float32)[..., None] / 255 * 0.72
    a = a * (1 - m) + np.array((20, 18, 20), np.float32) * m
    tro = np.array(F.warnai(ub("PavingStones070", 1.8), (150, 128, 112), 1.1)).astype(np.float32)
    tn = ub("PavingStones070", 1.8, "NormalGL")
    for x0, x1 in ((0, X(-setengah)), (X(setengah), JW)):
        a[:, x0:x1] = tro[:, x0:x1]
        nrm.paste(tn.crop((x0, 0, x1, JH)), (x0, 0))
    aus = np.array(ub("Concrete034", 2.5).convert("L")).astype(np.float32)
    aus = np.clip((aus / aus.mean() - 0.7) * 2.6, 0.35, 1.0)
    for sisi in (-setengah, setengah - 0.38):             # kerb cat aus
        x0, x1 = X(sisi), X(sisi + 0.38)
        for y in range(0, JH, 256):
            for y0, warna in ((y, (226, 96, 24)), (y + 128, (224, 218, 204))):
                o = aus[y0:y0 + 128, x0:x1][..., None]
                a[y0:y0 + 128, x0:x1] = a[y0:y0 + 128, x0:x1] * (1 - o) + np.array(warna, np.float32) * o
        a[:, x1:x1 + 5 if sisi < 0 else x1] *= 0.5
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), nrm.convert("RGB")


def langit_foto(nama, cerah=1.0):
    return ImageEnhance.Brightness(F.hdri(nama).resize((2048, 1024), Image.LANCZOS)).enhance(cerah)


def ridge(langit, warna_kabut, tinggi_px, seed):
    """Perbukitan hutan di cakrawala, teksturnya dari foto hutan, memudar ke kabut."""
    W, H = langit.size
    a = np.array(langit).astype(np.float32)
    hutan = np.array(F.ubin(F.material("Grass001"), W, H, 96)).astype(np.float32)
    rng = np.random.default_rng(seed)
    x = np.linspace(0, PI2, W, endpoint=False)
    for lapis, (skala, kabut) in enumerate(((1.0, 0.72), (0.55, 0.45))):
        garis = np.zeros(W)
        for k in (3, 7, 13, 29, 61):
            garis += np.sin(x * k + rng.uniform(0, PI2)) / k ** 0.75
        garis = H / 2 - tinggi_px * skala * (0.6 + 0.45 * garis)
        m = np.clip((np.arange(H)[:, None] - garis[None, :]) / 2.5, 0, 1)[..., None]     # tepi lembut
        isi = hutan * np.array((0.55, 0.75, 0.55)) * (1 - kabut) + np.array(warna_kabut, np.float32) * kabut
        a = a * (1 - m) + isi * m
    bawah = np.clip((np.arange(H) - H / 2) / 60.0, 0, 1)[:, None, None]
    a = a * (1 - bawah) + np.array(warna_kabut, np.float32) * 0.6 * bawah
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


def tanah_kota(dasar, warna, warna2, porsi, seed, ubin_px=256):
    """Tanah 1024 dengan petak rumput/tanah kering tak beraturan (bisa diulang tanpa sambungan)."""
    a = np.array(bahan(dasar, 1024, 1024, warna, ubin_px, 1.1, 0.5)).astype(np.float32)
    r = np.array(bahan("Grass001", 1024, 1024, warna2, 180, 1.2, 0.8)).astype(np.float32)
    rng = np.random.default_rng(seed)
    kecil = Image.fromarray((rng.random((7, 7)) * 255).astype(np.uint8))
    ubin = Image.new("L", (21, 21))
    for x in range(3):
        for y in range(3):
            ubin.paste(kecil, (x * 7, y * 7))
    n = np.array(ubin.resize((3072, 3072), Image.BICUBIC).crop((1024, 1024, 2048, 2048))).astype(np.float32)
    n += (r.mean(2) - r.mean()) * 0.6                       # tepi petak mengikuti helai rumput
    m = np.clip((n - np.quantile(n, 1 - porsi)) / 18, 0, 1)[..., None]
    im = Image.fromarray(np.clip(a * (1 - m) + r * m, 0, 255).astype(np.uint8))
    return im, F.ubin(F.material(dasar, "NormalGL"), 1024, 1024, ubin_px)


def tekstur(repo, rank):
    cfg = G.ARENA[rank]
    out = os.path.join(repo, "project/Assets/Resources/ArenaRaja/raja%d" % rank)
    simpan = lambda im, n: im.convert("RGB").save(os.path.join(out, n + ".png"), optimize=True)
    A = atlas_drift() if rank == 11 else atlas_top()
    F.kecilkan(A.img).save(os.path.join(out, "atlas.png"), optimize=True)
    if rank == 11:
        warna, nrm = jalan_braga(cfg["setengah"], cfg["bahu"])
        tanah, tn = tanah_kota("PavingStones070", (96, 82, 74), (70, 98, 44), 0.42, 31)
        langit = ridge(langit_foto("qwantani_dusk_2_puresky", 1.05), (150, 98, 88), 34, 11)
    else:
        warna, nrm, _ = F.jalan(cfg["tema"], cfg["setengah"], cfg["bahu"])
        tanah, tn = tanah_kota("Grass001", (84, 118, 50), (112, 104, 60), 0.3, 12, ubin_px=220)
        langit = F.langit(cfg["tema"])      # langit foto lama sudah bagus: dipertahankan
    F.kecilkan(warna, 128).save(os.path.join(out, "jalan.png"), optimize=True)
    simpan(nrm, "jalan_n")
    F.kecilkan(tanah).save(os.path.join(out, "tanah.png"), optimize=True)
    simpan(tn, "tanah_n")
    F.kecilkan(langit).save(os.path.join(out, "langit.png"), optimize=True)
    print("raja%d HD selesai" % rank)


TEMA = {11: (atlas_drift, prefab_drift), 12: (atlas_top, prefab_top)}
