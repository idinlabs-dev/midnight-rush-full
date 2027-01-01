#!/usr/bin/env python3
"""Pratinjau + statistik arena Raja TANPA Unity (render perangkat lunak, bukan tangkapan layar game).
Pakai: python3 tools/pratinjau_arena.py <folder_repo> <folder_keluar> [rank ...]
Meniru aturan MRArenaRajaDunia.cs: jalan 4 m per ruas, sektor 80 m, LOD0 dekat / LOD1 jauh."""
import json, math, os, struct, sys
import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from buat_arena_raja import ARENA, SEKTOR, bangun, kumulatif, sampel

RADIUS = (190.0, 240.0, 300.0)   # per kualitas rendah/sedang/tinggi
DEKAT = (90.0, 120.0, 150.0)
MAJU = 100.0                     # pusat streaming di depan kamera


def muat(out):
    d = open(os.path.join(out, "prefabs.bytes"), "rb").read()
    o = 4
    n, = struct.unpack_from("<i", d, o); o += 4
    P = {}
    for _ in range(n):
        L = d[o]; o += 1
        nama = d[o:o + L].decode(); o += L
        lods = []
        for _ in range(2):
            subs = []
            for _ in range(2):
                nv, ni = struct.unpack_from("<HH", d, o); o += 4
                v = np.frombuffer(d, "<f4", nv * 8, o).reshape(nv, 8); o += nv * 32
                t = np.frombuffer(d, "<u2", ni, o).reshape(-1, 3); o += ni * 2
                assert ni == 0 or t.max() < nv
                subs.append((v, t))
            lods.append(subs)
        P[nama] = lods
    assert o == len(d)
    return P


def instansi(v, x, y, z, yaw, sk):
    c, s = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
    R = np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
    w = v[:, :3] * sk @ R.T + (x, y, z)
    return w, v[:, 3:6] @ R.T, v[:, 6:8]


def statistik(T, P, pandang=1.0):
    sektor = {}
    for it in T.isi:
        sektor.setdefault((math.floor(it[1] / SEKTOR), math.floor(it[3] / SEKTOR)), []).append(it)
    tri = {k: [sum(len(s[1]) for it in v for s in P[it[0]][l]) for l in (0, 1)] for k, v in sektor.items()}
    draw = {k: [sum(any(len(P[it[0]][l][j][1]) for it in v) for j in (0, 1)) for l in (0, 1)] for k, v in sektor.items()}
    ruas = [(c0, min(c0 + 96, T.cum[-1])) for c0 in np.arange(0, T.cum[-1], 96)]
    hasil = []
    for q in range(3):
        terburuk = (0, 0, 0)
        for s in np.arange(T.start - 13, T.finish, 10):
            (x, z), (dx, dz) = sampel(T.p, T.cum, s)
            cx, cz = x - dx * 8, z - dz * 8
            mx, mz = cx + dx * MAJU, cz + dz * MAJU
            t = d = 0
            for k, v in tri.items():
                px, pz = (k[0] + .5) * SEKTOR, (k[1] + .5) * SEKTOR
                if math.hypot(px - mx, pz - mz) < RADIUS[q] * pandang:
                    l = 0 if math.hypot(px - cx, pz - cz) < DEKAT[q] else 1
                    t += v[l]; d += draw[k][l]
            for a, b in ruas:
                p = sampel(T.p, T.cum, (a + b) / 2)[0]
                if math.hypot(p[0] - mx, p[1] - mz) < RADIUS[q] * pandang + 60:
                    t += 2 * math.ceil((b - a) / 4); d += 1
            t += 2; d += 1  # tanah dasar
            terburuk = (max(terburuk[0], t), max(terburuk[1], d), 0)
        hasil.append(terburuk[:2])
    total = sum(v[0] for v in tri.values())
    return hasil, total, len(sektor)


# ------------------------------------------------------------------ rasterizer kecil
class Layar:
    def __init__(self, W, H, langit, yaw, f):
        self.W, self.H, self.f = W, H, f
        ys, xs = np.mgrid[0:H, 0:W]
        dx = (xs - W / 2) / f
        dy = (H * 0.44 - ys) / f
        az = np.arctan2(dy * 0 + np.cos(yaw) - dx * np.sin(yaw), np.sin(yaw) + dx * np.cos(yaw))
        el = np.arctan2(dy, np.sqrt(1 + dx * dx))
        L = np.array(langit.convert("RGB"))
        u = ((0.5 - az / (2 * math.pi)) % 1 * (L.shape[1] - 1)).astype(int)
        v = ((0.5 - el / math.pi) * (L.shape[0] - 1)).clip(0, L.shape[0] - 1).astype(int)
        self.c = L[v, u].astype(np.float32)
        self.z = np.zeros((H, W), np.float32)  # 1/z

    def tri(self, pv, uv, tex, terang, kabut, cut):
        """pv: 3x3 ruang kamera (kanan, atas, depan)."""
        dekat = 0.4
        poli = []
        for i in range(3):
            a, b = (pv[i], uv[i]), (pv[(i + 1) % 3], uv[(i + 1) % 3])
            ia, ib = a[0][2] >= dekat, b[0][2] >= dekat
            if ia:
                poli.append(a)
            if ia != ib:
                t = (dekat - a[0][2]) / (b[0][2] - a[0][2])
                poli.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
        for i in range(1, len(poli) - 1):
            self._isi([poli[0], poli[i], poli[i + 1]], tex, terang, kabut, cut)

    def _isi(self, v, tex, terang, kabut, cut):
        P = np.array([p for p, _ in v]); U = np.array([u for _, u in v])
        iz = 1 / P[:, 2]
        sx = self.W / 2 + P[:, 0] * iz * self.f
        sy = self.H * 0.44 - P[:, 1] * iz * self.f
        x0, x1 = max(0, int(sx.min())), min(self.W, int(sx.max()) + 1)
        y0, y1 = max(0, int(sy.min())), min(self.H, int(sy.max()) + 1)
        if x0 >= x1 or y0 >= y1:
            return
        xs, ys = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5)
        det = (sy[1] - sy[2]) * (sx[0] - sx[2]) + (sx[2] - sx[1]) * (sy[0] - sy[2])
        if abs(det) < 1e-9:
            return
        a = ((sy[1] - sy[2]) * (xs - sx[2]) + (sx[2] - sx[1]) * (ys - sy[2])) / det
        b = ((sy[2] - sy[0]) * (xs - sx[2]) + (sx[0] - sx[2]) * (ys - sy[2])) / det
        c = 1 - a - b
        m = (a >= -1e-6) & (b >= -1e-6) & (c >= -1e-6)
        if not m.any():
            return
        w = a * iz[0] + b * iz[1] + c * iz[2]
        m &= w > self.z[y0:y1, x0:x1]
        if not m.any():
            return
        aw, bw, cw, wm = a[m] * iz[0], b[m] * iz[1], c[m] * iz[2], w[m]
        u = (aw * U[0, 0] + bw * U[1, 0] + cw * U[2, 0]) / wm
        vv = (aw * U[0, 1] + bw * U[1, 1] + cw * U[2, 1]) / wm
        th, tw = tex.shape[:2]
        px = tex[((1 - vv % 1) * th).astype(int) % th, ((u % 1) * tw).astype(int) % tw]
        idx = np.nonzero(m)
        if cut:
            ok = px[:, 3] > 115
            idx = (idx[0][ok], idx[1][ok]); px, wm = px[ok], wm[ok]
        kab, fd = kabut
        f = np.exp(-((1 / wm) * fd) ** 2)[:, None]
        warna = np.minimum(255, px[:, :3] * terang) * f + np.array(kab) * (1 - f)
        yy, xx = idx[0] + y0, idx[1] + x0
        self.c[yy, xx] = warna
        self.z[yy, xx] = wm


def render(out, cfg, T, P, s, W=960, H=540):
    # supersampling 2x supaya tekstur foto tidak bergerigi di pratinjau
    return _render(out, cfg, T, P, s, W * 2, H * 2).resize((W, H), Image.LANCZOS)


def _render(out, cfg, T, P, s, W, H):
    tex = {n: np.array(Image.open(os.path.join(out, n + ".png")).convert("RGBA")) for n in ("atlas", "jalan", "tanah")}
    langit = Image.open(os.path.join(out, "langit.png"))
    (x, z), (dx, dz) = sampel(T.p, T.cum, s)
    cam = np.array((x - dx * 9, 3.6, z - dz * 9))
    yaw = math.atan2(dz, dx)
    kanan, atas, depan = np.array((dz, 0, -dx)), np.array((0, 1, 0)), np.array((dx, 0, dz))
    M = np.stack([kanan, atas, depan])
    L = Layar(W, H, langit, yaw, W * 0.62)
    grip = cfg["tema"] == "grip"
    kab = ((150, 164, 170), 0.0040) if grip else ((190, 104, 74), 0.0036)
    warna_cahaya = np.array((0.93, 0.98, 1.04)) if grip else np.array((1.08, 0.90, 0.78))
    batas_nyala = 0.0
    if cfg["tema"] == "hairpin":
        kab, warna_cahaya, batas_nyala = ((72, 48, 90), 0.0050), np.array((0.80, 0.68, 0.66)), 1 - 576 / 1024
    elif cfg["tema"] == "topspeed":
        kab, warna_cahaya = ((186, 214, 236), 0.0022), np.array((1.08, 1.06, 1.0))
    elif cfg["tema"] == "drift":
        kab, warna_cahaya, batas_nyala = ((180, 104, 80), 0.0040), np.array((1.06, 0.90, 0.80)), 1 - 576 / 1024
    elif cfg["tema"] == "pesisir":
        kab, warna_cahaya, batas_nyala = ((150, 78, 130), 0.0036), np.array((0.94, 0.80, 0.90)), 1 - 576 / 1024
    matahari = np.array((0.4, 0.75, -0.5)); matahari /= np.linalg.norm(matahari)

    def gambar(w, n, uv, t, tx, cut=False):
        pv = (w - cam) @ M.T
        for tri in np.asarray(t, int):
            p = pv[tri]
            if (p[:, 2] < 0.4).all() or p[:, 2].min() > 380:
                continue
            nn = n[tri[0]]
            cahaya = 0.78 + 0.32 * max(0.0, float(nn @ matahari))
            ao = 1.0 if cut else 0.72 + 0.28 * min(1.0, max(0.0, float(w[tri, 1].mean()) / 1.8))
            if tx is not tex["atlas"]:
                cahaya, ao = 1.06, 1.0
            nyala = tx is tex["atlas"] and float(uv[tri, 1].mean()) < batas_nyala
            L.tri(p, uv[tri], tx, np.array((1.05, 0.98, 0.9)) if nyala else warna_cahaya * cahaya * ao, kab, cut)

    e = T.tepi
    up = np.array((0, 1, 0.0))

    def kuad(pts, uvs, tx):
        gambar(np.array(pts, float), np.tile(up, (4, 1)), np.array(uvs, float), ((0, 1, 2), (0, 2, 3)), tx)

    # tanah: ubin dekat kamera supaya UV presisi
    for gx in range(-10, 11):
        for gz in range(-10, 11):
            x0, z0 = (math.floor(cam[0] / 32) + gx) * 32, (math.floor(cam[2] / 32) + gz) * 32
            kuad([(x0, -.12, z0), (x0, -.12, z0 + 32), (x0 + 32, -.12, z0 + 32), (x0 + 32, -.12, z0)],
                 [(0, 0), (0, 4), (4, 4), (4, 0)], tex["tanah"])
    for a in np.arange(max(0, s - 24), min(T.cum[-1] - 4, s + 340), 4.0):
        q = []
        for ss in (a, a + 4):
            (px, pz), (tx_, tz_) = sampel(T.p, T.cum, ss)
            q.append(((px - tz_ * e, 0, pz + tx_ * e), (px + tz_ * e, 0, pz - tx_ * e), ss / 20))
        kuad([q[0][0], q[1][0], q[1][1], q[0][1]],
             [(0, q[0][2] % 1), (0, q[0][2] % 1 + 0.2), (1, q[0][2] % 1 + 0.2), (1, q[0][2] % 1)], tex["jalan"])
    for nama, ix, iy, iz, iyaw, sk in T.isi:
        d = np.array((ix, 0, iz)) - cam
        if d @ depan < -25 or d @ depan > 330 or abs(d @ kanan) > 0.9 * max(0, d @ depan) + 40:
            continue
        lod = 0 if np.linalg.norm(d) < 150 else 1
        for j, (v, t) in enumerate(P[nama][lod]):
            if len(t):
                w, n, uv = instansi(v, ix, iy, iz, iyaw, sk)
                gambar(w, n, uv, t, tex["atlas"], j == 1)
    # banner WEB DEVELOPER: rumus sama dengan StartBanner.Place
    bp = os.path.join(out, "..", "..", "Tex", "banner_idin.png")
    if os.path.exists(bp):
        pojok, _ = banner(T)
        tb = np.array(Image.open(bp).convert("RGBA").resize((512, 512)))
        pv = (np.array(pojok) - cam) @ M.T
        uv = np.array([(0, 0.001), (0, 0.999), (0.999, 0.999), (0.999, 0.001)])
        for tri in ((0, 1, 2), (0, 2, 3)):
            L.tri(pv[list(tri)], uv[list(tri)], tb, np.array((0.95, 0.95, 0.95)), kab, False)
    # kotak penanda mobil (bukan model asli)
    for lat, warna in ((-2.6, (0, 200, 255)), (2.6, (255, 60, 60))):
        (px, pz), (tx_, tz_) = sampel(T.p, T.cum, s + 2)
        c = np.array((px + tz_ * lat, 0.75, pz - tx_ * lat))
        p = (c - cam) @ M.T
        if p[2] > 1:
            sx, sy, k = W / 2 + p[0] / p[2] * L.f, H * .44 - p[1] / p[2] * L.f, L.f / p[2]
            L.c[int(max(0, sy - .6 * k)):int(min(H, sy + .5 * k)), int(max(0, sx - k)):int(min(W, sx + k))] = warna
    return Image.fromarray(L.c.clip(0, 255).astype(np.uint8))


def banner(T):
    (x, z), (dx, dz) = sampel(T.p, T.cum, T.start - 13)
    fwd = np.array((dx, 0, dz)); kanan = np.array((dz, 0, -dx)); g = np.array((x, 0, z))
    w = h = 8.0
    base = g + fwd * 27 + kanan * (T.tepi + 3 + w * 0.15)
    ke = base - g; ke /= np.linalg.norm(ke)
    muka = fwd + ke; muka /= np.linalg.norm(muka)          # Slerp(.., 0.5) vektor satuan
    sx = np.array((muka[2], 0, -muka[0]))                  # +X lokal = cross(up, +Z lokal)
    pts = [base + sx * a + np.array((0, b, 0)) for a, b in ((-w / 2, 1.2), (-w / 2, 1.2 + h), (w / 2, 1.2 + h), (w / 2, 1.2))]
    facing = float(-muka @ ((g - base) / np.linalg.norm(g - base)))
    return pts, facing


def peta(T, path, judul):
    S = 640
    pts = np.array(T.p)
    lo, hi = pts.min(0), pts.max(0)
    k = (S - 60) / max(hi - lo)
    Q = lambda p: (30 + (p[0] - lo[0]) * k, S - 30 - (p[1] - lo[1]) * k)
    im = Image.new("RGB", (S, S), (14, 20, 34)); d = ImageDraw.Draw(im)
    d.line([Q(p) for p in T.p], fill=(0, 220, 255), width=4)
    for s, c, t in ((T.start, (80, 255, 120), "START"), (T.finish, (255, 90, 80), "FINIS")):
        x, y = Q(sampel(T.p, T.cum, s)[0])
        d.ellipse([x - 7, y - 7, x + 7, y + 7], fill=c); d.text((x + 10, y - 6), t, fill=c)
    d.text((10, 8), judul + "  (c) OpenStreetMap contributors", fill=(200, 210, 225))
    im.save(path)


if __name__ == "__main__":
    repo, keluar = sys.argv[1], sys.argv[2]
    os.makedirs(keluar, exist_ok=True)
    laporan = {}
    for rank in ([int(a) for a in sys.argv[3:]] or sorted(ARENA, reverse=True)):
        cfg, T, _, _, out = bangun(repo, rank)
        P = muat(out)
        hasil, total, nsek = statistik(T, P, {13: 0.82, 11: 0.85, 10: 0.85}.get(rank, 1.0))
        laporan["raja%d" % rank] = dict(
            panjang_balap_m=round(float(T.finish - T.start)), instans=len(T.isi), sektor=nsek,
            segitiga_total_lod0=int(total),
            terburuk_segitiga_drawcall={k: [int(a), int(b)] for k, (a, b) in zip(("rendah", "sedang", "tinggi"), hasil)},
            prefab={n: [sum(len(s[1]) for s in P[n][0]), sum(len(s[1]) for s in P[n][1])] for n in P},
        )
        pojok, facing = banner(T)
        jarak = min(T.jarak_jalan(a[0] + (b[0] - a[0]) * t, a[2] + (b[2] - a[2]) * t)
                    for a, b in [(pojok[0], pojok[3])] for t in np.linspace(0, 1, 30))
        laporan["raja%d" % rank]["banner"] = dict(menghadap_grid=round(facing, 2), jarak_ke_as_jalan_m=round(jarak, 1), tepi_jalan_m=T.tepi)
        peta(T, os.path.join(keluar, "peta_raja%d.png" % rank), "Raja #%d" % rank)
        for i, s in enumerate((T.start - 13, T.start + (820 if rank == 15 else 560))):
            render(out, cfg, T, P, s).save(os.path.join(keluar, "raja%d_%d.jpg" % (rank, i + 1)), quality=82)
    json.dump(laporan, open(os.path.join(keluar, "statistik.json"), "w"), indent=1)
    print(json.dumps(laporan))
