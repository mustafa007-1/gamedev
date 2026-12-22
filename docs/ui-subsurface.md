# Subsurface UI

Hivewreck's menu buttons and panels are drawn as soft, translucent slabs, like
honey wax or a dark hive shell. Frosted ice, packed snow and alabaster presets are
there too. Light seems to pass into the edges
and glow back out. One shader does this, with no textures and no raytracing.

![Every button state and both panel presets, rendered by Unity 2020.1.0f1](ui-subsurface-unity-render.png)

*Rendered by Unity 2020.1.0f1 in batch mode with the files below (linear colour space,
1920 × 1080, canvas scale 2). The button rows are Honey Wax and Frosted Ice. The panels
are Alabaster and Packed Snow.*

## Files

| Path | What it is |
|---|---|
| `Assets/_Project/Content/Shaders/UI/UISubsurface.shader` | The shader, `Hivewreck/UI Subsurface`. It works with uGUI masks (stencil and RectMask2D). |
| `Assets/_Project/Runtime/UI/UISubsurfaceElement.cs` | Goes on a button or panel `Image`. It animates hover, press, focus and disabled, and writes them into the vertex stream. |
| `Assets/_Project/Editor/UISubsurface/UISubsurfacePalette.cs` | Every colour and number for the five presets. |
| `Assets/_Project/Editor/UISubsurface/UISubsurfaceSetup.cs` | Writes the materials, styles `UIButton.prefab` and styles single images for the interface builder. Adds **Tools > Hivewreck UI > Reset Materials to Palette**. |
| `Assets/_Project/Editor/UIOverhaul/` | The interface builder that uses these materials on every screen. See [Interface](../README.md#interface) in the README. |
| `Tools/UISubsurface/preview_ui_subsurface.py` | A copy of the shader maths in numpy. Use it to tune colours and measure text contrast without opening Unity. |

## How it is applied

**Tools > Hivewreck UI > Build Full UI** writes the five materials to
`Assets/_Project/Content/Rendering/UISubsurface/` and then uses them:

- **Honey Wax** on `UIButton.prefab`, which every button in the game is an instance of,
  and on slider handles and toggles. The prefab loses its sprite, its Button transition
  is set to *None*, and it gets `UISubsurfaceElement` and `UIButtonFeedback`.
- **Hive Shadow** on every panel and HUD plate.
- The builder turns on the TexCoord1, TexCoord2 and TexCoord3 shader channels on both
  UI canvases.

The builder only creates materials that are missing, so values you tune by hand in the
Inspector survive a rebuild. **Reset Materials to Palette** writes the values from
`UISubsurfacePalette.cs` back over them.

Panels use the same component but have no `Selectable`, so they stay at rest. Only
buttons react to hover, press and focus.

## 1. How each state reacts to light

The UI is lit by one key light from the upper left. A second light sits *behind* the
UI and shows only through thin parts. The edges are thin, and the centre is thick and
nearly opaque, so the text always sits on the dense part.

| State | What the light does | What changes in the shader | Timing |
|---|---|---|---|
| **Normal** | Soft wax at rest. The edge facing the key light catches a pale rim. The shadow-side edge turns the scatter colour, as light bleeds through. | Thickness from the distance to the edge. Wrap diffuse, a little back-light transmission at the edges, soft specular and rim. | — |
| **Hover** (mouse over) | Something seems to light up inside. More back light passes through the thin edges, and a soft glow of the scatter colour spills past the outline. The rim brightens by 35 %. | Transmission strength rises by 0.7 (Honey Wax: from 0.45 to 1.15). A halo is drawn in a 7-unit margin around the button. The mesh grows into that margin, but the click area does not. | Eases in over about 0.1 s, settled by about 0.7 s |
| **Pressed** | The slab is pushed in. It gets thinner, so the core goes darker and warmer. The bevel turns concave, so the rim catches light on the other side. Specular halves. | Thickness × 0.65. Bevel normal × −0.6 (inverted). Rim × 0.6. | Eases in over about 45 ms, settled by about 0.3 s |
| **Focused** (keyboard or gamepad) | A crisp 2-unit ring of rim light sits 3 units inside the edge. It also gets half the hover glow, so the selected button is clear without a mouse. | Inset ring from the same distance field. Hover weight 0.5. | Same as press |
| **Disabled** | Light no longer passes through it: no transmission, no halo, no specular, a weaker rim. It reads as flat, matte, grey stone, and the label fades. | Desaturated 85 %. Opacity × 0.62. Label alpha 0.85. | Same as hover |

In this game, moving the mouse over a button also *selects* it (`HighlightFix.cs`).
So a mouse hover shows the halo and the focus ring together. A gamepad user sees the
ring and a weaker glow. The ring is the part that tells you which button has focus.

All state animation uses unscaled time, so it still works while the pause menu has
`Time.timeScale` set to 0.

## 2. How the shader works

The shader computes everything from one **signed distance field**: the distance from
each pixel to the rounded-rectangle outline. No thickness or normal textures are
needed. There is an optional `_ThicknessMap` slot, off by default.

| Step | Effect | Maths |
|---|---|---|
| Thickness | Dense centre, thin edges | `t = smoothstep(depth / _ThicknessPx)`, where `depth` is the distance inside the edge |
| Bevel normal | Rounded edges that catch light | Quarter-round profile: the normal tilts out along the distance-field gradient by `cos(bevel · π/2)` |
| Diffuse | Soft light, colour bleeding into shadow | Per-channel wrap lighting, `(N·L + w) / (1 + w)`. Each channel wraps by `w = _Wrap · (0.35 + 0.65 · scatterTint)`, so the tint's strongest channel reaches furthest into shadow. This is a cheap stand-in for a pre-integrated skin lookup table and needs no texture. |
| Edge colour | Scatter tint where it is thin | Albedo moves toward `_ScatterColor` by `thin · _ScatterEdge` |
| Transmission | Glow through thin parts | The fast translucency approximation from the DICE/EA *Frostbite* talk: `saturate(V · −normalize(L_back + N · δ))`, multiplied by `thin^_TransmissionPower` |
| Specular | Velvety, not plastic | One broad lobe (`(N·H)^10 · 0.16`) plus a grazing sheen on the bevel |
| Rim | Edges catch warm or cool light | `(1 − bevel)^2.5`, brighter on the side facing the key light |
| Opacity | Readable text | Alpha goes from `_EdgeAlpha` (0.60 on buttons) at the rim to `_CoreAlpha` (0.97) in the centre |

### Per-element data

Every button shares one material per preset, so uGUI can still batch them. The data
that differs per button travels in the vertex stream. The Unity 2020.1 canvas keeps
only the first **two** components of each UV channel. `UIVertex.uv1`–`uv3` are typed
`Vector4`, but z and w arrive in the shader as 0. A batch-mode render confirmed this.
So the layout uses pairs:

| Channel | Contents |
|---|---|
| `uv0.xy` | position across the quad, 0–1, halo margin included |
| `uv1.xy` | width, height in canvas units |
| `uv2.xy` | hover, press (0–1) |
| `uv3.xy` | selected, disabled (0–1) |

Corner radius (`_CornerRadius`) and halo margin (`_HaloPx`) are per-material, because
they are per-preset anyway.

### Cost

These figures come from reading the shader. They were **not** measured with the
profiler.

- **Texture reads:** 2 per pixel (the white sprite texture and the thickness map).
- **Arithmetic:** a few dozen operations, including 4 `pow`, 6 `normalize` and 1 `cos`.
  There are no loops and no branches on per-pixel data.
- **Mesh rebuilds:** only while a state is still easing, about 0.3–0.7 s after a
  change. Otherwise nothing is rebuilt and no material changes, so batching is kept.
- **Draw calls:** buttons share one material and panels share another, so uGUI can
  batch them the way it batches any shared material. Text keeps its own font material,
  as before.

The menus have at most seven panels and a few buttons, so I expect this to be well
within a 60 FPS budget on the hardware the game already targets. That is an
expectation, not a measurement.

## 3. Palette

All colours are sRGB hex values, set as material colours. The project renders in
linear colour space, and Unity converts the colours itself.

| Preset | Used for | Base albedo | Scatter (SSS) tint | Rim light | Text ink |
|---|---|---|---|---|---|
| **Honey Wax** | Warm buttons | `#F9D6A0` | `#FF8C42` amber | `#FFE8B8` | `#2B1638` plum (logo outline) |
| **Alabaster** | Warm panels | `#F1E9E2` | `#F3A98C` peach | `#FFF7EF` | `#2B1638` |
| **Frosted Ice** | Cool buttons | `#DDF1F8` | `#46C3EE` icy cyan | `#F4FCFF` | `#0F2538` deep navy |
| **Packed Snow** | Cool panels | `#EEF4F7` | `#8FD3EC` pale cyan | `#FFFFFF` | `#0F2538` |
| **Hive Shadow** | Panels and HUD plates in the game | `#2B1638` plum | `#E8566C` coral | `#FFB347` honey | `#FFF3D6` cream |

The game uses Honey Wax and Hive Shadow, which match the logo's amber, coral and plum.
Hive Shadow is dark, so cream text reads on it. Its core is 90 % opaque and its edge
72 %, a little of the game shows through, and it has no hover halo.

### Text contrast, measured on the Unity render above

Method: the median core colour beside the label, against the rendered ink. Ratios are
WCAG 2.x contrast. The guide for gameplay text is at least 4.5 : 1.

| Element | Normal | Hover | Pressed | Focused | Disabled |
|---|---|---|---|---|---|
| Honey Wax button | 10.7 : 1 | 10.7 : 1 | 9.0 : 1 | 10.7 : 1 | 3.5 : 1 |
| Frosted Ice button | 11.8 : 1 | 11.8 : 1 | 9.9 : 1 | 11.8 : 1 | 3.6 : 1 |
| Alabaster panel title | 11.9 : 1 | | | | |
| Packed Snow panel title | 12.0 : 1 | | | | |

Disabled labels are dimmed on purpose. WCAG does not apply its contrast minimum to
disabled controls, but these stay above 3 : 1, so they can still be read. The numpy
preview script gives the same figures to within 0.1.

## Limitations

- **Sprites are ignored.** The shader draws the shape itself and overwrites the sprite
  UVs. A sprite assigned to a styled `Image` is stretched over the whole shape, and
  atlas sub-rectangles are lost.
- **The halo can overlap.** The hover halo draws up to 7 canvas units outside the button.
  Buttons placed closer together than that will overlap slightly on hover.
- **Text is still legacy uGUI `Text`.**
- **Hive Shadow contrast depends on the scene.** Its edge lets the game show through.
  The interface captures measure cream body text at 6.3 : 1 or more on it, but a very
  bright scene behind a HUD plate lowers that.
