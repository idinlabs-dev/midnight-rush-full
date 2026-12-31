#!/usr/bin/env python3
"""Midnight Rush procedural PBR/UI textures (original art, no external assets)."""
import os, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

random.seed(29); np.random.seed(29)
ROOT = os.path.expanduser("~/workspace/midnight-rush")
TEX = os.path.join(ROOT, "project/Assets/Resources/Tex")
UI = os.path.join(ROOT, "project/Assets/Resources/UI")
QC = os.path.join(ROOT, "qc")
for d in (TEX, UI, QC): os.makedirs(d, exist_ok=True)
BOLD = "/usr/share/fonts/truetype/noto/NotoSans-Bold.ttf"
BOLDI = "/usr/share/fonts/truetype/noto/NotoSans-BoldItalic.ttf"
def font(sz, italic=True): return ImageFont.truetype(BOLDI if italic else BOLD, sz)

def save(im, name, folder=TEX):
    im.save(os.path.join(folder, name)); print(name, im.size)

def tile_noise(size, cells):
    g = np.random.rand(cells, cells).astype(np.float32)
    im = Image.fromarray((g*255).astype(np.uint8)).resize((size, size), Image.BICUBIC)
    return np.asarray(im).astype(np.float32)/255.0

def fbm(size, octaves=(4, 8, 16, 32, 64)):
    out = np.zeros((size, size), np.float32); amp, tot = 1.0, 0.0
    for c in octaves:
        # wrap-tile by mirroring quadrants
        n = tile_noise(size//2, c)
        full = np.block([[n, n[:, ::-1]], [n[::-1, :], n[::-1, ::-1]]])
        out += full*amp; tot += amp; amp *= 0.55
    return out/tot

def normal_from_height(h, strength=2.0):
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength
    gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength
    n = np.dstack([-gx, gy, np.ones_like(h)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return Image.fromarray(((n*0.5+0.5)*255).astype(np.uint8))

# ---------------- ASPHALT (wet night) ----------------
S = 1024
base = fbm(S)
agg = np.random.rand(S, S).astype(np.float32)
agg = (agg > 0.93).astype(np.float32)*0.5 + (agg < 0.05).astype(np.float32)*-0.3
patches = fbm(S, (3, 6, 12))
puddle = np.clip((fbm(S, (2, 4, 8)) - 0.58) * 4, 0, 1)  # wet blotches
lum = 0.055 + base*0.075 + agg*0.05 + (patches-0.5)*0.03
lum *= (1 - puddle*0.45)  # puddles darker
alb = np.dstack([lum*0.92, lum*1.0, lum*1.22])  # blue night tint
# tar seams + cracks
img = Image.fromarray((np.clip(alb, 0, 1)*255).astype(np.uint8))
dr = ImageDraw.Draw(img, "RGBA")
for _ in range(26):
    x, y = random.randrange(S), random.randrange(S); pts = [(x, y)]
    for _ in range(random.randrange(4, 10)):
        x += random.randint(-70, 70); y += random.randint(-25, 25); pts.append((x, y))
    dr.line(pts, fill=(8, 9, 12, 160), width=random.choice([1, 2, 2, 3]))
for _ in range(14):  # repair patches
    x, y = random.randrange(S), random.randrange(S); w, h = random.randint(60, 220), random.randint(40, 140)
    dr.rectangle([x, y, x+w, y+h], fill=(16, 18, 24, 90), outline=(5, 6, 8, 140), width=3)
save(img, "asphalt_albedo.png")
height = base*0.6 + np.clip(agg, 0, 1)*0.4
save(normal_from_height(height, 1.6), "asphalt_normal.png")
smooth = 0.42 + base*0.25 + puddle*0.33  # wet = smoother (reflective)
mask = np.zeros((S, S, 4), np.uint8); mask[..., 3] = (np.clip(smooth, 0, 1)*255).astype(np.uint8)
save(Image.fromarray(mask, "RGBA"), "asphalt_mask.png")

# ---------------- ROAD MARKINGS overlay (x=across, y=along 12m) ----------------
W, H = 512, 1024
mk = Image.new("RGBA", (W, H), (0, 0, 0, 0)); dr = ImageDraw.Draw(mk)
wear = np.asarray(Image.fromarray((np.random.rand(H//4, W//4)*255).astype(np.uint8)).resize((W, H), Image.BILINEAR))
def paint(x0, y0, x1, y1, col):
    dr.rectangle([x0, y0, x1, y1], fill=col)
paint(14, 0, 30, H, (235, 240, 245, 235))          # left edge
paint(W-30, 0, W-14, H, (235, 240, 245, 235))      # right edge
paint(52, 0, 60, H, (0, 220, 255, 150))            # cyan guide line
paint(W-60, 0, W-52, H, (255, 40, 180, 150))       # magenta guide line
for i in range(2):                                  # center dashes (2 per 12m)
    paint(W//2-7, i*512+40, W//2+7, i*512+300, (245, 248, 250, 240))
for lx in (W//4, 3*W//4):                           # lane dashes
    for i in range(2):
        paint(lx-5, i*512+290, lx+5, i*512+470, (200, 215, 230, 190))
a = np.asarray(mk).astype(np.float32)
a[..., 3] *= np.clip(0.55 + wear/255.0*0.7, 0, 1)   # worn paint
save(Image.fromarray(a.astype(np.uint8), "RGBA"), "marking.png")

# start/finish checker strip
ck = Image.new("RGBA", (512, 128), (10, 10, 12, 255)); dr = ImageDraw.Draw(ck)
for r in range(4):
    for c in range(16):
        if (r+c) % 2 == 0: dr.rectangle([c*32, r*32, c*32+32, r*32+32], fill=(240, 244, 248, 255))
save(ck, "checker.png")

# ---------------- SIDEWALK / BARRIER / CARBON ----------------
S2 = 512; n = fbm(S2)
lum = 0.16 + n*0.10
sw = Image.fromarray((np.clip(np.dstack([lum*0.95, lum, lum*1.1]), 0, 1)*255).astype(np.uint8))
dr = ImageDraw.Draw(sw)
for i in range(0, S2, 128):
    dr.line([(i, 0), (i, S2)], fill=(28, 30, 36), width=4)
    dr.line([(0, i), (S2, i)], fill=(28, 30, 36), width=4)
save(sw, "sidewalk_albedo.png"); save(normal_from_height(n, 1.2), "sidewalk_normal.png")

lum = 0.20 + fbm(S2)*0.12
bar = Image.fromarray((np.clip(np.dstack([lum*0.94, lum, lum*1.08]), 0, 1)*255).astype(np.uint8))
dr = ImageDraw.Draw(bar, "RGBA")
dr.rectangle([0, 300, S2, 356], fill=(18, 20, 26, 255))       # dark band
dr.rectangle([0, 316, S2, 340], fill=(0, 200, 235, 255))       # cyan reflector
for x in range(0, S2, 64): dr.line([(x, 0), (x, S2)], fill=(30, 32, 40, 200), width=3)
for _ in range(500):
    x, y = random.randrange(S2), random.randrange(S2)
    dr.point((x, y), fill=(10, 10, 12, 120))
save(bar, "barrier_albedo.png")
bem = Image.new("RGB", (S2, S2), (0, 0, 0)); dr = ImageDraw.Draw(bem)
dr.rectangle([0, 316, S2, 340], fill=(0, 190, 230))
save(bem, "barrier_emissive.png")

cb = Image.new("RGB", (256, 256), (12, 12, 14)); dr = ImageDraw.Draw(cb)
for y in range(0, 256, 8):
    for x in range(0, 256, 16):
        off = 8 if (y//8) % 2 else 0
        dr.rectangle([x+off, y, x+off+14, y+6], fill=(38, 40, 46))
        dr.rectangle([x+off, y, x+off+14, y+2], fill=(70, 74, 84))
save(cb, "carbon.png")

# ---------------- BUILDING FACADES x4 ----------------
def facade(idx, base_col, lit_ratio, warm):
    W, H = 512, 1024
    im = Image.new("RGB", (W, H), base_col); em = Image.new("RGB", (W, H), (0, 0, 0))
    dr, de = ImageDraw.Draw(im, "RGBA"), ImageDraw.Draw(em)
    # grime gradient
    for y in range(H):
        k = 1 - 0.35*(y/H)
        dr.line([(0, y), (W, y)], fill=(int(base_col[0]*k), int(base_col[1]*k), int(base_col[2]*k), 90))
    cols, rows = 8, 22; cw, rh = W//cols, (H-110)//rows
    for r in range(rows):
        y = 18 + r*rh
        dr.line([(0, y+rh-3), (W, y+rh-3)], fill=(0, 0, 0, 110), width=3)  # slab shadow
        for c in range(cols):
            x = 10 + c*cw; ww, wh = cw-20, rh-13
            lit = random.random() < lit_ratio
            if lit:
                if warm and random.random() < 0.7:
                    col = random.choice([(255, 196, 120), (255, 214, 150), (255, 176, 96)])
                else:
                    col = random.choice([(170, 225, 255), (200, 240, 255), (140, 210, 255)])
                b = random.uniform(0.55, 1.0); col = tuple(int(v*b) for v in col)
                dr.rectangle([x, y, x+ww, y+wh], fill=col)
                de.rectangle([x, y, x+ww, y+wh], fill=tuple(int(v*0.85) for v in col))
                if random.random() < 0.4:  # curtain split
                    dr.rectangle([x+ww//2, y, x+ww//2+3, y+wh], fill=(30, 26, 22, 200))
                    de.rectangle([x+ww//2, y, x+ww//2+3, y+wh], fill=(0, 0, 0))
            else:
                g = random.randint(14, 34)
                dr.rectangle([x, y, x+ww, y+wh], fill=(g, g+6, g+16))
                dr.line([(x, y+wh), (x+ww, y)], fill=(70, 95, 120, 70), width=5)  # glass sheen
            dr.rectangle([x, y, x+ww, y+wh], outline=(6, 8, 12, 255), width=3)
            if random.random() < 0.18:  # AC unit
                dr.rectangle([x+4, y+wh-9, x+20, y+wh-1], fill=(120, 126, 134, 255), outline=(40, 42, 48, 255))
    # storefront glow at ground floor
    gy = H-96
    dr.rectangle([0, gy, W, H], fill=(16, 18, 24, 255))
    for c in range(4):
        x = 12 + c*(W//4)
        col = random.choice([(0, 215, 255), (255, 45, 175), (255, 190, 90), (120, 255, 210)])
        dr.rectangle([x, gy+16, x+W//4-24, H-10], fill=tuple(int(v*0.75) for v in col))
        de.rectangle([x, gy+16, x+W//4-24, H-10], fill=col)
        for mx in range(x+18, x+W//4-24, 26):
            dr.line([(mx, gy+16), (mx, H-10)], fill=(10, 12, 16, 255), width=4)
            de.line([(mx, gy+16), (mx, H-10)], fill=(0, 0, 0), width=4)
    dr.rectangle([0, gy, W, gy+10], fill=(0, 0, 0, 160))
    save(im, f"facade{idx}_albedo.png"); save(em, f"facade{idx}_emissive.png")

facade(0, (34, 38, 50), 0.52, True)
facade(1, (26, 30, 44), 0.38, False)
facade(2, (44, 40, 46), 0.62, True)
facade(3, (22, 34, 48), 0.45, False)

# ---------------- NEON SIGNS (original brands) ----------------
SIGNS = [("RUSH HOTEL", (255, 45, 175)), ("NEON BAR", (0, 220, 255)),
         ("VOLTA", (255, 200, 40)), ("KARAOKE 88", (255, 90, 60)),
         ("RAMEN-YA", (255, 60, 90)), ("HOTEL BINTANG", (120, 255, 210)),
         ("CLUB ORBIT", (170, 90, 255)), ("SATE 24 JAM", (255, 150, 40))]
for i, (txt, col) in enumerate(SIGNS):
    im = Image.new("RGBA", (640, 200), (6, 8, 14, 235))
    glow = Image.new("RGBA", (640, 200), (0, 0, 0, 0)); dg = ImageDraw.Draw(glow)
    f = font(74)
    tw = dg.textlength(txt, font=f)
    if tw > 580: f = font(int(74*580/tw)); tw = dg.textlength(txt, font=f)
    x, y = (640-tw)/2, 58
    dg.rounded_rectangle([14, 14, 626, 186], 18, outline=col+(255,), width=6)
    dg.text((x, y), txt, font=f, fill=col+(255,))
    glow = glow.filter(ImageFilter.GaussianBlur(9))
    im.alpha_composite(glow); im.alpha_composite(glow)
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([14, 14, 626, 186], 18, outline=col+(255,), width=4)
    d.text((x, y), txt, font=f, fill=(255, 255, 255, 255))
    d.text((x, y), txt, font=f, fill=col+(140,))
    save(im, f"sign{i}.png")

# vertical sign
for i, (txt, col) in enumerate([("HOTEL", (255, 45, 175)), ("BAR", (0, 220, 255)), ("24H", (255, 200, 40))]):
    im = Image.new("RGBA", (160, 640), (6, 8, 14, 235)); d = ImageDraw.Draw(im)
    d.rounded_rectangle([10, 10, 150, 630], 16, outline=col+(255,), width=5)
    f = font(84)
    for j, ch in enumerate(txt):
        tw = d.textlength(ch, font=f)
        d.text(((160-tw)/2, 40+j*150), ch, font=f, fill=col+(255,))
    save(im, f"vsign{i}.png")

# ---------------- BILLBOARDS ----------------
def billboard(idx, title, sub, c1, c2):
    W, H = 1024, 512
    grad = np.zeros((H, W, 3), np.float32)
    for x in range(W):
        t = x/W
        for k in range(3): grad[:, x, k] = c1[k]*(1-t)+c2[k]*t
    im = Image.fromarray((grad*0.32).astype(np.uint8)); d = ImageDraw.Draw(im, "RGBA")
    for i in range(26):  # speed lines
        y = random.randrange(H); x = random.randrange(W//2)
        d.line([(x, y), (x+random.randint(120, 420), y)], fill=(255, 255, 255, random.randint(25, 90)), width=random.randint(2, 6))
    d.polygon([(0, H), (W*0.55, H), (W*0.38, H-120), (0, H-120)], fill=c2+(200,))
    d.text((56, 120), title, font=font(118), fill=(255, 255, 255, 255))
    d.text((60, 258), sub, font=font(52), fill=(200, 245, 255, 255))
    d.rectangle([0, 0, W-1, H-1], outline=(10, 12, 18, 255), width=14)
    save(im, f"billboard{idx}.png")
billboard(0, "VOLTA", "ENERGI TANPA BATAS", (0, 160, 220), (255, 180, 0))
billboard(1, "RUSHWORKS", "TUNING • AERO • GT", (255, 45, 175), (90, 0, 160))
billboard(2, "NEON GP", "BALAP MALAM KOTA NEON", (0, 220, 255), (0, 60, 140))

# chevron + banner
ch = Image.new("RGBA", (256, 256), (8, 10, 16, 255)); d = ImageDraw.Draw(ch)
for i in range(3):
    x = 30+i*62
    d.polygon([(x, 40), (x+52, 128), (x, 216), (x+30, 216), (x+82, 128), (x+30, 40)], fill=(0, 225, 255, 255))
save(ch, "chevron.png")
bn = Image.new("RGB", (1536, 256), (8, 10, 18)); d = ImageDraw.Draw(bn)
for c in range(48):
    if c % 2 == 0:
        d.rectangle([c*32, 0, c*32+32, 32], fill=(240, 244, 248))
        d.rectangle([c*32, 224, c*32+32, 256], fill=(240, 244, 248))
t = "MIDNIGHT RUSH  •  KOTA NEON"; f = font(104)
d.text(((1536-d.textlength(t, font=f))/2, 72), t, font=f, fill=(0, 230, 255))
save(bn, "banner.png")

# ---------------- SKYLINE backdrop cylinder ----------------
W, H = 2048, 640
sky = np.zeros((H, W, 3), np.float32)
top = np.array([4, 8, 26], np.float32); hor = np.array([26, 34, 74], np.float32)
for y in range(H):
    t = y/H; sky[y, :, :] = top*(1-t)+hor*t
im = Image.fromarray(sky.astype(np.uint8)); d = ImageDraw.Draw(im, "RGBA")
for _ in range(700):
    x, y = random.randrange(W), random.randrange(int(H*0.55))
    b = random.randint(90, 255); d.point((x, y), fill=(b, b, 255, 255))
# horizon neon haze
for x in range(0, W, 4):
    col = random.choice([(0, 200, 255), (255, 45, 175), (120, 90, 255)])
    d.line([(x, H-70), (x, H)], fill=col+(26,), width=4)
x = 0
while x < W:  # distant towers
    bw = random.randint(36, 110); bh = random.randint(120, 430)
    tone = random.randint(8, 20)
    d.rectangle([x, H-bh, x+bw, H], fill=(tone, tone+4, tone+14, 255))
    if random.random() < 0.3:  # antenna + beacon
        d.line([(x+bw//2, H-bh), (x+bw//2, H-bh-46)], fill=(60, 70, 90, 255), width=3)
        d.ellipse([x+bw//2-4, H-bh-54, x+bw//2+4, H-bh-46], fill=(255, 60, 80, 255))
    for wy in range(H-bh+14, H-12, 17):
        for wx in range(x+7, x+bw-8, 13):
            if random.random() < 0.42:
                col = random.choice([(255, 205, 140), (170, 225, 255), (255, 240, 210)])
                d.rectangle([wx, wy, wx+6, wy+9], fill=col+(random.randint(120, 255),))
    if random.random() < 0.22:  # neon edge
        col = random.choice([(0, 220, 255), (255, 45, 175)])
        d.line([(x+2, H-bh), (x+2, H)], fill=col+(200,), width=3)
    x += bw + random.randint(2, 18)
save(im, "skyline.png")

# ---------------- FX sprites ----------------
def radial(name, size, col, power=2.2, alpha=255):
    y, x = np.mgrid[0:size, 0:size]
    r = np.sqrt((x-size/2)**2 + (y-size/2)**2)/(size/2)
    a = np.clip(1-r, 0, 1)**power * alpha
    im = np.zeros((size, size, 4), np.uint8)
    im[..., 0], im[..., 1], im[..., 2] = col; im[..., 3] = a.astype(np.uint8)
    save(Image.fromarray(im, "RGBA"), name)
radial("halo.png", 256, (255, 240, 220), 2.6)
radial("glow_cyan.png", 256, (0, 220, 255), 2.0)
# smoke puff: noisy radial
S3 = 256; y, x = np.mgrid[0:S3, 0:S3]
r = np.sqrt((x-S3/2)**2 + (y-S3/2)**2)/(S3/2)
a = np.clip(1-r, 0, 1)**1.6 * (0.45 + fbm(S3, (4, 8, 16))*0.75)
im = np.zeros((S3, S3, 4), np.uint8); im[..., 0], im[..., 1], im[..., 2] = 205, 212, 222
im[..., 3] = (np.clip(a, 0, 1)*235).astype(np.uint8)
save(Image.fromarray(im, "RGBA"), "smoke.png")
# elongated wet reflection streak
W, H = 128, 512
yy = np.linspace(0, 1, H)[:, None]; xx = np.linspace(-1, 1, W)[None, :]
a = np.clip(1-np.abs(xx), 0, 1)**2 * (1-yy)**1.5
a *= 0.7 + 0.3*np.sin(yy*90 + fbm(H, (8, 16))[:, :1]*8)
im = np.zeros((H, W, 4), np.uint8); im[..., 0], im[..., 1], im[..., 2] = 255, 255, 255
im[..., 3] = (np.clip(a, 0, 1)*255).astype(np.uint8)
save(Image.fromarray(im, "RGBA"), "streak.png")
# exhaust flame
W, H = 128, 256
yy = np.linspace(0, 1, H)[:, None]; xx = np.linspace(-1, 1, W)[None, :]
width = (1-yy)*0.85+0.08
a = np.clip(1-np.abs(xx)/width, 0, 1)**1.5 * (1-yy*0.85)
im = np.zeros((H, W, 4), np.uint8)
core = np.clip(a*1.6-0.55, 0, 1)
im[..., 0] = (60 + core*195).astype(np.uint8)
im[..., 1] = (140 + core*115).astype(np.uint8)
im[..., 2] = 255
im[..., 3] = (np.clip(a, 0, 1)*255).astype(np.uint8)
save(Image.fromarray(im, "RGBA"), "flame.png")
# spark
radial("spark.png", 64, (255, 200, 110), 3.0)

# ---------------- LIVERIES (side decal + top stripe) ----------------
def livery(idx, c1, c2, text, style):
    W, H = 1024, 320
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im, "RGBA")
    if style == 0:  # twin slash stripes
        d.polygon([(0, 210), (W, 90), (W, 150), (0, 275)], fill=c1+(235,))
        d.polygon([(0, 282), (W, 160), (W, 190), (0, 312)], fill=c2+(235,))
    elif style == 1:  # diagonal blocks
        for i in range(6):
            x = i*175
            d.polygon([(x, H), (x+130, 60), (x+230, 60), (x+100, H)], fill=(c1 if i % 2 == 0 else c2)+(215,))
    else:  # checker fade
        for r in range(4):
            for c in range(28):
                if (r+c) % 2 == 0:
                    a = int(235*(1-c/30))
                    d.rectangle([c*37, 150+r*40, c*37+37, 190+r*40], fill=c1+(a,))
        d.rectangle([0, 128, W, 146], fill=c2+(235,))
    f = font(96); tw = d.textlength(text, font=f)
    d.text(((W-tw)/2+4, 24), text, font=f, fill=(0, 0, 0, 190))
    d.text(((W-tw)/2, 20), text, font=f, fill=(255, 255, 255, 245))
    save(im, f"livery{idx}_side.png")
    top = Image.new("RGBA", (256, 1024), (0, 0, 0, 0)); d = ImageDraw.Draw(top, "RGBA")
    d.rectangle([58, 0, 118, 1024], fill=c1+(240,))
    d.rectangle([138, 0, 198, 1024], fill=c2+(240,))
    save(top, f"livery{idx}_top.png")
livery(0, (0, 220, 255), (255, 45, 175), "RUSHWORKS", 0)
livery(1, (255, 190, 0), (16, 18, 24), "VOLTA", 1)
livery(2, (240, 244, 248), (255, 45, 90), "NEON GP", 2)

# ---------------- UI crops from Idin's concept art ----------------
K = os.path.join(ROOT, "konsep")
menu = Image.open(os.path.join(K, "ide-menu-utama-mobile.png")).convert("RGB")
save(menu.crop((430, 0, 1536, 864)).resize((1280, 1000)), "menu_bg.jpg", UI)
kota = Image.open(os.path.join(K, "konsep-balap-kota-neon.png")).convert("RGB")
save(kota.resize((1280, 720)), "splash_bg.jpg", UI)
arena = Image.open(os.path.join(K, "ide-grid-arena-balap.png")).convert("RGB")
names = ["arena_kota", "arena_tol", "arena_gunung", "arena_gurun"]
for i, nm in enumerate(names):
    x, y = (i % 2)*768, (i//2)*432
    save(arena.crop((x+4, y+4, x+764, y+392)).resize((760, 388)), nm + ".jpg", UI)
cars = Image.open(os.path.join(K, "ide-grid-jenis-mobil.png")).convert("RGB")
cnames = ["car_street", "car_muscle", "car_hyper", "car_rally", "car_track", "car_drift"]
for i, nm in enumerate(cnames):
    x, y = (i % 3)*512, 62 + (i//3)*401
    save(cars.crop((x+10, y+6, x+502, y+300)).resize((740, 442)), nm + ".jpg", UI)
# app icon: rear car crop + title bar
icon = menu.crop((700, 250, 1536, 864)).resize((512, 512))
d = ImageDraw.Draw(icon, "RGBA")
d.rectangle([0, 424, 512, 512], fill=(4, 8, 16, 225))
d.text((26, 436), "MIDNIGHT RUSH", font=font(46), fill=(0, 230, 255, 255))
save(icon, "icon.png", UI)

# QC contact sheet
sheet = Image.new("RGB", (1600, 1000), (18, 20, 26)); d = ImageDraw.Draw(sheet)
items = ["asphalt_albedo.png", "facade0_albedo.png", "facade1_albedo.png", "sign0.png",
         "billboard1.png", "skyline.png", "marking.png", "livery0_side.png", "barrier_albedo.png"]
pos = [(0, 0), (400, 0), (640, 0), (880, 0), (880, 170), (0, 400), (400, 400), (640, 400), (880, 600)]
sizes = [(400, 400), (240, 480), (240, 480), (720, 170), (720, 360), (400, 125), (200, 400), (720, 225), (400, 400)]
for nm, p, sz in zip(items, pos, sizes):
    im = Image.open(os.path.join(TEX, nm)).convert("RGB").resize(sz)
    sheet.paste(im, p); d.text((p[0]+8, p[1]+6), nm, font=font(22, False), fill=(0, 230, 255))
sheet.save(os.path.join(QC, "textures-contact-sheet.jpg"), quality=88)
print("DONE")
