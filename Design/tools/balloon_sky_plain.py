"""balloon_sky: the same sky with its clouds and birds taken out, as one smooth top-to-bottom gradient.
Each row's colour is the median of its clear sky (blue well above red), smoothed; run once on the old picture."""
from PIL import Image
import numpy as np
P = 'Assets/BoomSmash/Resources/UI/Festival/balloon_sky.png'
im = np.asarray(Image.open(P).convert('RGB')).astype(float)
H, W, _ = im.shape
sky = np.zeros((H, 3))
for y in range(H):
    row = im[y]
    m = (row[:, 2] - row[:, 0]) > 150
    sky[y] = np.median(row[m], axis=0) if m.sum() > 20 else sky[y - 1]
k = np.ones(81) / 81
for c in range(3):
    pad = np.pad(sky[:, c], 40, mode='edge')
    sky[:, c] = np.convolve(pad, k, mode='valid')
out = np.repeat(sky[:, None, :], W, axis=1)
noise = (np.random.RandomState(3).rand(H, W, 1) - 0.5) * 1.2  # a hint of grain, so the gradient shows no bands
Image.fromarray(np.clip(out + noise, 0, 255).astype(np.uint8)).save(P)
