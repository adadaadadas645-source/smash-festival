"""Stage Unlocked card, as the user's reference (Design/ZiplamaYarisi/20_stage_unlocked_ref.png):
- jump_unlock_scene: the scene cut out of the reference (the open lock over the stage's chest on its island), doubled and sharpened.
- jump_stage_plate: the navy plate with a gold rim that carries "Stage 2" on the card's cream box, drawn here (830x218)."""
from PIL import Image, ImageDraw, ImageFilter
D = 'Assets/BoomSmash/JumpRace/Resources/UI/Festival/'
ref = Image.open('Design/ZiplamaYarisi/20_stage_unlocked_ref.png').convert('RGB')
# From the frame's gold rim on the left to the one on the right, from the rim's top (under the title plate) to the pool's
# edge; under it the water fades into the card's deep blue behind the three stages, as on the reference.
import numpy as np
top = ref.crop((50, 291, 800, 880))
a = np.asarray(top).astype(float)
last = a[-6:].mean(axis=0)                       # the water's last rows, column by column
deep = np.array([6, 48, 196], float)             # the card's blue down by the stages
n = 151
t = (np.arange(n) / (n - 1))[:, None, None] ** 0.8
fade = last[None] * (1 - t) + deep[None, None] * t
full = np.concatenate([a, fade], axis=0).clip(0, 255).astype('uint8')
scene = Image.fromarray(full).resize((750 * 2, full.shape[0] * 2), Image.LANCZOS)
scene = scene.filter(ImageFilter.UnsharpMask(radius=2, percent=90, threshold=2))
scene.save(D + 'jump_unlock_scene.png')

W, H, R = 830, 218, 109
S = 3  # drawn large, then scaled down for smooth edges
im = Image.new('RGBA', (W * S, H * S), (0, 0, 0, 0))
d = ImageDraw.Draw(im)
def rr(box, r, fill): d.rounded_rectangle([v * S for v in box], radius=r * S, fill=fill)
rr((0, 4, W - 1, H - 1), R, (120, 70, 10, 255))            # dark rim edge, a little low for depth
rr((0, 0, W - 1, H - 6), R, (238, 178, 38, 255))          # gold rim
rr((5, 4, W - 6, H - 12), R - 5, (255, 222, 96, 255))     # gold rim highlight
rr((14, 14, W - 15, H - 20), R - 14, (196, 128, 20, 255)) # inner rim shadow
rr((19, 18, W - 20, H - 24), R - 19, (16, 44, 150, 255))  # navy
grad = Image.new('RGBA', im.size, (0, 0, 0, 0))
gd = ImageDraw.Draw(grad)
for y in range(18 * S, (H - 24) * S):
    k = (y - 18 * S) / ((H - 42) * S)
    c = (int(40 - 26 * k), int(86 - 50 * k), int(214 - 80 * k), 255)
    gd.line([(0, y), (W * S, y)], fill=c)
mask = Image.new('L', im.size, 0)
ImageDraw.Draw(mask).rounded_rectangle([19 * S, 18 * S, (W - 20) * S, (H - 24) * S], radius=(R - 19) * S, fill=255)
im.paste(grad, (0, 0), mask)
shine = Image.new('RGBA', im.size, (0, 0, 0, 0))
ImageDraw.Draw(shine).rounded_rectangle([40 * S, 24 * S, (W - 40) * S, 80 * S], radius=34 * S, fill=(255, 255, 255, 60))
shine = shine.filter(ImageFilter.GaussianBlur(6 * S))
im.alpha_composite(shine)
im = im.resize((W, H), Image.LANCZOS)
im.save(D + 'jump_stage_plate.png')
