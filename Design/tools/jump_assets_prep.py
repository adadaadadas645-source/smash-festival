"""Prepares three Jump Race pictures for the screens (run once; the originals are in git history):
- jump_cream_box: the star ornament taken out of the bottom, so the box can be any width; it is saved on its own
  as jump_cream_ornament and placed by the code where a card wants it.
- jump_howto_1: only the drawing, cut out of its own cream card, rounded on the left and fading out on the right.
- jump_howto_2: the same rounding and fade, cut to the same shape, so the three rows of How to Play match."""
import sys
from PIL import Image, ImageDraw, ImageFilter

D = sys.argv[1]  # .../JumpRace/Resources/UI/Festival


def cream_box():
    im = Image.open(D + '/jump_cream_box.png').convert('RGBA')
    W, H = im.size
    x0, x1, y0, y1 = 372, 936, 282, 366
    orn = im.crop((x0, y0, x1, y1))
    px = orn.load()
    for y in range(orn.height):
        for x in range(orn.width):
            r, g, b, a = px[x, y]
            # cream (b high) goes clear; the gold stays, with a soft edge between
            k = max(0.0, min(1.0, (175 - b) / 55.0))
            px[x, y] = (r, g, b, int(a * k))
    orn.save(D + '/jump_cream_ornament.png')
    src = im.load()
    for y in range(y0, y1):
        for x in range(x0, x1):
            src[x, y] = src[300, y]  # the cream of the same row, outside the ornament
    im.save(D + '/jump_cream_box.png')


def rounded_fade(im, size, radius, fade_from):
    im = im.resize(size, Image.LANCZOS)
    w, h = size
    m = Image.new('L', size, 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, w - 1, h - 1), radius=radius, fill=255)
    fade = Image.new('L', size, 255)
    fd = ImageDraw.Draw(fade)
    x0 = int(w * fade_from)
    for x in range(x0, w):
        t = (x - x0) / max(1, w - x0)
        fd.line((x, 0, x, h), fill=int(255 * (1 - t) ** 1.6))
    from PIL import ImageChops
    a = ImageChops.multiply(ImageChops.multiply(m, fade), im.split()[3])
    im.putalpha(a)
    return im


def howto():
    size, radius = (960, 700), 130
    h1 = Image.open(D + '/jump_howto_1.png').convert('RGBA').crop((58, 56, 1030, 760))
    h1 = h1.crop((0, 0, h1.width, int(h1.width * size[1] / size[0])))
    rounded_fade(h1, size, radius, 0.94).save(D + '/jump_howto_1.png')
    h2 = Image.open(D + '/jump_howto_2.png').convert('RGBA')
    # it already fades at its right edge; cut to the same shape from its left
    h = h2.width * size[1] / size[0]
    top = (h2.height - h) / 2
    h2 = h2.crop((0, int(top), h2.width, int(top + h)))
    rounded_fade(h2, size, radius, 0.80).save(D + '/jump_howto_2.png')


cream_box()
howto()
