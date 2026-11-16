#!/usr/bin/env python3
"""sheet.py <folder> <out.jpg> <cols> <cellw> name1 name2 ... : a labelled contact sheet of <folder>/<name>.png (16:10 cells)."""
import sys
from PIL import Image, ImageDraw
folder, out, cols, W = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
names = sys.argv[5:]
H = int(W * 900 / 1440)
rows = (len(names) + cols - 1) // cols
sh = Image.new('RGB', (W * cols, H * rows), 'white')
for i, n in enumerate(names):
    im = Image.open(f'{folder}/{n}.png').convert('RGB').resize((W, H), Image.LANCZOS)
    sh.paste(im, ((i % cols) * W, (i // cols) * H))
    d = ImageDraw.Draw(sh)
    d.rectangle([(i % cols) * W, (i // cols) * H, (i % cols) * W + 8 + 6 * len(n), (i // cols) * H + 15], fill='black')
    d.text(((i % cols) * W + 4, (i // cols) * H + 2), n, fill='white')
sh.save(out, quality=90)
print(out, sh.size)
