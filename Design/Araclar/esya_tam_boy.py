# The pieces' pictures at Royal Smash's full size (Resources/Items). Run: python3 Design/Araclar/esya_tam_boy.py
import os, re, numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, distance_transform_edt
R = os.path.expanduser('~/Developer/royal-smash/unity/RoyalSmash3D/Assets/Resources/Art/plan/')
H = os.path.dirname(os.path.abspath(__file__)); O = H + '/../../Assets/BoomSmash/Resources/Items/'; OLD = H + '/../../Backups/before_rs_look/Items/'
def rgb(p): return np.asarray(Image.open(p).convert('RGB')).astype(float)
def size(a, w, h): return np.asarray(Image.fromarray(np.clip(a, 0, 255).astype('uint8')).resize((w, h), Image.LANCZOS)).astype(float)
def full(a):
    solid = a[..., 3] >= 250; i = distance_transform_edt(~solid, return_distances=False, return_indices=True); return a[..., :3][i[0], i[1]]
def rs(n): return full(np.asarray(Image.open(R + n + '.png').convert('RGBA')).astype(float))
def save(a, n): Image.fromarray(np.clip(a, 0, 255).astype('uint8')).save(O + n + '.png')
# boxes
save(rs('toy_box_red'), 'box_1x1')
for s in ('1x2', '1x3', '2x1', '3x1'): save(rs('toy_box_red_' + s), 'box_' + s)
def longer(a, add, lo, hi):
    """Panel drawn on by its own wood, there and back, above and below the heart."""
    h = a.shape[0]
    while add > 0:
        k = min(add, hi - lo); a = np.concatenate([a[:lo + k], a[lo:lo + k][::-1], a[lo:]]); add -= k
    return a
for n in (4, 5):
    e = (n - 3) * 256; a = longer(rs('toy_box_red_1x3'), e, 130, 430); a = longer(a[::-1], e, 130, 430)[::-1]; save(a, f'box_1x{n}')
    a = rs('toy_box_red_3x1').transpose(1, 0, 2); a = longer(a, e, 130, 430); a = longer(a[::-1], e, 130, 430)[::-1]; save(a.transpose(1, 0, 2), f'box_{n}x1')
save(rs('stone_grey'), 'stone')
# tins: ours stay green; the fine drawing comes from the full size picture
save(rs('drum_side_green'), 'can_side_1'); save(rs('drum_top'), 'can_top')
for n in range(2, 6):
    big = rs(f'drum_side_{n}'); h, w = big.shape[:2]; mine = rgb(OLD + f'can_side_{n}.png'); up = size(mine, w, h)
    small = size(size(big, mine.shape[1], mine.shape[0]), w, h); lum = lambda q: q @ np.array([.3, .59, .11])
    print(n, round(float(np.corrcoef(lum(small)[::9, ::9].ravel(), lum(up)[::9, ::9].ravel())[0, 1]), 2))
    save(up + (lum(big) - lum(small))[..., None], f'can_side_{n}')
