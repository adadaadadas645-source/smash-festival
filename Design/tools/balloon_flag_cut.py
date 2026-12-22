"""Cuts the red flag out of balloon_tower_top.png into its own picture, balloon_flag.png, so the game can wave it
(BSFlagWave). Right of the star (x >= 600) the sky above the dome holds nothing but the flag, so all of it there is the
flag; its root next to the star stays in the tower's picture, where the wave is still (the wave grows from the pole out)."""
import numpy as np
from PIL import Image
D = 'Assets/BoomSmash/Resources/UI/Festival/'
a = np.asarray(Image.open(D + 'balloon_tower_top.png').convert('RGBA')).copy()
X0, Y0, Y1 = 600, 60, 340
part = a[Y0:Y1, X0:].copy()
ys, xs = np.where(part[..., 3] > 0)
y0, y1, x1 = ys.min(), ys.max() + 1, xs.max() + 1
flag = part[y0:y1, :x1]
Image.fromarray(flag).save(D + 'balloon_flag.png')
print('flag at', X0, Y0 + y0, 'size', flag.shape[1], flag.shape[0], 'of', a.shape[1], a.shape[0])
a[Y0:Y1, X0:] = 0
Image.fromarray(a).save(D + 'balloon_tower_top.png')
