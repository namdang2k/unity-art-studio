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

Follow this 5-step workflow to produce clean, style-consistent, transparent, 9-slice-ready UI sprites for Unity uGUI.

## Step 1: Inspect Project Art Direction & Theme

Before writing any image prompt:
1. Search the project for an active `UITheme` (`*UITheme*.asset`) or existing UI art folders (e.g. `Assets/**/Art/**`, `Assets/**/UI/**`).
2. Note the dominant art style (e.g. casual cartoon vector with bold outlines, glossy cel-shading, flat minimal, pixel art, fantasy painterly) and 3–4 primary hex colours.
3. If the project has reference UI sprites, inspect 1–2 of them so new assets match stroke weight, corner radius, and lighting direction (usually top-left highlight, bottom bevel shadow).

## Step 2: Select Asset Spec & Craft the Prompt

Read [references/asset-specs.md](./references/asset-specs.md) to pick the matching category (**Button 9-Slice**, **Panel Frame 9-Slice**, **Icon / Currency**, **Badge / Tag**, **Progress Bar**, **Tab / Card**, **Hero Banner**, or **Icon Sheet**).

Enforce these non-negotiable UI art prompt rules:
- **No baked-in text**: Never ask for letters or numbers inside buttons, panels, or badges (Unity `TMP_Text` renders text dynamically).
- **Clean solid background for alpha extraction**: Unless generating a full-bleed Hero Banner, require an isolated subject on a **flat, uniform solid background** with zero cast shadow onto the background:
  - Use **solid pure white (`#FFFFFF`)** when the subject has dark outlines / saturated colours.
  - Use **solid bright magenta (`#FF00FF`)** or **solid green (`#00FF00`)** when the subject itself is white or very light (e.g., white popup card, silver/white icon).
- **9-Slice geometry**: For buttons, frames, and progress bars, explicitly specify symmetrical rounded corners, uniform border thickness, and a flat/clean stretchable centre band.
- **Generous margin**: Keep the subject centred with ~10–15% empty margin on all sides so nothing clips at the canvas edge.

## Step 3: Generate the Raw Image

Invoke the image generation capability (e.g. Antigravity `image-generator` subagent) with the crafted English prompt and appropriate aspect ratio from [references/asset-specs.md](./references/asset-specs.md). Save the raw image to a scratch/temp path first (e.g. `<scratch>/raw_<name>.png`).

## Step 4: Post-Process with `process_ui_sprite.py`

Run [scripts/process_ui_sprite.py](./scripts/process_ui_sprite.py) (requires Python 3 + Pillow) to convert the raw image into a clean Unity-ready RGBA PNG and compute exact 9-slice borders:

```bash
# Example: 9-slice horizontal button (auto-detect solid background, trim, pad, resize, estimate 9-slice)
python ./scripts/process_ui_sprite.py \
  --input "<raw.png>" \
  --output "<Assets/Art/UI/btn_reward_gold.png>" \
  --remove-bg --bg-mode auto --tolerance 32 --feather 12 \
  --trim --pad 16 --resize 512x192 --estimate-9slice --json-report

# Example: White popup frame generated on magenta background
python ./scripts/process_ui_sprite.py \
  --input "<raw.png>" \
  --output "<Assets/Art/UI/panel_popup_cream.png>" \
  --remove-bg --bg-mode magenta --tolerance 45 --feather 10 \
  --trim --pad 16 --resize 512x512 --estimate-9slice --json-report

# Example: Square icon (no 9-slice)
python ./scripts/process_ui_sprite.py \
  --input "<raw.png>" \
  --output "<Assets/Art/UI/icon_gift.png>" \
  --remove-bg --bg-mode auto --tolerance 32 --feather 10 \
  --trim --pad 16 --resize 256x256 --json-report
```

Inspect the JSON report:
- Confirm `transparent_corners: true` (for alpha-extracted assets) and `touches_edge: false`.
- Record the computed `spriteBorder` (`left`, `bottom`, `right`, `top`) for Step 5.
- **Visually inspect the processed PNG** (read/view the file) to verify clean edges and no halo or eaten interior highlights. If halos remain, increase `--tolerance` slightly (e.g. `42`) or `--feather 16` and re-run.

## Step 5: Import & Wire in Unity

Follow [references/unity-import-checklist.md](./references/unity-import-checklist.md):
1. Place the final PNG in the project's UI art folder (e.g. `Assets/Art/UI/` or `Assets/Art/Generated/`).
2. Configure `TextureImporter`: `Sprite (2D and UI)`, `Single`, `Alpha Is Transparency = true`, `Mip Maps = false`, and apply the `spriteBorder` values from Step 4 for 9-slice assets.
3. If the project uses **Unity Art Studio** (`UITheme`), bind the sprite to the appropriate `UISpriteToken` or assign it to the target uGUI `Image` (`Image.Type.Sliced` for 9-slice assets).
