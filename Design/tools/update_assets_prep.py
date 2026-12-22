"""Update card art (Design/guncelleme_ekrani.md): run once on the user's three pictures.

python3 update_assets_prep.py FRAME.png HEADER.png ILLUSTRATION.png OUT_DIR
- frame (the panel with the picture window only): the near-clear red specks round its edge gone, the faint see-through
  (alpha 253) made solid, the picture window's blue cut out so the illustration shows through it from behind, cropped.
- header: the same clean-up, cropped.
- illustration: cut to the window's shape round the seagull, 1100 wide.
Prints where the window is in the cropped frame, as parts of its width and height (BSUIUpdate.cs uses them).
"""
import sys
from collections import deque
import numpy as np
from PIL import Image, ImageFilter


def clean(im):
    a = im[..., 3]
    red = (a < 160) & (im[..., 0] > 120) & (im[..., 1] < 100) & (im[..., 2] < 100)
    a[red] = 0
    a[a >= 240] = 255
    a[a < 8] = 0
    im[..., 3] = a
    return im


def crop(im, pad=4):
    ys, xs = np.where(im[..., 3] > 0)
    x0, x1, y0, y1 = max(0, xs.min() - pad), min(im.shape[1], xs.max() + 1 + pad), max(0, ys.min() - pad), min(im.shape[0], ys.max() + 1 + pad)
    return im[y0:y1, x0:x1], (x0, y0)


def window_mask(im, seed):
    h, w = im.shape[:2]
    ok = im[..., 0] < 110          # the blue inside the window; its gold rim stops the fill
    seen = np.zeros((h, w), bool)
    q = deque([seed])
    seen[seed] = True
    while q:
        y, x = q.popleft()
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            yy, xx = y + dy, x + dx
            if 0 <= yy < h and 0 <= xx < w and not seen[yy, xx] and ok[yy, xx]:
                seen[yy, xx] = True
                q.append((yy, xx))
    return seen


def main(frame_p, header_p, art_p, out):
    f = np.array(Image.open(frame_p).convert('RGBA')).astype(np.int32)
    f = clean(f)
    h, w = f.shape[:2]
    m = window_mask(f, (int(h * 0.29), w // 2))
    ys, xs = np.where(m)
    soft = np.array(Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.8))).astype(np.int32)
    f[..., 3] = np.minimum(f[..., 3], 255 - soft)
    f, (ox, oy) = crop(f)
    fh, fw = f.shape[:2]
    Image.fromarray(f.astype(np.uint8)).save(f'{out}/update_panel_frame.png', optimize=True)
    wx0, wx1, wy0, wy1 = xs.min() - ox, xs.max() + 1 - ox, ys.min() - oy, ys.max() + 1 - oy
    print(f'frame {fw}x{fh}; window x {wx0 / fw:.4f}..{wx1 / fw:.4f}, y {wy0 / fh:.4f}..{wy1 / fh:.4f} (from the top)')

    b = np.array(Image.open(header_p).convert('RGBA')).astype(np.int32)
    b, _ = crop(clean(b))
    Image.fromarray(b.astype(np.uint8)).save(f'{out}/update_header_banner.png', optimize=True)
    print(f'header {b.shape[1]}x{b.shape[0]}')

    art = Image.open(art_p).convert('RGB')
    aw, ah = art.size
    aspect = (wx1 - wx0) / (wy1 - wy0)
    ch = round(aw / aspect)
    top = min(ah - ch, max(0, round(ah * 0.47 - ch / 2)))   # the seagull's face and the boat, the balloon's lower half
    art = art.crop((0, top, aw, top + ch)).resize((1100, round(1100 / aspect)), Image.LANCZOS)
    art.save(f'{out}/update_illustration.png', optimize=True)
    print(f'illustration {art.size[0]}x{art.size[1]} (rows {top}..{top + ch} of {ah})')


if __name__ == '__main__':
    main(*sys.argv[1:5])
