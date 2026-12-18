"""Duck Race'in carpan cubugu, kirik kalp ve bilgi ekranindaki carpan resmi. Calistir: python3 Design/Araclar/carpan_resimleri.py"""
import os
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import distance_transform_edt as edt
OUT = os.path.join(os.path.dirname(__file__), '../../Assets/BoomSmash/Resources/UI/Festival/')
Q = 2            # once iki kat buyuk cizilir, sonra kucultulur

def sdf(mask):   # icinde arti, disinda eksi
    return edt(mask) - edt(~mask)

def shape(w, h, left, right, point, r, pad):
    """left: 'round' | 'notch', right: 'round' | 'point'. Koseler r kadar yuvarlak."""
    W, H = w * Q, h * Q
    p, t = pad * Q, point * Q
    pts = [(p, p), (W - p - (t if right == 'point' else 0), p)]
    if right == 'point': pts.append((W - p, H / 2))
    pts += [(W - p - (t if right == 'point' else 0), H - p), (p, H - p)]
    if left == 'notch': pts.append((p + t, H / 2))
    im = Image.new('L', (W, H)); ImageDraw.Draw(im).polygon(pts, fill=255)
    d = sdf(np.array(im) > 127)
    d = sdf(d > r * Q) + r * Q          # sivri koseleri yuvarlar
    return d

def lay(img, d, inset, colour, soft=1.0):
    """d'nin `inset` icinde kalan yerini boyar; colour: (H,W,3) ya da renk."""
    a = np.clip((d - inset * Q) / soft + 0.5, 0, 1)[..., None]
    img[..., :3] = img[..., :3] * (1 - a) + np.asarray(colour, float) * a
    img[..., 3:] = np.maximum(img[..., 3:], a * 255)

def ramp(h, w, stops):
    y = np.linspace(0, 1, h)
    c = np.stack([np.interp(y, [s[0] for s in stops], [s[1][k] for s in stops]) for k in range(3)], -1)
    return np.repeat(c[:, None], w, 1)

GOLD = [(0, (255, 226, 92)), (.45, (255, 186, 22)), (.55, (247, 160, 12)), (1, (214, 112, 4))]
GREEN = [(0, (122, 236, 40)), (.48, (62, 204, 14)), (.52, (48, 188, 10)), (1, (22, 140, 6))]
CREAM = [(0, (255, 248, 232)), (.6, (250, 234, 210)), (1, (232, 204, 172))]

def piece(left, right, on, w=284, h=136, point=34):
    d = shape(w, h, left, right, point, 20, 5)
    H, W = d.shape
    img = np.zeros((H, W, 4)); img[..., :3] = (60, 24, 0) if on else (10, 14, 84)
    if on:
        lay(img, d, 0, (120, 52, 0))
        lay(img, d, 2, ramp(H, W, GOLD))
        lay(img, d, 11, (10, 84, 4))
        lay(img, d, 13, ramp(H, W, GREEN))
        g = np.minimum(d - 18 * Q, (H * .44 - np.arange(H))[:, None])   # ustteki parlaklik
        a = np.clip(g / 10, 0, 1)[..., None] * .26
        img[..., :3] = img[..., :3] * (1 - a) + 255 * a
    else:
        lay(img, d, 7, (168, 122, 88))
        lay(img, d, 9, ramp(H, W, CREAM))
        rim = np.clip(1 - np.abs(d - 12 * Q) / (2.2 * Q), 0, 1) * (np.arange(H)[:, None] < H * .5)
        img[..., :3] += (255 - img[..., :3]) * rim[..., None] * .9
        img[..., 3] = np.clip((d - 7 * Q) + .5, 0, 1) * 255
    return done(img)

def done(img):
    im = Image.fromarray(np.clip(img, 0, 255).astype('uint8'), 'RGBA')
    pre = im.convert('RGBa').resize((im.width // Q * 2 // 2, im.height // Q * 2 // 2), Image.LANCZOS)
    return pre.convert('RGBA')

def track(w=1060, h=160):
    d = shape(w, h, 'round', 'round', 0, 38, 3)
    H, W = d.shape
    img = np.zeros((H, W, 4)); img[..., :3] = (8, 10, 70)
    lay(img, d, 0, (120, 52, 0)); lay(img, d, 2, ramp(H, W, GOLD)); lay(img, d, 8, (4, 6, 62)); lay(img, d, 10, (12, 20, 120))
    return done(img)

def broken():
    h = Image.open(OUT + 'icon_heart.png').convert('RGBA').resize((512, 458), Image.LANCZOS)
    zig = [(262, -5), (262, 96), (226, 168), (292, 226), (232, 300), (270, 352), (256, 470)]
    out = Image.new('RGBA', (600, 520))
    for side in (-1, 1):
        m = Image.new('L', h.size, 0)
        edge = -5 if side < 0 else 520
        ImageDraw.Draw(m).polygon([(edge, -5)] + [(x + side * -0 , y) for x, y in zig] + [(edge, 470)], fill=255)
        half = Image.composite(h, Image.new('RGBA', h.size), Image.composite(h.getchannel('A'), Image.new('L', h.size), m))
        dr = ImageDraw.Draw(half)
        dr.line([(x, y) for x, y in zig[1:6]] , fill=(92, 0, 12, 255), width=14, joint='curve')
        # catlagin ustu ve alti: kalbin kendi sinirlarinda kalir
        dr.line([zig[0], zig[1]], fill=(92, 0, 12, 255), width=14); dr.line([zig[5], zig[6]], fill=(92, 0, 12, 255), width=14)
        a = np.minimum(np.array(half.getchannel('A')), np.array(h.getchannel('A')))
        half.putalpha(Image.fromarray(a))
        wide = Image.new('RGBA', out.size); wide.alpha_composite(half, (44 + side * 14, 34))
        out.alpha_composite(wide.rotate(-side * 7, Image.BICUBIC, center=(300, 464)))
    return out.crop(out.getbbox()).resize((300, round(300 * out.crop(out.getbbox()).height / out.crop(out.getbbox()).width)), Image.LANCZOS)

def info():
    """x1'den x100'e: yazilar oyunda eklenir."""
    im = Image.new('RGBA', (512, 512))
    big = lambda on, w, h: piece('notch', 'point', on, w, h, 44)
    im.alpha_composite(big(False, 410, 178), (92, 318))
    im.alpha_composite(big(True, 440, 206), (72, 78))
    ar = Image.open(OUT + 'icon_drop_arrow.png').convert('RGBA'); ar = ar.crop(ar.getbbox()).rotate(180); ar.thumbnail((104, 104), Image.LANCZOS)
    r, g, b, a = [np.array(c).astype(float) for c in ar.split()]      # kirmizi ok yukselisi anlatmaz: yesil olur
    red = (r > g * 1.9) & (r > b * 1.9)
    ar = Image.fromarray(np.stack([np.where(red, r * .22 + g * .8, r), np.where(red, r * .84, g), np.where(red, b * .5, b), a], -1).clip(0, 255).astype('uint8'), 'RGBA')
    im.alpha_composite(ar, (292 - ar.width // 2, 262))
    dk = Image.open(OUT + 'icon_duck.png').convert('RGBA'); dk = dk.crop(dk.getbbox()); dk.thumbnail((190, 190), Image.LANCZOS)
    im.alpha_composite(dk, (0, 68))
    return im

for n, (l, r) in {'first': ('round', 'point'), 'mid': ('notch', 'point'), 'last': ('notch', 'round')}.items():
    piece(l, r, False).save(OUT + f'mult_{n}.png'); piece(l, r, True).save(OUT + f'mult_{n}_on.png')
track().save(OUT + 'mult_track.png'); broken().save(OUT + 'icon_heart_broken.png'); info().save(OUT + 'info_step_mult.png')
