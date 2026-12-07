---
name: ui-art-sprite-gen
description: >-
  End-to-end workflow for designing, generating, post-processing, and importing
  production-ready 2D Unity UI art and sprites (9-slice buttons, popup/panel frames,
  icons, currency badges, progress bars, tabs, cards, banners, and icon sheets).
  Use when the user asks to create, draw, generate, or restyle UI sprites, buttons,
  panels, frames, icons, badges, or HUD graphics for a Unity game.
---

# UI Art & Sprite Generation (`ui-art-sprite-gen`)

Follow this workflow to produce clean, transparent, halo-free 2D UI sprites for Unity uGUI without relying on chroma-key background removal.

## Golden Rule: NEVER Generate a Coloured Background for UI

- **STRICTLY FORBIDDEN**: Never ask for `#FF00FF` magenta/pink, `#00FF00` green screen, checkerboard, or coloured backdrops in UI prompts. Chroma-key backgrounds cause colour spill and pink/green halos that ruin anti-aliased outlines.
- **REQUIRED**: Every UI prompt (except full-bleed Hero Banners) MUST specify:
  > **`transparent background, PNG with alpha channel, no background, no backdrop, no outer drop shadow, isolated UI element only`**

## Step 1: Inspect Project Art Direction & Theme

1. Search for an active `UITheme` (`*UITheme*.asset`) or existing UI art folders (`Assets/**/Art/**`, `Assets/**/UI/**`).
2. Extract 3–4 dominant hex colours and match stroke weight, corner radius, and lighting direction.

## Step 2: Choose the Generation Route

Pick the cleanest route for the asset type (see [references/asset-specs.md](./references/asset-specs.md) for exact recipes):

- **Route A — Native RGBA Vector (`scripts/render_ui_chrome.py`)**: Best for clean 9-slice UI chrome (**Buttons, Popup Panels, Slots, Progress Bars, Badges, Tabs**). Renders at 4× supersampling directly onto a `(0, 0, 0, 0)` transparent canvas — **zero background ever drawn**, zero halo, exact `UITheme` hex colours, exact `spriteBorder` JSON in `< 0.2s`.
- **Route B — AI Image Generation (Transparent PNG)**: Best for **Ornate/Illustrated Popup Frames, Custom Icons, Currency, Mascots, Badges with Artwork**. Prompt explicitly for **`transparent background, PNG with alpha channel, no background, no backdrop, NO text`**.
- **Route C — Full-Bleed AI Image Generation**: For **Hero / Promo Banners** (`16:9` / `2:1`) where transparency is not needed.

## Step 3: Execute Generation

### Route A Example (Native RGBA, 0 Background)
```bash
python ./scripts/render_ui_chrome.py \
  --kind button --size 512x192 \
  --fill "#FA9929" --outline "#5A2D0C" --highlight "#FFFFFF" \
  --output "<Assets/Art/UI/btn_reward_orange.png>" --json-report

python ./scripts/render_ui_chrome.py \
  --kind panel --size 512x512 \
  --fill "#1B3C9E" --outline "#0B1648" --highlight "#FA9929" --surface "#FCF7ED" \
  --output "<Assets/Art/UI/panel_shop_sapphire.png>" --json-report
```

### Route B Example (AI `image-generator`)
Invoke `image-generator` with the English prompt from [references/asset-specs.md](./references/asset-specs.md) (always requesting **transparent background, PNG with alpha channel, no background**).

## Step 4: Post-Process & Verify (`scripts/process_ui_sprite.py`)

Run [scripts/process_ui_sprite.py](./scripts/process_ui_sprite.py) to trim, pad, resize, and compute `spriteBorder`:
- If the AI output **already has transparent corners**, `process_ui_sprite.py` automatically **skips background removal** (`bg_removal_applied: false`) and preserves 100% of the native alpha channel.
- If an AI model ignores the transparent request and outputs an opaque canvas, either:
  1. **Best quality (Dual-Pass Matting)**: Edit the generated image to change only the background to pure black `#000000` (and pure white `#FFFFFF`), then run `--dual-matting --input-white <w.png> --input-black <b.png>` for mathematically exact alpha with zero spill.
  2. **Quick fallback**: Run `--remove-bg --bg-mode auto --tolerance 32 --feather 12 --defringe 1` (includes RGB edge colour decontamination).

```bash
python ./scripts/process_ui_sprite.py \
  --input "<raw.png>" \
  --output "<Assets/Art/UI/panel_shop_offer.png>" \
  --remove-bg --trim --pad 16 --resize 512x512 --estimate-9slice --json-report
```

Visually inspect the output PNG to confirm `transparent_corners: true`, `touches_edge: false`, and zero colour fringe.

## Step 5: Import & Wire in Unity

Follow [references/unity-import-checklist.md](./references/unity-import-checklist.md) to configure `Sprite (2D and UI)`, apply `spriteBorder` `(left, bottom, right, top)`, and bind to `Image` (`Sliced`) or `UITheme`.
