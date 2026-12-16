"""Draws the ZoneFloat logo (requires Pillow): python tools/build_icon.py

Writes the app/tray icon, plus the logo as SVG and PNG for documents.
The mark is a clock showing 9:00, split into a day half and a night half.
"""
import io, pathlib, struct
from PIL import Image, ImageDraw

root = pathlib.Path(__file__).resolve().parent.parent
ico = root / "src/ZoneFloat/Assets/zonefloat.ico"
design = root / "docs/design"

NIGHT, DAY, INK, MOON = "#4659C2", "#FFB73D", "#232B5C", "#FFFFFF"

# Per size, in pixels: margin, ring width, hand width, minute length, hour length.
# Hand widths are even and lengths whole, so the hands land exactly on the pixel grid.
SPECS = {
    16: (0.4, 1.3, 2, 5, 4),
    20: (0.5, 1.5, 2, 6, 5),
    24: (0.6, 1.7, 2, 8, 6),
    32: (0.8, 2.2, 4, 10, 8),
    48: (1.2, 3.0, 4, 15, 11),
    64: (1.6, 4.0, 6, 20, 15),
    256: (6.0, 15.0, 22, 80, 58),
}


def shapes(size):
    """Yields (kind, colour, geometry) back to front, in pixels."""
    margin, ring, w, minute, hour = SPECS[size]
    c, r = size / 2, size / 2 - margin
    yield "circle", NIGHT, (c, c, r)
    yield "half", DAY, (c, c, r - ring)
    cap = w / 2 if w > 2 else 0  # rounding a 2 px hand only blurs its tip
    yield "bar", MOON, (c - hour, c - w / 2, c, c + w / 2, cap)
    yield "bar", INK, (c - w / 2, c - minute, c + w / 2, c + w / 2, cap)


def draw(size, scale=16):
    im = Image.new("RGBA", (size * scale,) * 2, (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for kind, colour, g in shapes(size):
        g = [v * scale for v in g]
        if kind == "bar":
            d.rounded_rectangle((g[0], g[1], g[2] - 1, g[3] - 1), g[4], fill=colour)
            continue
        x, y, r = g
        box = (x - r, y - r, x + r - 1, y + r - 1)
        if kind == "circle":
            d.ellipse(box, fill=colour)
        else:
            d.pieslice(box, 225, 405, fill=colour)
    return im.resize((size, size), Image.BOX)


def svg(size=256):
    body = []
    for kind, colour, g in shapes(size):
        if kind == "bar":
            x0, y0, x1, y1, r = g
            body.append(f'<rect x="{x0:g}" y="{y0:g}" width="{x1 - x0:g}" height="{y1 - y0:g}" rx="{r:g}" fill="{colour}"/>')
        elif kind == "circle":
            body.append('<circle cx="{:.5g}" cy="{:.5g}" r="{:.5g}" fill="{}"/>'.format(*g, colour))
        else:
            x, y, r = g
            k = r * 0.5 ** 0.5
            body.append(f'<path d="M{x - k:.2f} {y - k:.2f}A{r:g} {r:g} 0 0 1 {x + k:.2f} {y + k:.2f}Z" fill="{colour}"/>')
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {size} {size}" role="img" aria-label="ZoneFloat">\n  '
            + "\n  ".join(body) + "\n</svg>\n")


def frame(im):
    """One icon image: PNG at 256 px, and the more widely supported 32-bit bitmap below that."""
    n = im.width
    if n == 256:
        data = io.BytesIO()
        im.save(data, "PNG", optimize=True)
        return data.getvalue()
    flipped = im.transpose(Image.FLIP_TOP_BOTTOM)
    row = (n + 31) // 32 * 4
    alpha = flipped.getchannel("A").tobytes()
    mask = bytearray(row * n)  # 1 = transparent, for code that ignores alpha
    for i, a in enumerate(alpha):
        if a == 0:
            mask[i // n * row + i % n // 8] |= 0x80 >> i % n % 8
    pixels = flipped.tobytes("raw", "BGRA")
    header = struct.pack("<IiiHHIIiiII", 40, n, n * 2, 1, 32, 0, len(pixels) + len(mask), 0, 0, 0, 0)
    return header + pixels + bytes(mask)


def main():
    frames = [(n, frame(draw(n))) for n in SPECS]
    offset = 6 + 16 * len(frames)
    directory, blobs = struct.pack("<HHH", 0, 1, len(frames)), b""
    for n, data in frames:
        directory += struct.pack("<BBBBHHII", n % 256, n % 256, 0, 0, 1, 32, len(data), offset + len(blobs))
        blobs += data
    ico.write_bytes(directory + blobs)
    design.mkdir(parents=True, exist_ok=True)
    (design / "logo.svg").write_text(svg(), encoding="utf-8", newline="\n")
    draw(256).save(design / "logo.png", optimize=True)
    print(ico.stat().st_size, "bytes")


if __name__ == "__main__":
    main()
