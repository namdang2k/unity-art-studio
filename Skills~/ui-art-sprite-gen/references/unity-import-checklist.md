# Unity uGUI Sprite Import Checklist

After `process_ui_sprite.py` produces the final RGBA PNG, verify these Unity `TextureImporter` and uGUI settings:

## 1. TextureImporter Settings
- **Texture Type**: `Sprite (2D and UI)`
- **Sprite Mode**: `Single` (or `Multiple` for icon sheets)
- **Alpha Source**: `Input Texture Alpha`
- **Alpha Is Transparency**: `true` (prevents dark fringes on semi-transparent edges)
- **Generate Mip Maps**: `false` (keeps UI crisp; avoids blurry UI on mobile)
- **Wrap Mode**: `Clamp`
- **Filter Mode**: `Bilinear` (or `Point (no filter)` for pixel art)
- **Max Size**: `512` for buttons/panels/icons, `1024` for banners/sheets
- **Compression**: `Normal Quality` (ASTC 6x6 on Android/iOS for smooth gradients; `None` only if banding appears on small icons)

## 2. Applying 9-Slice Borders (`spriteBorder`)
`process_ui_sprite.py --estimate-9slice --json-report` prints:
```json
"spriteBorder": { "left": 48, "bottom": 42, "right": 48, "top": 42 }
```
In Unity's **Sprite Editor** (or via `TextureImporter.spriteBorder = new Vector4(left, bottom, right, top)`):
- `L` = `left`
- `B` = `bottom`
- `R` = `right`
- `T` = `top`

Sanity check:
- `left + right < width - 8` and `top + bottom < height - 8` (leaves a clean stretchable centre band).
- On the uGUI `Image` component: set **Image Type = Sliced**, **Fill Center = true**, and adjust **Pixels Per Unit Multiplier** if corners look too big or too small at runtime.

## 3. Wiring with Unity Art Studio
- **Assign to a single `Image`**: Select the GameObject in Hierarchy → open **Tools → Unity Art Studio → Open Studio → AI Art** → click **Assign to Selected Image**.
- **Bind globally via `UITheme`**: Pick a `UISpriteToken` (e.g. `BtnOrange`, `PanelWhite`, `CoinIcon`) → click **Bind to UITheme & Apply** so every `ThemedImage` using that token updates immediately.
- **Verify mobile UX**: Run the **UX Validator** tab to ensure buttons stay ≥ 48dp (`96px` at 1080p) and decorative images have `raycastTarget = false`.
