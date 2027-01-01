#!/usr/bin/env python3
"""Generator arena Raja Midnight Rush (butuh Pillow + numpy).

Pakai:  python3 tools/buat_arena_raja.py <folder_repo> [rank ...]
Baca    <repo>/arena-raja/osm-raw-*.json   (OpenStreetMap, ODbL)
Tulis   <repo>/project/Assets/Resources/ArenaRaja/raja<NN>/
          route.txt layout.txt prefabs.bytes atlas.png jalan.png tanah.png langit.png
Raja baru: tambah satu entri di ARENA (di bawah) + satu entri di MRArenaRajaDaftar.cs.
"""
import heapq, json, math, os, random, struct, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import numpy as np

R_BUMI = 6371000.0
SEKTOR = 80.0

# ------------------------------------------------------------------ konfigurasi
ARENA = {
    15: dict(
        tema="grip", osm="cipondoh", asal=(-6.3192826, 107.4658562),
        setengah=4.5, bahu=1.2, potong=(20.0, 5480.0), mulai=95.0, sisa=230.0, halus=7.0,
        waypoint=[(-330, -1200), (-220, -950), (-110, -200), (20, 0), (-230, 130), (-590, 300), (-900, 320),
                  (-1180, 470), (-1350, 0), (-1330, -300), (-1540, -620), (-1150, -780), (-820, -920),
                  (-400, -1060), (0, -1075)],
    ),
    14: dict(
        tema="agresif", osm="suryacipta", asal=(-6.4075787, 107.3384878),
        setengah=7.0, bahu=1.5, potong=(1290.0, 6200.0), mulai=80.0, sisa=230.0, halus=13.0,
        waypoint=[(1550, -1500), (900, -700), (100, 120), (-100, 130), (-620, 270), (-900, -620), (-450, -780),
                  (150, -880), (350, -840), (780, -490), (330, -90)],
    ),
    13: dict(   # Jalan Malioboro (way 357658484): turun-naik gang nyata -> tikungan patah beruntun
        tema="hairpin", osm="malioboro", asal=(-7.7932485, 110.3657751), komponen=True,
        setengah=5.0, bahu=1.2, potong=(20.0, 4980.0), mulai=95.0, sisa=230.0, halus=15.0,
        waypoint=[(43, 346), (-43, -346), (365, -380), (205, 250), (-200, 372), (-420, 188), (-495, -29),
                  (-95, -75), (-200, -330), (-43, -346), (-60, -465), (-400, -395), (-405, -660), (-90, -690),
                  (-113, -897), (385, -900)],
    ),
    12: dict(   # IKN Nusantara (node 9442672492): start dekat titik, lalu poros panjang ke barat daya
        tema="topspeed", osm="ikn", asal=(-0.9730669, 116.7087104), komponen=True,
        setengah=8.0, bahu=2.0, potong=(300.0, 9500.0), mulai=95.0, sisa=260.0, halus=70.0,
        waypoint=[(230, 150), (0, -60), (-150, -420), (-750, -620), (-1550, -420), (-1850, -1000),
                  (-3000, -1500), (-4700, -1850), (-5400, -2600), (-5200, -3600)],
    ),
    11: dict(   # Rian: Jalan Braga (way 955508063) -> Alun-alun Bandung, kota tua bertikungan siku untuk drift
        tema="drift", osm="braga", asal=(-6.9168925, 107.6091723), komponen=True,
        setengah=6.0, bahu=1.5, potong=(0.0, 9000.0), mulai=95.0, sisa=230.0, halus=10.0, rmin=13.0,
        waypoint=[(1190, -628), (314, -537), (335, -357), (357, -132), (440, -111), (528, 219), (125, 266), (135, 364),
                  (-18, 338), (-18, 80), (-4, 2), (89, -313), (73, -506), (-180, -473), (-450, -445)],
    ),
    10: dict(   # Putri: Pantai Losari (way 174056508) lewat Jalan Penghibur, pulang lewat Sultan Hasanuddin
        tema="pesisir", osm="losari", asal=(-5.1438827, 119.4069797), komponen=True,
        setengah=5.5, bahu=1.2, potong=(0.0, 9000.0), mulai=95.0, sisa=230.0, halus=14.0, rmin=13.0,
        waypoint=[(-301, -1180), (-187, -973), (-49, -653), (51, -543), (206, -353), (133, -23), (71, 132),
                  (-53, 391), (-146, 618), (-218, 887), (-235, 945), (20, 973), (123, 814), (257, 659), (361, 432),
                  (464, 225), (588, -43), (650, -126), (671, -270), (681, -467)],
    ),
}


# ------------------------------------------------------------------ rute OSM
def muat_osm(repo, nama, asal):
    d = json.load(open(os.path.join(repo, "arena-raja", "osm-raw-%s.json" % nama)))
    lat0, lon0 = asal
    buang = ("path", "motorway", "motorway_link", "footway", "construction", "cycleway", "steps", "pedestrian")
    pos, adj = {}, {}
    for w in d["elements"]:
        h = w.get("tags", {}).get("highway")
        if not h or h in buang:
            continue
        for nid, g in zip(w["nodes"], w["geometry"]):
            pos[nid] = (math.radians(g["lon"] - lon0) * R_BUMI * math.cos(math.radians(lat0)),
                        math.radians(g["lat"] - lat0) * R_BUMI)
        for a, b in zip(w["nodes"], w["nodes"][1:]):
            L = math.dist(pos[a], pos[b])
            adj.setdefault(a, {})[b] = L
            adj.setdefault(b, {})[a] = L
    return pos, adj


def komponen_utama(adj):
    """Jaringan jalan tersambung terbesar (data IKN punya potongan jalan terpisah)."""
    lihat, terbaik = set(), set()
    for n in adj:
        if n in lihat:
            continue
        tumpuk, k = [n], {n}
        while tumpuk:
            for v in adj[tumpuk.pop()]:
                if v not in k:
                    k.add(v)
                    tumpuk.append(v)
        lihat |= k
        if len(k) > len(terbaik):
            terbaik = k
    return {n: adj[n] for n in adj if n in terbaik}


def rute_osm(pos, adj, waypoint):
    simpul = [min(adj, key=lambda n: math.dist(pos[n], p)) for p in waypoint]
    jalur, dipakai = [simpul[0]], set()
    for a, b in zip(simpul, simpul[1:]):
        q, best, prev = [(0.0, a)], {a: 0.0}, {}
        while q:
            d, u = heapq.heappop(q)
            if u == b:
                break
            if d > best[u]:
                continue
            for v, L in adj[u].items():
                nd = d + L * (6 if frozenset((u, v)) in dipakai else 1)
                if nd < best.get(v, 1e18):
                    best[v], prev[v] = nd, u
                    heapq.heappush(q, (nd, v))
        seg = [b]
        while seg[-1] != a:
            seg.append(prev[seg[-1]])
        seg.reverse()
        for u, v in zip(seg, seg[1:]):
            dipakai.add(frozenset((u, v)))
        jalur += seg[1:]
    rapi = []
    for n in jalur:  # buang putar balik A-B-A
        if len(rapi) >= 2 and rapi[-2] == n:
            rapi.pop()
            continue
        rapi.append(n)
    return [pos[n] for n in rapi]


def kumulatif(p):
    s = [0.0]
    for a, b in zip(p, p[1:]):
        s.append(s[-1] + math.dist(a, b))
    return s


def sampel(p, cum, s):
    s = max(0.0, min(cum[-1], s))
    i = max(0, min(len(p) - 2, int(np.searchsorted(cum, s, "right")) - 1))
    L = cum[i + 1] - cum[i]
    t = (s - cum[i]) / L if L > 1e-6 else 0.0
    a, b = p[i], p[i + 1]
    dx, dz = (b[0] - a[0]) / max(L, 1e-6), (b[1] - a[1]) / max(L, 1e-6)
    return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t), (dx, dz)


def haluskan(p, dari, sampai, sigma, jarak=6.0):
    cum = kumulatif(p)
    rapat = [sampel(p, cum, s)[0] for s in np.arange(dari, min(sampai, cum[-1]), 1.0)]
    a = np.array(rapat)
    k = int(sigma * 3)
    g = np.exp(-0.5 * (np.arange(-k, k + 1) / sigma) ** 2)
    g /= g.sum()
    ext = np.vstack([2 * a[0] - a[1:k + 1][::-1], a, 2 * a[-1] - a[-k - 1:-1][::-1]])
    sm = np.stack([np.convolve(ext[:, i], g, "valid") for i in (0, 1)], 1)
    pts = [tuple(v) for v in sm]
    cum = kumulatif(pts)
    return [sampel(pts, cum, s)[0] for s in np.arange(0.0, cum[-1], jarak)]


def lunakkan(pts, rmin, jarak=6.0):
    """Perbesar radius tikungan yang terlalu patah (hanya titik di sekitarnya yang digeser)."""
    a = np.array(pts)
    for _ in range(600):
        h = np.arctan2(np.diff(a[:, 0]), np.diff(a[:, 1]))
        d = np.abs((np.diff(h) + math.pi) % (2 * math.pi) - math.pi)
        tajam = np.nonzero(d > jarak / rmin)[0] + 1
        if not len(tajam):
            break
        idx = sorted({j for i in tajam for j in range(i - 2, i + 3) if 0 < j < len(a) - 1})
        b = a.copy()
        for j in idx:
            b[j] = a[j] * 0.5 + (a[j - 1] + a[j + 1]) * 0.25
        pts = [tuple(v) for v in b]
        cum = kumulatif(pts)
        a = np.array([sampel(pts, cum, s)[0] for s in np.arange(0.0, cum[-1], jarak)])
    return [tuple(v) for v in a]


# ------------------------------------------------------------------ atlas (livery & detail di tekstur)
AT = 1024


def font(px):
    for f in ("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",):
        if os.path.exists(f):
            return ImageFont.truetype(f, px)
    return ImageFont.load_default(size=px)


def derau(img, kuat, seed):
    a = np.array(img).astype(np.int16)
    rng = np.random.default_rng(seed)
    n = rng.integers(-kuat, kuat + 1, a.shape[:2])
    a[..., :3] = np.clip(a[..., :3] + n[..., None], 0, 255)
    return Image.fromarray(a.astype(np.uint8), img.mode)


class Atlas:
    def __init__(self):
        self.img = Image.new("RGBA", (AT, AT), (128, 128, 128, 255))
        self.uv = {}
        self.x = self.y = self.h = 0

    def kotak(self, nama, w, h, warna=(128, 128, 128, 255)):
        if self.x + w > AT:
            self.x, self.y, self.h = 0, self.y + self.h, 0
        if self.y + h > AT:
            raise RuntimeError("atlas penuh: " + nama)
        im = Image.new("RGBA", (w, h), warna)
        return im, ImageDraw.Draw(im)

    def pasang(self, nama, im):
        w, h = im.size
        self.img.paste(im, (self.x, self.y))
        p = 3.0  # jarak aman dari tepi supaya mipmap tidak bocor
        self.uv[nama] = ((self.x + p) / AT, 1 - (self.y + h - p) / AT, (self.x + w - p) / AT, 1 - (self.y + p) / AT)
        self.x += w
        self.h = max(self.h, h)


def teks(d, box, s, warna, px):
    f = font(px)
    while d.textlength(s, font=f) > box[2] - box[0] - 8 and px > 8:
        px -= 2
        f = font(px)
    d.text(((box[0] + box[2]) / 2, (box[1] + box[3]) / 2), s, fill=warna, font=f, anchor="mm")


def warna_polos(A, nama, rgb, seed=1):
    im, _ = A.kotak(nama, 64, 64, rgb + (255,))
    A.pasang(nama, derau(im, 7, seed))


def chevron(A, nama, latar, tanda):
    im, d = A.kotak(nama, 256, 128, latar + (255,))
    for i in range(3):
        x = 30 + i * 72
        d.polygon([(x, 12), (x + 40, 12), (x + 78, 64), (x + 40, 116), (x, 116), (x + 38, 64)], fill=tanda + (255,))
    A.pasang(nama, im)
    u0, v0, u1, v1 = A.uv[nama]
    A.uv[nama + "_kiri"] = (u1, v0, u0, v1)


def papan(A, nama, w, h, latar, isi, warna, aksen):
    im, d = A.kotak(nama, w, h, latar + (255,))
    d.rectangle([4, 4, w - 5, h - 5], outline=aksen + (255,), width=6)
    n = len(isi)
    for i, s in enumerate(isi):
        teks(d, (8, 8 + i * (h - 16) / n, w - 8, 8 + (i + 1) * (h - 16) / n), s, warna + (255,), int((h - 16) / n * 0.72))
    A.pasang(nama, im)


def atlas_grip():
    A = Atlas()
    rng = random.Random(15)
    for nama, cat in (("dinding_hijau", (112, 170, 132)), ("dinding_biru", (98, 150, 186)),
                      ("dinding_krem", (214, 190, 146)), ("dinding_merah", (172, 92, 78))):
        im, d = A.kotak(nama, 256, 192, cat + (255,))
        d.rectangle([0, 160, 256, 192], fill=(92, 88, 82, 255))
        d.rectangle([104, 62, 156, 176], fill=(92, 60, 40, 255), outline=(235, 228, 210, 255), width=5)
        d.ellipse([143, 118, 150, 125], fill=(230, 200, 90, 255))
        for x in (24, 180):
            d.rectangle([x, 66, x + 56, 130], fill=(44, 58, 70, 255), outline=(236, 232, 220, 255), width=5)
            d.line([x + 28, 66, x + 28, 130], fill=(236, 232, 220, 255), width=4)
        for _ in range(40):  # noda lembap
            x = rng.randrange(256)
            d.line([x, 160, x, 160 - rng.randrange(4, 26)], fill=tuple(max(0, c - 28) for c in cat) + (255,), width=2)
        A.pasang(nama, derau(im, 6, 2))
    for nama, cat in (("genteng", (170, 80, 50)), ("genteng_tua", (112, 66, 52))):
        im, d = A.kotak(nama, 128, 128, cat + (255,))
        for y in range(0, 128, 16):
            d.line([0, y, 128, y], fill=(60, 30, 24, 255), width=3)
            for x in range((y // 16) % 2 * 8, 128, 16):
                d.arc([x, y + 2, x + 16, y + 18], 0, 180, fill=(214, 124, 84, 255), width=2)
        A.pasang(nama, derau(im, 10, 3))
    papan(A, "warung", 256, 128, (196, 40, 36), ["WARUNG KOPI", "BU ENOK"], (255, 240, 200), (255, 210, 60))
    papan(A, "gapura", 512, 128, (20, 110, 66), ["SELAMAT DATANG", "DESA CIPONDOH • TIRTAMULYA"], (255, 255, 255), (250, 200, 40))
    chevron(A, "chevron", (250, 204, 21), (17, 24, 39))
    im, d = A.kotak("merah_putih", 128, 128, (235, 235, 235, 255))
    d.rectangle([0, 0, 128, 64], fill=(190, 30, 36, 255))
    A.pasang("merah_putih", derau(im, 6, 4))
    warna_polos(A, "kayu", (104, 74, 46))
    warna_polos(A, "batang", (126, 112, 88))
    warna_polos(A, "beton", (150, 148, 140))
    warna_polos(A, "kubah", (40, 140, 120))
    warna_polos(A, "bambu", (166, 150, 84))
    warna_polos(A, "hitam", (30, 32, 34))
    # foliage (alpha) — dipakai material "cut"
    im, d = A.kotak("daun_kelapa", 256, 128, (60, 120, 50, 0))
    for i in range(6, 250, 7):
        t = i / 256
        for arah in (-1, 1):
            d.line([i, 64, i + 30, 64 + arah * 58 * math.sin(math.pi * min(0.95, t + 0.05))],
                   fill=(40 + rng.randrange(30), 112 + rng.randrange(40), 40, 255), width=5)
    d.line([0, 64, 250, 64], fill=(140, 150, 60, 255), width=6)
    A.pasang("daun_kelapa", im)
    im, d = A.kotak("pisang", 192, 192, (60, 130, 50, 0))
    for sudut in (-70, -38, -8, 24, 55, 82):
        a = math.radians(sudut)
        ux, uy = math.sin(a), -math.cos(a)
        cx, cy = 96 + ux * 50, 120 + uy * 50
        d.polygon([(96, 125), (cx - uy * 20, cy + ux * 20), (96 + ux * 100, 120 + uy * 100), (cx + uy * 20, cy - ux * 20)],
                  fill=(54, 134 + rng.randrange(40), 52, 255))
        d.line([96, 125, 96 + ux * 96, 120 + uy * 96], fill=(170, 190, 90, 255), width=3)
    d.rectangle([90, 118, 102, 192], fill=(120, 130, 60, 255))
    A.pasang("pisang", im)
    im, d = A.kotak("padi", 256, 96, (130, 160, 50, 0))
    for _ in range(520):
        x = rng.randrange(256)
        d.line([x, 96, x + rng.randrange(-14, 15), rng.randrange(6, 60)],
               fill=rng.choice([(104, 156, 46, 255), (142, 178, 52, 255), (192, 180, 66, 255)]), width=2)
    A.pasang("padi", im)
    im, d = A.kotak("pagar", 256, 96, (160, 140, 80, 0))
    for x in range(4, 256, 22):
        d.rectangle([x, 6, x + 9, 96], fill=(160, 138, 76, 255))
    for y in (28, 68):
        d.rectangle([0, y, 256, y + 9], fill=(122, 104, 58, 255))
    A.pasang("pagar", im)
    im, d = A.kotak("sawah", 256, 256, (62, 88, 78, 255))  # air memantul + baris bibit
    for y in range(8, 256, 20):
        for x in range(4, 256, 9):
            d.line([x, y + 7, x + rng.randrange(-4, 5), y - 4], fill=(122, 170, 62, 255), width=3)
    d.rectangle([0, 0, 255, 255], outline=(104, 84, 52, 255), width=10)
    A.pasang("sawah", derau(im, 5, 6))
    for nama in ("dinding_hijau_polos", "dinding_biru_polos", "dinding_krem_polos", "dinding_merah_polos"):
        A.pasang(nama, A.kotak(nama, 128, 128)[0])
    A.pasang("palem", A.kotak("palem", 192, 320, (60, 120, 50, 0))[0])
    return A


def atlas_tema(tema):
    import tema_13_12 as X
    if tema in X.TEMA:
        return X.TEMA[tema][0]()
    return atlas_grip() if tema == "grip" else atlas_agresif()


def atlas_agresif():
    A = Atlas()
    rng = random.Random(14)
    for nama, cat, label in (("pabrik_putih", (204, 206, 208), "PT MAJU JAYA LOGAM"),
                             ("pabrik_biru", (52, 88, 140), "PT NUSA KOMPONEN"),
                             ("pabrik_abu", (112, 118, 126), "GUDANG LOGISTIK C-14")):
        im, d = A.kotak(nama, 512, 192, cat + (255,))
        for x in range(0, 512, 12):
            d.line([x, 0, x, 192], fill=tuple(max(0, c - 22) for c in cat) + (255,), width=3)
        d.rectangle([0, 14, 512, 62], fill=(200, 30, 36, 255))
        teks(d, (0, 14, 512, 62), label, (255, 255, 255, 255), 38)
        for x in (30, 160, 290, 420):
            d.rectangle([x, 96, x + 66, 192], fill=(62, 66, 72, 255), outline=(250, 190, 20, 255), width=5)
            for y in range(106, 190, 10):
                d.line([x + 5, y, x + 61, y], fill=(96, 100, 108, 255), width=2)
        A.pasang(nama, derau(im, 5, 7))
    for nama, cat, label in (("kont_merah", (176, 36, 34), "MERAH API"), ("kont_biru", (28, 76, 156), "SAMUDRA"),
                             ("kont_hijau", (24, 118, 82), "NUSANTARA"), ("kont_oranye", (222, 112, 20), "KILAT CARGO")):
        im, d = A.kotak(nama, 256, 128, cat + (255,))
        for x in range(8, 256, 14):
            d.rectangle([x, 6, x + 6, 121], fill=tuple(max(0, c - 30) for c in cat) + (255,))
        d.rectangle([24, 40, 232, 86], fill=cat + (255,))
        teks(d, (24, 40, 232, 86), label, (255, 255, 255, 255), 36)
        d.polygon([(0, 128), (60, 100), (86, 100), (26, 128)], fill=(255, 255, 255, 255))
        d.rectangle([0, 0, 255, 127], outline=(40, 40, 44, 255), width=6)
        A.pasang(nama, derau(im, 7, 8))
    papan(A, "gantry", 512, 128, (150, 14, 20), ["KAWASAN INDUSTRI", "SURYACIPTA • KARAWANG"], (255, 255, 255), (255, 196, 0))
    chevron(A, "chevron", (200, 24, 30), (255, 255, 255))
    im, d = A.kotak("bahaya", 256, 64, (250, 190, 20, 255))
    for x in range(-64, 256, 52):
        d.polygon([(x, 64), (x + 26, 64), (x + 90, 0), (x + 64, 0)], fill=(20, 20, 22, 255))
    A.pasang("bahaya", derau(im, 8, 9))
    im, d = A.kotak("lampu_merah", 96, 192, (28, 30, 34, 255))
    for i, c in enumerate(((255, 36, 28), (90, 66, 14), (16, 72, 34))):
        d.ellipse([16, 10 + i * 60, 80, 66 + i * 60], fill=c + (255,), outline=(8, 8, 8, 255), width=4)
    A.pasang("lampu_merah", im)
    im, d = A.kotak("kabin", 192, 160, (180, 28, 30, 255))
    d.rectangle([14, 16, 178, 72], fill=(38, 58, 76, 255), outline=(220, 220, 224, 255), width=4)
    d.rectangle([0, 124, 192, 160], fill=(40, 42, 46, 255))
    for x in (18, 146):
        d.rectangle([x, 100, x + 28, 118], fill=(255, 220, 130, 255))
    teks(d, (40, 82, 152, 116), "B 9914 DMS", (255, 255, 255, 255), 18)
    A.pasang("kabin", im)
    A.pasang("kabin_samping", A.kotak("kabin_samping", 192, 192)[0])
    u0, v0, u1, v1 = A.uv["kabin_samping"]
    A.uv["kabin_samping_balik"] = (u1, v0, u0, v1)
    im, d = A.kotak("roda", 96, 96, (0, 0, 0, 0))
    d.ellipse([2, 2, 93, 93], fill=(20, 20, 22, 255))
    d.ellipse([28, 28, 68, 68], fill=(150, 154, 160, 255))
    d.ellipse([42, 42, 54, 54], fill=(50, 52, 56, 255))
    A.pasang("roda", im)
    im, d = A.kotak("pagar", 256, 96, (150, 156, 164, 0))
    for x in range(-96, 256, 18):
        d.line([x, 96, x + 96, 0], fill=(150, 156, 164, 255), width=2)
        d.line([x, 0, x + 96, 96], fill=(150, 156, 164, 255), width=2)
    d.rectangle([0, 0, 255, 7], fill=(120, 124, 130, 255))
    for x in (0, 124, 248):
        d.rectangle([x, 0, x + 7, 95], fill=(96, 100, 106, 255))
    A.pasang("pagar", im)
    im, d = A.kotak("pohon", 128, 192, (40, 90, 40, 0))
    d.rectangle([58, 130, 70, 192], fill=(92, 70, 48, 255))
    for _ in range(260):
        x, y = rng.gauss(64, 24), rng.gauss(80, 34)
        if ((x - 64) / 58) ** 2 + ((y - 80) / 76) ** 2 < 1:
            d.ellipse([x - 9, y - 7, x + 9, y + 7], fill=(36 + rng.randrange(30), 84 + rng.randrange(44), 40, 255))
    A.pasang("pohon", im)
    warna_polos(A, "atap", (92, 96, 104))
    warna_polos(A, "beton", (158, 154, 148))
    warna_polos(A, "baja", (74, 80, 90))
    warna_polos(A, "putih", (214, 214, 210))
    warna_polos(A, "merah", (188, 32, 30))
    warna_polos(A, "hitam", (26, 27, 30))
    warna_polos(A, "kaca_kuning", (255, 214, 120))
    return A


# ------------------------------------------------------------------ tekstur jalan / tanah / langit
def tek_jalan(tema, setengah, bahu):
    W, H = 512, 1024  # lebar = jalan + bahu; tinggi = 20 m
    total = 2 * (setengah + bahu)
    X = lambda m: int((m + setengah + bahu) / total * W)
    rng = random.Random(3 if tema == "grip" else 4)
    if tema == "grip":
        im = Image.new("RGB", (W, H), (108, 88, 62))
        d = ImageDraw.Draw(im)
        d.rectangle([X(-setengah), 0, X(setengah), H], fill=(44, 47, 52))
        im = derau(im, 14, 11)
        g = Image.new("L", (W, H), 0)
        gd = ImageDraw.Draw(g)
        for _ in range(26):  # genangan mengkilap
            x, y = rng.randrange(X(-setengah) + 30, X(setengah) - 30), rng.randrange(0, H)
            rx, ry = rng.randrange(12, 46), rng.randrange(30, 120)
            for dy in (-H, 0, H):
                gd.ellipse([x - rx, y + dy - ry, x + rx, y + dy + ry], fill=170)
        g = g.filter(ImageFilter.GaussianBlur(9))
        im = Image.composite(Image.new("RGB", (W, H), (78, 98, 122)), im, g)
        d = ImageDraw.Draw(im)
        for x in (-setengah + 0.25, setengah - 0.35):
            d.rectangle([X(x), 0, X(x + 0.1), H], fill=(214, 214, 204))
        for y in range(0, H, 256):
            d.rectangle([X(-0.06), y, X(0.06), y + 130], fill=(226, 184, 40))
        for x in (-1.6, 1.6):  # bekas ban
            d.rectangle([X(x - 0.18), 0, X(x + 0.18), H], fill=(36, 38, 42))
    else:
        im = Image.new("RGB", (W, H), (142, 136, 128))
        d = ImageDraw.Draw(im)
        d.rectangle([X(-setengah), 0, X(setengah), H], fill=(62, 60, 60))
        im = derau(im, 16, 12)
        d = ImageDraw.Draw(im)
        for x in (-setengah + 0.2, setengah - 0.35):
            d.rectangle([X(x), 0, X(x + 0.15), H], fill=(232, 232, 226))
        for x in (-0.22, 0.08):
            d.rectangle([X(x), 0, X(x + 0.14), H], fill=(236, 182, 24))
        for x in (-setengah / 2, setengah / 2):
            for y in range(0, H, 512):
                d.rectangle([X(x - 0.07), y, X(x + 0.07), y + 200], fill=(230, 230, 224))
        for _ in range(9):  # jejak rem agresif
            x = rng.uniform(-setengah + 1.5, setengah - 1.5)
            y, belok = rng.randrange(H), rng.uniform(-1.2, 1.2)
            for s in (0, 0.9):
                pts = [(X(x + s + belok * (t / 12) ** 2), y + t * 28) for t in range(13)]
                d.line(pts, fill=(28, 27, 28), width=8)
        for y in range(0, H, 128):  # kerb merah-putih di tepi bahu
            for a, b in ((-setengah - bahu, -setengah - bahu + 0.45), (setengah + bahu - 0.45, setengah + bahu)):
                d.rectangle([X(a), y, X(b), y + 63], fill=(196, 28, 30))
                d.rectangle([X(a), y + 64, X(b), y + 127], fill=(232, 230, 224))
    return im


def tek_tanah(tema):
    rng = random.Random(8)
    if tema == "grip":
        im = Image.new("RGB", (256, 256), (78, 112, 48))
        d = ImageDraw.Draw(im)
        for _ in range(2400):
            x, y = rng.randrange(256), rng.randrange(256)
            d.line([x, y, x + rng.randrange(-3, 4), y - rng.randrange(3, 9)],
                   fill=rng.choice([(96, 140, 52), (64, 96, 40), (128, 136, 62), (104, 88, 56)]), width=2)
        return derau(im, 9, 13)
    im = Image.new("RGB", (256, 256), (128, 120, 110))
    d = ImageDraw.Draw(im)
    for v in range(0, 256, 64):
        d.line([0, v, 256, v], fill=(96, 90, 82), width=2)
        d.line([v, 0, v, 256], fill=(96, 90, 82), width=2)
    return derau(im, 15, 14)


def tek_langit(tema):
    W, H = 1024, 512
    atas, cakr, bawah, awan = ((92, 112, 138), (182, 194, 200), (72, 84, 66), (214, 220, 224)) if tema == "grip" \
        else ((58, 40, 78), (244, 108, 52), (60, 44, 40), (255, 160, 96))
    v = np.linspace(0, 1, H)
    col = np.zeros((H, 3))
    for i in range(H):
        t = v[i]
        if t < 0.5:
            k = (t / 0.5) ** 1.6
            col[i] = np.array(atas) * (1 - k) + np.array(cakr) * k
        else:
            k = min(1, (t - 0.5) / 0.08)
            col[i] = np.array(cakr) * (1 - k) + np.array(bawah) * k
    a = np.repeat(col[:, None, :], W, 1)
    rng = np.random.default_rng(21)
    n = np.zeros((H, W))
    for skala, bobot in ((8, .55), (24, .3), (72, .15)):
        g = rng.random((skala // 2 + 2, skala))
        g[:, -1] = g[:, 0]
        n += bobot * np.array(Image.fromarray((g * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC)) / 255.0
    m = np.clip((n - 0.45) * 3.0, 0, 1) * np.clip((0.49 - v)[:, None] * 6, 0, 1)
    a = a * (1 - m[..., None] * 0.8) + np.array(awan) * m[..., None] * 0.8
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


# ------------------------------------------------------------------ mesh prefab (segitiga untuk bentuk)
class Mesh:
    def __init__(self, A, halus=1):
        self.A = A
        self.halus = halus      # LOD0 = 3: bentuk bundar tidak lagi bersegi
        self.sub = [([], []), ([], [])]  # 0 = solid, 1 = cut (alpha)

    def tri(self, cut, pts, uvs, n):
        v, t = self.sub[cut]
        b = len(v)
        for p, u in zip(pts, uvs):
            v.append((*p, *n, *u))
        t.extend(range(b, b + len(pts)) if len(pts) == 3 else (b, b + 1, b + 2, b, b + 2, b + 3))

    def poly(self, nama, pts, n, cut=0):
        u0, v0, u1, v1 = self.A.uv[nama]
        uv = [(u0, v0), (u0, v1), (u1, v1), (u1, v0)] if len(pts) == 4 else [(u0, v0), ((u0 + u1) / 2, v1), (u1, v0)]
        self.tri(cut, pts, uv, n)

    def sisi(self, nama, c, w, h, n, cut=0):
        """Quad tegak, pusat c, menghadap n; tulisan terbaca dari depan (kiri->kanan)."""
        rx, rz = -n[2], n[0]  # cross(up, -n)
        x, y, z = c
        a = (x - rx * w / 2, y - h / 2, z - rz * w / 2)
        b = (x - rx * w / 2, y + h / 2, z - rz * w / 2)
        cc = (x + rx * w / 2, y + h / 2, z + rz * w / 2)
        d = (x + rx * w / 2, y - h / 2, z + rz * w / 2)
        self.poly(nama, [a, b, cc, d], n, cut)

    def datar(self, nama, cx, y, cz, w, d, cut=0):
        self.poly(nama, [(cx - w / 2, y, cz - d / 2), (cx - w / 2, y, cz + d / 2),
                         (cx + w / 2, y, cz + d / 2), (cx + w / 2, y, cz - d / 2)], (0, 1, 0), cut)

    def kotak(self, nama, cx, y0, cz, w, h, d, depan=None, belakang=None, atas=None, samping=None, tutup=True):
        s = samping or nama
        self.sisi(depan or nama, (cx, y0 + h / 2, cz - d / 2), w, h, (0, 0, -1))
        self.sisi(belakang or depan or nama, (cx, y0 + h / 2, cz + d / 2), w, h, (0, 0, 1))
        self.sisi(s, (cx - w / 2, y0 + h / 2, cz), d, h, (-1, 0, 0))
        self.sisi(s, (cx + w / 2, y0 + h / 2, cz), d, h, (1, 0, 0))
        if tutup:
            self.datar(atas or nama, cx, y0 + h, cz, w, d)

    def pelana(self, nama, gable, w, d, y0, tinggi, lebih=0.5, segitiga=True):
        a, b, y1 = w / 2 + lebih, d / 2 + lebih, y0 + tinggi
        k = math.hypot(tinggi, b)
        self.poly(nama, [(-a, y0, -b), (-a, y1, 0), (a, y1, 0), (a, y0, -b)], (0, b / k, -tinggi / k))
        self.poly(nama, [(a, y0, b), (a, y1, 0), (-a, y1, 0), (-a, y0, b)], (0, b / k, tinggi / k))
        if segitiga:
            for x, s in ((-w / 2, -1), (w / 2, 1)):
                self.poly(gable, [(x, y0, -d / 2), (x, y1 - 0.1, 0), (x, y0, d / 2)], (s, 0, 0))

    def tabung(self, nama, cx, y0, cz, r0, r1, h, seg, tutup=False, atas=None):
        seg *= self.halus
        u0, v0, u1, v1 = self.A.uv[nama]
        for i in range(seg):
            a, b = 2 * math.pi * i / seg, 2 * math.pi * (i + 1) / seg
            m = (a + b) / 2
            p = lambda ang, r, y: (cx + math.cos(ang) * r, y, cz + math.sin(ang) * r)
            ua, ub = u0 + (u1 - u0) * i / seg, u0 + (u1 - u0) * (i + 1) / seg   # satu gambar membungkus keliling
            self.tri(0, [p(a, r0, y0), p(a, r1, y0 + h), p(b, r1, y0 + h), p(b, r0, y0)],
                     [(ua, v0), (ua, v1), (ub, v1), (ub, v0)], (math.cos(m), 0, math.sin(m)))
            if tutup:
                self.poly(atas or nama, [p(a, r1, y0 + h), (cx, y0 + h, cz), p(b, r1, y0 + h)], (0, 1, 0))

    def silang(self, nama, cx, y0, cz, w, h, kali=2):
        if self.halus > 1:
            kali += 1           # tajuk pohon lebih berisi dari semua arah
        for i in range(kali):
            a = math.pi * i / kali
            self.sisi(nama, (cx, y0 + h / 2, cz), w, h, (math.sin(a), 0, -math.cos(a)), cut=1)

    def ntri(self):
        return sum(len(t) // 3 for _, t in self.sub)


def prefab_grip(A):
    P = {}

    def baru(nama, jari):
        P[nama] = (Mesh(A, 3), Mesh(A), jari)
        return P[nama][0], P[nama][1]

    for nama, cat, atap in (("rumah_hijau", "dinding_hijau", "genteng"), ("rumah_biru", "dinding_biru", "genteng_tua"),
                            ("rumah_krem", "dinding_krem", "genteng"), ("rumah_merah", "dinding_merah", "genteng_tua")):
        a, b = baru(nama, 5.0)
        for m, penuh in ((a, True), (b, False)):
            m.kotak(cat, 0, 0, 0, 7, 3, 5.4, samping=cat + "_polos", tutup=False)
            m.pelana(atap, cat + "_polos", 7, 5.4, 3, 1.7, segitiga=penuh)
        a.datar("beton", 0, 0.12, -3.5, 7, 1.6)
        for x in (-3.1, 3.1):
            a.kotak("kayu", x, 0, -4.1, 0.14, 2.7, 0.14, tutup=False)
        a.poly(atap, [(-3.5, 2.6, -4.5), (-3.5, 3.05, -2.7), (3.5, 3.05, -2.7), (3.5, 2.6, -4.5)], (0, 0.97, -0.24))
    a, b = baru("warung", 3.5)
    for m in (a, b):
        m.kotak("kayu", 0, 0, 0.4, 4.6, 2.6, 2.8, depan="dinding_krem", tutup=False)
        m.pelana("genteng_tua", "kayu", 4.6, 2.8, 2.6, 0.9, 0.3, segitiga=False)
        m.sisi("warung", (0, 2.55, -1.75), 4.2, 1.15, (0, 0, -1))
    a.kotak("kayu", 0, 0, -1.9, 3.6, 0.9, 0.6)
    a, b = baru("mushola", 7.0)
    for m in (a, b):
        m.kotak("dinding_krem", 0, 0, 0, 9, 3.6, 8, tutup=False)
        m.pelana("genteng", "dinding_krem", 9, 8, 3.6, 1.8, segitiga=m is a)
        m.tabung("kubah", 0, 4.9, 0, 1.5, 1.2, 0.8, 6 if m is a else 4)
        m.tabung("kubah", 0, 5.7, 0, 1.2, 0.05, 1.1, 6 if m is a else 4)
    a.tabung("dinding_krem_polos", 4.9, 0, -2.5, 0.75, 0.6, 7.2, 5)      # menara bundar berplester
    a.tabung("beton", 4.9, 5.6, -2.5, 0.92, 0.92, 0.28, 5, tutup=True)    # balkon muazin
    a.tabung("kubah", 4.9, 7.2, -2.5, 0.78, 0.66, 0.5, 5)
    a.tabung("kubah", 4.9, 7.7, -2.5, 0.66, 0.02, 0.9, 5)
    a, b = baru("kelapa", 1.0)
    a.silang("palem", 0, 0, 0, 5.6, 9.6, 2)
    b.silang("palem", 0, 0, 0, 5.6, 9.6, 1)
    a, b = baru("pisang", 1.6)
    a.silang("pisang", 0, 0, 0, 3.2, 3.2, 2)
    b.silang("pisang", 0, 0, 0, 3.2, 3.2, 1)
    a, b = baru("padi", 2.0)
    for dz in (-1.2, 0.0, 1.2):
        a.sisi("padi", (0, 0.4, dz), 4.0, 0.8, (0, 0, -1), cut=1)
    b.sisi("padi", (0, 0.4, 0), 4.0, 0.8, (0, 0, -1), cut=1)
    a, b = baru("sawah", 11.5)
    for m in (a, b):
        m.datar("sawah", 0, -0.04, 0, 16, 16)
    a, b = baru("tiang", 0.3)
    a.kotak("beton", 0, 0, 0, 0.24, 8, 0.24, tutup=False)
    a.kotak("kayu", 0, 7.4, 0, 1.8, 0.12, 0.12, tutup=False)
    b.sisi("beton", (0, 4, 0), 0.24, 8, (0, 0, -1))
    a, b = baru("chevron", 1.3)
    for m in (a, b):
        m.sisi("chevron", (0, 1.45, 0), 2.4, 1.2, (0, 0, -1))
    a.sisi("hitam", (0, 1.45, 0.02), 2.4, 1.2, (0, 0, 1))
    for x in (-0.9, 0.9):
        a.kotak("hitam", x, 0, 0.1, 0.1, 0.9, 0.1, tutup=False)
    a, b = baru("chevron_kiri", 1.3)
    for m in (a, b):
        m.sisi("chevron_kiri", (0, 1.45, 0), 2.4, 1.2, (0, 0, -1))
    a.sisi("hitam", (0, 1.45, 0.02), 2.4, 1.2, (0, 0, 1))
    for x in (-0.9, 0.9):
        a.kotak("hitam", x, 0, 0.1, 0.1, 0.9, 0.1, tutup=False)
    a, b = baru("patok", 0.2)
    a.kotak("merah_putih", 0, 0, 0, 0.22, 0.85, 0.22)
    b.sisi("merah_putih", (0, 0.42, 0), 0.22, 0.85, (0, 0, -1))
    a, b = baru("pagar", 2.0)
    for m in (a, b):
        m.sisi("pagar", (0, 0.55, 0), 4.0, 1.1, (0, 0, -1), cut=1)
    a, b = baru("saung", 2.2)
    for m in (a, b):
        m.pelana("genteng_tua", "bambu", 2.6, 2.2, 2.1, 0.9, 0.35, segitiga=False)
        m.kotak("bambu", 0, 0.6, 0, 2.6, 0.18, 2.2)
    for x in (-1.2, 1.2):
        for z in (-1.0, 1.0):
            a.kotak("bambu", x, 0, z, 0.12, 2.2, 0.12, tutup=False)
    a, b = baru("gapura", 0.0)
    for m in (a, b):
        for s in (-1, 1):
            m.kotak("merah_putih", s * 6.9, 0, 0, 0.8, 5.6, 0.8)
        m.sisi("gapura", (0, 6.1, -0.2), 13.6, 2.2, (0, 0, -1))
        m.sisi("gapura", (0, 6.1, 0.2), 13.6, 2.2, (0, 0, 1))
    return P


def prefab_agresif(A):
    P = {}

    def baru(nama, jari):
        P[nama] = (Mesh(A, 3), Mesh(A), jari)
        return P[nama][0], P[nama][1]

    for nama, cat, w in (("pabrik_putih", "pabrik_putih", 30), ("pabrik_biru", "pabrik_biru", 26),
                         ("pabrik_abu", "pabrik_abu", 34)):
        a, b = baru(nama, w * 0.62)
        for m in (a, b):
            m.kotak(cat, 0, 0, 0, w, 9, 16, samping=cat, atas="atap")
        for i in range(3):  # atap gergaji
            x0 = -w / 2 + i * w / 3
            a.poly("atap", [(x0, 9, -8), (x0 + w / 3, 11, -8), (x0 + w / 3, 11, 8), (x0, 9, 8)], (-0.2, 0.98, 0))
            a.poly("kaca_kuning", [(x0 + w / 3, 9, -8), (x0 + w / 3, 11, -8), (x0 + w / 3, 11, 8), (x0 + w / 3, 9, 8)], (1, 0, 0))
            for z in (-8, 8):   # tutup sisi atap gergaji
                a.poly("atap", [(x0, 9, z), (x0 + w / 3, 11, z), (x0 + w / 3, 9, z)], (0, 0, 1 if z > 0 else -1))
    for nama in ("kont_merah", "kont_biru", "kont_hijau", "kont_oranye"):
        a, b = baru(nama, 3.4)
        for m in (a, b):
            m.kotak(nama, 0, 0, 0, 6.1, 2.6, 2.44)
    for nama, cat in (("truk_merah", "kont_merah"), ("truk_biru", "kont_biru")):
        a, b = baru(nama, 5.2)
        for m in (a, b):  # muka truk menghadap -X
            m.kotak(cat, 1.1, 1.25, 0, 7.0, 2.6, 2.5)
            m.kotak("merah", -3.7, 0.7, 0, 2.2, 2.6, 2.45, samping="kabin",
                    depan="kabin_samping", belakang="kabin_samping_balik", atas="merah")
        a.kotak("hitam", 0.2, 0.75, 0, 8.6, 0.4, 1.5)
        for x in (-3.8, 2.4, 3.7):
            for z in (-1.27, 1.27):
                a.sisi("roda", (x, 0.55, z), 1.1, 1.1, (0, 0, -1 if z < 0 else 1), cut=1)
    a, b = baru("barrier", 2.0)
    for m in (a, b):
        m.poly("bahaya", [(-2, 0, -0.35), (-2, 0.85, -0.12), (2, 0.85, -0.12), (2, 0, -0.35)], (0, 0.26, -0.97))
        m.datar("beton", 0, 0.85, 0, 4, 0.24)
    a.poly("beton", [(2, 0, 0.35), (2, 0.85, 0.12), (-2, 0.85, 0.12), (-2, 0, 0.35)], (0, 0.26, 0.97))
    a, b = baru("lampu_jalan", 0.3)
    a.tabung("baja", 0, 0, 0, 0.16, 0.1, 9, 4)
    a.kotak("baja", 0, 8.9, -1.1, 0.12, 0.12, 2.2, tutup=False)
    a.kotak("kaca_kuning", 0, 8.75, -2.1, 0.35, 0.16, 0.6)
    b.sisi("baja", (0, 4.5, 0), 0.2, 9, (0, 0, -1))
    a, b = baru("lampu_merah", 0.0)
    for m in (a, b):
        for s in (-1, 1):
            m.kotak("baja", s * 9.6, 0, 0, 0.3, 6.8, 0.3, tutup=False)
        m.kotak("baja", 0, 6.5, 0, 19.5, 0.3, 0.3)
        for x in (-3.5, 3.5):
            m.kotak("hitam", x, 4.9, 0, 0.8, 1.6, 0.5, depan="lampu_merah", belakang="hitam")
    a, b = baru("gantry", 0.0)
    for m in (a, b):
        for s in (-1, 1):
            m.kotak("bahaya", s * 9.6, 0, 0, 0.7, 7.4, 0.7)
        m.sisi("gantry", (0, 7.0, -0.38), 18.6, 2.6, (0, 0, -1))
        m.sisi("gantry", (0, 7.0, 0.38), 18.6, 2.6, (0, 0, 1))
    a, b = baru("tangki", 4.0)
    a.tabung("putih", 0, 0, 0, 3.6, 3.6, 8, 10, tutup=True, atas="atap")
    a.tabung("merah", 0, 6.2, 0, 3.64, 3.64, 0.8, 10)
    b.tabung("putih", 0, 0, 0, 3.6, 3.6, 8, 6, tutup=True, atas="atap")
    a, b = baru("cerobong", 1.6)
    for m, seg in ((a, 8), (b, 5)):
        m.tabung("putih", 0, 0, 0, 1.4, 1.0, 20, seg)
        m.tabung("merah", 0, 20, 0, 1.0, 0.95, 3, seg)
    a, b = baru("pagar", 2.5)
    for m in (a, b):
        m.sisi("pagar", (0, 1.1, 0), 5.0, 2.2, (0, 0, -1), cut=1)
    a, b = baru("chevron", 1.6)
    for m in (a, b):
        m.sisi("chevron", (0, 1.7, 0), 3.2, 1.6, (0, 0, -1))
    a.sisi("hitam", (0, 1.7, 0.02), 3.2, 1.6, (0, 0, 1))
    for x in (-1.2, 1.2):
        a.kotak("hitam", x, 0, 0.1, 0.12, 1.0, 0.12, tutup=False)
    a, b = baru("chevron_kiri", 1.6)
    for m in (a, b):
        m.sisi("chevron_kiri", (0, 1.7, 0), 3.2, 1.6, (0, 0, -1))
    a.sisi("hitam", (0, 1.7, 0.02), 3.2, 1.6, (0, 0, 1))
    for x in (-1.2, 1.2):
        a.kotak("hitam", x, 0, 0.1, 0.12, 1.0, 0.12, tutup=False)
    a, b = baru("kerucut", 0.3)
    a.tabung("merah", 0, 0, 0, 0.28, 0.04, 0.75, 4)
    b.silang("merah", 0, 0, 0, 0.3, 0.7, 1)
    a, b = baru("ban", 0.7)
    a.tabung("hitam", 0, 0, 0, 0.65, 0.65, 1.0, 6, tutup=True)
    a.tabung("merah", 0, 0.42, 0, 0.67, 0.67, 0.18, 6)
    b.tabung("hitam", 0, 0, 0, 0.65, 0.65, 1.0, 4)
    a, b = baru("pohon", 1.4)
    a.silang("pohon", 0, 0, 0, 3.0, 4.6, 2)
    b.silang("pohon", 0, 0, 0, 3.0, 4.6, 1)
    return P


# ------------------------------------------------------------------ penempatan
class Tata:
    def __init__(self, cfg, pts, prefab):
        self.p, self.cum, self.prefab = pts, kumulatif(pts), prefab
        self.tepi = cfg["setengah"] + cfg["bahu"]
        self.start = cfg["mulai"]
        self.finish = self.cum[-1] - cfg["sisa"]
        dense = [sampel(pts, self.cum, s)[0] for s in np.arange(0, self.cum[-1], 2.0)]
        self.dense = np.array(dense)
        self.isi, self.bulat = [], {}

    def titik(self, s, lat):
        (x, z), (dx, dz) = sampel(self.p, self.cum, s)
        return x + dz * lat, z - dx * lat, dx, dz  # kanan = cross(up, t) = (tz, -tx)

    def jarak_jalan(self, x, z):
        return float(np.sqrt(((self.dense - (x, z)) ** 2).sum(1).min()))

    def zona_banner(self, s, lat):
        return lat > 0 and self.start - 34 < s < self.start + 24 and lat < self.tepi + 13

    def taruh(self, nama, s, lat, yaw=None, skala=1.0, cek=True, tumpuk=False):
        x, z, dx, dz = self.titik(s, lat)
        jari = self.prefab[nama][2] * skala
        if cek:
            if self.jarak_jalan(x, z) < self.tepi + min(jari, abs(lat) - self.tepi) * 0.92 + 0.15:
                return False
            if self.jarak_jalan(x, z) < self.tepi + jari * 0.75:
                return False
            if self.zona_banner(s, lat):
                return False
        if not tumpuk and jari > 0.9:
            kx, kz = int(x // 24), int(z // 24)
            for i in (-1, 0, 1):
                for j in (-1, 0, 1):
                    for ox, oz, oj in self.bulat.get((kx + i, kz + j), ()):
                        if math.hypot(x - ox, z - oz) < (jari + oj) * 0.8:
                            return False
            self.bulat.setdefault((kx, kz), []).append((x, z, jari))
        if yaw is None:  # muka (-Z lokal) menghadap jalan
            sisi = 1 if lat >= 0 else -1
            yaw = math.degrees(math.atan2(dz * sisi, -dx * sisi))
        self.isi.append((nama, x, 0.0, z, yaw % 360, skala))
        return True

    def hadap(self, s):
        _, (dx, dz) = sampel(self.p, self.cum, s)
        return math.degrees(math.atan2(dx, dz))

    def tikungan(self):
        """Daftar (s_tengah, sudut) tikungan > 35 derajat; + = belok kanan."""
        hasil, s = [], 40.0
        while s < self.cum[-1] - 40:
            d = (self.hadap(s + 18) - self.hadap(s - 18) + 180) % 360 - 180
            if abs(d) > 35 and (not hasil or s - hasil[-1][0] > 45):
                best = max(np.arange(s, s + 30, 3), key=lambda q: abs((self.hadap(q + 18) - self.hadap(q - 18) + 180) % 360 - 180))
                hasil.append((float(best), d))
                s = best + 45
            s += 6
        return hasil

    def marka_tikungan(self):
        for s, d in self.tikungan():
            luar = -1 if d > 0 else 1
            for ds in (-9, 0, 9):
                # chevron menghadap pembalap yang datang, di sisi luar tikungan
                self.taruh("chevron" if d > 0 else "chevron_kiri", s + ds, luar * (self.tepi + 1.6), yaw=self.hadap(s + ds - 8), tumpuk=True)


def tata_grip(T, rng):
    L, e = T.cum[-1], T.tepi
    for s, off in ((T.start + 120, 0), (T.finish + 2, 0)):
        T.isi.append(("gapura", *(lambda p: (p[0], 0.0, p[1]))(sampel(T.p, T.cum, s)[0]), T.hadap(s) % 360, 1.0))
    T.marka_tikungan()
    rumah = ["rumah_hijau", "rumah_biru", "rumah_krem", "rumah_merah"]
    kampung = lambda s: 0 < s < 520 or 850 < s < 1750 or 2900 < s < 3650 or 4750 < s < L
    s, hitung = 12.0, 0
    while s < L - 6:
        for sisi in (-1, 1):
            if kampung(s):
                hitung += 1
                nama = "warung" if hitung % 11 == 3 else "mushola" if hitung % 47 == 20 else rng.choice(rumah)
                if T.taruh(nama, s + rng.uniform(-2, 2), sisi * (e + {"mushola": 9, "warung": 3.6}.get(nama, 6.2))):
                    if rng.random() < 0.55:
                        T.taruh("pagar", s, sisi * (e + 0.9), tumpuk=True)
                if rng.random() < 0.7:
                    T.taruh("pisang" if rng.random() < 0.5 else "kelapa", s + rng.uniform(-5, 5), sisi * (e + rng.uniform(11, 20)))
        s += 13.0
    for s in np.arange(8, L - 6, 17.0):
        for sisi in (-1, 1):
            if not kampung(s):
                for k, jauh in enumerate((10.0, 27.0, 44.0)):
                    T.taruh("sawah", s, sisi * (e + jauh), yaw=T.hadap(s), tumpuk=True)
                for ds in (-5.5, 3.0):
                    T.taruh("padi", s + ds, sisi * (e + rng.uniform(1.4, 2.4)), yaw=T.hadap(s) + 90, tumpuk=True)
                T.taruh("pisang", s + rng.uniform(-8, 8), sisi * (e + rng.uniform(55, 66)), skala=rng.uniform(1.6, 2.4), tumpuk=True)
                if rng.random() < 0.22:
                    T.taruh("saung", s, sisi * (e + rng.uniform(16, 30)))
                if rng.random() < 0.35:
                    T.taruh("kelapa", s + rng.uniform(-6, 6), sisi * (e + rng.uniform(1.8, 2.4)), skala=rng.uniform(.85, 1.15))
            if rng.random() < 0.28:
                T.taruh("kelapa", s + rng.uniform(-8, 8), sisi * (e + rng.uniform(30, 60)), skala=rng.uniform(.8, 1.2))
    for s in np.arange(20, L - 10, 34.0):
        T.taruh("tiang", s, -(e + 1.0), yaw=T.hadap(s), tumpuk=True)
    for s, d in T.tikungan():
        for ds in range(-18, 19, 6):
            T.taruh("patok", s + ds, (1 if d > 0 else -1) * (e + 0.35), tumpuk=True)


def tata_agresif(T, rng):
    L, e = T.cum[-1], T.tepi
    for s in (T.start + 130, T.finish + 2):
        (x, z), _ = sampel(T.p, T.cum, s)
        T.isi.append(("gantry", x, 0.0, z, T.hadap(s) % 360, 1.0))
    for s in np.arange(T.start + 520, T.finish - 200, 640.0):
        (x, z), _ = sampel(T.p, T.cum, s)
        T.isi.append(("lampu_merah", x, 0.0, z, T.hadap(s) % 360, 1.0))
    T.marka_tikungan()
    # barrier rapat di kedua sisi: lorong sempit yang "menekan"
    for s in np.arange(4, L - 4, 4.4):
        for sisi in (-1, 1):
            if int(s / 220) % 3 != 2 or sisi < 0:
                x, z, dx, dz = T.titik(s, sisi * (e + 0.7))
                if T.jarak_jalan(x, z) > e + 0.4 and not T.zona_banner(s, sisi * (e + 0.7)):
                    T.isi.append(("barrier", x, 0.0, z, (math.degrees(math.atan2(dz * sisi, -dx * sisi))) % 360, 1.0))
    for s, d in T.tikungan():
        luar = -1 if d > 0 else 1
        for ds in range(-15, 16, 5):
            T.taruh("ban", s + ds, luar * (e + 2.4), tumpuk=True)
            T.taruh("kerucut", s + ds, -luar * (e + 0.25), tumpuk=True)
    s = 20.0
    while s < L - 10:
        for sisi in (-1, 1):
            blok = int((s + (sisi > 0) * 130) / 240) % 3
            if blok == 0:  # pabrik
                nama = rng.choice(["pabrik_putih", "pabrik_biru", "pabrik_abu"])
                if T.taruh(nama, s, sisi * (e + 19)):
                    T.taruh("cerobong" if rng.random() < 0.35 else "tangki", s + rng.uniform(-8, 8), sisi * (e + 36))
                for ds in (-14, -9, -4, 1, 6, 11, 16):
                    T.taruh("pagar", s + ds, sisi * (e + 4.6), tumpuk=True)
            elif blok == 1:  # yard kontainer
                for ds in (-14, -6, 2, 10):
                    for jauh in (7.0, 12.0):
                        nama = rng.choice(["kont_merah", "kont_biru", "kont_hijau", "kont_oranye"])
                        if rng.random() < 0.75 and T.taruh(nama, s + ds, sisi * (e + jauh)) and rng.random() < 0.5:
                            n, x, _, z, yaw, sk = T.isi[-1]
                            T.isi.append((rng.choice(["kont_merah", "kont_biru", "kont_oranye"]), x, 2.6, z, yaw, sk))
            else:  # parkir truk + pohon peneduh
                if rng.random() < 0.8:
                    T.taruh(rng.choice(["truk_merah", "truk_biru"]), s, sisi * (e + 4.6))
                for ds in (-12, -4, 4, 12):
                    T.taruh("pohon", s + ds, sisi * (e + 10 + rng.uniform(0, 3)), skala=rng.uniform(.9, 1.2))
                T.taruh(rng.choice(["pabrik_putih", "pabrik_abu"]), s, sisi * (e + 30))
        s += 36.0
    for i, s in enumerate(np.arange(15, L - 10, 38.0)):
        sisi = 1 if i % 2 else -1
        T.taruh("lampu_jalan", s, sisi * (e + 1.7), tumpuk=True)


# ------------------------------------------------------------------ tulis
def tulis_prefab(path, P):
    nama = list(P)
    with open(path, "wb") as f:
        f.write(b"MRR1" + struct.pack("<i", len(nama)))
        for n in nama:
            b = n.encode()
            f.write(struct.pack("<B", len(b)) + b)
            for lod in (0, 1):
                for verts, tris in P[n][lod].sub:
                    f.write(struct.pack("<HH", len(verts), len(tris)))
                    for v in verts:
                        f.write(struct.pack("<8f", *v))
                    f.write(struct.pack("<%dH" % len(tris), *tris))
    return nama


def bangun(repo, rank):
    cfg = ARENA[rank]
    pos, adj = muat_osm(repo, cfg["osm"], cfg["asal"])
    if cfg.get("komponen"):
        adj = komponen_utama(adj)
    mentah = rute_osm(pos, adj, cfg["waypoint"])
    pts = haluskan(mentah, cfg["potong"][0], cfg["potong"][1], cfg["halus"])
    if cfg.get("rmin"):
        pts = lunakkan(pts, cfg["rmin"])
    import tema_13_12, tema_11_10
    tema = cfg["tema"]
    X = tema_11_10 if tema in tema_11_10.TEMA else tema_13_12
    baru = tema in X.TEMA
    buat_atlas, buat_prefab, buat_tata = X.TEMA[tema] if baru else \
        (atlas_grip, prefab_grip, tata_grip) if tema == "grip" else (atlas_agresif, prefab_agresif, tata_agresif)
    import arena_hd   # #11 & #12: atlas foto 2048 + objek 3D (rute & tata letak sama)
    if rank in arena_hd.TEMA:
        buat_atlas, buat_prefab = arena_hd.TEMA[rank]
    A = buat_atlas()
    P = buat_prefab(A)
    T = Tata(cfg, pts, P)
    buat_tata(T, random.Random(1000 + rank))

    out = os.path.join(repo, "project", "Assets", "Resources", "ArenaRaja", "raja%02d" % rank)
    os.makedirs(out, exist_ok=True)
    with open(os.path.join(out, "route.txt"), "w") as f:
        f.write("# (c) OpenStreetMap contributors (ODbL)\nR %.2f %.2f\n" % (T.start, T.finish))
        for x, z in pts:
            f.write("P %.2f %.2f\n" % (x, z))
    nama = tulis_prefab(os.path.join(out, "prefabs.bytes"), P)
    with open(os.path.join(out, "layout.txt"), "w") as f:
        for n, x, y, z, yaw, sk in T.isi:
            f.write("%s %.2f %.2f %.2f %.1f %.3f\n" % (n, x, y, z, yaw, sk))
    import foto_tekstur   # tekstur foto (atlas, jalan, tanah, langit, normal map)
    if rank in arena_hd.TEMA:
        arena_hd.tekstur(repo, rank)
    else:
        foto_tekstur.kerjakan(repo, rank)
    return cfg, T, P, A, out


if __name__ == "__main__":
    sys.modules.setdefault("buat_arena_raja", sys.modules[__name__])
    repo = sys.argv[1] if len(sys.argv) > 1 else "."
    for rank in ([int(a) for a in sys.argv[2:]] or sorted(ARENA, reverse=True)):
        cfg, T, P, A, out = bangun(repo, rank)
        print("raja", rank, "panjang %.0f m balap %.0f m" % (T.cum[-1], T.finish - T.start),
              "instans", len(T.isi), "tikungan", len(T.tikungan()))
