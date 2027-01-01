#!/usr/bin/env python3
"""Tekstur FOTO untuk arena Raja #15-#12 (menggantikan gambar polos buatan kode).
Tata letak atlas (UV) sama persis dengan buat_arena_raja.py; hanya isinya yang diganti foto.

Pakai:  python3 tools/foto_tekstur.py <folder_repo> [folder_material] [rank ...]
  foto livery : tools/livery/*.jpg
  material    : ambientCG (CC0), diunduh otomatis ke folder_material
  langit      : Poly Haven (CC0), diunduh otomatis ke folder_material
"""
import io, math, os, random, sys, urllib.request, zipfile
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter

DI_SINI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DI_SINI)
import buat_arena_raja as G

LIVERY = os.path.join(DI_SINI, "livery")
SUMBER = "/tmp/mr_material"
S = 2                      # atlas akhir 2048 px (UV tidak berubah)
AT = G.AT * S

# ------------------------------------------------------------------ bahan dasar
def unduh(url, tujuan):
    if not os.path.exists(tujuan):
        req = urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"})
        with urllib.request.urlopen(req) as r, open(tujuan, "wb") as f:
            f.write(r.read())
    return tujuan


def material(nama, peta="Color"):
    folder = os.path.join(SUMBER, nama)
    if not os.path.isdir(folder):
        os.makedirs(SUMBER, exist_ok=True)
        z = unduh("https://ambientcg.com/get?file=%s_1K-JPG.zip" % nama, folder + ".zip")
        zipfile.ZipFile(z).extractall(folder)
    return Image.open(os.path.join(folder, "%s_1K-JPG_%s.jpg" % (nama, peta))).convert("RGB")


def hdri(nama):
    os.makedirs(SUMBER, exist_ok=True)
    return Image.open(unduh("https://dl.polyhaven.org/file/ph-assets/HDRIs/extra/Tonemapped%%20JPG/%s.jpg" % nama,
                            os.path.join(SUMBER, nama + ".jpg"))).convert("RGB")


def livery(nama, q):
    """Kuadran q (0 kiri-atas, 1 kanan-atas, 2 kiri-bawah, 3 kanan-bawah)."""
    im = Image.open(os.path.join(LIVERY, nama + ".jpg")).convert("RGB")
    w, h = im.width // 2, im.height // 2
    p = 8
    return im.crop(((q % 2) * w + p, (q // 2) * h + p, (q % 2 + 1) * w - p, (q // 2 + 1) * h - p))


def potongan(nama, q):
    """Lepas latar magenta -> RGBA, dipangkas pas ke objek."""
    a = np.array(livery(nama, q)).astype(np.float32)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    magenta = np.minimum(r, b) - g                      # tinggi = latar
    alfa = np.clip((110 - magenta) / 60, 0, 1)
    lebih = np.clip(magenta, 0, None) * (magenta > 12)  # buang pantulan ungu di tepi
    a[..., 0] = r - lebih * 0.8
    a[..., 2] = b - lebih * 0.8
    im = Image.fromarray(np.dstack([np.clip(a, 0, 255), alfa * 255]).astype(np.uint8), "RGBA")
    return im.crop(im.getchannel("A").point(lambda v: 255 if v > 128 else 0).getbbox())


def rapikan_alfa(im):
    """Isi warna piksel transparan dengan warna tetangga supaya mipmap tidak berpinggiran."""
    a = np.array(im.convert("RGBA")).astype(np.float32)
    al = a[..., 3:] / 255.0
    rgb, isi = a[..., :3], al > 0.5
    dasar = (rgb * al).sum((0, 1)) / max(al.sum(), 1)
    hasil = np.where(isi, rgb, dasar)
    for rad in (24, 10, 4):
        w = np.array(Image.fromarray((al[..., 0] * 255).astype(np.uint8)).filter(ImageFilter.BoxBlur(rad))) / 255.0
        c = np.array(Image.fromarray((rgb * al).astype(np.uint8)).filter(ImageFilter.BoxBlur(rad))).astype(np.float32)
        hasil = np.where((~isi) & (w[..., None] > 0.02), c / np.maximum(w[..., None], 0.02), hasil)
    a[..., :3] = np.clip(hasil, 0, 255)
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def ubin(tex, w, h, px_x, px_y=None):
    """Susun tekstur berulang mengisi w x h; satu ubin berukuran px_x x px_y."""
    t = tex.resize((max(1, int(px_x)), max(1, int(px_y or px_x))), Image.LANCZOS)
    im = Image.new(tex.mode, (w, h))
    for x in range(0, w, t.width):
        for y in range(0, h, t.height):
            im.paste(t, (x, y))
    return im


def warnai(tex, rgb, kontras=1.0):
    """Beri warna pada foto material, detail terang-gelapnya tetap."""
    a = np.array(tex.convert("RGB")).astype(np.float32)
    lum = a.mean(2)
    k = 1 + (lum / max(lum.mean(), 1) - 1) * kontras
    return Image.fromarray(np.clip(np.array(rgb, np.float32) * k[..., None], 0, 255).astype(np.uint8))


def relief(nama, w, h, px, kuat=0.9):
    """Warna material dengan bayangan dari normal map dipanggang ke dalamnya (kesan 3D)."""
    c = np.array(ubin(material(nama), w, h, px)).astype(np.float32)
    n = np.array(ubin(material(nama, "NormalGL"), w, h, px)).astype(np.float32) / 127.5 - 1
    L = np.array((-0.35, 0.65, 0.67))
    k = 1 + kuat * ((n @ L) - L[2])
    return Image.fromarray(np.clip(c * k[..., None], 0, 255).astype(np.uint8))


def lapuk(im, kuat=0.8, seed=1):
    """Kotoran & goresan nyata (foto papan logam tua) di atas gambar."""
    rng = random.Random(seed)
    g = livery("kaca", 3).convert("L")
    x, y = rng.randrange(g.width // 2), rng.randrange(g.height // 2)
    w = max(64, min(g.width - x, im.width * 2))
    g = g.crop((x, y, x + w, y + max(32, min(g.height - y, int(w * im.height / im.width))))).resize(im.size, Image.LANCZOS)
    k = np.array(g).astype(np.float32)
    k = 1 + (k / max(np.percentile(k, 75), 1) - 1) * kuat
    yy = np.linspace(0, 1, im.height)[:, None]
    k *= 1.04 - 0.14 * yy ** 3                       # lebih kusam di bagian bawah
    a = np.array(im.convert("RGBA")).astype(np.float32)
    a[..., :3] = np.clip(a[..., :3] * np.clip(k, 0.45, 1.1)[..., None], 0, 255)
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def muat_ke(obj, w, h, bawah=True):
    """Regangkan potongan foto mengisi kotak (disisakan tepi tipis transparan)."""
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    o = obj.resize((w - 8, h - (4 if bawah else 8)), Image.LANCZOS)
    im.paste(o, (4, 4))
    return im


# ------------------------------------------------------------------ isi tiap bagian atlas
def isi_bagian(nama, asli, w, h, tema):
    """asli = gambar lama bagian itu (ukuran w x h); kembalikan foto penggantinya."""
    rumah = ["dinding_hijau", "dinding_biru", "dinding_krem", "dinding_merah"]
    if nama in rumah:
        return livery("rumah", rumah.index(nama)).resize((w, h), Image.LANCZOS)
    if nama.endswith("_polos"):
        f = livery("rumah", rumah.index(nama[:-6]))
        f = f.crop((0, 0, int(f.width * .072), f.height)).resize((max(8, w // 7), h), Image.LANCZOS)
        im = Image.new("RGB", (w, h))
        for i, x in enumerate(range(0, w, f.width)):
            im.paste(f if i % 2 == 0 else f.transpose(Image.FLIP_LEFT_RIGHT), (x, 0))
        return im
    if nama in ("genteng", "genteng_tua"):
        warna = {"genteng": (166, 82, 52), "genteng_tua": (116, 70, 56)}[nama]
        if tema == "hairpin":
            warna = (150, 78, 56)
        t = warnai(relief("RoofingTiles006", w, h, h * 0.9, 1.4), warna, 1.1)
        d = np.array(t).astype(np.float32)
        langkah = h / 10
        for y in range(h):                       # bayangan tiap baris genteng
            f = (y % langkah) / langkah
            gel = np.abs(np.sin(np.arange(w) / (h / 14.0) * math.pi))
            d[y] *= (0.62 + 0.5 * min(1, f * 1.8)) * (0.8 + 0.28 * gel)[:, None]
        return lapuk(Image.fromarray(np.clip(d, 0, 255).astype(np.uint8)), 0.6, 3)
    if nama == "seng" or (nama == "atap" and tema == "agresif"):
        return warnai(relief("CorrugatedSteel005", w, h, h), (108, 112, 120), 1.3)

    pabrik = ["pabrik_putih", "pabrik_biru", "pabrik_abu"]
    if nama in pabrik:
        f = livery("gudang", pabrik.index(nama))
        im = ubin(f, w, h, h * 0.92, h)
        # papan nama perusahaan dicat, ikut lapuk
        label = asli.crop((0, int(h * 14 / 192), w, int(h * 62 / 192)))
        im.paste(lapuk(label, 0.9, 5).convert("RGB"), (0, int(h * 0.06)))
        return im
    kont = ["kont_merah", "kont_biru", "kont_hijau", "kont_oranye"]
    if nama in kont:
        f = livery("kontainer", kont.index(nama))
        im = f.crop((0, f.height // 4, f.width, f.height * 3 // 4)).resize((w, h), Image.LANCZOS)
        # tulisan livery dicat di atas gelombang baja
        a, o = np.array(im).astype(np.float32), np.array(asli.convert("RGB")).astype(np.float32)
        putih = np.clip((o.min(2) - 170) / 60, 0, 1)[..., None]
        lum = a.mean(2, keepdims=True) / max(a.mean(), 1)
        a = a * (1 - putih * 0.92) + np.clip(232 * (0.35 + 0.65 * lum), 0, 255) * putih * 0.92
        return Image.fromarray(a.astype(np.uint8))

    truk = livery("gudang", 3)
    if nama == "kabin_samping":
        return truk.resize((w, h), Image.LANCZOS)
    if nama == "kabin":
        cat = truk.crop((int(truk.width * .45), int(truk.height * .55), int(truk.width * .75), int(truk.height * .85)))
        im = cat.resize((w, h), Image.LANCZOS)
        kaca = truk.crop((int(truk.width * .30), int(truk.height * .15), int(truk.width * .68), int(truk.height * .42)))
        im.paste(kaca.resize((int(w * .86), int(h * .38)), Image.LANCZOS), (int(w * .07), int(h * .08)))
        grill = warnai(relief("CorrugatedSteel005", int(w * .5), int(h * .24), h * .3, 2), (70, 72, 78), 2)
        im.paste(grill.rotate(180), (int(w * .25), int(h * .52)))
        d = ImageDraw.Draw(im)
        for y in range(int(h * .53), int(h * .76), 9):
            d.line([w * .25, y, w * .75, y], fill=(24, 24, 28), width=3)
        d.rectangle([0, h * .80, w, h], fill=(34, 35, 38))
        for x in (.05, .78):
            d.ellipse([w * x, h * .82, w * (x + .17), h * .93], fill=(255, 226, 160), outline=(180, 180, 186), width=4)
        d.rectangle([w * .34, h * .83, w * .66, h * .93], fill=(236, 236, 232))
        G.teks(d, (w * .34, h * .83, w * .66, h * .93), "B 9914 DMS", (16, 16, 18), int(h * .08))
        return lapuk(im, 0.5, 8)
    if nama == "roda":
        return muat_ke(potongan("kendaraan", 2), w, h, False)

    # ---- tumbuhan & kendaraan (foto potongan)
    if nama == "palem":
        return muat_ke(potongan("tanaman", 0), w, h)
    if nama == "pisang":
        return muat_ke(potongan("tanaman", 1), w, h)
    if nama == "pohon":
        return muat_ke(potongan("tanaman", 2), w, h)
    if nama == "padi":
        return muat_ke(potongan("tanaman", 3), w, h)
    if nama == "daun_kelapa":
        return muat_ke(potongan("kendaraan", 3), w, h, False)
    if nama == "andong":
        return muat_ke(potongan("kendaraan", 0), w, h)
    if nama == "becak":
        return muat_ke(potongan("kendaraan", 1), w, h)
    if nama == "hutan":
        im = muat_ke(potongan("ikn", 0), w, h)
        # tepi atas & samping dibuat bergerigi seperti tajuk, bukan potongan kotak
        x = np.linspace(-1, 1, w)[None, :]
        y = np.linspace(0, 1, h)[:, None]
        rng = np.random.default_rng(9)
        n = np.array(Image.fromarray((rng.random((22, 22)) * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)) / 255.0
        bentuk = np.sqrt((x / 0.98) ** 2 + (np.clip(0.75 - y, 0, None) / 0.72) ** 2) + (n - 0.5) * 0.55
        a = np.array(im)
        a[..., 3] = (a[..., 3] * np.clip((0.98 - bentuk) * 14, 0, 1)).astype(np.uint8)
        return Image.fromarray(a, "RGBA")
    if nama == "emergen":
        return muat_ke(potongan("ikn", 1), w, h)
    if nama == "garuda":
        return muat_ke(potongan("ikn", 2), w, h)
    if nama == "sawah":
        im = livery("kaca", 2).resize((w, h), Image.LANCZOS)
        d = ImageDraw.Draw(im)
        pematang = ubin(material("Ground037"), w, h, w)
        m = Image.new("L", (w, h), 0)
        ImageDraw.Draw(m).rectangle([0, 0, w - 1, h - 1], outline=255, width=w // 22)
        im.paste(pematang, (0, 0), m)
        return im

    # ---- gedung & toko
    ruko = ["atas_krem", "atas_putih", "atas_hijau", "atas_bata"]
    if nama in ruko:
        f = livery("ruko_atas", ruko.index(nama))
        return ubin(f, w, h, w / 2, h)
    toko = ["toko_batik", "toko_bakpia", "toko_hotel", "toko_angkringan"]
    if nama in toko:
        f = livery("toko", toko.index(nama))
        atas = int(h * 34 / 128)
        im = asli.convert("RGB")
        papan = lapuk(im.crop((0, 0, w, atas)), 0.7, 11).convert("RGB")
        isi = f.crop((0, int(f.height * .12), f.width, int(f.height * .96))).resize((w // 2, h - atas), Image.LANCZOS)
        isi = ImageEnhance.Brightness(isi).enhance(0.82)   # bagian ini menyala sendiri di shader
        im.paste(isi, (0, atas))
        im.paste(isi.transpose(Image.FLIP_LEFT_RIGHT) if nama != "toko_hotel" else isi, (w // 2, atas))
        im.paste(ImageEnhance.Brightness(papan).enhance(0.9), (0, 0))
        return im
    if nama in ("kaca_biru", "kaca_tosca"):
        f = livery("kaca", 0 if nama == "kaca_biru" else 1)
        return ubin(f, w, h, w, h)

    # ---- permukaan polos -> material foto
    polos = {
        "kayu": ("Wood049", (112, 78, 50)), "batang": ("Bark012", (128, 112, 90)), "bambu": ("Wood049", (178, 156, 92)),
        "beton": ("Concrete034", (156, 152, 146)), "batu": ("Rock030", (128, 124, 118)), "kubah": ("Metal032", (42, 134, 116)),
        "hitam": ("Metal032", (28, 29, 32)), "putih": ("PaintedPlaster017", (222, 222, 216)),
        "baja": ("CorrugatedSteel005", (96, 104, 116)), "merah": ("PaintedMetal004", (178, 36, 30)),
        "kuning": ("PaintedMetal004", (226, 172, 28)), "emas": ("Metal032", (198, 158, 74)),
        "perunggu": ("Rock030", (88, 118, 100)), "hijau": ("Grass001", (78, 116, 52)),
        "hijau_tua": ("Metal032", (32, 72, 58)), "terpal": ("PaintedPlaster017", (38, 82, 146)),
        "tanah_merah": ("Ground048", (164, 88, 52)), "atap": ("CorrugatedSteel005", (100, 104, 112)),
    }
    if nama in polos:
        bahan, warna = polos[nama]
        t = material(bahan)
        im = warnai(t.resize((w * 2, h * 2), Image.LANCZOS).crop((0, 0, w, h)), warna, 0.5 if bahan == "PaintedMetal004" else 1.2)
        if nama == "terpal":
            a = np.array(im).astype(np.float32)
            a *= (0.86 + 0.2 * np.sin(np.arange(w) / w * math.pi * 10))[None, :, None]
            im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
        return im
    if nama in ("pagar", "rangka"):       # bentuk (alpha) tetap, permukaannya foto
        bahan, warna = (("Wood049", (150, 122, 76)) if tema == "grip" else
                        ("PaintedMetal004", (220, 168, 30)) if nama == "rangka" else ("CorrugatedSteel005", (150, 156, 164)))
        t = warnai(ubin(material(bahan), w, h, max(w, h)), warna, 0.9).convert("RGBA")
        t.putalpha(asli.getchannel("A"))
        return t
    if nama == "kubah":                        # kubah logam berpanel, ada kilap
        a = np.array(warnai(ubin(material("Metal032"), w, h, w), (44, 140, 120), 1.0)).astype(np.float32)
        a *= (0.8 + 0.5 * np.exp(-((np.linspace(0, 1, w) - 0.35) / 0.18) ** 2))[None, :, None]
        for k in range(0, h, h // 6):
            a[k:k + 3] *= 0.62
        for k in range(0, w, w // 6):
            a[:, k:k + 3] *= 0.7
        return lapuk(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), 0.5, 6)
    if nama == "kaca_kuning" and tema == "agresif":   # jendela atap pabrik
        f = livery("kaca", 0)
        return lapuk(warnai(f.crop((0, 0, f.width // 2, f.height // 2)).resize((w, h), Image.LANCZOS), (170, 158, 128), 1.2), 0.9, 4)
    if nama in ("lampu_merah", "lampion", "cermin", "bendera", "kaca_kuning", "lentera"):
        a = np.array(asli.convert("RGBA")).astype(np.float32)
        if nama == "bendera":              # lipatan kain
            a[..., :3] *= (0.86 + 0.2 * np.sin(np.linspace(0, 3 * math.pi, w)))[None, :, None]
        if nama in ("kaca_kuning", "lentera"):   # kisi jendela / kaca lentera
            a[..., :3] *= 0.94
            for k in (0, w // 2, w - 5):
                a[:, k:k + 5, :3] *= 0.35
                a[k * h // w:k * h // w + 5, :, :3] *= 0.35
        return lapuk(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA"), 0.45, 13)
    # papan nama, chevron, marka bahaya, dll: cat di atas logam tua
    return lapuk(asli, 0.85, len(nama))


# ------------------------------------------------------------------ atlas
def atlas_foto(A, tema):
    """A = atlas lama (1024). Hasil: gambar 2048 berisi foto, UV sama."""
    lama = A.img
    baru = Image.new("RGBA", (AT, AT), (110, 108, 104, 255))
    pad = 3
    for nama, (u0, v0, u1, v1) in A.uv.items():
        if u0 > u1:       # versi cermin berbagi gambar
            continue
        x0, x1 = round(u0 * G.AT - pad), round(u1 * G.AT + pad)
        y0, y1 = round((1 - v1) * G.AT - pad), round((1 - v0) * G.AT + pad)
        w, h = (x1 - x0) * S, (y1 - y0) * S
        asli = lama.crop((x0, y0, x1, y1)).resize((w, h), Image.LANCZOS)
        im = isi_bagian(nama, asli, w, h, tema).convert("RGBA")
        if im.getchannel("A").getextrema()[0] < 250:
            im = rapikan_alfa(im)
        baru.paste(im, (x0 * S, y0 * S))
    return baru


# ------------------------------------------------------------------ jalan
JW, JH = 1024, 2048            # lebar jalan+bahu x 20 m


def jalan(tema, setengah, bahu):
    """Kembalikan (warna, normal, arm atau None)."""
    total = 2 * (setengah + bahu)
    ppx, ppy = JW / total, JH / 20.0
    X = lambda m: (m + setengah + bahu) * ppx
    rng = random.Random({"grip": 3, "agresif": 4, "hairpin": 5, "topspeed": 6}[tema])
    ubin_m = lambda t, m: ubin(t, JW, JH, m * ppx, m * ppy)

    # aspal: butiran foto + retak + tambalan
    gelap = {"grip": (60, 62, 66), "agresif": (78, 74, 72), "hairpin": (68, 66, 68), "topspeed": (66, 68, 72)}[tema]
    butir = np.array(ubin_m(material("Asphalt031"), 2.5).convert("L")).astype(np.float32)
    retak = np.array(ubin_m(material("Asphalt026C"), 10.0).convert("L").rotate(180)).astype(np.float32)
    k = (1 + (butir / butir.mean() - 1) * 1.5) * np.clip(1 + (retak / retak.mean() - 1) * 0.55, 0.65, 1.3)
    a = np.clip(np.array(gelap, np.float32) * k[..., None], 0, 255)
    nrm = ubin_m(material("Asphalt031", "NormalGL"), 2.5)

    def lapis(mask, warna, kuat=1.0):
        nonlocal a
        m = np.array(mask).astype(np.float32)[..., None] / 255.0 * kuat
        a = a * (1 - m) + np.array(warna, np.float32) * m

    def kosong():
        m = Image.new("L", (JW, JH), 0)
        return m, ImageDraw.Draw(m)

    # lintasan roda lebih halus & gelap
    m, d = kosong()
    lajur = [-setengah / 2, setengah / 2] if setengah < 6 else [-setengah * .75, -setengah * .25, setengah * .25, setengah * .75]
    for c in lajur:
        for s in (-0.85, 0.85):
            d.rectangle([X(c + s - .3), 0, X(c + s + .3), JH], fill=110)
    lapis(m.filter(ImageFilter.GaussianBlur(ppx * 0.18)), (24, 24, 26), 0.75)

    # bekas rem lembut (bukan garis hitam pekat)
    if tema != "topspeed":
        m, d = kosong()
        for _ in range(7 if tema == "agresif" else 4):
            x = rng.uniform(-setengah + 1.5, setengah - 2)
            y, belok = rng.randrange(0, JH - 500), rng.uniform(-1.0, 1.0)
            for geser in (0, 1.5):
                for i in range(30):
                    t = i / 30
                    p = lambda t: (X(x + geser + belok * t * t), y + t * 760)
                    d.line([p(t), p(t + 1 / 30)], fill=int(210 * math.sin(math.pi * (t * .9 + .05))), width=int(.16 * ppx))
        lapis(m.filter(ImageFilter.GaussianBlur(2)), (20, 20, 22), 0.5)

    # marka cat, aus
    aus = np.array(ubin_m(material("Concrete034").convert("L"), 3.0)).astype(np.float32)
    aus = np.clip((butir / butir.mean()) * 0.6 + (aus / aus.mean()) * 0.4, 0, 1.2)

    def marka(x, lebar, warna, y0=0, y1=JH):
        nonlocal a
        x0, x1 = int(X(x)), max(int(X(x)) + 2, int(X(x + lebar)))
        o = np.clip((aus[y0:y1, x0:x1] - 0.72) * 3.2, 0.25, 0.95)[..., None]
        a[y0:y1, x0:x1] = a[y0:y1, x0:x1] * (1 - o) + np.array(warna, np.float32) * o

    putih, kuning = (214, 214, 206), (222, 172, 36)
    for x in (-setengah + 0.2, setengah - 0.34):
        marka(x, 0.14, putih)
    if tema == "grip" or tema == "hairpin":
        for y in range(0, JH, 512):
            marka(-0.06, 0.12, kuning, y, y + 270)
    else:
        for x in (-0.22, 0.09):
            marka(x, 0.13, kuning)
        for x in (-setengah / 2, setengah / 2):
            for y in range(0, JH, 1024):
                marka(x - 0.07, 0.14, putih, y, y + 400)

    # bahu / trotoar
    bahu_tex = {"grip": ("Ground037", 3.0, (132, 112, 84)), "agresif": ("PavingStones070", 1.8, (138, 130, 120)),
                "hairpin": ("PavingStones131", 1.6, (126, 112, 100)), "topspeed": ("PavingStones070", 2.0, (170, 166, 156))}[tema]
    bt = np.array(warnai(ubin_m(material(bahu_tex[0]), bahu_tex[1]), bahu_tex[2], 1.1)).astype(np.float32)
    bn = ubin_m(material(bahu_tex[0], "NormalGL"), bahu_tex[1])
    m, d = kosong()
    d.rectangle([0, 0, X(-setengah), JH], fill=255)
    d.rectangle([X(setengah), 0, JW, JH], fill=255)
    nrm.paste(bn, (0, 0), m)
    if tema == "grip":   # tepi tanah tidak rata
        for _ in range(420):
            x = rng.choice([X(-setengah), X(setengah)]) + rng.gauss(0, 7)
            y, r = rng.randrange(JH), rng.randrange(4, 15)
            d.ellipse([x - r, y - r * 2, x + r, y + r * 2], fill=rng.randrange(120, 255))
        m = m.filter(ImageFilter.GaussianBlur(2))
    mm = np.array(m).astype(np.float32)[..., None] / 255
    a = a * (1 - mm) + bt * mm
    if tema in ("agresif", "hairpin"):          # kerb cat belang di tepi luar
        dua = ((196, 34, 32), (224, 222, 214)) if tema == "agresif" else ((28, 28, 30), (214, 212, 204))
        for x in (-setengah - bahu, setengah + bahu - 0.42):
            for i, y in enumerate(range(0, JH, 128)):
                marka(x, 0.42, dua[i % 2], y, y + 128)

    # basah: genangan gelap + memantulkan (peta kekasaran)
    arm = None
    if tema in ("grip", "hairpin"):
        m, d = kosong()
        for _ in range(22 if tema == "grip" else 9):
            x = rng.uniform(X(-setengah) + 30, X(setengah) - 30)
            y = rng.randrange(JH)
            rx, ry = rng.randrange(22, 80), rng.randrange(70, 240)
            for dy in (-JH, 0, JH):
                d.ellipse([x - rx, y + dy - ry, x + rx, y + dy + ry], fill=255)
        m = m.filter(ImageFilter.GaussianBlur(20))
        pecah = np.array(ubin_m(material("Asphalt026C"), 6.0).convert("L")).astype(np.float32)
        basah = np.clip((np.array(m) / 255.0) * 1.5 - (pecah / pecah.mean() - 0.7) * 0.7, 0, 1)
        basah *= 1 - mm[..., 0]
        a *= (1 - 0.2 * basah)[..., None]
        kasar = np.clip((0.85 - 0.72 * basah + mm[..., 0] * 0.15) * 255, 0, 255).astype(np.uint8)
        arm = Image.merge("RGB", (Image.new("L", (JW, JH), 255), Image.fromarray(kasar), Image.new("L", (JW, JH), 0))).resize((512, 1024))
        n = np.array(nrm).astype(np.float32)
        n = n * (1 - basah[..., None]) + np.array((128, 128, 255), np.float32) * basah[..., None]  # air rata
        nrm = Image.fromarray(n.astype(np.uint8))
    warna = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    return warna, nrm.resize((512, 1024), Image.LANCZOS), arm


# ------------------------------------------------------------------ tanah (ubin 8 m)
def tanah(tema):
    N = 1024
    if tema == "grip":
        g = ubin(material("Grass004"), N, N, N / 2)
        t = ubin(material("Ground037"), N, N, N)
        nm, per = "Grass004", N / 2
    elif tema == "topspeed":
        g = ubin(material("Grass001"), N, N, N / 2)
        t = ubin(warnai(material("Ground048"), (150, 92, 60)), N, N, N / 2)
        nm, per = "Grass001", N / 2
    else:
        nm = "PavingStones070" if tema == "agresif" else "PavingStones131"
        warna = (132, 124, 114) if tema == "agresif" else (112, 98, 90)
        g = warnai(ubin(material(nm), N, N, N / 4), warna, 1.0)
        t = warnai(ubin(material("Concrete034"), N, N, N / 2), warna, 2.5)
        per = N / 4
    # bercak alami, bisa diulang tanpa sambungan
    rng = np.random.default_rng(5)
    r = rng.random((9, 9)); r[-1] = r[0]; r[:, -1] = r[:, 0]
    m = np.array(Image.fromarray((r * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC)).astype(np.float32)
    m = np.clip((m - 140) * 2.5, 0, 200).astype(np.uint8)
    warna = Image.composite(t, g, Image.fromarray(m))
    return warna, ubin(material(nm, "NormalGL"), 512, 512, per / 2)


# ------------------------------------------------------------------ langit (equirect foto)
def langit(tema):
    nama = {"grip": "kloofendal_overcast_puresky", "agresif": "industrial_sunset_puresky",
            "hairpin": "qwantani_night_puresky", "topspeed": "kloofendal_48d_partly_cloudy_puresky"}[tema]
    W, H = 2048, 1024
    im = hdri(nama).resize((W, H), Image.LANCZOS)
    if tema == "hairpin":                     # malam biru pekat, bintang tetap terlihat
        a = np.array(im).astype(np.float32) / 255
        im = Image.fromarray((np.clip((a ** 2.1) * np.array((0.38, 0.45, 0.78)) + (0.012, 0.016, 0.045), 0, 1) * 255).astype(np.uint8))
    if tema in ("grip", "topspeed"):          # garis pepohonan/bukit jauh di cakrawala
        bukit = potongan("ikn", 3)
        # isi penuh bagian bawah potongan supaya tidak ada celah di atas tanah
        bw, bh = 520, 74 if tema == "topspeed" else 44
        b = bukit.resize((bw, bh), Image.LANCZOS)
        b = b.crop((30, 0, bw - 30, bh))
        kabut = (150, 178, 205) if tema == "topspeed" else (150, 162, 168)
        arr = np.array(b).astype(np.float32)
        arr[..., :3] = arr[..., :3] * 0.62 + np.array(kabut) * 0.38
        b = Image.fromarray(arr.astype(np.uint8), "RGBA")
        x, i = 0, 0
        while x < W:
            p = b if i % 2 == 0 else b.transpose(Image.FLIP_LEFT_RIGHT)
            im.paste(p, (x, H // 2 - int(bh * 0.7)), p)
            x += b.width - 40
            i += 1
        d = ImageDraw.Draw(im)
        d.rectangle([0, H // 2 + int(bh * 0.18), W, H], fill=tuple(int(c * 0.55) for c in kabut))
    return im


# ------------------------------------------------------------------ utama
def kecilkan(im, warna=256):
    """PNG palet supaya ukuran unduhan kecil (di HP tetap dikompres ASTC)."""
    if im.mode == "RGBA":
        return im.quantize(warna, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.FLOYDSTEINBERG)
    return im.quantize(warna, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.FLOYDSTEINBERG)


def kerjakan(repo, rank):
    cfg = G.ARENA[rank]
    tema = cfg["tema"]
    out = os.path.join(repo, "project/Assets/Resources/ArenaRaja/raja%d" % rank)
    A = G.atlas_tema(tema)
    kecilkan(atlas_foto(A, tema)).save(os.path.join(out, "atlas.png"), optimize=True)
    warna, nrm, arm = jalan(tema, cfg["setengah"], cfg["bahu"])
    kecilkan(warna, 96).save(os.path.join(out, "jalan.png"), optimize=True)
    nrm.save(os.path.join(out, "jalan_n.png"), optimize=True)
    if arm:
        arm.save(os.path.join(out, "jalan_arm.png"), optimize=True)
    warna, nrm = tanah(tema)
    kecilkan(warna).save(os.path.join(out, "tanah.png"), optimize=True)
    nrm.save(os.path.join(out, "tanah_n.png"), optimize=True)
    kecilkan(langit(tema)).save(os.path.join(out, "langit.png"), optimize=True)
    print("raja%d selesai" % rank)


if __name__ == "__main__":
    repo = sys.argv[1]
    if len(sys.argv) > 2:
        SUMBER = sys.argv[2]
    for r in [int(x) for x in sys.argv[3:]] or [15, 14, 13, 12]:
        kerjakan(repo, r)
