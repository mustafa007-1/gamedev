"""Draws the HIVEWRECK emblem, wordmark and lockups with Pillow.

Usage: python make_logo.py <font.ttf> <out_dir>
"""
import math
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

PLUM = (43, 22, 56, 255)
PLUM_SOFT = (43, 22, 56, 110)
AMBER = (255, 179, 71)
CORAL = (232, 86, 108)
CREAM = (255, 243, 214, 255)
MINT = (91, 227, 176, 255)
WHITE = (255, 255, 255, 255)

SS = 2  # supersampling factor


def vertical_gradient(size, stops):
    """stops: list of (position 0..1, (r, g, b))."""
    w, h = size
    column = Image.new("RGBA", (1, h))
    for y in range(h):
        t = y / max(h - 1, 1)
        for (p0, c0), (p1, c1) in zip(stops, stops[1:]):
            if p0 <= t <= p1:
                k = (t - p0) / (p1 - p0) if p1 > p0 else 0
                column.putpixel((0, y), tuple(int(a + (b - a) * k) for a, b in zip(c0, c1)) + (255,))
                break
    return column.resize((w, h))


def hexagon(cx, cy, r, rotation_deg=-90):
    return [(cx + r * math.cos(math.radians(rotation_deg + 60 * i)),
             cy + r * math.sin(math.radians(rotation_deg + 60 * i))) for i in range(6)]


def bezier(p0, p1, p2, steps=40):
    pts = []
    for i in range(steps + 1):
        t = i / steps
        x = (1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * p1[0] + t ** 2 * p2[0]
        y = (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * p1[1] + t ** 2 * p2[1]
        pts.append((x, y))
    return pts


def thick_line(draw, pts, color, width):
    # Stamping circles along the curve gives a smooth, even stroke.
    r = width / 2
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        steps = max(int(math.hypot(x1 - x0, y1 - y0) / (r * 0.25)), 1)
        for i in range(steps + 1):
            x = x0 + (x1 - x0) * i / steps
            y = y0 + (y1 - y0) * i / steps
            draw.ellipse((x - r, y - r, x + r, y + r), fill=color)


def sparkle(draw, cx, cy, r, color, outline=None):
    if outline is not None:
        sparkle(draw, cx, cy, r * 1.35, outline)
    k = r * 0.22
    draw.polygon([(cx, cy - r), (cx + k, cy - k), (cx + r, cy), (cx + k, cy + k),
                  (cx, cy + r), (cx - k, cy + k), (cx - r, cy), (cx - k, cy - k)], fill=color)


def draw_emblem(size):
    """Hexagon hive badge with antennae, a crack and a cheeky bug face. Drawn on a 1024 grid."""
    S = size * SS
    u = S / 1024.0

    def P(x, y):
        return (x * u, y * u)

    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    cx, cy, R = 512, 572, 372

    # Soft drop shadow under the badge
    shadow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(shadow).polygon([P(x, y + 26) for x, y in hexagon(cx, cy, R)], fill=PLUM_SOFT)
    img = Image.alpha_composite(img, shadow.filter(ImageFilter.GaussianBlur(18 * u)))

    d = ImageDraw.Draw(img)
    # Antennae (behind the badge)
    for side in (-1, 1):
        pts = bezier((cx + side * 70, cy - 300), (cx + side * 95, cy - 470), (cx + side * 230, cy - 500), steps=60)
        thick_line(d, [P(*p) for p in pts], PLUM, int(34 * u))
        tx, ty = cx + side * 236, cy - 502
        d.ellipse([*P(tx - 50, ty - 50), *P(tx + 50, ty + 50)], fill=PLUM)
        d.ellipse([*P(tx - 36, ty - 36), *P(tx + 36, ty + 36)], fill=MINT)
        d.ellipse([*P(tx - 20, ty - 24), *P(tx - 4, ty - 8)], fill=WHITE)

    # Badge rim and gradient face
    d.polygon([P(*p) for p in hexagon(cx, cy, R)], fill=PLUM)
    inner_pts = [P(*p) for p in hexagon(cx, cy, R - 44)]
    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).polygon(inner_pts, fill=255)
    face = vertical_gradient((S, S), [(0.0, (255, 214, 120)), (0.45, AMBER), (1.0, CORAL)])

    # Honeycomb texture
    comb = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    cd = ImageDraw.Draw(comb)
    r = 64
    for row in range(-2, 14):
        for col in range(-2, 12):
            hx = col * r * math.sqrt(3) + (row % 2) * r * math.sqrt(3) / 2
            hy = row * r * 1.5
            cd.polygon([P(*p) for p in hexagon(hx, hy, r - 6)], outline=(255, 255, 255, 46), width=int(7 * u))
    face = Image.alpha_composite(face, comb)

    # Soft key light from the upper left
    glow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(glow).ellipse([*P(220, 230), *P(620, 520)], fill=(255, 250, 230, 120))
    face = Image.alpha_composite(face, glow.filter(ImageFilter.GaussianBlur(60 * u)))
    img.paste(face, (0, 0), mask)

    d = ImageDraw.Draw(img)
    # Angry brows
    d.polygon([P(300, 432), P(318, 392), P(470, 470), P(456, 506)], fill=PLUM)
    d.polygon([P(724, 432), P(706, 392), P(554, 470), P(568, 506)], fill=PLUM)
    # Big eyes with catchlights
    for ex in (400, 624):
        d.ellipse([*P(ex - 80, 492), *P(ex + 80, 676)], fill=PLUM)
        d.ellipse([*P(ex - 50, 518), *P(ex - 6, 566)], fill=WHITE)
        d.ellipse([*P(ex + 20, 600), *P(ex + 42, 622)], fill=WHITE)
    # Mandibles
    for side in (-1, 1):
        base = cx + side * 34
        d.polygon([P(base, 716), P(base + side * 70, 712), P(base + side * 22, 806)], fill=PLUM)
        d.polygon([P(base + side * 8, 728), P(base + side * 52, 726), P(base + side * 22, 780)], fill=CREAM)

    # Crack running in from the right rim, with flying shards
    crack = [(822, 494), (770, 520), (796, 572), (712, 626), (742, 676), (676, 744)]
    d.line([P(*p) for p in crack], fill=PLUM, width=int(22 * u), joint="curve")
    d.line([P(x - 6, y - 6) for x, y in crack[1:]], fill=CREAM, width=int(6 * u), joint="curve")
    for shard in ([(880, 430), (930, 400), (912, 462)], [(902, 520), (962, 534), (918, 568)], [(850, 360), (874, 330), (884, 372)]):
        d.polygon([P(*p) for p in shard], fill=PLUM)
        sx = sum(p[0] for p in shard) / 3
        sy = sum(p[1] for p in shard) / 3
        d.polygon([P(sx + (x - sx) * 0.55, sy + (y - sy) * 0.55) for x, y in shard], fill=(255, 179, 71, 255))

    # Sparkles
    sparkle(d, *P(150, 330), 46 * u, CREAM, PLUM)
    sparkle(d, *P(205, 250), 22 * u, CREAM, PLUM)
    sparkle(d, *P(140, 800), 28 * u, CREAM, PLUM)

    return img.resize((size, size), Image.LANCZOS)


def draw_wordmark(font_path, height):
    """HIVEWRECK in the game's menu font: cream-to-coral fill, thick plum outline and drop shadow."""
    H = height * SS
    font = ImageFont.truetype(font_path, H)
    text = "HIVEWRECK"
    stroke = int(H * 0.11)
    probe = ImageDraw.Draw(Image.new("L", (1, 1)))
    l, t, r, b = probe.textbbox((0, 0), text, font=font, stroke_width=stroke)
    pad = int(H * 0.2)
    w, h = r - l + pad * 2, b - t + pad * 2
    origin = (pad - l, pad - t)
    shadow_offset = int(H * 0.09)

    img = Image.new("RGBA", (w, h + shadow_offset), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.text((origin[0], origin[1] + shadow_offset), text, font=font, fill=PLUM_SOFT, stroke_width=stroke, stroke_fill=PLUM_SOFT)
    d.text(origin, text, font=font, fill=PLUM, stroke_width=stroke, stroke_fill=PLUM)

    fill_mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(fill_mask).text(origin, text, font=font, fill=255)
    gradient = vertical_gradient(img.size, [(0.0, (255, 248, 228)), (0.42, (255, 214, 120)), (0.62, AMBER), (1.0, CORAL)])
    img.paste(gradient, (0, 0), fill_mask)

    # Thin shine line across the upper part of the letters
    shine_mask = Image.new("L", img.size, 0)
    sy = origin[1] + int(H * 0.30)
    ImageDraw.Draw(shine_mask).rectangle((0, sy, img.size[0], sy + int(H * 0.05)), fill=150)
    shine_mask = Image.composite(shine_mask, Image.new("L", img.size, 0), fill_mask)
    img.paste(Image.new("RGBA", img.size, WHITE), (0, 0), shine_mask)

    return img.resize((img.size[0] // SS, img.size[1] // SS), Image.LANCZOS)


def trim(img, margin):
    box = img.getbbox()
    cropped = img.crop(box)
    out = Image.new("RGBA", (cropped.size[0] + margin * 2, cropped.size[1] + margin * 2), (0, 0, 0, 0))
    out.paste(cropped, (margin, margin))
    return out


def horizontal_lockup(font_path, emblem_size):
    emblem = trim(draw_emblem(emblem_size), 0)
    word = trim(draw_wordmark(font_path, int(emblem.size[1] * 0.30)), 0)
    gap = int(emblem.size[1] * 0.06)
    w = emblem.size[0] + gap + word.size[0]
    h = emblem.size[1]
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    out.paste(emblem, (0, 0), emblem)
    out.paste(word, (emblem.size[0] + gap, (h - word.size[1]) // 2 + int(h * 0.04)), word)
    return trim(out, int(h * 0.04))


def main():
    font_path, out_dir = sys.argv[1], Path(sys.argv[2])
    out_dir.mkdir(parents=True, exist_ok=True)

    trim(draw_emblem(1024), 0).resize((1024, 1024), Image.LANCZOS).save(out_dir / "Hivewreck_Icon.png")
    lockup = horizontal_lockup(font_path, 520)
    # 2048 px wide: Unity's default maximum texture size, so it imports without resampling.
    lockup = lockup.resize((2048, round(lockup.size[1] * 2048 / lockup.size[0])), Image.LANCZOS)
    lockup.save(out_dir / "Hivewreck_Logo.png")

    # Previews on the menu's dark and light backgrounds, for checking contrast
    logo = Image.open(out_dir / "Hivewreck_Logo.png")
    for name, bg in (("preview_dark.png", (30, 24, 40, 255)), ("preview_light.png", (225, 222, 228, 255))):
        canvas = Image.new("RGBA", (logo.size[0] + 80, logo.size[1] + 80), bg)
        canvas.paste(logo, (40, 40), logo)
        canvas.save(out_dir / name)
    print("done", logo.size)


if __name__ == "__main__":
    main()
