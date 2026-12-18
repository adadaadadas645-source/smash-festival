# Draws the pieces' pictures (Resources/Items) from Royal Smash's own art. Run: python3 Design/Araclar/esya_resimleri.py
import os, numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, distance_transform_edt
R = os.path.expanduser('~/Developer/royal-smash/unity/RoyalSmash3D/Assets/Resources/Art/')
O = os.path.join(os.path.dirname(__file__), '../../Assets/BoomSmash/Resources/Items/')
def load(p): return np.asarray(Image.open(R + p + '.png').convert('RGBA')).astype(float)
def full(a, at=250):
    """No see-through corners: they take the colour of the nearest solid point."""
    solid = a[..., 3] >= at
    idx = distance_transform_edt(~solid, return_distances=False, return_indices=True)
    return a[..., :3][idx[0], idx[1]]
def trim(a):
    ys, xs = np.where(a[..., 3] > 128); return a[ys.min():ys.max()+1, xs.min():xs.max()+1]
def size(a, w, h): return np.asarray(Image.fromarray(np.clip(a, 0, 255).astype('uint8')).resize((w, h), Image.LANCZOS)).astype(float)
def save(a, n): Image.fromarray(np.clip(a, 0, 255).astype('uint8')).save(O + n + '.png')
def like(a, b):
    """a in b's colours."""
    ma, sa, mb, sb = a.mean((0, 1)), a.std((0, 1)), b.mean((0, 1)), b.std((0, 1)); return (a - ma) * (sb / sa * .5 + .5) + mb

# ---- wood: one framed board in every length, the crate its short one
crate = size(full(trim(load('items/wood_crate'))), 512, 512); save(crate, 'wood_1x1'); save(size(crate, 256, 256), 'wood_end')
board = size(full(trim(load('items/wood_plank_1x2'))), 512, 1024)
grain = full(load('plan/plank_1x5'))
def framed(n):
    H = 512 * n
    if n == 2: return board
    e = 200; out = np.zeros((H, 512, 3)); out[:e] = board[:e]; out[-e:] = board[-e:]
    out[e:-e] = size(board[e:-e], 512, H - 2 * e)            # the frame's long sides, drawn out along the grain
    x0, x1 = 96, 416                                         # on the panel, the real grain of a long board over the panel's own light
    own = out[e:-e, x0:x1]; g = size(grain[150:-150, 90:-90], x1 - x0, H - 2 * e)
    soft = lambda q: gaussian_filter(q, (60, 24, 0), mode='nearest')
    g = soft(own) + (g - soft(g)) * .8
    m = np.zeros((H, 512)); m[e + 60:H - e - 60, x0 + 24:x1 - 24] = 1; m = gaussian_filter(m, (30, 10))[..., None]
    p = np.zeros_like(out); p[e:-e, x0:x1] = g
    return out * (1 - m) + p * m
for n in range(2, 6):
    b = framed(n); save(size(b, 512, 512 * n), f'wood_1x{n}'); save(size(np.rot90(b, -1), 512 * n, 512), f'wood_{n}x1')

# ---- ice: every length in the same clear blue
blue = full(trim(load('plan/ice_3x1')))
def deep(p): return like(full(trim(load(p))), blue)
save(size(deep('items/ice_block'), 512, 512), 'ice_1x1')
save(size(deep('items/ice_bar_1x2'), 512, 1024), "ice_1x2"); save(size(deep('items/ice_bar_2x1'), 1024, 512), "ice_2x1")
for n in range(3, 6): save(size(deep(f'plan/ice_1x{n}'), 512, 512 * n), f'ice_1x{n}'); save(size(deep(f'plan/ice_{n}x1'), 512 * n, 512), f'ice_{n}x1')

# ---- round pieces whose picture repeats along them: no seam where it meets itself
def seamless(a, b=90):
    h = a.shape[0]; t = np.linspace(0, 1, b)[:, None, None]; t = t * t * (3 - 2 * t)
    out = a[b:].copy(); out[-b:] = out[-b:] * (1 - t) + a[:b] * t        # its end runs into its own start
    return size(out, a.shape[1], h)
for n in ('log_side', 'column_side', 'icecol_side'):
    src = os.path.join(os.path.dirname(__file__), '../../Backups/before_items_quality/Items/', n + '.png')
    save(seamless(np.asarray(Image.open(src).convert('RGB')).astype(float)), n)

# ---- jam jars: glass with its jam's depth, one soft light down it
JAM = dict(blue=(22, 92, 232), pink=(240, 30, 140), yellow=(250, 172, 8), red=(222, 14, 26), orange=(246, 96, 6), purple=(124, 34, 214))
rng = np.random.default_rng(3)
for name, c in JAM.items():
    for n, H in ((1, 512), (2, 768), (3, 1024)):
        W = 1024; px = H / n                                              # one cell up, in pixels
        v = ((np.arange(H) + .5) / px)[::-1][:, None]; u = ((np.arange(W) + .5) / W)[None, :]
        base = np.array(c, float); dark = base * .52; light = base + (255 - base) * .7; glow = np.clip(base * 1.12 + 22, 0, 255)
        a = np.ones((H, W, 1)) * base
        def mix(a, b, k): k = np.clip(k, 0, 1)[..., None]; return a * (1 - k) + b * k
        a = mix(a, dark, np.repeat(np.clip((.2 - v) / .2, 0, 1) ** 1.4 * .75, W, 1))             # the thick foot
        a = mix(a, dark, np.repeat(np.clip((v - (n - .36)) / .16, 0, 1) * .6, W, 1))              # shade under the cloth
        top = n - .3; mid = np.clip((v - .16) / .2, 0, 1) * np.clip((top - v) / .2, 0, 1)
        def band(at, w): d = np.abs((u - at + .5) % 1 - .5); return np.exp(-d * d / w)
        for at in (.25, .75):
            a = mix(a, glow, band(at + .05, .006) * mid * .9)                                      # light through the jam
            a = mix(a, light, band(at - .075, .00045) * mid * .92)                                 # the window's light on the glass
            a = mix(a, light, band(at - .035, .00006) * mid * .45)
            a = mix(a, light, band(at + .13, .0002) * mid * .28)
        foot = np.exp(-((v - .075) / .022) ** 2); a = mix(a, light, np.repeat(foot * .4, W, 1))    # the glass's rim at its foot
        spots = np.zeros((H, W))
        for _ in range(26 * n):
            x, y = rng.integers(0, W), rng.uniform(.2, n - .4); r = rng.uniform(3, 8); yy = int(H - y * px)
            y0, y1, x0, x1, s = max(0, yy - 12), min(H, yy + 12), max(0, x - 12), min(W, x + 12), px / (W / 3.08)
            Y, X = np.mgrid[y0:y1, x0:x1]; spots[y0:y1, x0:x1] += np.exp(-((X - x) ** 2 + ((Y - yy) / s) ** 2) / r ** 2)
        a = mix(a, light, spots * .22)
        save(a, f'jar_{name}' + ('' if n == 1 else f'_{n}'))
print('drawn')
