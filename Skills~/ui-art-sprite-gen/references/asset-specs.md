# UI Asset Specs & Prompt Recipes (Zero-Background Edition)

> **CRITICAL RULE**: Never request pink/magenta (`#FF00FF`), green screen (`#00FF00`), or coloured backdrops for UI sprites. Always request **`transparent background, PNG with alpha channel, no background, no backdrop`**, or use `render_ui_chrome.py` for native 0-background RGBA rendering.

## Quick Reference Matrix

| Category | Recommended Route | Aspect Ratio | Target PNG Size | 9-Slice |
|---|---|---|---|---|
| Clean Horizontal CTA Button | Route A (`render_ui_chrome.py --kind button`) or Route B | 16:9 / 3:1 | `512x192` | Yes |
| Clean Modal Popup / Card Frame | Route A (`render_ui_chrome.py --kind panel`) or Route B | 1:1 / 3:4 | `512x512` | Yes |
| Ornate / Illustrated Popup Frame | Route B (AI, Transparent PNG) | 3:4 / 1:1 | `512x680` / `512x512` | Yes |
| Slot / Cell Frame | Route A (`render_ui_chrome.py --kind slot`) | 1:1 | `256x256` | Yes |
| Icon & Currency | Route B (AI, Transparent PNG) | 1:1 | `256x256` | No |
| Badge / Tag / Ribbon | Route A (`--kind badge`) or Route B | 2:1 | `256x128` | Yes |
| Progress Bar Track & Fill | Route A (`--kind progress-track` / `progress-fill`) | 4:1 | `512x96` | Yes |
| Tab Button | Route A (`--kind tab`) | 4:3 | `256x192` | Yes |
| Hero / Promo Banner | Route C (AI, Full-Bleed) | 16:9 / 2:1 | `1024x512` | No |
| UI Icon Sheet | Route B (AI, Transparent PNG) | 1:1 | `1024x1024` | No |

---

## Prompt Templates (Route B — AI Image Generation)

Replace `{STYLE}` with the project's art direction and `{PALETTE}` with hex colours from `UITheme`.

### 1. Button (9-Slice)
```text
A single horizontal rounded rectangular game UI button background, {STYLE}, coloured {PRIMARY_COLOR} with a subtle top glossy highlight and darker bottom bevel edge. Perfectly symmetrical left-to-right, flat clean central area suitable for Unity 9-slice stretching, centered with generous even margin. Strictly NO text, NO letters, NO icons inside. Transparent background, PNG with alpha channel, no background, no backdrop, no outer drop shadow.
```

### 2. Modal Popup / Ornate Panel Frame (9-Slice)
```text
A single front-facing flat game UI popup panel frame, {STYLE}, warm cream flat interior {SURFACE_COLOR} with a thick glossy decorative border {PRIMARY_COLOR} and crisp dark outer outline. Uniform border thickness on all four sides, decorations confined to corners so straight edges stretch cleanly for Unity 9-slice, centered with even margin. Strictly NO text, NO buttons, NO icons inside. Transparent background, PNG with alpha channel, no background, no backdrop, no outer glow, no drop shadow.
```

### 3. Icon & Currency (1:1)
```text
A single centered 2D game UI icon of {SUBJECT}, {STYLE}, {PALETTE}. Strong bold silhouette readable at small 48dp mobile size, clean crisp outer contour, centered with 15% padding on all sides. Strictly NO text, NO numbers, NO background frame. Transparent background, PNG with alpha channel, no background, no backdrop, no cast shadow.
```

### 4. Badge / Tag / Ribbon
```text
A single horizontal game UI tag badge shape, {STYLE}, coloured {ACCENT_COLOR} with crisp outline and glossy top edge. Clean empty interior for dynamic text overlay, centered with even margin. Strictly NO text, NO letters, NO numbers. Transparent background, PNG with alpha channel, no background, no backdrop, no outer shadow.
```

### 5. Hero Banner / Promo Header (Route C — Full-Bleed)
```text
A wide 16:9 landscape mobile game promotional UI banner illustration showing {SUBJECT}, {STYLE}, {PALETTE}. Keep focal illustration balanced slightly to one side so UI text can sit cleanly on the opposite side. Strictly NO text, NO logos, NO UI buttons baked into the image.
```

### 6. Dual-Pass Matting Fallback (Only if an AI model outputs an opaque canvas)
If a specific image model ignores `transparent background` and returns an opaque background:
1. **Pass 1**: Generate the asset on a pure `#FFFFFF` white background (NO pink/magenta, NO green screen).
2. **Pass 2**: Edit that exact image with: `"Keep the foreground UI object 100% identical in shape, position, lighting, and colour. Replace ONLY the solid background with flat pure #000000 black."`
3. Run:
   ```bash
   python ./scripts/process_ui_sprite.py --dual-matting --input-white pass1_white.png --input-black pass2_black.png --output final.png --trim --pad 16 --estimate-9slice --json-report
   ```
