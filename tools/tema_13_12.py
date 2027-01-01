"""Tema arena Raja #13 (hairpin, Malioboro malam) dan #12 (top speed, IKN siang).
Dipakai oleh buat_arena_raja.py. Segitiga untuk bentuk, tekstur untuk detail/livery."""
import math, random
from PIL import Image, ImageDraw, ImageFilter
import numpy as np
from buat_arena_raja import AT, Atlas, Mesh, teks, derau, warna_polos, chevron, papan, sampel

GLOW_Y = 576   # baris atlas mulai di sini = menyala sendiri (shader: uv.y < 1 - GLOW_Y/AT)


def mulai_glow(A):
    assert A.y + A.h <= GLOW_Y, "atlas non-glow menabrak area glow (%d)" % (A.y + A.h)
    A.x, A.y, A.h = 0, GLOW_Y, 0


def poligon_cut(A, nama, w, h, gambar):
    im, d = A.kotak(nama, w, h, (0, 0, 0, 0))
    gambar(d)
    A.pasang(nama, im)


# ====================================================================== HAIRPIN
def atlas_hairpin():
    A = Atlas()
    rng = random.Random(13)
    # lantai atas ruko (tidak menyala): jendela krepyak khas bangunan lama
    for nama, cat in (("atas_krem", (204, 184, 142)), ("atas_putih", (206, 204, 196)),
                      ("atas_hijau", (96, 140, 116)), ("atas_bata", (156, 84, 66))):
        im, d = A.kotak(nama, 256, 128, cat + (255,))
        for x in (16, 100, 184):
            d.pieslice([x, 12, x + 56, 60], 180, 360, fill=(70, 52, 40, 255), outline=(232, 224, 204, 255), width=4)
            d.rectangle([x, 36, x + 56, 108], fill=(52, 84, 66, 255), outline=(232, 224, 204, 255), width=4)
            d.line([x + 28, 36, x + 28, 108], fill=(232, 224, 204, 255), width=3)
            for y in range(46, 104, 9):
                d.line([x + 6, y, x + 50, y], fill=(30, 52, 40, 255), width=2)
        d.rectangle([0, 112, 256, 128], fill=tuple(c - 40 for c in cat) + (255,))
        A.pasang(nama, derau(im, 7, 31))
    for nama, cat in (("genteng", (150, 74, 52)), ("seng", (88, 94, 104))):
        im, d = A.kotak(nama, 128, 128, cat + (255,))
        for y in range(0, 128, 16):
            d.line([0, y, 128, y], fill=tuple(c // 2 for c in cat) + (255,), width=3)
        for x in range(0, 128, 12):
            d.line([x, 0, x, 128], fill=tuple(min(255, c + 30) for c in cat) + (255,), width=2)
        A.pasang(nama, derau(im, 9, 32))
    for nama, cat in (("kayu", (96, 62, 38)), ("batu", (118, 116, 112)), ("hitam", (24, 24, 28)),
                      ("terpal", (36, 82, 150)), ("hijau_tua", (30, 72, 58))):
        warna_polos(A, nama, cat, 33)

    def andong(d):   # kuda + kereta, menghadap kiri
        c = (106, 66, 40, 255)
        d.ellipse([34, 56, 112, 100], fill=c)
        d.polygon([(40, 70), (20, 28), (34, 18), (62, 62)], fill=c)
        d.polygon([(22, 22), (2, 48), (14, 56), (36, 36)], fill=c)
        for x in (44, 60, 90, 102):
            d.line([x, 92, x - 4, 150], fill=c, width=8)
        d.line([108, 70, 128, 120], fill=(40, 30, 24, 255), width=7)
        d.line([100, 78, 150, 92], fill=(60, 44, 30, 255), width=5)
        d.rectangle([146, 62, 238, 112], fill=(30, 94, 64, 255), outline=(232, 190, 60, 255), width=5)
        d.rectangle([140, 20, 246, 36], fill=(150, 30, 30, 255), outline=(232, 190, 60, 255), width=3)
        for x in (152, 232):
            d.line([x, 34, x, 64], fill=(232, 190, 60, 255), width=5)
        for x in (160, 222):
            d.ellipse([x - 32, 90, x + 32, 154], outline=(232, 190, 60, 255), width=6)
            for k in range(8):
                a = k * math.pi / 4
                d.line([x, 122, x + 30 * math.cos(a), 122 + 30 * math.sin(a)], fill=(232, 190, 60, 255), width=3)

    def becak(d):
        for x in (34, 124):
            d.ellipse([x - 28, 66, x + 28, 122], outline=(20, 20, 22, 255), width=8)
            d.ellipse([x - 5, 89, x + 5, 99], fill=(180, 180, 184, 255))
        d.polygon([(6, 30), (60, 46), (60, 92), (14, 92)], fill=(190, 36, 36, 255))
        d.arc([2, 4, 84, 84], 180, 300, fill=(240, 196, 60, 255), width=12)
        d.line([58, 80, 124, 94], fill=(20, 20, 22, 255), width=7)
        d.line([104, 40, 124, 94], fill=(20, 20, 22, 255), width=7)
        d.line([88, 40, 112, 38], fill=(20, 20, 22, 255), width=7)

    def pohon(d):
        d.rectangle([56, 112, 72, 192], fill=(82, 62, 44, 255))
        for _ in range(240):
            x, y = rng.gauss(64, 24), rng.gauss(72, 30)
            if ((x - 64) / 58) ** 2 + ((y - 72) / 66) ** 2 < 1:
                d.ellipse([x - 9, y - 7, x + 9, y + 7], fill=(34 + rng.randrange(26), 88 + rng.randrange(40), 50, 255))

    poligon_cut(A, "andong", 256, 160, andong)
    poligon_cut(A, "becak", 160, 128, becak)
    poligon_cut(A, "pohon", 128, 192, pohon)

    mulai_glow(A)   # ---------------- di bawah ini menyala
    for nama, latar, label, warna in (("toko_batik", (122, 30, 38), "BATIK SEKAR JAGAD", (255, 222, 120)),
                                      ("toko_bakpia", (24, 92, 70), "BAKPIA HANGAT 13", (255, 244, 214)),
                                      ("toko_hotel", (30, 48, 104), "HOTEL MELATI SINTA", (210, 232, 255)),
                                      ("toko_angkringan", (150, 84, 16), "ANGKRINGAN MAS JO", (255, 250, 230))):
        im, d = A.kotak(nama, 256, 128, (46, 32, 24, 255))
        d.rectangle([0, 0, 256, 34], fill=latar + (255,))
        teks(d, (0, 0, 256, 34), label, warna + (255,), 22)
        for x in (10, 92, 174):
            d.rectangle([x, 42, x + 72, 124], fill=(178, 130, 64, 255), outline=(80, 52, 30, 255), width=4)
            for i in range(5):
                bx = x + 8 + i * 12
                d.rectangle([bx, 58 + rng.randrange(20), bx + 9, 112],
                            fill=rng.choice([(110, 30, 30, 255), (40, 60, 90, 255), (90, 60, 20, 255), (30, 80, 60, 255)]))
        A.pasang(nama, im)
    papan(A, "gapura", 512, 96, (22, 74, 58), ["JALAN MALIOBORO", "SUGENG RAWUH • YOGYAKARTA"], (255, 226, 140), (232, 190, 60))
    papan(A, "lesehan", 256, 96, (170, 92, 20), ["LESEHAN GUDEG", "BU SINTA"], (255, 246, 220), (255, 214, 90))
    chevron(A, "chevron", (235, 180, 20), (14, 14, 20))

    def lampion(d):
        d.line([0, 6, 512, 6], fill=(60, 40, 30, 255), width=3)
        for i, x in enumerate(range(24, 512, 58)):
            c = [(255, 90, 50, 255), (255, 190, 50, 255), (255, 130, 40, 255)][i % 3]
            d.line([x, 6, x, 16], fill=(60, 40, 30, 255), width=2)
            d.ellipse([x - 17, 14, x + 17, 56], fill=c)
            d.rectangle([x - 8, 12, x + 8, 18], fill=(90, 50, 20, 255))
            d.rectangle([x - 8, 52, x + 8, 58], fill=(90, 50, 20, 255))
    poligon_cut(A, "lampion", 512, 64, lampion)

    def cermin(d):
        d.ellipse([2, 2, 93, 93], fill=(232, 110, 20, 255))
        d.ellipse([12, 12, 83, 83], fill=(150, 184, 214, 255))
        d.arc([22, 22, 72, 72], 180, 270, fill=(255, 255, 255, 255), width=7)
        d.polygon([(30, 70), (48, 50), (66, 70)], fill=(70, 84, 104, 255))
    poligon_cut(A, "cermin", 96, 96, cermin)
    warna_polos(A, "lentera", (255, 206, 112), 34)
    return A


def prefab_hairpin(A):
    P = {}

    def baru(nama, jari):
        P[nama] = (Mesh(A, 3), Mesh(A), jari)
        return P[nama][0], P[nama][1]

    for nama, atas, toko, atap in (("ruko_batik", "atas_krem", "toko_batik", "genteng"),
                                   ("ruko_bakpia", "atas_putih", "toko_bakpia", "genteng"),
                                   ("ruko_hotel", "atas_hijau", "toko_hotel", "seng"),
                                   ("ruko_angkringan", "atas_bata", "toko_angkringan", "genteng")):
        a, b = baru(nama, 4.6)
        for m in (a, b):   # muka = -Z
            m.sisi(toko, (0, 1.7, -3), 8, 3.4, (0, 0, -1))
            m.sisi(atas, (0, 5.0, -3), 8, 3.2, (0, 0, -1))
            for s in (-1, 1):
                m.sisi(atas, (s * 4, 3.3, 0), 6, 6.6, (s, 0, 0))
            m.pelana(atap, atas, 8, 6, 6.6, 1.6, 0.25, segitiga=m is a)
        a.sisi(atas, (0, 3.3, 3), 8, 6.6, (0, 0, 1))
        a.poly("terpal" if nama != "ruko_batik" else "genteng",   # kanopi emper
               [(-4, 2.2, -4.0), (-4, 2.5, -3.0), (4, 2.5, -3.0), (4, 2.2, -4.0)], (0, 0.95, -0.31))
    a, b = baru("lampu_malio", 0.5)
    for m in (a, b):
        m.kotak("lentera", 0, 4.0, 0, 0.55, 0.7, 0.55, atas="hijau_tua")
    a.tabung("hijau_tua", 0, 0, 0, 0.16, 0.08, 4.0, 4)
    a.tabung("hijau_tua", 0, 4.7, 0, 0.5, 0.02, 0.45, 4)
    b.sisi("hijau_tua", (0, 2, 0), 0.2, 4, (0, 0, -1))
    a, b = baru("andong", 1.9)
    for m in (a, b):
        m.sisi("andong", (0, 1.25, 0), 4.0, 2.5, (0, 0, -1), cut=1)
    a.sisi("andong", (0, 1.25, 0.9), 4.0, 2.5, (0, 0, -1), cut=1)
    a, b = baru("becak", 1.2)
    for m in (a, b):
        m.sisi("becak", (0, 0.85, 0), 2.2, 1.7, (0, 0, -1), cut=1)
    a.sisi("becak", (0, 0.85, 0.55), 2.2, 1.7, (0, 0, -1), cut=1)
    a, b = baru("lesehan", 2.6)
    for m in (a, b):
        m.pelana("terpal", "terpal", 4.4, 2.8, 2.2, 0.7, 0.2, segitiga=False)
        m.sisi("lesehan", (0, 1.95, -1.65), 4.0, 0.9, (0, 0, -1))
    a.kotak("kayu", 0, 0, 0, 3.4, 0.45, 1.6)
    for x in (-2.1, 2.1):
        for z in (-1.35, 1.35):
            a.kotak("hitam", x, 0, z, 0.1, 2.2, 0.1, tutup=False)
    a, b = baru("pohon", 1.4)
    a.silang("pohon", 0, 0, 0, 3.4, 5.2, 2)
    b.silang("pohon", 0, 0, 0, 3.4, 5.2, 1)
    a, b = baru("tugu", 2.4)
    for m, seg in ((a, 4), (b, 4)):
        m.kotak("atas_putih", 0, 0, 0, 2.8, 2.6, 2.8, samping="atas_putih")
        m.tabung("batu", 0, 2.6, 0, 1.1, 0.6, 8.5, seg)
        m.tabung("lentera", 0, 11.1, 0, 0.75, 0.02, 2.4, seg)
    a, b = baru("chevron", 1.3)
    for m in (a, b):
        m.sisi("chevron", (0, 1.5, 0), 2.4, 1.2, (0, 0, -1))
    a.sisi("hitam", (0, 1.5, 0.02), 2.4, 1.2, (0, 0, 1))
    for x in (-0.9, 0.9):
        a.kotak("hitam", x, 0, 0.1, 0.1, 0.95, 0.1, tutup=False)
    a, b = baru("chevron_kiri", 1.3)
    for m in (a, b):
        m.sisi("chevron_kiri", (0, 1.5, 0), 2.4, 1.2, (0, 0, -1))
    a.sisi("hitam", (0, 1.5, 0.02), 2.4, 1.2, (0, 0, 1))
    for x in (-0.9, 0.9):
        a.kotak("hitam", x, 0, 0.1, 0.1, 0.95, 0.1, tutup=False)
    a, b = baru("cermin", 0.6)   # cermin cembung tikungan buta
    for m in (a, b):
        m.sisi("cermin", (0, 2.9, 0), 1.3, 1.3, (0, 0, -1), cut=1)
    a.kotak("hitam", 0, 0, 0.05, 0.1, 2.4, 0.1, tutup=False)
    a, b = baru("lampion", 0.0)   # melintang di atas jalan
    for m in (a, b):
        m.sisi("lampion", (0, 6.0, 0), 13.6, 1.1, (0, 0, -1), cut=1)
    a, b = baru("gapura", 0.0)
    for m in (a, b):
        for s in (-1, 1):
            m.kotak("hijau_tua", s * 7.2, 0, 0, 0.7, 5.8, 0.7)
        m.sisi("gapura", (0, 6.3, -0.2), 14.4, 2.2, (0, 0, -1))
        m.sisi("gapura", (0, 6.3, 0.2), 14.4, 2.2, (0, 0, 1))
    return P


def tata_hairpin(T, rng):
    L, e = T.cum[-1], T.tepi

    def pusat(nama, s):
        (x, z), _ = sampel(T.p, T.cum, s)
        T.isi.append((nama, x, 0.0, z, T.hadap(s) % 360, 1.0))

    tik = T.tikungan()
    dekat_tik = lambda s, r: any(abs(s - q) < r for q, _ in tik)
    for s in (T.start + 110, T.finish + 2):
        pusat("gapura", s)
    for s in np.arange(T.start + 45, L - 20, 74.0):
        if not dekat_tik(s, 25) and abs(s - T.start - 110) > 25 and abs(s - T.finish) > 25:
            pusat("lampion", float(s))
    T.marka_tikungan()
    for i, (s, d) in enumerate(tik):
        luar = -1 if d > 0 else 1
        T.taruh("cermin", s + 7, luar * (e + 0.9), yaw=T.hadap(s - 8), tumpuk=True)
        if i % 4 == 1:
            T.taruh("tugu", s + 2, luar * (e + 7.0))
    ruko = ["ruko_batik", "ruko_bakpia", "ruko_hotel", "ruko_angkringan"]
    # deretan ruko rapat dekat jalan: ujung tikungan tertutup bangunan
    for baris in (e + 4.6, e + 13.5):
        s = 6.0
        while s < L - 6:
            for sisi in (-1, 1):
                if baris < e + 8 and rng.random() < 0.09:
                    T.taruh("lesehan", s, sisi * (e + 3.0))
                else:
                    T.taruh(rng.choice(ruko), s, sisi * baris)
            s += 8.6 if baris < e + 8 else 11.0
    for i, s in enumerate(np.arange(10, L - 8, 19.0)):
        for sisi in (-1, 1):
            if not T.zona_banner(s, sisi * (e + 0.6)):
                T.taruh("lampu_malio", s + (sisi > 0) * 9, sisi * (e + 0.6), tumpuk=True, cek=False) \
                    if T.jarak_jalan(*T.titik(s + (sisi > 0) * 9, sisi * (e + 0.6))[:2]) > e + 0.35 else None
        if i % 3 == 0:
            nama = ("andong", "becak", "pohon")[(i // 3) % 3]
            T.taruh(nama, s + 5, (1 if (i // 9) % 2 else -1) * (e + 1.9), yaw=(T.hadap(s + 5) + 90) % 360, tumpuk=True)


# ===================================================================== TOPSPEED
def atlas_topspeed():
    A = Atlas()
    rng = random.Random(12)
    for nama, kaca, sirip in (("kaca_biru", (70, 132, 178), (226, 232, 236)), ("kaca_tosca", (52, 140, 132), (232, 228, 214))):
        im, d = A.kotak(nama, 256, 320, kaca + (255,))
        for y in range(0, 320, 32):
            d.rectangle([0, y, 256, y + 5], fill=sirip + (255,))
            if y % 96 == 64:
                d.rectangle([0, y + 5, 256, y + 15], fill=(66, 134, 62, 255))   # taman vertikal
        for x in range(0, 256, 32):
            d.line([x, 0, x, 320], fill=tuple(c - 30 for c in kaca) + (255,), width=3)
        d.polygon([(30, 0), (90, 0), (20, 320), (0, 320), (0, 200)], fill=tuple(min(255, c + 34) for c in kaca) + (255,))
        A.pasang(nama, derau(im, 4, 41))
    for nama, cat in (("putih", (230, 232, 230)), ("beton", (166, 166, 160)), ("tanah_merah", (164, 82, 48)),
                      ("emas", (196, 156, 70)), ("perunggu", (86, 118, 100)), ("baja", (112, 122, 132)),
                      ("kuning", (236, 184, 24)), ("hitam", (30, 32, 36)), ("batang", (112, 96, 72)),
                      ("hijau", (52, 120, 56))):
        warna_polos(A, nama, cat, 42)
    papan(A, "gantry", 512, 128, (18, 70, 150), ["IKN NUSANTARA", "SUMBU KEBANGSAAN • KALIMANTAN TIMUR"], (255, 255, 255), (255, 255, 255))
    papan(A, "titik_nol", 256, 96, (235, 235, 228), ["TITIK NOL", "NUSANTARA"], (140, 20, 24), (196, 156, 70))
    for nama, isi in (("jarak500", "500 m"), ("jarak1", "GASPOL ▲")):
        papan(A, nama, 160, 96, (22, 110, 66), [isi], (255, 255, 255), (255, 255, 255))
    chevron(A, "chevron", (30, 90, 190), (255, 255, 255))
    im, d = A.kotak("bendera", 128, 96, (240, 240, 238, 255))
    d.rectangle([0, 0, 128, 48], fill=(206, 24, 34, 255))
    A.pasang("bendera", im)

    def hutan(d):   # rumpun rimba Kalimantan
        for _ in range(7):
            x = rng.randrange(30, 226)
            d.line([x, 256, x + rng.randrange(-8, 9), 90 + rng.randrange(60)], fill=(104, 88, 66, 255), width=7)
        for _ in range(900):
            x, y = rng.gauss(128, 58), rng.gauss(118, 52)
            if 14 < x < 242 and 8 < y < 240:
                d.ellipse([x - 11, y - 8, x + 11, y + 8],
                          fill=(20 + rng.randrange(44), 78 + rng.randrange(74), 34 + rng.randrange(22), 255))

    def emergen(d):   # pohon menjulang (ulin/meranti)
        d.polygon([(58, 256), (66, 60), (74, 60), (84, 256)], fill=(128, 108, 82, 255))
        for _ in range(240):
            x, y = rng.gauss(70, 24), rng.gauss(50, 22)
            if 8 < x < 120 and 6 < y < 100:
                d.ellipse([x - 9, y - 6, x + 9, y + 6], fill=(30 + rng.randrange(30), 100 + rng.randrange(60), 44, 255))

    def garuda(d):   # sayap Istana Garuda: bilah-bilah perunggu kehijauan
        for i in range(16):
            t = i / 15
            for s in (-1, 1):
                x = 256 + s * (14 + i * 15)
                atas = 150 - 132 * t ** 0.8
                d.polygon([(x - s * 7, 192), (x - s * 2, atas + 34), (x + s * 18, atas), (x + s * 10, 192)],
                          fill=(70 + i * 3, 122 + i * 2, 104 + i * 2, 255))
        d.polygon([(238, 192), (244, 50), (256, 22), (282, 34), (262, 46), (270, 60), (274, 192)], fill=(196, 156, 70, 255))

    def rangka(d):
        for y in range(0, 256, 32):
            d.line([2, y, 29, y + 32], fill=(236, 184, 24, 255), width=4)
            d.line([29, y, 2, y + 32], fill=(236, 184, 24, 255), width=4)
        d.rectangle([0, 0, 4, 255], fill=(236, 184, 24, 255))
        d.rectangle([27, 0, 31, 255], fill=(236, 184, 24, 255))

    poligon_cut(A, "hutan", 256, 256, hutan)
    poligon_cut(A, "emergen", 128, 256, emergen)
    poligon_cut(A, "garuda", 512, 192, garuda)
    poligon_cut(A, "rangka", 32, 256, rangka)
    assert A.y + A.h <= AT
    return A


def prefab_topspeed(A):
    P = {}

    def baru(nama, jari):
        P[nama] = (Mesh(A, 3), Mesh(A), jari)
        return P[nama][0], P[nama][1]

    a, b = baru("hutan", 4.0)
    a.silang("hutan", 0, 0, 0, 10, 10, 2)
    b.silang("hutan", 0, 0, 0, 10, 10, 1)
    a, b = baru("emergen", 2.5)
    a.silang("emergen", 0, 0, 0, 8, 17, 2)
    b.silang("emergen", 0, 0, 0, 8, 17, 1)
    a, b = baru("tebing", 5.0)
    for m, nx in ((a, 10), (b, 4)):     # gundukan tanah berbatu yang tidak rata
        rng = random.Random(77)
        baris = ((-2.5, 0.0), (-1.2, 1.5), (0.2, 2.6), (1.6, 3.1), (4.2, 2.4), (5.4, 0.0))
        titik = []
        for i in range(nx + 1):
            t = i / nx
            ujung = math.sin(math.pi * (0.06 + 0.88 * t)) ** 0.5
            titik.append([(-7.5 + 15 * t + (rng.uniform(-.5, .5) if 0 < i < nx else 0),
                           y * ujung * rng.uniform(0.75, 1.2),
                           z + (rng.uniform(-.45, .45) if y else 0)) for z, y in baris])
        for i in range(nx):
            for k in range(len(baris) - 1):
                q = [titik[i][k], titik[i][k + 1], titik[i + 1][k + 1], titik[i + 1][k]]
                u = np.subtract(q[1], q[0]); v = np.subtract(q[3], q[0])
                n = np.cross(u, v); n = n / (np.linalg.norm(n) + 1e-9)
                m.poly("hijau" if k >= 3 else "tanah_merah", q, tuple(float(c) for c in n))
    for nama, kaca, t in (("menara_biru", "kaca_biru", 32), ("menara_tosca", "kaca_tosca", 22)):
        a, b = baru(nama, 10.0)
        for m in (a, b):
            m.kotak(kaca, 0, 0, 0, 15, t, 12, atas="putih")
        a.kotak("putih", 0, t, 0, 9, 1.6, 7)
    a, b = baru("rel", 3.0)   # guardrail
    for m in (a, b):
        m.sisi("baja", (0, 0.7, 0), 6.0, 0.36, (0, 0, -1))
    for x in (-2, 2):
        a.kotak("hitam", x, 0, 0.1, 0.12, 0.7, 0.12, tutup=False)
    a, b = baru("lampu_surya", 0.3)
    a.tabung("putih", 0, 0, 0, 0.18, 0.1, 9, 4)
    a.kotak("putih", 0, 8.8, -1.0, 0.2, 0.2, 2.2)
    a.datar("hitam", 0, 9.4, 0, 1.6, 0.9)
    b.sisi("putih", (0, 4.5, 0), 0.25, 9, (0, 0, -1))
    a, b = baru("bendera", 0.3)
    for m in (a, b):
        m.sisi("bendera", (0.9, 6.1, 0), 1.8, 1.2, (0, 0, -1))
        m.sisi("baja", (0, 3.4, 0), 0.14, 6.8, (0, 0, -1))
    a, b = baru("crane", 3.0)
    for m in (a, b):
        m.sisi("rangka", (0, 20, 0), 2.4, 40, (0, 0, -1), cut=1)
        m.kotak("kuning", 7, 40, 0, 26, 1.0, 1.0)
        m.kotak("beton", -4.5, 38.4, 0, 3, 1.6, 1.4)
    a.sisi("rangka", (0, 20, 0), 2.4, 40, (1, 0, 0), cut=1)
    a, b = baru("garuda", 28.0)
    for m in (a, b):
        m.kotak("putih", 0, 0, 0, 52, 5, 16, samping="beton")
        m.kotak("kaca_tosca", 0, 5, 0, 34, 6, 11, atas="putih")
        m.sisi("garuda", (0, 23, 1.0), 66, 25, (0, 0, -1), cut=1)
    a.kotak("putih", 0, 0, -11, 24, 1.4, 6)
    for x in range(-15, 16, 6):
        a.kotak("putih", x, 5, -6.5, 0.9, 6, 0.9, tutup=False)
    a, b = baru("titik_nol", 4.0)
    for m in (a, b):
        m.tabung("beton", 0, 0, 0, 3.6, 3.0, 0.8, 8 if m is a else 5, tutup=True)
        m.sisi("titik_nol", (0, 2.2, -1.4), 5.0, 1.9, (0, 0, -1))
        m.tabung("emas", 0, 0.8, 0, 0.7, 0.05, 9, 4)
    a, b = baru("gantry", 0.0)
    for m in (a, b):
        for s in (-1, 1):
            m.kotak("baja", s * 11.0, 0, 0, 0.6, 7.6, 0.6)
        m.sisi("gantry", (0, 7.4, -0.35), 21.4, 3.0, (0, 0, -1))
        m.sisi("gantry", (0, 7.4, 0.35), 21.4, 3.0, (0, 0, 1))
    for nama in ("jarak500", "jarak1"):
        a, b = baru(nama, 1.2)
        for m in (a, b):
            m.sisi(nama, (0, 1.9, 0), 2.6, 1.55, (0, 0, -1))
        a.kotak("baja", 0, 0, 0.1, 0.14, 1.2, 0.14, tutup=False)
    for nama in ("chevron", "chevron_kiri"):
        a, b = baru(nama, 1.6)
        for m in (a, b):
            m.sisi(nama, (0, 1.7, 0), 3.4, 1.7, (0, 0, -1))
        a.sisi("hitam", (0, 1.7, 0.02), 3.4, 1.7, (0, 0, 1))
        for x in (-1.2, 1.2):
            a.kotak("hitam", x, 0, 0.1, 0.12, 1.0, 0.12, tutup=False)
    return P


def tata_topspeed(T, rng):
    L, e = T.cum[-1], T.tepi

    def pusat(nama, s):
        (x, z), _ = sampel(T.p, T.cum, s)
        T.isi.append((nama, x, 0.0, z, T.hadap(s) % 360, 1.0))

    for s in (T.start + 150, T.start + (T.finish - T.start) * 0.5, T.finish + 2):
        pusat("gantry", s)
    T.marka_tikungan()
    # landmark dulu supaya tidak tertimpa pepohonan
    T.taruh("titik_nol", T.start + 60, -(e + 9))
    # Istana Garuda: diputar menghadap pembalap yang datang, bukan tegak lurus jalan
    gx, gz = T.titik(T.start + 430, -(e + 46))[:2]
    vx, vz = T.titik(T.start + 290, 0.0)[:2]
    T.taruh("garuda", T.start + 430, -(e + 46), yaw=math.degrees(math.atan2(gx - vx, gz - vz)))
    for s in np.arange(T.start + 40, T.start + 1500, 62.0):   # distrik pemerintahan
        for sisi in (-1, 1):
            if sisi < 0 and T.start + 260 < s < T.start + 500:
                continue
            T.taruh(rng.choice(["menara_biru", "menara_tosca"]), s + rng.uniform(-8, 8), sisi * (e + rng.uniform(20, 30)))
    for s in np.arange(T.start + 900, T.finish - 300, 760.0):
        T.taruh("crane", s, (1 if int(s) % 2 else -1) * (e + 26))
        T.taruh("menara_tosca", s + 35, (1 if int(s) % 2 else -1) * (e + 28))
    for s in np.arange(T.finish - 900, T.finish - 20, 300.0):   # papan hitung mundur
        T.taruh("jarak1", s, e + 2.2, yaw=T.hadap(s), tumpuk=True)
    T.taruh("jarak500", T.finish - 500, -(e + 2.2), yaw=T.hadap(T.finish - 500), tumpuk=True)
    for s in np.arange(6, L - 4, 6.0):   # guardrail menerus
        for sisi in (-1, 1):
            x, z, dx, dz = T.titik(s, sisi * (e + 0.8))
            if T.jarak_jalan(x, z) > e + 0.5 and not T.zona_banner(s, sisi * (e + 0.8)):
                T.isi.append(("rel", x, 0.0, z, math.degrees(math.atan2(dz * sisi, -dx * sisi)) % 360, 1.0))
    for i, s in enumerate(np.arange(20, L - 10, 48.0)):
        T.taruh("lampu_surya", s, (1 if i % 2 else -1) * (e + 1.6), tumpuk=True)
    for s in np.arange(T.start + 20, T.start + 340, 16.0):
        for sisi in (-1, 1):
            if not T.zona_banner(s, sisi * (e + 2)):
                T.taruh("bendera", s, sisi * (e + 2.0), yaw=T.hadap(s), tumpuk=True)
    for s in np.arange(4, L - 4, 11.0):
        for sisi in (-1, 1):
            if sisi < 0 and T.start + 260 < s < T.start + 500:   # pandangan ke Istana Garuda dibiarkan terbuka
                continue
            if rng.random() < 0.10 and s > T.start + 1500:
                T.taruh("tebing", s, sisi * (e + 8))
            if s > T.start + 1500 or rng.random() < 0.25:
                T.taruh("hutan", s + rng.uniform(-3, 3), sisi * (e + rng.uniform(9, 17)), skala=rng.uniform(.8, 1.2))
            if rng.random() < 0.55:
                T.taruh("hutan", s + rng.uniform(-5, 5), sisi * (e + rng.uniform(28, 46)), skala=rng.uniform(1.2, 1.8))
            if rng.random() < 0.10:
                T.taruh("emergen", s, sisi * (e + rng.uniform(20, 58)), skala=rng.uniform(.8, 1.3))


# ====================================================== jalan / tanah / langit
def tek_jalan(tema, setengah, bahu):
    W, H = 512, 1024
    total = 2 * (setengah + bahu)
    X = lambda m: int((m + setengah + bahu) / total * W)
    rng = random.Random(13 if tema == "hairpin" else 12)
    if tema == "hairpin":
        im = Image.new("RGB", (W, H), (150, 138, 122))
        d = ImageDraw.Draw(im)
        for y in range(0, H, 40):   # teraso/andesit trotoar
            for x in list(range(0, X(-setengah), 22)) + list(range(X(setengah), W, 22)):
                d.rectangle([x, y, x + 20, y + 38], fill=rng.choice([(132, 126, 118), (156, 146, 128), (114, 108, 104)]))
        d.rectangle([X(-setengah), 0, X(setengah), H], fill=(54, 52, 58))
        im = derau(im, 13, 51)
        d = ImageDraw.Draw(im)
        for y in range(0, H, 128):   # kerb hitam-putih
            for a in (-setengah - 0.3, setengah):
                d.rectangle([X(a), y, X(a + 0.3), y + 63], fill=(236, 232, 220))
                d.rectangle([X(a), y + 64, X(a + 0.3), y + 127], fill=(22, 22, 24))
        for y in range(0, H, 256):
            d.rectangle([X(-0.07), y, X(0.07), y + 128], fill=(228, 190, 66))
        for x in (-2.4, 2.4):   # jejak ban menyilang
            for k in range(2):
                pts = [(X(x + 0.5 * math.sin(t / 128 * math.pi * 2 + k * 2) + k * 0.5), t) for t in range(0, H + 1, 16)]
                d.line(pts, fill=(34, 32, 36), width=7)
    else:
        im = Image.new("RGB", (W, H), (112, 132, 92))
        d = ImageDraw.Draw(im)
        d.rectangle([X(-setengah - 0.9), 0, X(setengah + 0.9), H], fill=(170, 168, 160))
        d.rectangle([X(-setengah), 0, X(setengah), H], fill=(46, 48, 54))
        im = derau(im, 8, 52)
        d = ImageDraw.Draw(im)
        for x in (-setengah + 0.25, setengah - 0.4):
            d.rectangle([X(x), 0, X(x + 0.15), H], fill=(240, 240, 236))
        d.rectangle([X(-0.5), 0, X(0.5), H], fill=(58, 112, 54))      # median cat hijau
        for x in (-0.62, 0.5):
            d.rectangle([X(x), 0, X(x + 0.12), H], fill=(242, 190, 30))
        for x in (-5.5, -3.0, 2.9, 5.4):   # marka putus panjang = rasa cepat
            for y in range(0, H, 512):
                d.rectangle([X(x), y, X(x + 0.13), y + 300], fill=(232, 232, 228))
    return im


def tek_tanah(tema):
    rng = random.Random(9)
    if tema == "hairpin":
        im = Image.new("RGB", (256, 256), (98, 88, 78))
        d = ImageDraw.Draw(im)
        for y in range(0, 256, 32):
            for x in range((y // 32) % 2 * 16 - 16, 256, 32):
                d.rectangle([x + 1, y + 1, x + 30, y + 30], fill=rng.choice([(104, 94, 82), (88, 80, 74), (112, 100, 84)]))
        return derau(im, 8, 53)
    im = Image.new("RGB", (256, 256), (62, 104, 46))
    d = ImageDraw.Draw(im)
    for _ in range(1100):
        x, y = rng.randrange(256), rng.randrange(256)
        r = rng.randrange(2, 8)
        d.ellipse([x - r, y - r, x + r, y + r], fill=rng.choice([(74, 120, 50), (50, 92, 40), (88, 128, 52), (140, 82, 50)]))
    return derau(im, 10, 54)


def tek_langit(tema):
    W, H = 1024, 512
    atas, cakr, bawah = ((10, 14, 44), (72, 48, 92), (34, 26, 36)) if tema == "hairpin" \
        else ((44, 112, 214), (188, 222, 244), (60, 92, 64))
    col = np.zeros((H, 3))
    for i, t in enumerate(np.linspace(0, 1, H)):
        if t < 0.5:
            k = (t / 0.5) ** 1.7
            col[i] = np.array(atas) * (1 - k) + np.array(cakr) * k
        else:
            k = min(1, (t - 0.5) / 0.08)
            col[i] = np.array(cakr) * (1 - k) + np.array(bawah) * k
    a = np.repeat(col[:, None, :], W, 1)
    rng = np.random.default_rng(13 if tema == "hairpin" else 12)
    v = np.linspace(0, 1, H)
    if tema != "hairpin":
        n = np.zeros((H, W))
        for skala, bobot in ((10, .55), (28, .3), (80, .15)):
            g = rng.random((skala // 2 + 2, skala))
            g[:, -1] = g[:, 0]
            n += bobot * np.array(Image.fromarray((g * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC)) / 255.0
        m = np.clip((n - 0.52) * 4.0, 0, 1) * np.clip((0.47 - v)[:, None] * 7, 0, 1)
        a = a * (1 - m[..., None]) + np.array((252, 253, 255)) * m[..., None]
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    d = ImageDraw.Draw(im)
    r = random.Random(7)
    if tema == "hairpin":
        for _ in range(420):
            x, y = r.randrange(W), int(r.random() ** 1.4 * 200)
            d.point((x, y), fill=r.choice([(255, 255, 255), (190, 200, 255), (255, 226, 180)]))
        d.ellipse([700, 96, 730, 126], fill=(246, 240, 214))
        # Gunung Merapi di utara (u = 0,25)
        d.polygon([(100, 262), (196, 228), (240, 196), (250, 200), (262, 194), (312, 230), (420, 262)], fill=(30, 24, 52))
        d.line([256, 196, 262, 180, 276, 170, 300, 166], fill=(112, 96, 136), width=4)
        x = 0
        while x < W:   # siluet atap kota + jendela
            w, h = r.randrange(10, 34), r.randrange(4, 17)
            d.rectangle([x, 256 - h, x + w, 264], fill=(24, 18, 32))
            if r.random() < 0.7:
                d.point((x + r.randrange(2, w - 2), 258 - r.randrange(2, h)), fill=(255, 196, 90))
            x += w
    else:
        for lapis, (warna, tinggi) in enumerate((((110, 150, 150), 22), ((52, 100, 70), 11))):
            pts = [(0, 264)]
            for x in range(0, W + 1, 8):
                k = x % W
                pts.append((x, 256 - tinggi - 7 * math.sin(k / W * 2 * math.pi * (3 + lapis * 4)) - r.randrange(0, 6)))
            d.polygon(pts + [(W, 264)], fill=warna)
    return im


TEMA = {"hairpin": (atlas_hairpin, prefab_hairpin, tata_hairpin),
        "topspeed": (atlas_topspeed, prefab_topspeed, tata_topspeed)}
