# UI Asset Specs & Prompt Recipes

Use these specs to keep proportions, backgrounds, and 9-slice structure consistent across all UI assets.

## Quick Reference Matrix

| Category | Aspect Ratio | Target PNG Size | Remove BG | BG Colour in Prompt | 9-Slice |
|---|---|---|---|---|---|
| Horizontal CTA Button | 16:9 or 3:1 | `512x192` | Yes | White (or Magenta if light button) | Yes |
| Pill Button | 3:1 | `512x160` | Yes | White / Magenta | Yes |
| Square / Round Icon Button | 1:1 | `256x256` | Yes | White / Magenta | Optional |
| Modal Popup / Card Frame | 1:1 | `512x512` | Yes | Magenta (for white/cream panels) | Yes |
| Slot / Cell Frame | 1:1 | `256x256` | Yes | Magenta / White | Yes |
| Icon / Currency | 1:1 | `256x256` | Yes | White (or Magenta if white icon) | No |
| Badge / Tag / Ribbon | 2:1 | `256x128` | Yes | White / Magenta | Yes |
| Progress Bar Track & Fill | 4:1 or 16:9 | `512x96` | Yes | Magenta / White | Yes |
| Tab Button | 4:3 | `256x192` | Yes | White / Magenta | Yes |
| Hero / Promo Banner | 16:9 or 2:1 | `1024x512` | No | Full-bleed scene | No |
| Icon Pack / Sprite Sheet | 1:1 | `1024x1024` | Yes | White / Magenta | No |

---

## Prompt Templates by Category

Replace `{STYLE}` with the project's art direction (e.g., `"2D casual mobile game cartoon vector UI, bold clean dark-brown outline, glossy cel-shaded bevel, vibrant saturation"`) and `{PALETTE}` with hex colours from `UITheme`.

### 1. Button (9-Slice)
```text
A single horizontal rounded rectangular game UI button background, {STYLE}, coloured {PRIMARY_COLOR} with a subtle top glossy highlight and darker bottom bevel edge. Perfectly symmetrical left-to-right, flat clean central area suitable for 9-slice stretching, centered with generous even margin. Strictly NO text, NO letters, NO icons inside. Isolated on a completely flat solid #FFFFFF white background with no drop shadow onto the background.
```

### 2. Modal Popup / Panel Frame (9-Slice)
```text
A single square game UI popup panel card frame, {STYLE}, warm cream interior {SURFACE_COLOR} with a thick rounded decorative outer border and subtle inner rim. Uniform border thickness on all four sides, large clean flat empty interior for UI text, perfectly symmetrical for 9-slice scaling, centered with generous margin. Strictly NO text, NO buttons, NO icons inside. Isolated on a completely flat solid #FF00FF magenta background with no shadow on the background.
```

### 3. Icon & Currency (1:1)
```text
A single centered 2D game UI icon of {SUBJECT}, {STYLE}, {PALETTE}. Strong bold silhouette readable at small 48dp mobile size, clean crisp outer contour, centered with 15% padding on all sides. Strictly NO text, NO numbers, NO background frame. Isolated on a completely flat solid #FFFFFF white background with no cast shadow.
```

### 4. Badge / Tag / Ribbon
```text
A single horizontal game UI tag badge shape, {STYLE}, coloured {ACCENT_COLOR} with crisp outline and glossy top edge. Clean empty interior for dynamic text overlay, centered with even margin. Strictly NO text, NO letters, NO numbers. Isolated on a completely flat solid #FFFFFF white background with no shadow.
```

### 5. Progress Bar (Track / Fill)
- **Track**: `"A single horizontal rounded capsule progress bar empty track, {STYLE}, dark recessed interior {SURFACE_DARK}, clean outer border, perfectly straight horizontal center for 9-slice, NO text, isolated on flat solid #FFFFFF white background."`
- **Fill**: `"A single horizontal rounded capsule progress bar glossy fill bar, {STYLE}, vibrant {PRIMARY_COLOR} with subtle top shine, straight uniform middle section for 9-slice, NO text, isolated on flat solid #FFFFFF white background."`

### 6. Tab / Shop Card Frame
```text
A single vertical rounded game UI shop card frame, {STYLE}, clean bordered rectangle with subtle header accent strip at top and large open interior, symmetrical left-to-right, NO text, NO icons. Isolated on a completely flat solid #FF00FF magenta background with no shadow.
```

### 7. Hero Banner / Promo Header (Full-Bleed)
```text
A wide 16:9 landscape mobile game promotional UI banner illustration showing {SUBJECT}, {STYLE}, {PALETTE}. Keep focal illustration balanced slightly to the left/right so UI text can sit cleanly on the opposite side. Strictly NO text, NO logos, NO UI buttons baked into the image.
```

### 8. UI Icon Sheet (Grid)
```text
A clean 3x3 grid sprite sheet of 9 matching 2D mobile game UI icons: {LIST_9_ICONS}. {STYLE}, {PALETTE}. Every icon strictly centered inside its own equal grid cell with wide empty spacing between icons, no overlapping borders, no grid lines, no labels or text. Isolated on a completely flat solid #FFFFFF white background.
```
