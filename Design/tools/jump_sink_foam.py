"""jump_sink_foam: the soft ring of white water round a float where it meets the sea while it goes under (512x128)."""
import math, random
from PIL import Image, ImageFilter
W, H = 512, 128
random.seed(7)
im = Image.new('RGBA', (W, H), (0, 0, 0, 0))
px = im.load()
for y in range(H):
    for x in range(W):
        u, v = (x - W / 2) / (W / 2 - 6), (y - H / 2) / (H / 2 - 6)
        r = math.hypot(u, v)
        band = max(0.0, 1 - abs(r - 0.82) / 0.2)            # the ring
        inner = max(0.0, 1 - r / 0.8) * 0.25                # a little white inside it
        n = 0.75 + 0.25 * math.sin(x * 0.21 + math.sin(y * 0.4) * 2) * math.sin(x * 0.07 + 1.3)
        a = min(1.0, (band ** 1.6) * n + inner) * (0.55 + 0.45 * max(0, v + 0.3))
        px[x, y] = (236, 250, 255, int(255 * a))
for _ in range(90):                                         # bubbles on the ring
    t = random.random() * math.tau
    rr = 0.82 + random.uniform(-0.1, 0.1)
    cx, cy = W / 2 + math.cos(t) * rr * (W / 2 - 6), H / 2 + math.sin(t) * rr * (H / 2 - 6)
    s = random.uniform(1.5, 4)
    for y in range(int(cy - s), int(cy + s) + 1):
        for x in range(int(cx - s), int(cx + s) + 1):
            if 0 <= x < W and 0 <= y < H and math.hypot(x - cx, y - cy) <= s:
                px[x, y] = (255, 255, 255, 255)
im = im.filter(ImageFilter.GaussianBlur(1.2))
im.save('Assets/BoomSmash/JumpRace/Resources/UI/Festival/jump_sink_foam.png')
