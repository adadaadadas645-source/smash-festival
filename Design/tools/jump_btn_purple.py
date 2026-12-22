"""jump_btn_purple: the game's purple button (btn_purple_large) for the Race Over card's "Try again in", with the dark band
along its lower inside lifted to the same bright purple as its middle (the user's wish), its gold rim and gloss as they are."""
import numpy as np
from PIL import Image
src = 'Assets/BoomSmash/Resources/UI/Festival/btn_purple_large.png'
a = np.asarray(Image.open(src).convert('RGBA')).astype(float)
r, g, b, al = a[..., 0], a[..., 1], a[..., 2], a[..., 3]
purple = (b > r + 25) & (b > g + 60) & (al > 10)
h, w = al.shape
ref_row = 165
out = a.copy()
for y in range(ref_row, h):
    k = min(1.0, (y - ref_row) / 90.0)
    for_row = purple[y]
    ref = a[ref_row, :, :3]
    target = ref * (1 - 0.08 * k)                    # a touch darker low down, so it still reads round
    cur = a[y, :, :3]
    new = np.maximum(cur, target)
    out[y, for_row, :3] = new[for_row]
Image.fromarray(out.clip(0, 255).astype('uint8')).save('Assets/BoomSmash/JumpRace/Resources/UI/Festival/jump_btn_purple.png')
