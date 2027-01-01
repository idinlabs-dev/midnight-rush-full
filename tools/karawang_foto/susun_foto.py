#!/usr/bin/env python3
"""Midnight Rush - susun tekstur FOTO ke atlas Jelajah Karawang (tata letak UV tetap).

python3 susun_foto.py <folder Assets> <folder sumber: gen/ dan cc0/> <folder tekstur asli>
Koordinat sel dibaca langsung dari MRKwAtlas.cs sehingga tidak ada UV yang bergeser.
Folder sumber: gen/{toko,atas,rumah,gedung,pohon,kendaraan,muka,depan,langit}.png dan
cc0/ (ambientCG *_1K-JPG_Color/NormalGL, sawah.jpg & air.jpg dari Pexels).
Folder tekstur asli = salinan Resources/Karawang/tex SEBELUM skrip dijalankan.
"""
import os, re, sys
import numpy as np
from PIL import Image, ImageFilter, ImageEnhance

ASET, SUMBER, ASLI = sys.argv[1:4]
TEX = os.path.join(ASET, "Resources/Karawang/tex")
rng = np.random.default_rng(7)
LZ = Image.LANCZOS

# ---------------------------------------------------------------- util
def buka(p, mode="RGB"): return Image.open(os.path.join(SUMBER, p)).convert(mode)
def arr(im): return np.asarray(im).astype(np.float32) / 255.0
def img(a): return Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8))
def lum(a): return a[..., 0] * .299 + a[..., 1] * .587 + a[..., 2] * .114

def cc0(nama, warna="Color"): return buka(f"cc0/{nama}_1K-JPG_{warna}.jpg")

def panggang(nama, kuat=1.0, terang=1.0):
    """Warna foto + bayangan dari normal map (genteng, seng, paving jadi timbul)."""
    c = arr(cc0(nama)); n = arr(cc0(nama, "NormalGL")) * 2 - 1
    l = np.array([-0.35, 0.65, 0.68]); l /= np.linalg.norm(l)
    s = (n @ l) / l[2]
    s = 1 + (s - 1) * kuat
    return img(c * s[..., None] * terang)

def petak(sumber, w, h, skala):
    """Ubin berulang: satu salinan sumber berukuran `skala` piksel."""
    s = sumber.resize((skala, skala), LZ)
    out = Image.new("RGB", (w, h))
    for x in range(0, w, skala):
        for y in range(0, h, skala): out.paste(s, (x, y))
    return out

def potong(im, w, h, cx=0.5, cy=0.5):
    """Potong tengah ke rasio w:h lalu ubah ukuran."""
    W, H = im.size; r = w / h
    if W / H > r: nw, nh = int(H * r), H
    else: nw, nh = W, int(W / r)
    x = int((W - nw) * cx); y = int((H - nh) * cy)
    return im.crop((x, y, x + nw, y + nh)).resize((w, h), LZ)

def grid(im, kol, brs, i, tepi=0.006):
    W, H = im.size; cw, ch = W / kol, H / brs; c, r = i % kol, i // kol
    return im.crop((int(c * cw + cw * tepi), int(r * ch + ch * tepi), int((c + 1) * cw - cw * tepi), int((r + 1) * ch - ch * tepi)))

def noise(w, h, skala):
    n = rng.random((max(2, h // skala), max(2, w // skala))).astype(np.float32)
    return arr(img(n).resize((w, h), Image.BICUBIC))

def terangkan(im, gamma=0.82, kontras=1.04):
    return ImageEnhance.Contrast(img(arr(im) ** gamma)).enhance(kontras).filter(ImageFilter.UnsharpMask(1.2, 60, 2))

# ---------------------------------------------------------------- chroma key
def kunci(im):
    a = arr(im.convert("RGB")); r, g, b = a[..., 0], a[..., 1], a[..., 2]
    m = np.minimum(r, b) - g
    al = np.clip((0.43 - m) / 0.22, 0, 1)
    al = arr(img(al).filter(ImageFilter.MinFilter(3)))          # kikis 1 px tepi bercampur latar
    dekat = arr(img((m > 0.25).astype(np.float32)).filter(ImageFilter.MaxFilter(9)))
    lebih = np.clip(m - 0.04 * (1 - dekat) + 0.03 * dekat, 0, None)
    a = a.copy(); a[..., 0] -= lebih * (0.92 + 0.08 * dekat); a[..., 2] -= lebih * (0.92 + 0.08 * dekat)
    return img(np.dstack([a, al]))

def rapat(rgba):
    al = np.asarray(rgba)[..., 3] > 110
    ys = np.where(al.sum(1) > 3)[0]; xs = np.where(al.sum(0) > 3)[0]
    return rgba.crop((xs[0], ys[0], xs[-1] + 1, ys[-1] + 1))

def rembes(rgba):
    """Isi warna piksel transparan dari tetangganya agar mipmap tidak bergaris gelap."""
    a = arr(rgba); al = a[..., 3:4]
    hasil = a[..., :3].copy(); isi = (al > 0.5).astype(np.float32)
    for rad in (2, 5, 12, 30):
        pm = img(a[..., :3] * (al > 0.5)).filter(ImageFilter.GaussianBlur(rad))
        w = img(np.repeat((al > 0.5).astype(np.float32), 3, 2)).filter(ImageFilter.GaussianBlur(rad))
        pm, w = arr(pm), arr(w)[..., :1]
        bisa = (isi < 0.5) & (w > 0.02)
        hasil = np.where(bisa, pm / np.maximum(w, 1e-3), hasil)
        isi = np.where(bisa, 1.0, isi)
    return img(np.dstack([hasil, al[..., 0]]))

# ---------------------------------------------------------------- atlas
def baca_uv(kelas):
    src = open(os.path.join(ASET, "Scripts/Karawang/MRKwAtlas.cs")).read()
    i = src.index("class " + kelas); j = src.find("public static class", i + 10)
    blok = src[i:j if j > 0 else len(src)]
    uv = r"new MRUv\(([\d.]+)f, ([\d.]+)f, ([\d.]+)f, ([\d.]+)f\)"
    hasil = {}
    for m in re.finditer(r"(\w+) = " + uv, blok): hasil[m[1]] = [tuple(map(float, m.groups()[1:]))]
    for m in re.finditer(r"MRUv\[\] (\w+) = \{(.*?)\};", blok, re.S):
        hasil[m[1]] = [tuple(map(float, x)) for x in re.findall(uv, m[2])]
    return hasil

class Atlas:
    def __init__(self, nama, w, h, asliW, kelas):
        self.w, self.h = w, h
        o = Image.open(os.path.join(ASLI, nama + ".png")).convert("RGBA")
        # warna dan alpha diubah ukurannya terpisah: Pillow mempremultiply dan menghitamkan RGB di bawah alpha 0
        self.im = o.convert("RGB").resize((w, h), LZ); self.im.putalpha(o.getchannel("A").resize((w, h), LZ))
        self.asli = self.im.copy(); self.uv = baca_uv(kelas); self.nama = nama
        self.tepi = w / asliW * 1.0      # UV disisipkan 1 px pada atlas asli
        self.dipakai = set()
    def kotak(self, k, i=0):
        u0, v0, u1, v1 = self.uv[k][i]
        return (int(round(u0 * self.w - self.tepi)), int(round((1 - v1) * self.h - self.tepi)),
                int(round(u1 * self.w + self.tepi)), int(round((1 - v0) * self.h + self.tepi)))
    def ukuran(self, k, i=0):
        x0, y0, x1, y1 = self.kotak(k, i); return x1 - x0, y1 - y0
    def lama(self, k, i=0): return self.asli.crop(self.kotak(k, i))
    def tempel(self, k, i, im, alpha=None):
        x0, y0, x1, y1 = self.kotak(k, i); w, h = x1 - x0, y1 - y0
        if im.size != (w, h): im = im.resize((w, h), LZ)
        if alpha is not None:
            a = np.full((h, w), alpha, np.float32) if np.isscalar(alpha) else alpha
            im = im.convert("RGB"); im.putalpha(img(a))
        self.im.paste(im.convert("RGBA"), (x0, y0))
        self.dipakai.add((k, i))
    def simpan(self):
        self.im.save(os.path.join(TEX, self.nama + ".png"), optimize=True)

# =============================================== ATLAS BANGUNAN 4096
B = Atlas("bangun", 4096, 4096, 2048, "MRAtlasB")
toko, atas, rumah, gedung = (buka(f"gen/{n}.png") for n in ("toko", "atas", "rumah", "gedung"))

def lampu(im, ambang=0.36, lebar=0.34, maks=0.92):
    """Alpha = masker cahaya: hanya interior/jendela terang yang menyala di malam hari."""
    a = arr(im); l = lum(a); hangat = np.clip((a[..., 0] - a[..., 2]) * 2 + 0.6, 0, 1)
    m = np.clip((l - ambang) / lebar, 0, 1) * (0.55 + 0.45 * hangat)
    return arr(img(m).filter(ImageFilter.GaussianBlur(1.5))) * maks

def fasad(k, i, sumber, terang=0.8, **kw):
    w, h = B.ukuran(k, i); s = potong(sumber, w, h, cy=kw.pop("cy", 0.5))
    m = lampu(s, **kw)
    B.tempel(k, i, terangkan(s, terang), m)

# urutan TOKO dipertahankan: 0 kelontong, 1 rolling, 2 apotek, 3 bengkel, 4 makanan, 5 kaca kantor, 6 tutup, 7 ponsel
for i in range(8): fasad("TOKO", i, grid(toko, 2, 4, i, 0.04), 0.78, cy=0.55, ambang=0.34)
for i in range(8): fasad("ATAS", i, grid(atas, 2, 4, i), 0.95, cy=0.42, ambang=0.52, lebar=0.25, maks=0.6)
for i in range(8):
    s = grid(rumah, 2, 4, i); W, H = s.size
    fasad("RUMAH", i, s.crop((4, int(H * .10), W - 4, int(H * .91))), 0.7, ambang=0.55, lebar=0.25)
for i, sel in enumerate((0, 1)):
    fasad("SAMPING", i, grid(atas, 2, 4, (5, 7)[sel]).crop((20, 20, 330, 300)), 0.92, ambang=0.55, maks=0.5)
g = [grid(gedung, 2, 4, i) for i in range(8)]
hotel = g[6].crop((0, 0, g[6].width, int(g[6].height * .52)))
fasad("GEDUNG", 0, hotel, 0.72, ambang=0.30)
fasad("GEDUNG", 1, g[2].crop((0, 30, g[2].width, 230)), 0.72, ambang=0.28)
fasad("GEDUNG", 2, g[5].crop((0, 40, g[5].width, g[5].height)), 0.72, ambang=0.24)
fasad("GEDUNG", 3, g[5].transpose(Image.FLIP_LEFT_RIGHT).crop((0, 0, g[5].width, 260)), 0.68, ambang=0.28)
fasad("GUDANG", 0, g[7], 0.7, ambang=0.6)
fasad("GUDANG", 1, g[7].crop((0, 0, int(g[7].width * .6), g[7].height)), 0.7, ambang=0.6)
fasad("MASJID", 0, g[0], 0.68)
fasad("SEKOLAH", 0, g[1], 0.75, ambang=0.5)
fasad("MALL", 0, g[2], 0.75, ambang=0.3)
fasad("PASAR", 0, g[3].crop((0, int(g[3].height * .22), g[3].width, int(g[3].height * .9))), 0.72, ambang=0.28)
fasad("STASIUN", 0, g[4].crop((0, 0, g[4].width, int(g[4].height * .74))), 0.75, ambang=0.45)

def pasang(k, i, im, alpha=0.0): B.tempel(k, i, potong(im, *B.ukuran(k, i)), alpha)

genteng = [panggang("RoofingTiles006", 1.3, 1.0), panggang("RoofingTiles012A", 1.6, 0.9), panggang("RoofingTiles013A", 1.8, 1.25)]
for i in range(3):
    w, h = B.ukuran("GENTENG", i)
    a = arr(petak(genteng[i], w, h, w)); a *= (0.82 + 0.3 * noise(w, h, 24))[..., None]
    B.tempel("GENTENG", i, img(a), 0.0)
seng = arr(panggang("CorrugatedSteel007A", 1.6))
w, h = B.ukuran("SENG")
gel = 0.78 + 0.28 * np.sin(np.arange(w) / w * 2 * np.pi * 9)[None, :, None]
karat = noise(w, h, 14)[..., None]
sa = arr(petak(img(np.repeat(lum(seng)[..., None], 3, 2)), w, h, w))
sa = sa * gel * np.array([.82, .86, .9]) * (1 - np.clip(karat - .55, 0, 1) * np.array([.4, 1.1, 1.6]))
B.tempel("SENG", 0, img(sa), 0.0)
plester = arr(cc0("PaintedPlaster017"))
def dinding(w, h, warna=1.0):
    a = arr(petak(img(plester), w, h, max(w, h)))
    a = a * (0.86 + 0.2 * noise(w, h, 40))[..., None] * (1 - 0.10 * np.clip(noise(w, h, 6) - .5, 0, 1))[..., None]
    return a * warna
w, h = B.ukuran("DAK"); B.tempel("DAK", 0, img(arr(cc0("Concrete034").resize((w, h), LZ)) * (0.72 + 0.18 * noise(w, h, 30))[..., None]), 0.0)
w, h = B.ukuran("POLOS"); B.tempel("POLOS", 0, img(dinding(w, h, 1.08)), 0.0)
def silinder(w, h): x = np.linspace(-1, 1, w)[None, :, None]; return 0.45 + 0.65 * np.sqrt(1 - (x * 0.93) ** 2)
metal = lum(arr(cc0("Metal032")))
w, h = B.ukuran("TOREN")
rib = 1 - 0.22 * (np.abs(np.sin(np.arange(h) / h * np.pi * 7)) < 0.18)[:, None, None]
B.tempel("TOREN", 0, img(arr(img(metal).resize((w, h)).convert("RGB")) * silinder(w, h) * rib * np.array([1.45, .82, .3])), 0.0)
w, h = B.ukuran("KUBAH")
keramik = lum(arr(panggang("RoofingTiles012A", 2.2).resize((w, h), LZ)))[..., None]
B.tempel("KUBAH", 0, img(keramik / keramik.mean() * np.array([.10, .46, .36]) * (0.85 + .3 * noise(w, h, 10))[..., None]), 0.06)

def aspal(w, h, skala, terang=0.85):
    a = arr(petak(cc0("Asphalt012"), w, h, skala)); l = lum(a)[..., None]
    return np.repeat(l, 3, 2) * np.array([.96, .99, 1.05]) * terang * (0.86 + .28 * noise(w, h, max(8, w // 5)))[..., None]
w, h = B.ukuran("JALAN_KECIL")
j = aspal(w, h, w, 1.35); x = np.linspace(0, 1, w)[None, :, None]
j *= 1 - 0.12 * np.exp(-((x - .28) / .08) ** 2) - 0.12 * np.exp(-((x - .72) / .08) ** 2)
t = np.clip((np.abs(x - .5) - .42) / .08, 0, 1)
j = j * (1 - t) + arr(petak(cc0("Gravel023"), w, h, w)) * 0.35 * t
B.tempel("JALAN_KECIL", 0, img(j), 0.0)
pav = panggang("PavingStones070", 1.0, 0.85)
w, h = B.ukuran("PAVING"); B.tempel("PAVING", 0, petak(pav, w, h, w), 0.0)
w, h = B.ukuran("JALAN_TANAH")
tanah = arr(petak(cc0("Ground048"), w, h, w)) * np.array([1.35, 1.25, 1.05])
x = np.linspace(0, 1, w)[None, :, None]
tanah *= 1 - 0.3 * np.exp(-((x - .3) / .09) ** 2) - 0.3 * np.exp(-((x - .7) / .09) ** 2)
B.tempel("JALAN_TANAH", 0, img(tanah), 0.0)
w, h = B.ukuran("HALAMAN"); B.tempel("HALAMAN", 0, petak(panggang("PavingStones070", .7, .72), w, h, w // 2), 0.0)
w, h = B.ukuran("RUMPUT"); B.tempel("RUMPUT", 0, petak(cc0("Grass004"), w, h, w), 0.0)

for i in range(len(B.uv["KANOPI"])):                      # terpal bergaris: lipatan + serat + kotor
    a = arr(B.lama("KANOPI", i).convert("RGB")); h, w = a.shape[:2]
    lipat = 0.86 + 0.16 * np.sin(np.arange(w) / w * 2 * np.pi * 8)[None, :] + 0.12 * (noise(w, h, 9) - .5)
    turun = np.linspace(1.08, 0.7, h)[:, None]
    B.tempel("KANOPI", i, img(a * (lipat * turun * (0.9 + .2 * noise(w, h, 2)))[..., None] * 0.92), 0.0)

kotor = cc0("Concrete034")
def papan(k, i):
    """Papan nama: teks asli dipertahankan, diberi tekstur cetak, sorot lampu, dan bingkai aluminium."""
    a = arr(B.lama(k, i).convert("RGB")); h, w = a.shape[:2]
    tek = lum(arr(potong(kotor, w, h, cx=rng.random(), cy=rng.random())))
    tek = 1 + (tek - tek.mean()) * 0.9
    x = np.linspace(0, 1, w)[None, :]; y = np.linspace(0, 1, h)[:, None]
    sorot = 0.80 + 0.22 * np.exp(-((x - .5) / .42) ** 2) + 0.10 * (1 - y)
    noda = 1 - 0.28 * np.clip(noise(w, h, 18) - .55, 0, 1) - 0.18 * y ** 4
    a = a * (tek * sorot * noda * (0.96 + .08 * noise(w, h, 2)))[..., None]
    t = max(3, h // 16)
    m = arr(petak(cc0("Metal032"), w, h, w)) * 0.55
    bingkai = np.ones((h, w), bool); bingkai[t:-t, t:-t] = False
    a = np.where(bingkai[..., None], m, a)
    a[:2] *= 1.6; a[t:t + 3, t:-t] *= 0.55
    al = np.where(bingkai, 0.0, 0.62)
    B.tempel(k, i, img(a), al.astype(np.float32))
for k in ("PAPAN", "BESAR"):
    for i in range(len(B.uv[k])): papan(k, i)
B.simpan()

# =============================================== ATLAS PROP 4096 x 2048
P = Atlas("prop", 4096, 2048, 2048, "MRAtlasP")
pohon, kend, muka, depan = (buka(f"gen/{n}.png") for n in ("pohon", "kendaraan", "muka", "depan"))

_lbl = {}
def sel_kunci(sumber, kol, brs, i):
    """Ambil objek utuh per sel (berdasar titik pusat), walau melewati garis grid."""
    from scipy import ndimage
    if id(sumber) not in _lbl:
        k = np.asarray(kunci(sumber)).copy(); l, n = ndimage.label(ndimage.binary_dilation(k[..., 3] > 110, iterations=2))
        _lbl[id(sumber)] = (k, l, ndimage.center_of_mass(k[..., 3] > 110, l, range(1, n + 1)), ndimage.find_objects(l))
    k, l, pusat, obj = _lbl[id(sumber)]
    H, W = l.shape; pilih = []
    for j, (cy, cx) in enumerate(pusat):
        if int(cx * kol / W) == i % kol and int(cy * brs / H) == i // kol: pilih.append(j + 1)
    besar = max((l == j).sum() for j in pilih)
    pilih = [j for j in pilih if (l == j).sum() > besar * 0.004]
    m = k.copy(); m[..., 3] = np.where(np.isin(l, pilih), m[..., 3], 0)
    return rapat(Image.fromarray(m))

def sprite(k, i, s, terang=0.92, jarak=2, bawah=True):
    w, h = P.ukuran(k, i)
    kanvas = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    s = s.resize((w - 2 * jarak, h - jarak - (0 if bawah else jarak)), LZ)
    rgb = ImageEnhance.Brightness(s.convert("RGB")).enhance(terang).filter(ImageFilter.UnsharpMask(1, 70, 2))
    rgb.putalpha(s.getchannel("A"))
    kanvas.paste(rgb, (jarak, jarak))
    P.tempel(k, i, rembes(kanvas))

for i in range(3): sprite("POHON", i, sel_kunci(pohon, 3, 2, i))
sprite("PISANG", 0, sel_kunci(pohon, 3, 2, 3))
sprite("SEMAK", 0, sel_kunci(pohon, 3, 2, 4))
sprite("RUMPUT_TUFT", 0, sel_kunci(pohon, 3, 2, 5))

mobil = [sel_kunci(kend, 3, 2, i) for i in range(3)]
for i in range(3): sprite("MOBIL", i, mobil[i])
for i in range(3): sprite("MOTOR", i, sel_kunci(kend, 3, 2, 3 + i))
for i in range(3): sprite("MUKA", i, sel_kunci(muka, 3, 2, i))

# foto depan ditaruh di ruang atlas yang masih kosong (koordinat dipakai MRKwFoto.cs)
terisi = [P.kotak(k, i) for k in P.uv for i in range(len(P.uv[k]))]
def cari_kosong(w, h):
    for y in range(P.h - h - 4, 0, -8):
        for x in range(0, P.w - w - 4, 8):
            if all(x + w + 4 <= a or x >= c + 4 or y + h + 4 <= b or y >= d + 4 for a, b, c, d in terisi):
                if np.asarray(P.asli.crop((x, y, x + w, y + h)))[..., 3].max() == 0: return x, y
    raise SystemExit("atlas prop penuh")
uv_depan = []
for i in range(3):
    w, h = P.ukuran("MUKA", i); x, y = cari_kosong(w, h); terisi.append((x, y, x + w, y + h))
    u = ((x + 2) / P.w, 1 - (y + h - 2) / P.h, (x + w - 2) / P.w, 1 - (y + 2) / P.h)
    uv_depan.append(u)
    P.uv.setdefault("DEPAN", []).append(u)
    sprite("DEPAN", i, sel_kunci(depan, 3, 1, i))

for i in range(2): sprite("GEROBAK", i, sel_kunci(muka, 3, 2, 3 + i))
pos = sel_kunci(muka, 3, 2, 5).convert("RGB")
pw, ph = pos.size
P.tempel("POS", 0, potong(pos.crop((int(pw * .13), int(ph * .17), int(pw * .61), int(ph * .93))), *P.ukuran("POS")), 1.0)

def isi(k, i, im, alpha=1.0): P.tempel(k, i, potong(im.convert("RGB"), *P.ukuran(k, i)), alpha)
def polos(k, tekstur, warna):
    w, h = P.ukuran(k); l = lum(arr(tekstur.resize((w * 2, h * 2), LZ).crop((0, 0, w, h))))[..., None]
    P.tempel(k, 0, img(l / max(l.mean(), .05) * np.array(warna) / 255), 1.0)
lama = {k: np.asarray(P.lama(k).convert("RGB")).reshape(-1, 3).mean(0) for k in
        ("ABU", "GELAP", "PUTIH", "KUNING", "KAYU", "MERAH", "BIRU", "HIJAU", "BETON")}
for k, t in (("ABU", "Metal032"), ("GELAP", "Metal032"), ("PUTIH", "PaintedPlaster017"), ("KUNING", "PaintedPlaster017"),
             ("KAYU", "Wood051"), ("MERAH", "PaintedPlaster017"), ("BIRU", "PaintedPlaster017"),
             ("HIJAU", "PaintedPlaster017"), ("BETON", "Concrete034")):
    polos(k, cc0(t), lama[k])

def cetak(k, i, kain=0.0, kusam=0.35):
    """Media cetak/cat: gambar lama + butiran bahan, lipatan kain, dan noda cuaca."""
    o = P.lama(k, i); a = arr(o.convert("RGB")); al = arr(o.getchannel("A")); h, w = a.shape[:2]
    tek = lum(arr(potong(kotor, w, h, cx=rng.random(), cy=rng.random())))
    a = a * (1 + (tek - tek.mean()) * 0.8)[..., None]
    a = a * (1 - kusam * np.clip(noise(w, h, 14) - .5, 0, 1))[..., None]
    if kain > 0:
        x = np.linspace(0, 1, w)[None, :]; y = np.linspace(0, 1, h)[:, None]
        a = a * (1 + kain * np.sin((x * 5 + y * 0.8 + noise(w, h, 40) * 0.8) * 2 * np.pi) * (0.4 + .6 * y))[..., None]
    P.tempel(k, i, img(a), al)
for i in range(6): cetak("SPANDUK", i, 0.13)
for i in range(4): cetak("BALIHO", i, 0.04, 0.2)
for i in range(4): cetak("GAPURA", i, 0.0, 0.45)
for i in range(4): cetak("RAMBU", i, 0.0, 0.5)
for k in ("HALTE", "TUGU", "POMPA", "LAMPU_MERAH", "KERB"): cetak(k, 0)
cetak("TENDA_MUKA", 0, 0.14)
cetak("TENDA", 0, 0.18)
o = P.lama("PAGAR_BESI"); w, h = o.size
bm = arr(petak(cc0("Metal032"), w, h, w)) * 0.32 * (0.7 + .6 * noise(w, h, 3))[..., None]
P.tempel("PAGAR_BESI", 0, img(bm), arr(o.getchannel("A")))
w, h = P.ukuran("PAGAR_TEMBOK")
bata = arr(potong(cc0("Bricks059"), w, h)); pl = dinding(w, h, 0.82)
kelupas = np.clip((noise(w, h, 22) - .68) * 8, 0, 1)[..., None]
tembok = pl * (1 - kelupas) + bata * kelupas; tembok[: h // 9] *= 0.55; tembok[-h // 6:] *= np.array([.6, .66, .52])
P.tempel("PAGAR_TEMBOK", 0, img(tembok), arr(P.lama("PAGAR_TEMBOK").getchannel("A")))
isi("TROTOAR", 0, petak(panggang("PavingStones070", 1.0, 0.9), *P.ukuran("TROTOAR"), P.ukuran("TROTOAR")[0]))
def cat_jalan(k, warna, aus):
    w, h = P.ukuran(k); a = aspal(w, h, 256, 0.85); c = np.array(warna) / 255
    m = np.clip(1.25 - aus * np.clip(noise(w, h, 3) - .45, 0, 1) * 3, 0, 1)[..., None]
    return w, h, a, a * (1 - m) + c * m
w, h, a, c = cat_jalan("ZEBRA", (205, 203, 192), 0.55)
garis = (np.floor(np.linspace(0, 10, w, endpoint=False)).astype(int) % 2 == 0)[None, :, None]
P.tempel("ZEBRA", 0, img(np.where(garis, c, a)), 1.0)
w, h, a, c = cat_jalan("MARKA", (205, 203, 192), 0.4); P.tempel("MARKA", 0, img(c), 1.0)
P.simpan()

# =============================================== TANAH, JALAN, AIR, REL
def asli(n): return Image.open(os.path.join(ASLI, n + ".png")).convert("RGBA")
def simpan(n, a): img(a).convert("RGBA").save(os.path.join(TEX, n + ".png"), optimize=True)

for n in ("aspal", "aspal1", "aspal2"):
    o = asli(n); W, H = o.width * 4, o.height * 4
    base = aspal(W, H, 512, 1.0)
    rep = W / 1024
    x = np.linspace(0, 1, W)[None, :]
    if n != "aspal":                       # jejak ban di tiap lajur
        for pusat in (.16, .36, .64, .84): base *= (1 - 0.13 * np.exp(-((x - pusat) / .035) ** 2))[..., None]
    tambal = np.clip((noise(W, H, 150) - .74) * 4, 0, 1)[..., None]
    base *= 1 - 0.08 * tambal
    orig = arr(o.resize((W, H), Image.BILINEAR).convert("RGB"))
    m = np.clip((lum(orig) - 0.36) / 0.22, 0, 1)
    aus = np.clip(1.15 - np.clip(noise(W, H, 5) - .5, 0, 1) * 1.4, 0, 1)
    m = (m * aus)[..., None]
    cat = orig * (0.88 + 0.2 * noise(W, H, 3))[..., None]
    simpan(n, base * (1 - m) + cat * m)

def mulus(im, ukuran):
    """Buat foto bisa diulang tanpa garis sambungan."""
    a = arr(im.resize((ukuran, ukuran), LZ)); b = np.roll(a, (ukuran // 2, ukuran // 2), (0, 1))
    r = np.abs(np.linspace(-1, 1, ukuran))
    w = np.clip((np.maximum(r[None, :], r[:, None]) - 0.7) / 0.3, 0, 1)[..., None]
    return a * (1 - w) + b * w

s = buka("cc0/sawah.jpg"); W, H = s.size
simpan("sawah", mulus(s.crop((int(W * .15), int(H * .3), int(W * .15 + H * .65), int(H * .95))), 1024) * 0.82)
t = mulus(cc0("Ground048"), 1024) * np.array([1.2, 1.15, 1.0])
r = mulus(cc0("Grass004"), 1024) * 0.75
m = np.clip((noise(1024, 1024, 90) - .45) * 3, 0, 1)[..., None]
m *= np.clip(np.minimum(np.linspace(0, 8, 1024), np.linspace(8, 0, 1024)), 0, 1)[None, :, None]
simpan("tanah", t * (1 - m) + r * m)
beton = mulus(cc0("Concrete034"), 1024) * 0.52 * (0.85 + .3 * noise(1024, 1024, 70))[..., None]
for p in (0, 512): beton[p:p + 6] *= 0.55; beton[:, p:p + 6] *= 0.55
simpan("industri", beton)
air = buka("cc0/air.jpg"); W, H = air.size
a = arr(potong(air.crop((0, H // 3, W, H)), 512, 1024))
b = a[::-1]; r = np.linspace(0, 1, 1024)[:, None, None]
w = np.clip((np.abs(r * 2 - 1) - .6) / .4, 0, 1)
a = a * (1 - w) + b * w
simpan("air", a * np.array([.8, .95, .95]))

o = arr(asli("rel").resize((512, 1024), Image.NEAREST).convert("RGB"))
kerikil = arr(petak(cc0("Gravel023"), 512, 1024, 512)) * np.array([.46, .42, .38])
kayu = arr(petak(cc0("Wood051"), 512, 1024, 512)) * 0.95
l = lum(o); rel = l > 0.6; bantal = l < 0.22
hasil = np.where(bantal[..., None], kayu, kerikil)
x = np.arange(512)
kol = np.where(rel.mean(0) > 0.5)[0]
for grup in np.split(kol, np.where(np.diff(kol) > 1)[0] + 1):
    c, h2 = grup.mean(), len(grup) / 2
    d = (x - c) / h2
    kilap = 0.25 + 0.6 * np.exp(-((d + .15) / .35) ** 2)
    for xi in grup:
        hasil[:, xi] = kilap[xi] * np.array([.9, .92, .95])
    hasil[:, int(grup[-1]) + 1:int(grup[-1]) + 14] *= 0.5
simpan("rel", hasil)

w = 512
trot = arr(petak(panggang("PavingStones070", 1.0, 0.92), w, w, w))
k = int(w * 12 / 128)
blok = np.where((np.arange(w) < w // 2)[:, None, None], 0.12, 0.8) * (0.8 + .3 * noise(w, w, 5))[..., None]
trot[:, :k] = blok[:, :k]
simpan("trotoar", trot)

# =============================================== LANGIT + BENGKEL
buka("gen/langit.png").resize((2048, 880), LZ).save(os.path.join(TEX, "langit.png"), optimize=True)
cc0("Bricks059").resize((1024, 1024), LZ).save(os.path.join(TEX, "bengkel_bata.png"), optimize=True)
img(dinding(512, 512, 0.9)).save(os.path.join(TEX, "bengkel_plester.png"), optimize=True)
cc0("Concrete034").resize((1024, 1024), LZ).save(os.path.join(TEX, "bengkel_beton.png"), optimize=True)
img(seng[..., :3]).resize((512, 512), LZ).save(os.path.join(TEX, "bengkel_seng.png"), optimize=True)

# =============================================== PROFIL 3D MOBIL (dari siluet foto)
def profil(s, n=24):
    al = np.asarray(s)[..., 3] > 110; H, W = al.shape; atas_, bawah_ = [], []
    for i in range(n + 1):
        x = int(min(W - 1, max(0, i / n * (W - 1)))); x0, x1 = max(0, x - 3), min(W, x + 4)
        kolom = al[:, x0:x1].sum(1) >= 3
        ys = np.where(kolom)[0]
        if len(ys) == 0: ys = np.where(al[:, x0:x1].any(1))[0]
        if len(ys) == 0: print("kolom kosong", i, W, H, al.sum(0).nonzero()[0][:5]); ys = np.array([H - 1])
        atas_.append(1 - ys[0] / H)
    for i in (1, n - 1): atas_[i] = max(atas_[i], 0.3)
    return atas_
def f(v): return f"{v:.4f}f"
baris = ["// DIBUAT OTOMATIS oleh tools/karawang_foto/susun_foto.py dari siluet foto mobil.",
         "namespace MidnightRush.Karawang", "{", "    public static class MRKwFoto", "    {",
         "        // tinggi atap per 1/24 panjang mobil (0 = bemper depan), relatif tinggi foto"]
baris.append("        public static readonly float[][] Profil = {")
for s in mobil: baris.append("            new[] { " + ", ".join(f(v) for v in profil(s)) + " },")
baris += ["        };", "        public static readonly MRUv[] Depan = {"]
for u in uv_depan: baris.append(f"            new MRUv({u[0]:.5f}f, {u[1]:.5f}f, {u[2]:.5f}f, {u[3]:.5f}f),")
baris += ["        };", "    }", "}", ""]
open(os.path.join(ASET, "Scripts/Karawang/MRKwFoto.cs"), "w").write("\n".join(baris))
print("selesai")

# =============================================== perkecil PNG (pembulatan halus, tak terlihat setelah ASTC)
import glob
for n in ("bangun","prop","aspal","aspal1","aspal2","sawah","tanah","industri","air","rel","trotoar","langit","bengkel_bata","bengkel_plester","bengkel_beton","bengkel_seng"):
    p = os.path.join(TEX, n + ".png"); o = Image.open(p)
    if n in ("aspal1", "aspal2"): o = o.resize((768, 1536), LZ)
    elif n in ("aspal", "tanah", "sawah", "industri", "bengkel_bata", "bengkel_beton"): o = o.resize((768, 768), LZ)
    a = np.asarray(o).copy()
    a[..., :3] = np.minimum(255, (a[..., :3].astype(np.uint16) + 3) // 6 * 6)
    Image.fromarray(a).save(p, optimize=True)
print("ukuran dirapikan")
