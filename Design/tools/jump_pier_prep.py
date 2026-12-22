"""jump_shore_pier: takes away the drawn splash under the pier's legs and lets the legs go on down into the sea,
bluer and fainter with depth, so that the live sea around them is the only water. Run once on the picture as drawn."""
from PIL import Image
P = 'Assets/BoomSmash/JumpRace/Resources/UI/Festival/jump_shore_pier.png'
im = Image.open(P).convert('RGBA')
px = im.load()
W, H = im.size
warm = lambda p: p[3] > 40 and p[0] > p[2] + 25
SEA = (52, 150, 205)
DEPTH = 64

# The splash and its drops: everything blue or white below the deck, by the legs.
for y in range(440, H):
    for x in range(730, W):
        if px[x, y][3] and not warm(px[x, y]):
            px[x, y] = (0, 0, 0, 0)

# The legs: the runs of wood across the row just under the deck.
ROW = 455
legs, x = [], 730
while x < W:
    if warm(px[x, ROW]):
        s = x
        while x < W and warm(px[x, ROW]): x += 1
        if x - s > 30: legs.append((s, x))
    x += 1

for a, b in legs:
    # Where the leg's bottom ring ends: the last row that the leg still fills across.
    y = ROW
    while y + 1 < H and sum(warm(px[c, y + 1]) for c in range(a, b)) > 0.8 * (b - a): y += 1
    bottom = y
    for yy in range(bottom - 24, bottom + 1):  # close the pin holes the splash's drops left in the ring
        for c in range(a + 2, b - 2):
            if px[c, yy][3] < 200:
                up = yy - 1
                while up > ROW and px[c, up][3] < 200: up -= 1
                px[c, yy] = px[c, up]
    for yy in range(bottom + 1, H):          # clear what is left under it
        for c in range(a - 6, b + 6):
            px[c, yy] = (0, 0, 0, 0)
    for d in range(1, DEPTH):                # the leg under the water: its wood, bluer and fainter as it goes down
        t = d / DEPTH
        k = 0.5 + 0.35 * t
        for c in range(a, b):
            r, g, bl, al = px[c, ROW + 4 + (d % 18)]
            if al == 0: continue
            r, g, bl = (int(v + (s - v) * k) for v, s in zip((r, g, bl), SEA))
            px[c, bottom + d] = (r, g, bl, int(al * 0.7 * (1 - t) ** 1.3))
    print('leg', a, b, 'ring bottom', bottom)
im.save(P)
