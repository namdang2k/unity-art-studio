---
name: ui-sprite-atlas
description: >-
  Creates, configures, and optimizes Unity 6 SpriteAtlas V2 (.spriteatlasv2) assets
  for uGUI and 2D game sprites via an automated prebuild pipeline (Built-in or
  Addressables late-binding), including uGUI 9-slice-safe packing, Master/Variant
  atlases, and mobile ASTC platform overrides. Use when the user asks to create,
  pack, group, or optimize sprite atlases for UI or 2D sprites in Unity.
---

# Unity UI & 2D SpriteAtlas V2 (`ui-sprite-atlas`)

Follow this workflow to generate clean, build-safe **SpriteAtlas V2** (`.spriteatlasv2`) assets for Unity 6 projects without breaking 9-slice uGUI sprites or mixing Editor/Runtime APIs.

## Golden Rules (SpriteAtlas V2)

1. **Strict Editor vs. Runtime Separation**:
   - **Editor authoring**: `SpriteAtlasAsset` + `SpriteAtlasImporter` (`UnityEditor.U2D`). Never call `new SpriteAtlas()` or modify `SpriteAtlas` directly in editor scripts.
   - **Runtime queries**: `SpriteAtlas` + `SpriteAtlasManager` (`UnityEngine.U2D`). The only editor-safe call on a loaded `SpriteAtlas` is `SpriteAtlas.GetPackables()`.
2. **Always Enable & Verify Sprite Packer Mode**:
   - Set `EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;` in your prebuild/setup code.
   - Read `EditorSettings.spritePackerMode` back and confirm it is **not** `SpritePackerMode.Disabled` (an atlas created while `Disabled` imports silently but never packs).
3. **Project `Assets/` Only**:
   - Only pack sprites whose asset paths start with `Assets/` (never `Packages/`, built-in Unity assets, or external files).
4. **Two-Step V2 Authoring Pattern**:
   - `SpriteAtlasAsset` → `Add(packables)` → `SpriteAtlasAsset.Save(asset, path)` → `AssetDatabase.ImportAsset(path)` → `AssetImporter.GetAtPath(path) as SpriteAtlasImporter` → configure settings → `importer.SaveAndReimport()`.
5. **Default to Automated Prebuild (`IPreprocessBuildWithReport`)**:
   - Generate/refresh atlases automatically during build unless the user explicitly asks for manual editor authoring or a `[MenuItem]` preview button.

## Step 1: Check Existing Atlas Scripts

Scan the project for files containing `// [UNITY-SKILL:SPRITEATLAS]`.
- If found, report the existing script paths and ask the user whether to:
  1. **Update existing scripts** in place,
  2. **Create new scripts** with different names, or
  3. **Abort** and keep current setup unchanged.

## Step 2: Choose Delivery Mechanism

Ask the user which delivery model fits the sprites:

| Delivery Option | `includeInBuild` | Best For | Scripts Required |
|---|---|---|---|
| **Option A: Built-in Data** | `true` | Core HUD, shared UI chrome (`Assets/Art/UI/Generated`), onboarding, always-loaded sprites | 1 script: `IPreprocessBuildWithReport` |
| **Option B: Addressables Late-Binding** | `false` | Per-feature popups, seasonal events, DLC, localized UI, large icon catalogs | 3 scripts: Prebuild (`IPreprocessBuildWithReport`) + Addressables build (`IPostprocessBuildWithReport`) + Runtime loader (`SpriteAtlasManager.atlasRequested`) |

## Step 3: Pick Atlas Grouping Strategy

Organize UI atlases by **screen lifetime** so opening one popup does not pull unrelated textures into RAM:
- **Folder-based (recommended for Unity Art Studio)**:
  - `Assets/Art/UI/Generated` → `Assets/Atlases/UI_Shared.spriteatlasv2`
  - `Assets/Art/UI/HUD` → `Assets/Atlases/UI_HUD.spriteatlasv2`
  - `Assets/Art/UI/Shop` → `Assets/Atlases/UI_Shop.spriteatlasv2`
- **Naming prefix**: e.g., `icon_` → `Assets/Atlases/UI_Icons.spriteatlasv2`.
- **Master + Variant**: Create a `0.5f` scale variant referencing the master runtime `SpriteAtlas` (`SetMasterAtlas`) for low-RAM mobile devices.

## Step 4: Apply uGUI-Safe Mobile Packing Settings

For uGUI 9-slice buttons, panels, and HUD sprites, always configure `SpriteAtlasImporter` with:
- `textureSettings.generateMipMaps = false` (keeps UI crisp on mobile)
- `textureSettings.filterMode = FilterMode.Bilinear` (or `Point` for pixel art)
- `packingSettings.padding = 4` (prevents bilinear edge bleeding between neighbors)
- `packingSettings.enableRotation = false` (required for uGUI 9-slice / `Image.Type.Sliced` safety)
- `packingSettings.enableTightPacking = false` (required for 9-slice borders; set `true` only for non-sliced icons/characters)
- `packingSettings.enableAlphaDilation = true` (eliminates dark fringes on transparent UI outlines)
- **Platform overrides**:
  - `Android`: `maxTextureSize = 2048`, `format = TextureImporterFormat.ASTC_6x6`
  - `iOS`: `maxTextureSize = 2048`, `format = TextureImporterFormat.ASTC_4x4`

## Step 5: Generate Scripts from Verified Templates

Use the copy-paste-ready Unity 6 C# templates in [references/spriteatlas-v2-templates.md](./references/spriteatlas-v2-templates.md):
- **Template 1**: Built-in UI Prebuild Generator (`IPreprocessBuildWithReport`)
- **Template 2**: Addressables Late-Binding triad (Prebuild + Postprocess + Runtime Loader)
- **Template 3**: Master + Variant Atlas helper

Always include `// [UNITY-SKILL:SPRITEATLAS]` at the top of generated scripts, verify `EditorSettings.spritePackerMode != SpritePackerMode.Disabled`, and never edit `.meta` files manually.
