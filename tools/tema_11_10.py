"""Tema arena Raja #11 (drift, Braga -> Alun-alun Bandung, senja) dan #10 (agresif, Pantai Losari, neon petang).
Dipakai oleh buat_arena_raja.py. Segitiga untuk bentuk, tekstur untuk detail/livery."""
import math, random
from PIL import Image, ImageDraw, ImageFilter
import numpy as np
from buat_arena_raja import Atlas, Mesh, teks, derau, warna_polos, chevron, papan, sampel
from tema_13_12 import mulai_glow, poligon_cut

PUTIH = (255, 255, 255, 255)


def pembuat(A):
    P = {}

    def baru(nama, jari):
        P[nama] = (Mesh(A), Mesh(A), jari)
        return P[nama][0], P[nama][1]
    return P, baru


def petak(A, nama, w, h, warna, seed=1, gambar=None, kuat=6):
    im, d = A.kotak(nama, w, h, warna + (255,))
    if gambar:
        gambar(d)
    A.pasang(nama, derau(im, kuat, seed))


def prefab_chevron(baru, lebar, tinggi):
    for nama in ("chevron", "chevron_kiri"):
        a, b = baru(nama, 1.4)
        for m in (a, b):
            m.sisi(nama, (0, 1.5, 0), lebar, tinggi, (0, 0, -1))
        a.sisi("hitam", (0, 1.5, 0.02), lebar, tinggi, (0, 0, 1))
        for x in (-0.9, 0.9):
            a.kotak("hitam", x, 0, 0.1, 0.1, 1.5 - tinggi / 2 + 0.05, 0.1, tutup=False)


# ====================================================================== DRIFT (Braga)
def atlas_drift():
    A = Atlas()
    rng = random.Random(11)
    # --- tidak menyala (baris < 576)
    for nama, cat, trim in (("deco_krem", (222, 200, 158), (150, 82, 52)), ("deco_putih", (226, 222, 210), (60, 96, 96)),
                            ("deco_salem", (206, 138, 112), (244, 228, 200)), ("deco_hijau", (140, 164, 132), (240, 232, 206))):
        def fasad(d, trim=trim, cat=cat):  # lantai atas art deco: sirip datar + jendela tinggi
            d.rectangle([0, 0, 256, 14], fill=trim + (255,))
            d.rectangle([0, 20, 256, 25], fill=trim + (255,))
            for x in (18, 70, 150, 202):
                d.rectangle([x, 38, x + 36, 108], fill=(70, 62, 60, 255), outline=trim + (255,), width=4)
                d.line([x + 18, 38, x + 18, 108], fill=trim + (255,), width=3)
                d.line([x, 62, x + 36, 62], fill=trim + (255,), width=3)
            for x in (117, 127, 137):
                d.rectangle([x, 26, x + 4, 128], fill=tuple(min(255, c + 24) for c in cat) + (255,))
            d.rectangle([0, 114, 256, 128], fill=trim + (255,))
        petak(A, nama, 256, 128, cat, 51, fasad)

    def merdeka(d):
        d.rectangle([0, 0, 512, 16], fill=(170, 168, 160, 255))
        for x in range(14, 500, 40):
            d.rectangle([x, 34, x + 20, 112], fill=(64, 70, 84, 255), outline=(190, 188, 180, 255), width=3)
        d.rectangle([0, 128, 512, 160], fill=(120, 112, 104, 255))
        teks(d, (150, 116, 362, 142), "GEDUNG MERDEKA", (60, 40, 30, 255), 24)
    petak(A, "merdeka", 512, 160, (232, 230, 220), 52, merdeka)
    for nama, cat in (("atap", (116, 74, 58)), ("batu", (132, 128, 122)), ("batu_tua", (86, 84, 84)),
                      ("hitam", (26, 26, 30)), ("kayu", (110, 72, 44)), ("besi", (38, 62, 58)),
                      ("masjid", (228, 224, 212)), ("kubah_hijau", (46, 122, 96)), ("emas", (214, 170, 66)),
                      ("oranye", (236, 104, 24))):
        warna_polos(A, nama, cat, 53)

    def rumput(d):
        for x in range(0, 128, 16):
            d.rectangle([x, 0, x + 7, 128], fill=(62, 138, 70, 255))
    petak(A, "rumput", 128, 128, (76, 156, 78), 54, rumput, 14)
    chevron(A, "chevron", (236, 96, 20), (24, 20, 30))

    def pohon(d):
        d.rectangle([58, 108, 70, 192], fill=(84, 60, 46, 255))
        for _ in range(230):
            x, y = rng.gauss(64, 24), rng.gauss(70, 28)
            if ((x - 64) / 58) ** 2 + ((y - 70) / 62) ** 2 < 1:
                d.ellipse([x - 9, y - 7, x + 9, y + 7], fill=(52 + rng.randrange(30), 86 + rng.randrange(36), 44, 255))
    poligon_cut(A, "pohon", 128, 192, pohon)

    def lukisan(d):   # lapak lukisan khas trotoar Braga
        for i, (x, y) in enumerate(((4, 6), (88, 14), (172, 4), (24, 76), (132, 72))):
            d.rectangle([x, y, x + 76, y + 58], fill=(176, 124, 56, 255))
            d.rectangle([x + 5, y + 5, x + 71, y + 53], fill=[(240, 150, 70), (50, 90, 150), (60, 130, 90), (190, 60, 70), (230, 200, 120)][i] + (255,))
            d.polygon([(x + 8, y + 50), (x + 32, y + 22 + i * 3), (x + 50, y + 44), (x + 66, y + 26), (x + 69, y + 50)], fill=(46, 40, 52, 255))
            d.ellipse([x + 48, y + 10, x + 62, y + 22], fill=(255, 226, 150, 255))
        for x in (14, 124, 236):
            d.line([x, 134, x + 8, 160], fill=(96, 66, 40, 255), width=6)
        d.rectangle([2, 134, 254, 140], fill=(96, 66, 40, 255))
    poligon_cut(A, "lukisan", 256, 160, lukisan)

    def bola(d):
        d.ellipse([2, 2, 61, 61], fill=(122, 118, 114, 255))
        d.ellipse([12, 8, 34, 26], fill=(168, 162, 154, 255))
    poligon_cut(A, "bola", 64, 64, bola)

    mulai_glow(A)   # ---------------- di bawah ini menyala (etalase, lampu, papan)
    for nama, latar, label, warna in (("toko_roti", (128, 44, 32), "ROTI SUMBER HANGAT", (255, 232, 160)),
                                      ("toko_galeri", (28, 70, 84), "GALERI LUKIS SENJA", (255, 244, 220)),
                                      ("toko_kopi", (56, 36, 30), "KEDAI KOPI RIAN", (255, 186, 90)),
                                      ("toko_kafe", (44, 40, 96), "KAFE 1920", (230, 214, 255))):
        im, d = A.kotak(nama, 256, 128, (58, 44, 40, 255))
        d.rectangle([0, 0, 256, 34], fill=latar + (255,))
        teks(d, (0, 0, 256, 34), label, warna + (255,), 23)
        for x in (10, 92, 174):
            d.pieslice([x, 40, x + 72, 88], 180, 360, fill=(255, 198, 104, 255))
            d.rectangle([x, 64, x + 72, 124], fill=(240, 174, 88, 255))
            d.line([x + 36, 42, x + 36, 124], fill=(80, 50, 34, 255), width=4)
            d.rectangle([x, 64, x + 72, 124], outline=(80, 50, 34, 255), width=4)
            d.rectangle([x + 8, 98, x + 28, 124], fill=(110, 66, 40, 255))
        A.pasang(nama, im)
    papan(A, "gapura", 512, 96, (44, 30, 40), ["JALAN BRAGA", "BANDUNG • ZONA DRIFT SENJA"], (255, 206, 120), (236, 120, 40))
    papan(A, "alun", 512, 96, (24, 88, 66), ["ALUN-ALUN BANDUNG"], (255, 255, 255), (214, 170, 66))
    papan(A, "drift", 256, 96, (22, 18, 30), ["DRIFT ZONE", "RIAN #11"], (255, 150, 60), (206, 100, 240))
    warna_polos(A, "lentera", (255, 204, 110), 55)
    warna_polos(A, "jendela", (255, 190, 100), 56)

    def gantung(d):
        d.arc([-40, -60, 552, 30], 20, 160, fill=(60, 40, 36, 255), width=3)
        for x in range(28, 500, 38):
            y = 13 + 17 * math.sin(math.pi * x / 512)
            d.ellipse([x - 8, y, x + 8, y + 20], fill=(255, 210, 120, 255))
    poligon_cut(A, "gantung", 512, 64, gantung)
    return A


def prefab_drift(A):
    P, baru = pembuat(A)
    for nama, fas, toko in (("braga_roti", "deco_krem", "toko_roti"), ("braga_galeri", "deco_putih", "toko_galeri"),
                            ("braga_kopi", "deco_salem", "toko_kopi"), ("braga_kafe", "deco_hijau", "toko_kafe")):
        a, b = baru(nama, 4.8)
        for m in (a, b):
            m.sisi(toko, (0, 1.7, -3), 8.4, 3.4, (0, 0, -1))
            m.sisi(fas, (0, 5.2, -3), 8.4, 3.6, (0, 0, -1))
            for s in (-1, 1):
                m.sisi(fas, (s * 4.2, 3.5, 0), 6, 7.0, (s, 0, 0))
            m.datar("atap", 0, 7.0, 0, 8.4, 6)
        a.kotak(fas, 0, 7.0, -2.75, 3.6, 1.1, 0.5)                      # parapet bertingkat art deco
        a.sisi(fas, (0, 3.5, 3), 8.4, 7.0, (0, 0, 1))
        a.datar("batu", 0, 3.4, -3.5, 8.4, 1.0)                         # kanopi beton
    a, b = baru("lampu_braga", 0.4)
    a.tabung("besi", 0, 0, 0, 0.15, 0.08, 4.2, 4)
    a.kotak("besi", 0, 3.9, 0, 1.3, 0.1, 0.1, tutup=False)
    for x in (-0.65, 0.65):
        a.kotak("lentera", x, 3.35, 0, 0.36, 0.5, 0.36, atas="besi")
    b.sisi("besi", (0, 2.1, 0), 0.18, 4.2, (0, 0, -1))
    b.sisi("lentera", (0, 4.1, 0), 1.4, 0.4, (0, 0, -1))
    a, b = baru("bola", 0.35)                                            # bola batu pembatas trotoar
    a.silang("bola", 0, 0, 0, 0.72, 0.72, 2)
    b.silang("bola", 0, 0, 0, 0.72, 0.72, 1)
    a, b = baru("lukisan", 1.4)
    for m in (a, b):
        m.sisi("lukisan", (0, 0.9, 0), 2.8, 1.75, (0, 0, -1), cut=1)
    a, b = baru("pohon", 1.4)
    a.silang("pohon", 0, 0, 0, 3.4, 5.2, 2)
    b.silang("pohon", 0, 0, 0, 3.4, 5.2, 1)
    a, b = baru("gantung", 0.0)                                          # untaian lampu melintang jalan
    for m in (a, b):
        m.sisi("gantung", (0, 6.6, 0), 17.0, 1.5, (0, 0, -1), cut=1)
    a, b = baru("gedung_merdeka", 17.0)
    for m in (a, b):
        m.kotak("merdeka", 0, 0, 0, 32, 8, 10, samping="masjid", atas="batu")
        m.tabung("masjid", -15, 0, -4.5, 3.2, 3.2, 10, 8 if m is a else 5, tutup=True, atas="batu")
    for x in range(-6, 15, 5):
        a.sisi("batu_tua", (x, 10, -4.8), 0.12, 4, (0, 0, -1))
        a.sisi("oranye", (x + 0.6, 11.4, -4.8), 1.2, 0.9, (0, 0, -1))
    a, b = baru("masjid_raya", 20.0)
    for m, seg in ((a, 10), (b, 6)):
        m.kotak("masjid", 0, 0, 0, 30, 7, 18, atas="batu")
        m.tabung("kubah_hijau", 0, 7, 0, 7.0, 6.4, 2.6, seg)
        m.tabung("kubah_hijau", 0, 9.6, 0, 6.4, 4.2, 2.8, seg)
        m.tabung("kubah_hijau", 0, 12.4, 0, 4.2, 0.05, 2.6, seg)
        for x in (-19, 19):                                              # menara kembar
            m.tabung("masjid", x, 0, -3, 1.9, 1.4, 30, max(4, seg - 4))
            m.tabung("kubah_hijau", x, 30, -3, 1.9, 0.05, 4.5, max(4, seg - 4))
    for x in (-19, 19):
        a.tabung("jendela", x, 24, -3, 2.1, 2.1, 1.6, 6)
        a.tabung("emas", x, 34.4, -3, 0.15, 0.02, 2.0, 4)
    for x in range(-12, 13, 6):
        a.sisi("jendela", (x, 3.0, -9.05), 2.6, 4.4, (0, 0, -1))
    a, b = baru("rumput", 11.5)
    for m in (a, b):
        m.datar("rumput", 0, -0.04, 0, 16, 16)
    a, b = baru("papan_alun", 0.0)
    for m in (a, b):
        m.sisi("alun", (0, 1.6, 0), 11.0, 2.0, (0, 0, -1))
    for x in (-4.5, 4.5):
        a.kotak("hitam", x, 0, 0.1, 0.2, 0.7, 0.2, tutup=False)
    a, b = baru("papan_drift", 1.6)
    for m in (a, b):
        m.sisi("drift", (0, 2.0, 0), 2.4, 0.9, (0, 0, -1))
    a.sisi("hitam", (0, 2.0, 0.02), 2.4, 0.9, (0, 0, 1))
    for x in (-0.9, 0.9):
        a.kotak("hitam", x, 0, 0.1, 0.12, 1.55, 0.12, tutup=False)
    a, b = baru("kerucut", 0.3)                                          # clipping point
    a.tabung("oranye", 0, 0, 0, 0.3, 0.04, 0.8, 5)
    b.silang("oranye", 0, 0, 0, 0.3, 0.7, 1)
    a, b = baru("ban", 0.7)
    a.tabung("hitam", 0, 0, 0, 0.65, 0.65, 1.0, 6, tutup=True)
    a.tabung("oranye", 0, 0.4, 0, 0.67, 0.67, 0.2, 6)
    b.tabung("hitam", 0, 0, 0, 0.65, 0.65, 1.0, 4)
    a, b = baru("gapura", 0.0)
    for m in (a, b):
        for s in (-1, 1):
            m.kotak("deco_krem", s * 8.6, 0, 0, 1.0, 5.8, 1.0, atas="atap")
        m.sisi("gapura", (0, 6.6, -0.2), 18.2, 2.4, (0, 0, -1))
        m.sisi("gapura", (0, 6.6, 0.2), 18.2, 2.4, (0, 0, 1))
    prefab_chevron(baru, 2.6, 1.3)
    return P


def cari_s(T, x, z, dari=0.0, sampai=None):
    """Jarak rute yang paling dekat dengan titik (x, z) meter."""
    ss = np.arange(dari, sampai if sampai is not None else T.cum[-1], 4.0)
    return float(min(ss, key=lambda s: math.dist(sampel(T.p, T.cum, s)[0], (x, z))))


def di_jalan(T, nama, s, lat=0.0, yaw=None):
    x, z, _, _ = T.titik(s, lat)
    T.isi.append((nama, x, 0.0, z, (T.hadap(s) if yaw is None else yaw) % 360, 1.0))


def hadap_pembalap(T, s, lat, mundur):
    """yaw supaya muka (-Z) menghadap pembalap yang berada 'mundur' meter sebelum objek."""
    x, z = T.titik(s, lat)[:2]
    vx, vz = T.titik(max(0.0, s - mundur), 0.0)[:2]
    return math.degrees(math.atan2(x - vx, z - vz))


def tata_drift(T, rng):
    L, e = T.cum[-1], T.tepi
    braga0 = cari_s(T, -18, 330)                # ujung utara Braga
    braga1 = cari_s(T, 73, -500, braga0)        # Braga bertemu Asia Afrika
    for s in (braga0 + 25, T.finish + 2):
        di_jalan(T, "gapura", s)
    T.marka_tikungan()
    tik = T.tikungan()
    for i, (s, d) in enumerate(tik):            # perlengkapan drift: clipping point dalam, ban di luar
        dalam = 1 if d > 0 else -1
        for ds in (-8, -4, 0, 4, 8):
            T.taruh("kerucut", s + ds, dalam * (e + 0.3), tumpuk=True)
        for ds in range(-10, 15, 4):
            T.taruh("ban", s + ds, -dalam * (e + 2.9), tumpuk=True)
        T.taruh("papan_drift", s - 30, -dalam * (e + 0.1), yaw=T.hadap(s - 30), tumpuk=True)
    # Alun-alun: lapangan + Masjid Raya di sisi selatan (kiri) menjelang finis
    for ds in range(-150, 70, 16):
        for jauh in (11.0, 27.0, 43.0):
            T.taruh("rumput", T.finish + ds, -(e + jauh), yaw=T.hadap(T.finish + ds), tumpuk=True)
    lat = -(e + 34)
    T.taruh("masjid_raya", T.finish + 88, lat, yaw=hadap_pembalap(T, T.finish + 88, lat, 150), cek=False)
    T.taruh("papan_alun", T.finish - 55, -(e + 5), yaw=hadap_pembalap(T, T.finish - 55, -(e + 5), 45), cek=False)
    T.taruh("gedung_merdeka", braga1 + 55, e + 9.5)
    alun = lambda s, sisi: sisi < 0 and s > T.finish - 170
    deco = ["braga_roti", "braga_galeri", "braga_kopi", "braga_kafe"]
    for baris, langkah in ((e + 4.4, 8.8), (e + 13.0, 12.0)):
        s = 6.0
        while s < L - 6:
            for sisi in (-1, 1):
                di_braga = braga0 < s < braga1
                if alun(s, sisi):
                    continue
                if di_braga and baris < e + 8 and rng.random() < 0.12:
                    T.taruh("lukisan", s, sisi * (e + 2.6))
                elif baris < e + 8 or di_braga or rng.random() < 0.55:
                    T.taruh(rng.choice(deco), s, sisi * baris)
                else:
                    T.taruh("pohon", s, sisi * (baris + rng.uniform(-2, 3)), skala=rng.uniform(1.0, 1.5))
            s += langkah
    for s in np.arange(10, L - 8, 21.0):
        for sisi in (-1, 1):
            u = s + (sisi > 0) * 10
            x, z = T.titik(u, sisi * (e + 0.7))[:2]
            if T.jarak_jalan(x, z) > e + 0.45 and not T.zona_banner(u, sisi * (e + 0.7)):
                T.taruh("lampu_braga", u, sisi * (e + 0.7), yaw=T.hadap(u), tumpuk=True, cek=False)
            if braga0 < u < braga1 or u > T.finish - 170:
                for k in (5.0, 10.5, 16.0):     # deretan bola batu
                    if rng.random() < 0.8:
                        T.taruh("bola", u + k, sisi * (e + 0.45), tumpuk=True)
    for s in np.arange(braga0 + 60, braga1 - 20, 34.0):
        di_jalan(T, "gantung", s)


# ====================================================================== AGRESIF (Losari)
def atlas_pesisir():
    A = Atlas()
    rng = random.Random(10)
    # --- tidak menyala
    for nama, cat in (("dinding_ungu", (92, 70, 130)), ("dinding_tosca", (36, 110, 122)),
                      ("dinding_koral", (188, 86, 96)), ("dinding_navy", (42, 54, 100))):
        def fasad(d, cat=cat):
            for x in (14, 98, 182):
                d.rectangle([x, 22, x + 60, 100], fill=(24, 30, 56, 255), outline=(236, 226, 230, 255), width=4)
                d.line([x + 30, 22, x + 30, 100], fill=(236, 226, 230, 255), width=3)
                d.rectangle([x - 4, 76, x + 64, 82], fill=(236, 226, 230, 255))
            d.rectangle([0, 0, 256, 8], fill=tuple(c // 2 for c in cat) + (255,))
        petak(A, nama, 256, 128, cat, 61, fasad)

    def laut(d):
        for _ in range(420):
            x, y = rng.randrange(-20, 256), rng.randrange(256)
            d.line([x, y, x + rng.randrange(8, 34), y], width=2,
                   fill=rng.choice([(46, 92, 140), (64, 120, 160), (150, 90, 150), (238, 124, 128), (28, 60, 104)]) + (255,))
    petak(A, "laut", 256, 256, (36, 74, 118), 62, laut, 5)
    for nama, cat in (("atap", (60, 52, 84)), ("batu", (188, 178, 170)), ("hitam", (26, 24, 34)),
                      ("kayu", (122, 78, 48)), ("batang", (120, 98, 80)), ("putih", (236, 232, 236)),
                      ("pink", (232, 44, 130)), ("oranye", (240, 118, 30)), ("kubah_merah", (204, 60, 36)),
                      ("kubah_kuning", (246, 178, 40))):
        warna_polos(A, nama, cat, 63)
    chevron(A, "chevron", (226, 30, 120), (255, 255, 255))

    def daun(d):
        for i in range(6, 250, 7):
            t = i / 256
            for arah in (-1, 1):
                d.line([i, 40, i + 22, 40 + arah * 36 * math.sin(math.pi * min(0.95, t + 0.05))],
                       fill=(30 + rng.randrange(30), 96 + rng.randrange(40), 60, 255), width=5)
        d.line([0, 40, 250, 40], fill=(120, 130, 70, 255), width=5)
    poligon_cut(A, "daun", 256, 80, daun)

    def pagar(d):
        d.rectangle([0, 4, 255, 14], fill=(236, 232, 236, 255))
        d.rectangle([0, 52, 255, 58], fill=(236, 232, 236, 255))
        for x in range(6, 256, 30):
            d.rectangle([x, 4, x + 6, 80], fill=(236, 232, 236, 255))
    poligon_cut(A, "pagar", 256, 80, pagar)

    def layar(d):   # layar pinisi: dua tiang, tujuh layar
        d.line([96, 0, 96, 190], fill=(92, 60, 40, 255), width=5)
        d.line([164, 14, 164, 190], fill=(92, 60, 40, 255), width=5)
        krem = (244, 230, 204, 255)
        for x, atas, lebar in ((96, 20, 54), (164, 36, 48)):
            d.polygon([(x + 4, atas + 40), (x + lebar, atas + 150), (x + 4, atas + 150)], fill=krem)
            d.polygon([(x + 4, atas), (x + 30, atas + 38), (x + 4, atas + 34)], fill=krem)
        for ujung, y in ((2, 176), (24, 184), (50, 186)):
            d.polygon([(92, 12), (ujung, y), (ujung + 30, y)], fill=krem)
    poligon_cut(A, "layar", 256, 192, layar)

    mulai_glow(A)   # ---------------- di bawah ini menyala (neon)
    for nama, latar, label, warna in (("toko_coto", (52, 10, 40), "COTO MAKASSAR", (255, 90, 190)),
                                      ("toko_ijo", (6, 44, 40), "ES PISANG IJO", (110, 255, 170)),
                                      ("toko_hotel", (14, 16, 60), "HOTEL LOSARI PUTRI", (90, 224, 255)),
                                      ("toko_seafood", (56, 24, 6), "IKAN BAKAR 10", (255, 186, 60))):
        im, d = A.kotak(nama, 256, 128, (38, 30, 52, 255))
        d.rectangle([0, 0, 256, 38], fill=latar + (255,))
        d.rectangle([2, 2, 253, 36], outline=warna + (255,), width=3)
        teks(d, (0, 0, 256, 38), label, warna + (255,), 24)
        for x in (10, 92, 174):
            d.rectangle([x, 46, x + 72, 124], fill=(250, 196, 130, 255), outline=warna + (255,), width=4)
            d.line([x + 36, 46, x + 36, 124], fill=(70, 44, 60, 255), width=4)
            d.rectangle([x + 4, 100, x + 68, 120], fill=(120, 70, 74, 255))
        A.pasang(nama, im)

    def huruf(nama, tulisan, w, h, warna, tepi):   # huruf raksasa berdiri (alpha-cut)
        def gambar(d):
            from buat_arena_raja import font
            px = h
            while d.textlength(tulisan, font=font(px)) > w - 16:
                px -= 2
            d.text((w / 2, h / 2), tulisan, font=font(px), anchor="mm", fill=warna + (255,),
                   stroke_width=4, stroke_fill=tepi + (255,))
        poligon_cut(A, nama, w, h, gambar)
    huruf("huruf_losari", "PANTAI LOSARI", 768, 96, (240, 40, 60), (255, 236, 236))
    huruf("huruf_city", "MAKASSAR", 512, 96, (255, 252, 250), (232, 44, 130))
    papan(A, "gapura", 512, 96, (44, 12, 62), ["PANTAI LOSARI", "MAKASSAR • NEON KOTA"], (255, 132, 210), (80, 230, 255))
    papan(A, "putri", 256, 96, (20, 8, 40), ["PUTRI #10", "JANGAN MEPET!"], (255, 90, 180), (90, 230, 255))
    papan(A, "epe", 256, 64, (130, 40, 20), ["PISANG EPE"], (255, 228, 150), (255, 190, 60))
    warna_polos(A, "neon_pink", (255, 72, 180), 64)
    warna_polos(A, "neon_biru", (70, 228, 255), 65)
    warna_polos(A, "jendela", (255, 200, 120), 66)
    return A


def prefab_pesisir(A):
    P, baru = pembuat(A)
    for nama, fas, toko in (("neon_coto", "dinding_ungu", "toko_coto"), ("neon_ijo", "dinding_tosca", "toko_ijo"),
                            ("neon_hotel", "dinding_navy", "toko_hotel"), ("neon_seafood", "dinding_koral", "toko_seafood")):
        a, b = baru(nama, 4.8)
        tinggi = 10.0 if nama == "neon_hotel" else 6.8
        for m in (a, b):
            m.sisi(toko, (0, 1.7, -3), 8.4, 3.4, (0, 0, -1))
            m.sisi(fas, (0, (3.4 + tinggi) / 2, -3), 8.4, tinggi - 3.4, (0, 0, -1))
            for s in (-1, 1):
                m.sisi(fas, (s * 4.2, tinggi / 2, 0), 6, tinggi, (s, 0, 0))
            m.datar("atap", 0, tinggi, 0, 8.4, 6)
        a.sisi(fas, (0, tinggi / 2, 3), 8.4, tinggi, (0, 0, 1))
        a.kotak("neon_pink" if nama in ("neon_coto", "neon_seafood") else "neon_biru", 0, tinggi, -2.9, 8.4, 0.18, 0.18)
    a, b = baru("laut", 0.0)
    for m in (a, b):
        m.datar("laut", 0, -0.04, 0, 24, 24)
    a, b = baru("kelapa", 1.0)
    a.tabung("batang", 0, 0, 0, 0.24, 0.13, 7.4, 5)
    u0, v0, u1, v1 = A.uv["daun"]
    for i in range(6):
        s = math.pi * 2 * i / 6 + 0.3
        c, sn = math.cos(s), math.sin(s)
        sx, sz = -sn * 0.9, c * 0.9
        a.tri(1, [(-sx * .3, 7.4, -sz * .3), (c * 3.4 - sx, 5.7, sn * 3.4 - sz), (c * 3.4 + sx, 5.7, sn * 3.4 + sz),
                  (sx * .3, 7.4, sz * .3)], [(u0, v0), (u1, v0), (u1, v1), (u0, v1)], (0, 1, 0))
    b.silang("batang", 0, 0, 0, 0.35, 7.0, 1)
    for s in (0, math.pi / 2):
        b.sisi("daun", (0, 7.3, 0), 6.4, 2.4, (math.sin(s), 0, -math.cos(s)), cut=1)
    for nama, neon in (("lampu_pink", "neon_pink"), ("lampu_biru", "neon_biru")):
        a, b = baru(nama, 0.3)
        a.tabung("putih", 0, 0, 0, 0.14, 0.08, 5.0, 4)
        a.kotak(neon, 0, 5.0, 0, 0.55, 0.9, 0.55)
        b.sisi("putih", (0, 2.5, 0), 0.16, 5.0, (0, 0, -1))
        b.sisi(neon, (0, 5.45, 0), 0.55, 0.9, (0, 0, -1))
    a, b = baru("pagar_laut", 2.0)
    for m in (a, b):
        m.sisi("pagar", (0, 0.55, 0), 4.0, 1.1, (0, 0, -1), cut=1)
    a, b = baru("barrier", 1.0)                                  # pembatas rapat pink-putih: "pemblok"
    a.kotak("pink", 0, 0, 0, 2.6, 0.8, 0.45, atas="putih")
    b.sisi("pink", (0, 0.4, -0.22), 2.6, 0.8, (0, 0, -1))
    a, b = baru("epe", 2.0)
    for m in (a, b):
        m.pelana("oranye", "oranye", 3.0, 2.0, 2.2, 0.7, 0.2, segitiga=False)
        m.sisi("epe", (0, 2.1, -1.25), 2.8, 0.7, (0, 0, -1))
        m.kotak("kayu", 0, 0.4, 0, 2.6, 0.8, 1.2)
    for x in (-1.4, 1.4):
        a.kotak("hitam", x, 0, -0.9, 0.08, 2.2, 0.08, tutup=False)
        a.kotak("hitam", x, 0, 0.9, 0.08, 2.2, 0.08, tutup=False)
    a, b = baru("pinisi", 9.0)
    for m in (a, b):
        # lambung: dua sisi miring + geladak
        m.poly("kayu", [(-6, 0, -1.4), (-9, 2.4, -2.2), (9, 2.8, -2.2), (6, 0, -1.4)], (0, -0.3, -0.95))
        m.poly("kayu", [(6, 0, 1.4), (9, 2.8, 2.2), (-9, 2.4, 2.2), (-6, 0, 1.4)], (0, -0.3, 0.95))
        m.datar("putih", 0, 2.4, 0, 15, 4.0)
        m.sisi("layar", (0, 9.6, 0), 19, 14.4, (0, 0, -1), cut=1)
    a.sisi("layar", (0, 9.6, 0.05), 19, 14.4, (0, 0, 1), cut=1)
    a, b = baru("masjid99", 30.0)                                # Masjid 99 Kubah (bentuk sederhana) di atas laut
    for m in (a, b):
        m.kotak("batu", 0, 0, 0, 56, 3, 22, atas="putih")
        m.kotak("putih", 0, 3, 0, 40, 6, 14)
        m.sisi("jendela", (0, 5.6, -7.05), 36, 2.4, (0, 0, -1))
    def kubah(m, x, y, z, r, cat, seg):
        m.tabung(cat, x, y, z, r, r * 0.82, r * 0.6, seg)
        m.tabung(cat, x, y + r * 0.6, z, r * 0.82, 0.05, r * 0.85, seg)
    kubah(a, 0, 9, 0, 6.0, "kubah_merah", 8)
    kubah(b, 0, 9, 0, 6.0, "kubah_merah", 5)
    for i, x in enumerate((-16, -9.5, 9.5, 16)):
        kubah(a, x, 9, -2, 3.0, "kubah_kuning" if i % 3 else "kubah_merah", 6)
        kubah(b, x, 9, -2, 3.0, "kubah_kuning", 4)
    for x in range(-24, 25, 8):
        kubah(a, x, 3, -9, 1.5, "kubah_kuning" if x % 16 else "kubah_merah", 4)
    for nama, w, h, alas in (("huruf_losari", 28.0, 3.5, 1.3), ("huruf_city", 19.0, 3.56, 1.3)):
        a, b = baru(nama, 0.0)
        for m in (a, b):
            m.sisi(nama, (0, alas + h / 2, 0), w, h, (0, 0, -1), cut=1)
        a.kotak("putih", 0, 0, 0.1, w, alas, 0.7)
    a, b = baru("papan_putri", 1.6)
    for m in (a, b):
        m.sisi("putri", (0, 2.1, 0), 3.8, 1.45, (0, 0, -1))
    a.sisi("hitam", (0, 2.1, 0.02), 3.8, 1.45, (0, 0, 1))
    for x in (-1.5, 1.5):
        a.kotak("hitam", x, 0, 0.1, 0.12, 1.4, 0.12, tutup=False)
    a, b = baru("gapura", 0.0)
    for m in (a, b):
        for s in (-1, 1):
            m.kotak("neon_biru" if s < 0 else "neon_pink", s * 8.0, 0, 0, 0.55, 5.8, 0.55)
        m.sisi("gapura", (0, 6.6, -0.2), 17.0, 2.4, (0, 0, -1))
        m.sisi("gapura", (0, 6.6, 0.2), 17.0, 2.4, (0, 0, 1))
    prefab_chevron(baru, 2.8, 1.4)
    return P


def tata_pesisir(T, rng):
    L, e = T.cum[-1], T.tepi
    utara = cari_s(T, -235, 945)                         # ujung utara: Jalan Ujung Pandang
    for s in (T.start + 140, T.finish + 2):
        di_jalan(T, "gapura", s)
    # laut di sisi barat (kiri saat ke utara), petak 24 m sejajar sumbu supaya tidak saling tumpuk
    pts = T.dense[: int(utara / 2)]
    laut_z = []
    for cz in np.arange(-1236, 805, 24.0):
        dekat = pts[np.abs(pts[:, 1] - cz) < 30]
        if not len(dekat):
            continue
        tepi_x = float(dekat[:, 0].min()) - e - 9.0
        x1 = math.floor((tepi_x - 12) / 24) * 24
        laut_z.append((cz, tepi_x))
        for k in range(9):
            cx = x1 - k * 24
            if T.jarak_jalan(cx, cz) > e + 17.5:
                T.isi.append(("laut", float(cx), 0.0, float(cz), 0.0, 1.0))
    # landmark di laut & anjungan
    tengah = cari_s(T, 120, 20, 0, utara)
    x, z = T.titik(tengah + 170, -(e + 105))[:2]
    T.isi.append(("masjid99", x, 0.0, z, hadap_pembalap(T, tengah + 170, -(e + 105), 230) % 360, 1.0))
    for nama, s in (("huruf_losari", tengah), ("huruf_city", tengah + 95)):
        T.taruh(nama, s, -(e + 6.5), yaw=hadap_pembalap(T, s, -(e + 6.5), 42), cek=False)
    for i, s in enumerate(np.arange(tengah - 560, utara - 120, 170.0)):
        lat = -(e + 42 + (i % 3) * 14)
        x, z = T.titik(s, lat)[:2]
        if abs(s - tengah - 170) > 110 and T.jarak_jalan(x, z) > e + 30:
            T.isi.append(("pinisi", x, 0.0, z, (T.hadap(s) + 70 + (i % 2) * 40) % 360, 1.0))
    T.marka_tikungan()
    for i, (s, d) in enumerate(T.tikungan()):
        luar = -1 if d > 0 else 1
        for ds in range(-12, 13, 3):
            T.taruh("barrier", s + ds, luar * (e + 0.5), yaw=T.hadap(s + ds) + 90, tumpuk=True)
    for s in np.arange(T.start + 260, T.finish - 100, 420.0):
        T.taruh("papan_putri", s, e + 1.6, yaw=T.hadap(s), tumpuk=True)
    def di_huruf(s):    # pandangan ke huruf raksasa dibiarkan bersih
        return tengah - 48 < s < tengah + 12 or tengah + 52 < s < tengah + 106
    # promenade laut: pagar, kelapa, lampu neon, gerobak pisang epe
    for s in np.arange(6, utara - 20, 4.0):
        if T.jarak_jalan(*T.titik(s, -(e + 5.0))[:2]) > e + 4.4:
            T.taruh("pagar_laut", s, -(e + 8.4), yaw=T.hadap(s) - 90, tumpuk=True)
    for i, s in enumerate(np.arange(14, utara - 20, 15.0)):
        if di_huruf(s):
            continue
        T.taruh("kelapa", s, -(e + 3.4), skala=rng.uniform(.85, 1.15), tumpuk=True)
        if i % 3 == 1:
            T.taruh("epe", s + 7, -(e + 4.0), tumpuk=True)
    for i, s in enumerate(np.arange(8, L - 8, 18.0)):
        for sisi in (-1, 1):
            x, z = T.titik(s, sisi * (e + 0.9))[:2]
            if T.jarak_jalan(x, z) > e + 0.5 and not (sisi < 0 and di_huruf(s)) and not T.zona_banner(s, sisi * (e + 0.9)):
                T.taruh("lampu_pink" if (i + (sisi > 0)) % 2 else "lampu_biru", s, sisi * (e + 0.9), tumpuk=True, cek=False)
    toko = ["neon_coto", "neon_ijo", "neon_hotel", "neon_seafood"]

    def di_laut(x, z):
        return any(abs(z - cz) < 24 and x < bx + 2 for cz, bx in laut_z)
    for baris, langkah in ((e + 4.8, 8.8), (e + 14.0, 12.5)):
        s = 6.0
        while s < L - 6:
            for sisi in (-1, 1):
                if s < utara and sisi < 0:
                    continue                                 # sisi laut dibiarkan terbuka
                x, z = T.titik(s, sisi * baris)[:2]
                if di_laut(x, z):
                    continue
                if baris < e + 8 or rng.random() < 0.6:
                    T.taruh(rng.choice(toko), s, sisi * baris)
                else:
                    T.taruh("kelapa", s, sisi * baris, skala=rng.uniform(.9, 1.2))
            s += langkah


# ====================================================================== tekstur
def tek_jalan(tema, setengah, bahu):
    W, H = 512, 1024   # lebar = jalan + bahu; tinggi = 20 m
    total = 2 * (setengah + bahu)
    X = lambda m: int((m + setengah + bahu) / total * W)
    rng = random.Random(11 if tema == "drift" else 10)
    if tema == "drift":    # batu andesit (sett) khas Braga + jejak ban drift
        im = Image.new("RGB", (W, H), (150, 120, 104))
        d = ImageDraw.Draw(im)
        d.rectangle([X(-setengah), 0, X(setengah), H], fill=(50, 46, 50))
        for baris, y in enumerate(range(0, H, 32)):
            x = X(-setengah) - (baris % 2) * 20
            while x < X(setengah):
                v = rng.randrange(-9, 12)
                d.rectangle([max(x, X(-setengah)) + 2, y + 2, min(x + 40, X(setengah)) - 2, y + 30], fill=(76 + v, 70 + v, 72 + v))
                x += 40
        jejak = Image.new("L", (W, H), 0)
        g = ImageDraw.Draw(jejak)
        for _ in range(7):   # busur jejak ban, periodik di sumbu v
            x0, amp, fasa = rng.uniform(-3.2, 3.2), rng.uniform(0.6, 1.8), rng.uniform(0, 6.28)
            for roda in (0.0, 0.9):
                p = [(X(x0 + roda + amp * math.sin(2 * math.pi * y / H + fasa)), y) for y in range(0, H + 1, 16)]
                g.line(p, fill=rng.randrange(75, 140), width=9)
        im = Image.composite(Image.new("RGB", (W, H), (16, 14, 18)), im, jejak.filter(ImageFilter.GaussianBlur(2)))
        d = ImageDraw.Draw(im)
        for y in range(0, H, 128):   # kerb oranye-putih
            for x in (-setengah, setengah - 0.35):
                d.rectangle([X(x), y, X(x + 0.35), y + 63], fill=(232, 110, 28))
                d.rectangle([X(x), y + 64, X(x + 0.35), y + 127], fill=(236, 228, 214))
        return derau(im, 8, 71)
    im = Image.new("RGB", (W, H), (176, 150, 150))
    d = ImageDraw.Draw(im)
    d.rectangle([X(-setengah), 0, X(setengah), H], fill=(46, 44, 60))
    im = derau(im, 13, 72)
    d = ImageDraw.Draw(im)
    for x, c in ((-setengah + 0.15, (80, 224, 255)), (setengah - 0.3, (255, 76, 176))):
        d.rectangle([X(x), 0, X(x + 0.15), H], fill=c)
    for y in range(0, H, 256):
        d.rectangle([X(-0.08), y, X(0.08), y + 130], fill=(244, 240, 244))
    for x in (-setengah / 2 - 0.7, -setengah / 2 + 0.7, setengah / 2 - 0.7, setengah / 2 + 0.7):  # alur ban
        d.rectangle([X(x - 0.16), 0, X(x + 0.16), H], fill=(36, 34, 48))
    return im


def tek_tanah(tema):
    rng = random.Random(11 if tema == "drift" else 10)
    latar, nat = ((146, 118, 104), (108, 86, 78)) if tema == "drift" else ((164, 140, 148), (120, 100, 116))
    im = Image.new("RGB", (256, 256), latar)
    d = ImageDraw.Draw(im)
    for y in range(0, 256, 32):
        d.line([0, y, 256, y], fill=nat, width=2)
        for x in range((y // 32 % 2) * 32, 256, 64):
            d.line([x, y, x, y + 32], fill=nat, width=2)
    return derau(im, 10, rng.randrange(1000))


def tek_langit(tema):
    W, H = 1024, 512
    atas, cakr, bawah, awan = ((56, 44, 100), (255, 150, 70), (84, 58, 56), (255, 190, 130)) if tema == "drift" \
        else ((26, 30, 92), (255, 110, 140), (44, 50, 92), (255, 160, 190))
    v = np.linspace(0, 1, H)
    col = np.zeros((H, 3))
    for i in range(H):
        t = v[i]
        if t < 0.5:
            k = (t / 0.5) ** 1.8
            col[i] = np.array(atas) * (1 - k) + np.array(cakr) * k
        else:
            k = min(1, (t - 0.5) / 0.07)
            col[i] = np.array(cakr) * (1 - k) + np.array(bawah) * k
    a = np.repeat(col[:, None, :], W, 1)
    rng = np.random.default_rng(111 if tema == "drift" else 110)
    n = np.zeros((H, W))
    for skala, bobot in ((8, .55), (24, .3), (72, .15)):
        g = rng.random((skala // 2 + 2, skala))
        g[:, -1] = g[:, 0]
        n += bobot * np.array(Image.fromarray((g * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC)) / 255.0
    m = np.clip((n - 0.48) * 3.2, 0, 1) * np.clip((0.48 - v)[:, None] * 7, 0, 1)
    a = a * (1 - m[..., None] * 0.75) + np.array(awan) * m[..., None] * 0.75
    if tema == "pesisir":   # matahari terbenam di atas laut (barat)
        yy, xx = np.mgrid[0:H, 0:W]
        # u = 0.5 - azimut/2pi (azimut dari +Z ke +X); barat = azimut -90 derajat -> u = 0.75
        r = np.hypot(xx - 0.75 * W, (yy - 0.472 * H) * 1.0)
        cahaya = np.clip(1 - r / 130, 0, 1)[..., None] ** 2
        a = a + cahaya * np.array((110, 90, 30))
        piring = (r < 20) & (yy < 0.5 * H)
        a[piring] = (255, 224, 150)
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


TEMA = {"drift": (atlas_drift, prefab_drift, tata_drift), "pesisir": (atlas_pesisir, prefab_pesisir, tata_pesisir)}
