# -*- coding: utf-8 -*-
"""Turn the comic panel into a multi-size .ico for the installer.

Icon sizes from 16px up are read by Windows, so 16/32 must stay legible: they
use a tighter crop around the face, larger sizes use a wider crop.
"""
import sys
import pathlib
from PIL import Image, ImageDraw, ImageFilter

SRC = pathlib.Path(sys.argv[1])
OUT = pathlib.Path(sys.argv[2])
PREVIEW = OUT.with_suffix(".png")

img = Image.open(SRC).convert("RGBA")
W, H = img.size
print("source", W, H)

# Panel 2 occupies roughly y 38%..69% of the comic; her face sits around
# x 52%..80%, y 46%..66%. Tune per size so 16/32 still reads.
CROPS = {
    # panel 2 is roughly y 0.38..0.70; keep the box well inside it so the
    # speech bubble of panel 3 never sneaks in
    16: (0.545, 0.430, 0.735, 0.620),   # tight: face + eyes
    24: (0.540, 0.425, 0.745, 0.630),
    32: (0.530, 0.415, 0.765, 0.650),
    48: (0.512, 0.400, 0.790, 0.675),
    64: (0.492, 0.388, 0.820, 0.700),
    128: (0.470, 0.375, 0.860, 0.665),
    256: (0.430, 0.365, 0.900, 0.650),
}


def rounded(im, radius_ratio=0.18):
    w, h = im.size
    mask = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(mask)
    r = int(min(w, h) * radius_ratio)
    d.rounded_rectangle([0, 0, w - 1, h - 1], radius=r, fill=255)
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    out.paste(im, (0, 0), mask)
    return out


frames = {}
for size in sorted(CROPS):
    x0, y0, x1, y1 = CROPS[size]
    box = (int(x0 * W), int(y0 * H), int(x1 * W), int(y1 * H))
    crop = img.crop(box)
    # upscale first for crisp small icons, then fit to square and downsample
    work = crop.resize((crop.width * 3, crop.height * 3), Image.LANCZOS)
    side = max(work.size)
    canvas = Image.new("RGBA", (side, side), crop.getpixel((crop.width // 2, 4)))
    canvas.paste(work, ((side - work.width) // 2, (side - work.height) // 2))
    icon = canvas.resize((size, size), Image.LANCZOS)
    if size >= 48:
        icon = icon.filter(ImageFilter.UnsharpMask(radius=1.2, percent=60, threshold=2))
    frames[size] = rounded(icon)

big = frames[256]
big.save(PREVIEW, "PNG")
big.save(OUT, format="ICO", sizes=[(s, s) for s in sorted(frames)])
print("wrote", OUT, "sizes", sorted(frames))
print("preview", PREVIEW)
