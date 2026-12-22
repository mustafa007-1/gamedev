"""CPU preview of the Hivewreck/UI Subsurface shader.

Mirrors the fragment shader in Assets/_Project/Content/Shaders/UI/UISubsurface.shader
line by line with numpy, so the palette can be tuned and the text contrast measured
without opening Unity. It is a preview of the maths, not a Unity capture.

The project renders in linear colour space, so colours are linearised before lighting,
blended in linear and encoded back to sRGB, as Unity does.

Usage:  python Tools/UISubsurface/preview_ui_subsurface.py [output.png]
Writes the preview image and prints a contrast table (WCAG 2.x ratios).
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
FONT_PATH = ROOT / "Assets/_Project/Content/Art/UI/sofachrome rg.ttf"
SCALE = 2.0  # preview pixels per canvas unit (about 1080p for an 800x600 reference)

# Material defaults; each preset overrides some of them (same names as the shader).
DEFAULTS = dict(
    BevelPx=10, BevelStrength=1.2, ThicknessPx=22, CoreAlpha=0.97, EdgeAlpha=0.74,
    LightDir=(-0.45, 0.6, 0.66), Ambient=0.38, Wrap=0.55, ScatterEdge=0.55,
    TransmissionStrength=0.45, TransmissionPower=2.2, TransmissionDistortion=0.35,
    HoverTransmission=0.7, HaloStrength=0.55, SpecStrength=0.16, SpecPower=10,
    SheenStrength=0.22, RimStrength=0.7, RimPower=2.5, FocusRingPx=2, FocusInsetPx=3,
    PressDepth=0.35, PressInvert=0.6, DisabledDesaturate=0.85, DisabledAlpha=0.62,
)

# Keep in step with UISubsurfacePalette.cs.
PRESETS = {
    "Honey Wax": dict(Base="#F9D6A0", Scatter="#FF8C42", Rim="#FFE8B8", Ink="#2B1638",
                      BevelPx=6, ThicknessPx=11, radius=9, halo=7, EdgeAlpha=0.6),
    "Frosted Ice": dict(Base="#DDF1F8", Scatter="#46C3EE", Rim="#F4FCFF", Ink="#0F2538",
                        BevelPx=6, ThicknessPx=11, radius=9, halo=7, EdgeAlpha=0.6,
                        Wrap=0.45, TransmissionStrength=0.55),
    "Alabaster": dict(Base="#F1E9E2", Scatter="#F3A98C", Rim="#FFF7EF", Ink="#2B1638",
                      BevelPx=12, ThicknessPx=30, radius=22, halo=0,
                      CoreAlpha=0.93, EdgeAlpha=0.66, TransmissionStrength=0.35,
                      RimStrength=0.55),
    "Packed Snow": dict(Base="#EEF4F7", Scatter="#8FD3EC", Rim="#FFFFFF", Ink="#0F2538",
                        BevelPx=12, ThicknessPx=30, radius=22, halo=0,
                        CoreAlpha=0.93, EdgeAlpha=0.66, TransmissionStrength=0.35,
                        RimStrength=0.55, Wrap=0.45),
}

DISABLED_LABEL_ALPHA = 0.85  # UISubsurfaceElement.disabledLabelAlpha

STATES = {  # hover, press, selected, disabled
    "Normal": (0.0, 0.0, 0.0, 0.0),
    "Hover": (1.0, 0.0, 1.0, 0.0),  # HighlightFix selects on hover, so both are on
    "Pressed": (1.0, 1.0, 1.0, 0.0),
    "Focused (pad)": (0.5, 0.0, 1.0, 0.0),
    "Disabled": (0.0, 0.0, 0.0, 1.0),
}


def hex_to_srgb(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)])


def to_linear(c):
    c = np.asarray(c, dtype=np.float64)
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def to_srgb(c):
    c = np.clip(c, 0.0, 1.0)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


def luminance(srgb):
    return float(np.dot(to_linear(srgb), [0.2126, 0.7152, 0.0722]))


def contrast(a_srgb, b_srgb):
    la, lb = luminance(a_srgb), luminance(b_srgb)
    return (max(la, lb) + 0.05) / (min(la, lb) + 0.05)


def saturate(x):
    return np.clip(x, 0.0, 1.0)


def normalize(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-8)


def shade(preset, size_units, state):
    """Return (linear rgb HxWx3, alpha HxW) for one element, halo margin included."""
    m = dict(DEFAULTS, **preset)
    hover, press, selected, disabled = state
    live = 1.0 - disabled
    halo = m["halo"]
    w, h = size_units
    qw, qh = w + 2 * halo, h + 2 * halo
    px, py = int(round(qw * SCALE)), int(round(qh * SCALE))
    xs = (np.arange(px) + 0.5) / SCALE - qw / 2
    ys = qh / 2 - (np.arange(py) + 0.5) / SCALE  # +y up, like the canvas
    X, Y = np.meshgrid(xs, ys)
    p = np.stack([X, Y], -1)

    radius = min(m["radius"], 0.5 * min(w, h))
    q = np.abs(p) - (np.array([w / 2, h / 2]) - radius)
    outer = np.maximum(q, 0)
    outer_len = np.linalg.norm(outer, axis=-1)
    inner = np.where((q[..., 0] > q[..., 1])[..., None], [1.0, 0.0], [0.0, 1.0])
    direction = np.where((outer_len > 1e-4)[..., None], outer / np.maximum(outer_len, 1e-8)[..., None], inner)
    g = direction * np.where(p < 0, -1.0, 1.0)
    d = outer_len + np.minimum(np.maximum(q[..., 0], q[..., 1]), 0) - radius

    aa = max(1.0 / SCALE, 1e-3)  # fwidth(d) for a unit-gradient distance field
    coverage = saturate(0.5 - d / aa)
    depth = np.maximum(-d, 0)

    t = saturate(depth / m["ThicknessPx"])
    thickness = t * t * (3 - 2 * t) * (1 - m["PressDepth"] * press)
    thin = 1 - thickness

    bevel = saturate(depth / m["BevelPx"])
    slope = np.cos(bevel * np.pi / 2)
    bevel_sign = 1 + (-m["PressInvert"] - 1) * press
    nxy = g * (slope * m["BevelStrength"] * bevel_sign)[..., None]
    n = normalize(np.concatenate([nxy, np.ones(d.shape + (1,))], -1))

    L = normalize(np.array(m["LightDir"], dtype=np.float64))
    V = np.array([0.0, 0.0, 1.0])
    ndl = n @ L

    base = to_linear(hex_to_srgb(m["Base"]))
    scatter = to_linear(hex_to_srgb(m["Scatter"]))
    rim_c = to_linear(hex_to_srgb(m["Rim"]))

    wrap = m["Wrap"] * (0.35 + 0.65 * scatter)
    diffuse = saturate((ndl[..., None] + wrap) / (1 + wrap))
    diffuse = m["Ambient"] + (1 - m["Ambient"]) * diffuse

    albedo = base + (scatter - base) * (thin * m["ScatterEdge"])[..., None]
    color = albedo * diffuse

    back = normalize(np.array([-L[0] * 0.35, -L[1] * 0.35, -1.0]))
    H = normalize(back + n * m["TransmissionDistortion"])
    through = saturate(-(H @ V))
    trans_amount = (m["TransmissionStrength"] + m["HoverTransmission"] * hover) * live
    color = color + scatter * (thin ** m["TransmissionPower"] * through * trans_amount)[..., None]

    half = normalize(L + V)
    spec = saturate(n @ half) ** m["SpecPower"] * m["SpecStrength"]
    sheen = (1 - saturate(n[..., 2])) ** 1.5 * m["SheenStrength"]
    color = color + rim_c * ((spec + sheen) * live * (1 - 0.5 * press))[..., None]

    rim_mask = (1 - bevel) ** m["RimPower"]
    lxy = L[:2] / np.linalg.norm(L[:2])
    facing = saturate((g @ lxy) * 0.5 + 0.5)
    rim = rim_mask * (0.35 + 0.65 * facing) * m["RimStrength"]
    rim = rim * (1 + 0.35 * hover) * (1 - 0.4 * press)
    color = color + rim_c * (rim * (0.35 + 0.65 * live))[..., None]

    ring_dist = np.abs(d + m["FocusInsetPx"] + 0.5 * m["FocusRingPx"]) - 0.5 * m["FocusRingPx"]
    ring = saturate(0.5 - ring_dist / aa) * selected * live
    color = color + (rim_c - color) * (ring * 0.9)[..., None]

    alpha = (m["EdgeAlpha"] + (m["CoreAlpha"] - m["EdgeAlpha"]) * thickness) * coverage

    halo_fade = 1 - saturate(d / max(halo, 1e-3))
    halo_a = np.where(d > 0, halo_fade ** 2 * hover * m["HaloStrength"] * live, 0.0)
    mix = saturate(halo_a / np.maximum(alpha + halo_a, 1e-4))
    color = color + (scatter * 1.15 - color) * mix[..., None]
    alpha = alpha + halo_a * (1 - alpha)

    grey = (color @ np.array([0.2126, 0.7152, 0.0722]))[..., None] * 0.92
    color = color + (grey - color) * (m["DisabledDesaturate"] * disabled)
    alpha = alpha * (1 + (m["DisabledAlpha"] - 1) * disabled)
    return color, alpha


def backdrop(w, h):
    """Dark plum-to-teal gradient with diagonal bands, so translucency shows."""
    y = np.linspace(0, 1, h)[:, None]
    x = np.linspace(0, 1, w)[None, :]
    top, bottom = to_linear(hex_to_srgb("#1E1828")), to_linear(hex_to_srgb("#123A3F"))
    img = top + (bottom - top) * y[..., None] + 0 * x[..., None]
    bands = (np.sin((x * w + y * h) / 22.0) > 0.6)[..., None]
    return np.where(bands, img * 1.9 + 0.01, img)


def composite(canvas, color, alpha, x0, y0):
    h, w = alpha.shape
    region = canvas[y0:y0 + h, x0:x0 + w]
    canvas[y0:y0 + h, x0:x0 + w] = color * alpha[..., None] + region * (1 - alpha[..., None])


def draw_label(img, draw, text, font, ink_hex, box, label_alpha=1.0):
    """Measure contrast of the ink against the pixels under the text, then draw it.

    label_alpha < 1 blends the ink with what is underneath (in linear, as Unity does),
    which is how the disabled label is faded.
    """
    x0, y0, x1, y1 = box
    tw, th = draw.textbbox((0, 0), text, font=font)[2:]
    tx, ty = x0 + (x1 - x0 - tw) // 2, y0 + (y1 - y0 - th) // 2
    under = np.asarray(img, dtype=np.float64)[ty:ty + th, tx:tx + tw, :3] / 255.0
    under_mean = to_linear(under.reshape(-1, 3).mean(axis=0))
    ink_lin = to_linear(hex_to_srgb(ink_hex))
    ink = to_srgb(ink_lin * label_alpha + under_mean * (1 - label_alpha))
    ratios = [contrast(ink, px) for px in under.reshape(-1, 3)[::7]]
    fill = tuple(int(v * 255 + 0.5) for v in ink)
    draw.text((tx, ty), text, font=font, fill=fill)
    return min(ratios), float(np.median(ratios))


def main(out_path):
    button = (160, 30)  # UIButton.prefab size in canvas units
    col_w, row_h, pad = 380, 110, 30
    width = pad + col_w * len(STATES)
    height = 80 + row_h * 2 + 420
    lin = backdrop(width, height)

    rows = [("Honey Wax", "#2B1638"), ("Frosted Ice", "#0F2538")]
    placements = []
    for r, (name, _) in enumerate(rows):
        for c, (state_name, state) in enumerate(STATES.items()):
            color, alpha = shade(PRESETS[name], button, state)
            x0 = pad + c * col_w + (col_w - alpha.shape[1]) // 2 - pad // 2
            y0 = 80 + r * row_h + (row_h - alpha.shape[0]) // 2
            composite(lin, color, alpha, x0, y0)
            halo_px = int(PRESETS[name]["halo"] * SCALE)
            placements.append((name, state_name, (x0 + halo_px, y0 + halo_px,
                                                  x0 + alpha.shape[1] - halo_px, y0 + alpha.shape[0] - halo_px)))

    panels = [("Alabaster", "Honey Wax"), ("Packed Snow", "Frosted Ice")]
    panel_size = (300, 170)
    panel_boxes = []
    for i, (panel, btn) in enumerate(panels):
        color, alpha = shade(PRESETS[panel], panel_size, STATES["Normal"])
        x0 = pad + i * (width // 2)
        y0 = 80 + row_h * 2 + 40
        composite(lin, color, alpha, x0, y0)
        bcolor, balpha = shade(PRESETS[btn], button, STATES["Normal"])
        bx = x0 + (alpha.shape[1] - balpha.shape[1]) // 2
        by = y0 + alpha.shape[0] - balpha.shape[0] - 40
        composite(lin, bcolor, balpha, bx, by)
        hp = int(PRESETS[btn]["halo"] * SCALE)
        panel_boxes.append((panel, btn, (x0, y0, x0 + alpha.shape[1], y0 + 140),
                            (bx + hp, by + hp, bx + balpha.shape[1] - hp, by + balpha.shape[0] - hp)))

    img = Image.fromarray((to_srgb(lin) * 255 + 0.5).astype(np.uint8), "RGB")
    draw = ImageDraw.Draw(img)
    label_font = ImageFont.truetype(str(FONT_PATH), int(14 * SCALE))
    title_font = ImageFont.truetype(str(FONT_PATH), int(22 * SCALE))
    caption = ImageFont.truetype("arial.ttf", 22) if Path("C:/Windows/Fonts/arial.ttf").exists() else label_font

    for c, state_name in enumerate(STATES):
        draw.text((pad + c * col_w + 20, 30), state_name, font=caption, fill="#E8E2EE")

    results = []
    for name, state_name, box in placements:
        ink = PRESETS[name]["Ink"]
        fade = DISABLED_LABEL_ALPHA if state_name == "Disabled" else 1.0
        lo, med = draw_label(img, draw, "PLAY", label_font, ink, box, fade)
        results.append((name, state_name, ink, lo, med))
    for panel, btn, title_box, btn_box in panel_boxes:
        lo, med = draw_label(img, draw, "PAUSED", title_font, PRESETS[panel]["Ink"], title_box)
        results.append((panel + " panel title", "Normal", PRESETS[panel]["Ink"], lo, med))
        lo, med = draw_label(img, draw, "RESUME", label_font, PRESETS[btn]["Ink"], btn_box)
        results.append((btn + " on " + panel, "Normal", PRESETS[btn]["Ink"], lo, med))

    draw.text((pad, height - 30), "CPU preview of the shader maths (numpy), not a Unity capture.",
              font=caption, fill="#B9B0C4")
    img.save(out_path)

    print(f"{'Element':34} {'State':14} {'Ink':8} {'Worst':>7} {'Median':>7}")
    for name, state_name, ink, lo, med in results:
        print(f"{name:34} {state_name:14} {ink:8} {lo:7.2f} {med:7.2f}")


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else str(Path(__file__).with_name("preview.png")))
