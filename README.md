# Unity Art Studio (`com.namdang.art-studio`)

A reusable, **zero-third-party-dependency** Unity 6 UPM package providing a complete uGUI Design System, Editor Scaffolding & Mobile UX Validation Studio, and a **Pluggable AI Art Agent Harness** (defaulting to **Claude CLI** for prompt enhancement + **Antigravity CLI** for image generation).

## Installation (Unity Package Manager)

1. Open **Window → Package Manager**.
2. Click **+ → Add package from git URL...**
3. Enter:
   ```
   https://github.com/namdang2k/unity-art-studio.git
   ```
   *(Or pin a version: `https://github.com/namdang2k/unity-art-studio.git#v1.0.0`)*

## Quick Start

1. Open **Tools → Unity Art Studio → Open Studio** (built with Unity 6 UI Toolkit).
2. **Theme Tab**: Click **Bootstrap Default Theme** to create `Assets/Resources/UI/DefaultUITheme.asset` and auto-discover sprites & TMP fonts from your project. Check live WCAG contrast ratios and click **Apply to Scene / Prefab**.
3. **Builder Tab**: One-click scaffold standardized **Tab Screen**, **Modal Popup**, **List Cell**, **Buttons (48dp+ touch safe)**, **Progress Bar**, or **Badge** — optionally save directly as Prefab and generate a `UIKitPanel` C# stub.
4. **UX Validator Tab**: Scan any Scene, Prefab, or Selection for missing sprites/fonts/references, missing `UILayerTag`, undersized touch targets (<48dp), decorative `raycastTarget`, missing `UISafeArea`, and low contrast — with **Select**, **Auto-Fix**, and **Ad Banner Safe Zone Preview** in Scene View.
5. **AI Art Tab**:
   - Choose **Prompt Harness** (default: **Claude CLI**, also supports Antigravity CLI, Codex CLI, None, Custom CLI).
   - Choose **Image Gen Harness** (default: **Antigravity CLI**, also supports Claude CLI + MCP, Custom CLI).
   - Enter a prompt, pick an **Asset Preset** (`Button 9-Slice`, `Panel Frame 9-Slice`, `Icon / Badge`, `Hero / Banner`, `Custom`), and run either the **2-step flow** (*1. Enhance Prompt → Review/Edit → 2. Generate Image*) or **Enhance & Generate (1-Click)**.
   - Generated PNGs are automatically imported as **Sprite (2D & UI)** (with 9-slice borders for buttons/panels), previewed live inside the Studio, and can be assigned with 1 click to the selected `Image` or bound to any `UITheme` `UISpriteToken`.

## Modifying Existing Game Prefabs

You do **not** have to rebuild your game's existing UI Prefabs from scratch. Unity Art Studio automatically detects **Prefab Mode** (`PrefabStageUtility.GetCurrentPrefabStage()`) and supports full **Undo** (`Ctrl+Z`) across all tabs.

### Recommended Workflow

Double-click any UI `.prefab` in the Project window to open **Prefab Mode**, then open **Tools → Unity Art Studio → Open Studio** alongside it (or select a Prefab instance / child object in the Scene Hierarchy).

### 1. Restyle Existing Prefabs with `UITheme` (Theme Tab)
1. In Prefab Mode, select your existing `Image` or `TMP_Text` GameObjects and attach **`ThemedImage`** or **`ThemedText`** (`ArtStudio.UI`).
2. Pick the matching `Sprite Token` / `Color Token` (on `ThemedImage`) or `Font Token` / `Color Token Override` (on `ThemedText`).
3. In the **Theme** tab, click **Apply to Scene / Prefab** (targets the currently open Prefab Stage automatically) or select a specific subtree and click **Apply to Selection**.
4. Save the Prefab (`Ctrl+S`). Any future edits to `DefaultUITheme.asset` will automatically update every Prefab using `ThemedImage` / `ThemedText` (`[ExecuteAlways]`).

### 2. Replace or Generate Sprites on Existing Prefabs (AI Art Tab)
1. Open your Prefab in Prefab Mode and select the child `Image` you want to restyle (e.g., a button background, popup frame, or icon).
2. In the **AI Art** tab, generate a new asset using **Render Native RGBA (0 BG)** (for crisp 9-slice chrome) or **Enhance & Generate (1-Click)**.
3. Apply it directly to the Prefab in one of two ways:
   - **Single object**: Click **Assign to Selected Image** — assigns the new sprite and automatically sets `Image.Type.Sliced` for 9-slice presets (`Button9Slice`, `PanelFrame9Slice`).
   - **All matching elements**: Pick a `UISpriteToken` and click **Bind to UITheme & Apply** — updates the theme token and pushes the new sprite to every `ThemedImage` in the open Prefab / Scene.
4. Save the Prefab (`Ctrl+S`).

### 3. Add Standardized Widgets Inside Existing Prefabs (Builder Tab)
1. Open your existing Prefab in Prefab Mode and select the parent container `Transform` where the new element should live.
2. In the **Builder** tab, keep **Also Save as Prefab Asset** unchecked and click any widget (**Primary / Secondary / Danger / Teal Button**, **Progress Bar**, **Badge / Tag**, **List / Grid Cell**).
3. The widget spawns directly under the selected `Transform` with 48dp+ touch-safe sizing and active `UITheme` styling. Save the Prefab (`Ctrl+S`).

### 4. Audit & Auto-Fix Existing Prefabs (UX Validator Tab)
1. Open the Prefab in Prefab Mode (or select a Prefab instance in the Hierarchy).
2. In the **UX Validator** tab, click **Scan Scene / Prefab** (or **Scan Selection**).
3. Review the findings (missing sprites/fonts, touch targets `< 48dp`, decorative `raycastTarget`, missing `UISafeArea`, missing `UILayerTag`, low contrast):
   - Click **Select** to jump to the child GameObject inside the Prefab.
   - Click **Fix** on individual issues, or **Fix All Safe Issues** to batch-patch safe problems automatically.
4. Save the Prefab (`Ctrl+S`).

> **Tip (Prefab Instances in a Scene)**: If you modify a Prefab instance in the Scene Hierarchy instead of Prefab Mode, remember to click **Overrides → Apply All** in the Inspector to write those changes back to the `.prefab` asset.

## Bundled Agent Skills (`Skills~/`)

This package ships three Agent Skills under `Skills~/`:
- **`ui-art-sprite-gen`**: End-to-end 2D UI sprite design, native RGBA chrome rendering, transparent AI generation, Python post-processing (`process_ui_sprite.py`), and Unity 9-slice import checklist.
- **`ui-sprite-atlas`**: Unity 6 **SpriteAtlas V2** (`.spriteatlasv2`) automated prebuild workflow (Built-in or Addressables late-binding), uGUI 9-slice-safe packing (`enableRotation = false`, `enableTightPacking = false`), Master/Variant atlases, and mobile ASTC overrides.
- **`ui-prompt-harness`**: Strict Prompt-Harness skill converting Vietnamese/English UI requests + `UIAssetPreset` + `UITheme` hex palettes into clean, single-paragraph English prompts matching Unity Art Studio's 9-slice & transparent RGBA output contracts.

Install all bundled skills in 1 click via:
- **Tools → Unity Art Studio → Install Bundled Skills (Global)** (`~/.gemini/config/skills` & `~/.agents/skills`), or
- **Tools → Unity Art Studio → Install Bundled Skills (This Project)** (`<ProjectRoot>/.agents/skills`), or
- The **Install Bundled Skills** buttons inside **AI Art → Advanced Harness Settings**.

## Requirements

- Unity `6000.0+` with `com.unity.ugui` (includes TextMeshPro).
- For the **AI Art** tab: local CLI binaries installed on your machine (e.g. `claude` and/or `agy`), or any custom CLI harness configured in Advanced Settings.

## Running Package Tests

Add `"testables": ["com.namdang.art-studio"]` to your project's `Packages/manifest.json`, then run `UIArtStudioTests` and `UIHarnessTests` in **Window → General → Test Runner → EditMode**.
